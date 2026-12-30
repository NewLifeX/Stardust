using System.Diagnostics;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using NewLife;
using NewLife.Agent;
using NewLife.Agent.Command;
using NewLife.Agent.Models;
using NewLife.Agent.WebPanel.Security;
using NewLife.Configuration;
using NewLife.Log;
using NewLife.Model;
using NewLife.Net;
using NewLife.Remoting;
using NewLife.Remoting.Clients;
using NewLife.Serialization;
using NewLife.Threading;
using Stardust;
using Stardust.Deployment;
using Stardust.Managers;
using Stardust.Models;
using Stardust.Plugins;
using StarAgent.WebPanel;
using IHost = NewLife.Agent.IHost;
using ServiceModel = NewLife.Agent.Models.ServiceModel;
using NewLife.Agent.WebPanel;

namespace StarAgent;

internal class Program
{
    private static void Main(String[] args)
    {
        // 帮助/版本命令不初始化日志与运行时，保持 star 输出干净
        if (PackageCommand.TryRunMeta(args)) return;

        // 必须最先执行：工作线程尚未创建，此时调整运行时参数才有效
        TuneRuntime(args);

        // 小内存设备优先：关掉用不到的协议栈，避免多装载一整套程序集
        TrimRuntimeFeatures();

        // 先按宿主语言初始化日志语言，保证首次写出的配置文件注释即为本地语言，避免稍后改写
        StarLocalization.InitLogCulture();

        // NativeAOT 下自定义命令处理器的元数据需显式保留
        AotRoots.Ensure();

        // 自定义命令处理器必须静态注册：NativeAOT 下程序集类型枚举不可靠，反射扫描会静默丢命令。
        // 依赖上游未发布的 API，仅在本地源码模式下启用；正式包版本仍由反射发现（见 AotRoots 的元数据保留）
#if LOCAL_NEWLIFE_SOURCE
        CommandFactory.RegisterCustomFactory(s => new CommandHandler.ListServices(s));
        CommandFactory.RegisterCustomFactory(s => new CommandHandler.StartService(s));
        CommandFactory.RegisterCustomFactory(s => new CommandHandler.StopService(s));
        CommandFactory.RegisterCustomFactory(s => new CommandHandler.RestartService(s));
#endif

#if NETFRAMEWORK
        // .NET Framework 默认给 POST 附加 Expect: 100-continue 头，请求体要等服务端 100 响应后才发送。
        // 弱网、代理或休眠唤醒场景下容易造成请求体迟到，被服务端按最低速率限制断开（MinRequestBodyDataRate），
        // 导致登录/心跳偶发失败。这里统一关闭，只需设置一次，影响整个进程
        ServicePointManager.Expect100Continue = false;
#endif

#if !NET40
        // 用不到的配置不要输出
        Runtime.CreateConfigOnMissing = false;
#endif

        // star 命令：应用包管理入口。放在控制台日志初始化之前，避免输出日志横幅。
        // 不是 star 命令时返回 false，继续原有服务逻辑
        if (PackageCommand.TryRun(args)) return;

        XTrace.UseConsole();

        var msWait = 3_000;
        if ("-upgrade".EqualIgnoreCase(args))
        {
            // 旧进程拉起新版后只等 3 秒就判定冒烟通过并落盘 success，这里多留 3 秒再交接（-restart 重启服务、
            // -run 正式接管），避免重启动作把旧进程正在写入的事件打断
            msWait = 6_000;
            XTrace.WriteLine("Update mode started; waiting {0} second(s)", msWait / 1000);
            Thread.Sleep(msWait);
        }
        else if ("-delay".EqualIgnoreCase(args))
        {
            XTrace.WriteLine("Delayed startup; waiting {0} second(s)", msWait / 1000);
            Thread.Sleep(msWait);
        }

        var set = StarSetting.Current;
        if (set.IsNew)
        {
#if DEBUG
            set.Server = "http://localhost:6600";
#endif

            set.Save();
        }

        // 用户模式存储配置，方便服务模式读取。因为服务模式无法读取用户和分辨率等信息
        var set2 = StarAgentSetting.Current;

        // 证书目录。平台下发的 HTTPS 证书默认放在代理安装目录的上级 certs，即 /root/agent → /root/certs
        CertManager.Current.CertPath = set2.CertPath.IsNullOrEmpty() ? CertManager.DefaultCertPath : set2.CertPath;
        CertManager.Current.Log = XTrace.Log;

        if (!"-s".EqualIgnoreCase(args) && !"-restart".EqualIgnoreCase(args))
            ThreadPoolX.QueueUserWorkItem(() => LoadUser(set2));

        // 以服务工作时，提高当前进程优先级，确保星尘代理能够有效管控各个应用进程
        if ("-s".EqualIgnoreCase(args) || "-run".EqualIgnoreCase(args))
        {
            try
            {
                var process = Process.GetCurrentProcess();
                process.PriorityClass = ProcessPriorityClass.AboveNormal;
            }
            catch { }
        }

        var svc = new MyService
        {
            StarSetting = set,
            AgentSetting = set2,
            UseAutorun = set2.UseAutorun,

            Log = XTrace.Log,
        };

        // 处理 -server 参数，建议在-start启动时添加
        svc.SetServer(args);

#if !NET40
        // 注册增强版机器信息提供者
        MachineInfo.Provider = new MachineInfoProvider();
#endif

        // Zip发布
        if (svc.RunZipDeploy(args)) return;

        // 修复
        if ("-repair".EqualIgnoreCase(args))
        {
            svc.Repair();
            return;
        }

        svc.Main(args);
    }

    #region 原生分配器调优
    /// <summary>glibc 分配器参数。见 mallopt(3)，均为负数常量</summary>
    private const Int32 M_TRIM_THRESHOLD = -1;
    private const Int32 M_TOP_PAD = -2;
    private const Int32 M_MMAP_THRESHOLD = -3;

    /// <summary>需要注入给运行时的参数。这些开关都在进程初始化阶段读取，只能通过环境变量生效</summary>
    /// <remarks>首项同时作为"已经重载过镜像"的标记，见 <see cref="TuneRuntime"/></remarks>
    private static readonly String[][] _runtimeEnv =
    [
        // glibc 分配器：单竞技场 + 空闲堆及时归还
        ["MALLOC_ARENA_MAX", "1"],
        ["MALLOC_TRIM_THRESHOLD_", "65536"],
        ["MALLOC_MMAP_THRESHOLD_", "65536"],
        ["MALLOC_TOP_PAD_", "0"],
    ];

    /// <summary>setenv 的托管委托</summary>
    private delegate Int32 SetEnvFunc(String name, String value, Int32 overwrite);

    /// <summary>unsetenv 的托管委托</summary>
    private delegate Int32 UnsetEnvFunc(String name);

    /// <summary>execv 的托管委托</summary>
    private delegate Int32 ExecVFunc(String path, [MarshalAs(UnmanagedType.LPArray, ArraySubType = UnmanagedType.LPStr)] String[] argv);

    /// <summary>mallopt 的托管委托</summary>
    private delegate Int32 MalloptFunc(Int32 param, Int32 value);

    /// <summary>选择省内存的启动参数，降低边缘小内存设备上的常驻内存</summary>
    /// <param name="args">命令行参数，只有常驻运行才需要重载镜像</param>
    /// <remarks>
    /// glibc 默认为每个线程准备一个内存竞技场（32 位 1MB、64 位 64MB 虚拟空间），并在竞技场内缓存空闲块；
    /// 星尘代理常驻 20 多个线程，实测在 armv7 设备上仅竞技场就占掉约两成常驻内存。
    /// 又因为默认的 trim/mmap 阈值偏大，空闲堆长时间不归还操作系统。
    /// <para>
    /// 这些开关只能在进程初始化阶段由环境变量决定（运行时 mallopt 改不动，竞技场早已建好），
    /// 因此这里先设好环境变量并原地重新加载自身镜像（execv，PID 不变，宿主 systemd 无感知）。
    /// 省下的是几十 MB，代价是启动慢一些（关闭预编译镜像需要全量 JIT）。
    /// </para>
    /// <para>
    /// 关闭 ICU 不在这里做：它要靠 runtimeconfig 里的 <c>System.Globalization.Invariant</c>，
    /// 才能在运行时初始化阶段就生效——有些嵌入式系统压根没装 ICU，走环境变量注入时
    /// 进程可能在重载镜像之前就先崩了。
    /// </para>
    /// <para>
    /// 环境变量只对本进程有效，星尘代理会托管大量业务进程，新镜像启动后立即 unsetenv，
    /// 避免这些参数被业务进程继承而改变它们的运行时行为。
    /// </para>
    /// <para>不能写成 DllImport("libc")：Linux 上 libc.so 多是链接脚本，直接按库名加载会失败，需显式逐个尝试真实文件名。</para>
    /// </remarks>
    private static void TuneRuntime(String[] args)
    {
        if (!Runtime.Linux) return;

#if NET6_0_OR_GREATER
        // 安装、卸载、启动停止等一次性命令不占用常驻内存，没必要为它们多付一次进程启动
        if (!IsDaemonMode(args)) return;

        try
        {
            if (!TryLoadLibc(out var lib)) return;
            if (GetExport<SetEnvFunc>(lib, "setenv") is not { } setEnv) return;

            if (Environment.GetEnvironmentVariable(_runtimeEnv[0][0]).IsNullOrEmpty())
            {
                // 首次进入：注入环境变量后重启镜像，成功则不会返回
                foreach (var item in _runtimeEnv) setEnv(item[0], item[1], 1);

                if (GetExport<ExecVFunc>(lib, "execv") is { } execv)
                {
                    var cmdline = File.ReadAllBytes("/proc/self/cmdline");
                    var argv = Encoding.UTF8.GetString(cmdline).TrimEnd('\0').Split('\0');
                    // execv 要求 argv 以 NULL 结尾，托管数组不会自动补上，缺失时 exec 直接返回 -1
                    var full = new String[argv.Length + 1];
                    argv.CopyTo(full, 0);
                    if (argv.Length > 0 && !argv[0].IsNullOrEmpty()) execv(GetSelfExe(), full);
                }
            }
            else if (GetExport<UnsetEnvFunc>(lib, "unsetenv") is { } unsetEnv)
            {
                // 重新加载后的镜像：参数已被 glibc 消费，清掉以免被托管的业务进程继承
                foreach (var item in _runtimeEnv) unsetEnv(item[0]);
            }

            // 兜底：exec 不可用（如容器未挂载 /proc）时，阈值类参数仍可在运行时调整
            if (GetExport<MalloptFunc>(lib, "mallopt") is { } mallopt)
            {
                mallopt(M_TRIM_THRESHOLD, 64 * 1024);
                mallopt(M_MMAP_THRESHOLD, 64 * 1024);
                mallopt(M_TOP_PAD, 0);
            }
        }
        catch
        {
            // 非 glibc（如 musl）或受限环境没有这些接口，保持系统默认即可
        }
#endif
    }

    /// <summary>关闭代理用不到的运行时特性，减少程序集装载</summary>
    /// <remarks>
    /// 星尘代理只与服务端做 HTTP/1.1 通信，用不到 HTTP/3。
    /// .NET 在探测 HTTP/3 支持时会连带装载 <c>System.Net.Quic</c>（约 0.5MB 常驻），
    /// 在 arm64 设备上实测确实被加载，小内存设备上没有任何收益，统一关掉。
    /// </remarks>
    private static void TrimRuntimeFeatures()
    {
#if NET6_0_OR_GREATER
        try
        {
            AppContext.SetSwitch("System.Net.SocketsHttpHandler.Http3Support", false);
        }
        catch
        {
            // 开关名字随运行时版本变化时忽略
        }
#endif
    }

    /// <summary>判断是否为常驻运行模式</summary>    /// <param name="args">命令行参数</param>
    /// <returns>常驻或交互运行返回真</returns>
    /// <remarks>安装、卸载等一次性命令不需要为内存优化多付一次进程启动</remarks>
    private static Boolean IsDaemonMode(String[] args)
    {
        if (args == null || args.Length == 0) return true;

        foreach (var item in args)
        {
            if (item.IsNullOrEmpty()) continue;
            if (item.EqualIgnoreCase("-s", "-run", "-restart", "-delay", "-upgrade", "-repair")) return true;
        }

        return false;
    }

#if NET6_0_OR_GREATER
    /// <summary>取当前进程可执行文件的真实路径</summary>
    /// <returns>真实路径，解析失败时返回 /proc/self/exe</returns>
    /// <remarks>
    /// 不能直接把 /proc/self/exe 交给 execv：内核按传入路径的文件名设置进程名，
    /// 进程名会从 dotnet 变成 exe，平台侧按进程名识别代理的逻辑都会失准。
    /// </remarks>
    private static String GetSelfExe()
    {
        try
        {
            if (File.ResolveLinkTarget("/proc/self/exe", true) is { } target && File.Exists(target.FullName)) return target.FullName;
        }
        catch
        {
            // 忽略，退回 /proc/self/exe
        }

        return "/proc/self/exe";
    }

    /// <summary>加载 libc。逐个尝试真实文件名，兼容 glibc 与 musl</summary>
    /// <param name="lib">库句柄</param>
    /// <returns>成功返回真</returns>
    private static Boolean TryLoadLibc(out IntPtr lib)
    {
        foreach (var name in new[] { "libc.so.6", "libc.so", "libc" })
        {
            if (NativeLibrary.TryLoad(name, out lib)) return true;
        }

        lib = IntPtr.Zero;
        return false;
    }

    /// <summary>取导出函数并转换为托管委托</summary>
    /// <typeparam name="TFunc">委托类型</typeparam>
    /// <param name="lib">库句柄</param>
    /// <param name="name">导出名</param>
    /// <returns>委托实例，不存在时返回空</returns>
    /// <remarks>NativeAOT 只支持泛型重载，非泛型的 Type 版本会在 AOT 下抛 PlatformNotSupportedException</remarks>
    private static TFunc? GetExport<TFunc>(IntPtr lib, String name) where TFunc : Delegate
    {
        if (!NativeLibrary.TryGetExport(lib, name, out var fn) || fn == IntPtr.Zero) return null;

        return Marshal.GetDelegateForFunctionPointer<TFunc>(fn);
    }
#endif

    #endregion

    /// <summary>用户模式存储配置，方便服务模式读取。因为服务模式无法读取用户和分辨率等信息</summary>
    /// <param name="set"></param>
    private static void LoadUser(StarAgentSetting set)
    {
        set.UserName = Environment.UserName;

        var info = new NodeInfo();
#if NET5_0_OR_GREATER
        // OperatingSystem.IsWindows() 为平台分析器认可的守卫，与 Runtime.Windows 与或后行为等价
        if (OperatingSystem.IsWindows() && Runtime.Windows) StarClient.FillOnWindows(info);
#else
        if (Runtime.Windows) StarClient.FillOnWindows(info);
#endif
        if (Runtime.Linux) StarClient.FillOnLinux(info);

        set.Dpi = info.Dpi;
        set.Resolution = info.Resolution;

        set.Save();
    }
}

/// <summary>服务类。名字可以自定义</summary>
internal class MyService : ServiceBase, IServiceProvider
{
    public StarSetting StarSetting { get; set; }

    public StarAgentSetting AgentSetting { get; set; }

    /// <summary>宿主服务提供者</summary>
    public IServiceProvider Provider { get; set; }

    private IObjectContainer _container;

    public MyService()
    {
        ServiceName = "StarAgent";
        DisplayName = "Stardust agent";
        Description = "Node guardian agent for Stardust. Deployed on every application server or edge node, providing process supervision, remote deployment, performance metrics collection (CPU/memory/disk/network/GPU), log and metric reporting, and supporting Windows services, Linux systemd, and IoT edge environments.";

        //// 控制应用服务。有些问题，只能控制当前进程管理的服务，而不能管理后台服务管理的应用
        //AddMenu('z', "启动所有应用服务", () => _Manager?.StartAll());
        //AddMenu('x', "停止所有应用服务", () => _Manager?.StopAll("菜单控制"));

        MachineInfo.RegisterAsync();

        _container = ObjectContainer.Current;
        Provider = ObjectContainer.Provider;
    }

    #region Web面板
    /// <summary>创建Web管理面板。返回 StarAgent 定制面板实例</summary>
    /// <param name="service">所属服务</param>
    /// <returns>StarAgent Web管理面板</returns>
    protected override AgentWebPanel CreateWebPanel(ServiceBase service)
    {
        WriteLog("Creating the StarAgent web management panel");

        var set = NewLife.Agent.Setting.Current;
        set.WebPort = AgentSetting.LocalPort;

        // StarAgent 以 staragent.config 为唯一配置入口，启动时同步到框架面板配置
        set.WebBind = AgentSetting.WebBind;
        set.Save();

        ProtectConfigFiles();

        var panel = new StarPanel(service);

        // 安全默认：面板仅本机监听，需要局域网访问时在 staragent.config 配置 WebBind=* 或指定IP
        var address = WebBindHelper.Parse(AgentSetting.WebBind);
        if (address != null)
        {
            panel.Server.Local.Address = address;

            // 地址重用：多实例可监听同一端口，先启动者接收请求，前者退出后由后者接管。
            // 仅回环地址启用，开放到局域网时保持独占，避免端口被本地进程抢占。
            panel.Server.ReuseAddress = IPAddress.IsLoopback(address);
        }

        return panel;
    }

    /// <summary>收紧星尘相关配置文件的权限，避免同机低权限用户读取密钥</summary>
    private static void ProtectConfigFiles()
    {
        foreach (var provider in new IConfigProvider?[] { StarSetting.Provider, StarAgentSetting.Provider, NewLife.Agent.Setting.Provider })
        {
            if (provider is FileConfigProvider file && !file.FileName.IsNullOrEmpty())
                WebPanelSecurity.ProtectFile(file.FileName.GetBasePath());
        }
    }
    #endregion

    #region 服务控制
    protected override void Init()
    {
        base.Init();

        // 自定义Systemd工作模式
        if (Host is Systemd sd)
        {
            var set = sd.Setting;
            set.ServiceName = ServiceName;

            // 无限重试启动
            set.StartLimitInterval = 0;

            // 只杀主进程StarAgent，避免误杀应用进程
            set.KillMode = "process";
            set.KillSignal = "SIGINT";

            // 禁止被OOM杀死
            set.OOMScoreAdjust = -1000;

            // 检查并修正旧版KillMode
            FixSystemdService(set);
        }

        // 创建 star 命令别名。失败不影响服务启动
        StarLauncher.EnsureAlias();
    }

    private void FixSystemdService(SystemdSetting set)
    {
        var servicePath = Systemd.ServicePath;
        if (servicePath.IsNullOrEmpty()) return;

        var file = servicePath.CombinePath($"{set.ServiceName}.service");
        if (!File.Exists(file)) return;

        var txt = File.ReadAllText(file);
        if (!txt.IsNullOrEmpty() && txt.Contains("KillMode") && txt.Contains("StarAgent")) return;

        WriteLog("Legacy service file detected; correcting KillMode");

        Host.Install(UpgradeHealer.BuildServiceModel(this));
    }
    #endregion

    private ApiServer _server;
    private TimerX _timer;
    internal StarClient _Client;
    internal StarFactory _factory;
    private ServiceManager _Manager;
    private PluginManager _PluginManager;
    //private String _lastVersion;
    private AliyunDnsClient? _AliyunDns;

    #region 调度核心
    /// <summary>服务启动</summary>
    /// <remarks>
    /// 安装Windows服务后，服务启动会执行一次该方法。
    /// 控制台菜单按5进入循环调试也会执行该方法。
    /// </remarks>
    public override void StartWork(String reason)
    {
        var set = AgentSetting;

        StartFactory();

        // 应用服务管理
        var manager = new ServiceManager
        {
            Delay = set.Delay,
            StartupHook = set.StartupHook,

            Tracer = _factory?.Tracer,
            Log = XTrace.Log,
        };
        manager.SetServices(set.Services);
        manager.ServiceChanged += OnServiceChanged;

        _Manager = manager;
        _container.AddSingleton(manager);

        // 插件管理器
        var pm = _PluginManager = new PluginManager
        {
            Identity = "StarAgent",
            Provider = this,

            Log = XTrace.Log,
        };
        _container.AddSingleton(pm);

        // 监听端口，用于本地通信
        if (set.LocalPort > 0) StartLocalServer(set.LocalPort);

        // 启动星尘客户端，连接服务端
        StartClient();

        // 自愈历史升级残局：旧版升级失败会留下 *.del 备份、服务入口可能被指向备份文件。
        // 新版进程启动即清理，设备只需重启一次服务即可完成补升级，无需人工登录机器
        HealUpgrade();

        _Manager.Start();
        StarAgentSetting.Provider.Changed += OnSettingChanged;

        // 启动插件
        WriteLog("Starting plugin [{0}]", pm.Identity);
#if NET5_0_OR_GREATER
        // NativeAOT 不能加载新的托管程序集，插件只能编译进代理本体
        if (!System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported)
            WriteLog("NativeAOT build: external plugin assemblies in the plugin directory cannot be loaded; only plugins compiled into the agent are available");
#endif
        pm.Load();
        pm.Init();
        foreach (var item in pm.Plugins)
        {
            if (item is IAgentPlugin plugin)
            {
                try
                {
                    plugin.Start();
                }
                catch (Exception ex)
                {
                    XTrace.WriteException(ex);
                }
            }
        }

        if (_Client != null) _Client.Plugins = pm.Plugins.Select(e => e.GetType().Name.TrimSuffix("Plugin")).ToArray();

        // 辅助任务清理数据
        ThreadPoolX.QueueUserWorkItem(Fix);

        // 启动阿里云DNS动态域名解析
        _AliyunDns = AliyunDnsClient.Start();
        if (_AliyunDns != null) _AliyunDns.Tracer = _factory?.Tracer;

        base.StartWork(reason);
    }

    private void OnSettingChanged(Object? sender, EventArgs eventArgs)
    {
        WriteLog("Reloading application services");

        // 支持动态更新
        //_Manager.Services = AgentSetting.Services;
        _Manager.SetServices(AgentSetting.Services);
    }

    private void OnServiceChanged(Object? sender, EventArgs eventArgs)
    {
        var set = AgentSetting;
        var mgrServices = _Manager.Services ?? [];
        var setServices = set.Services ?? [];

        // 按名称索引配置中的服务
        var setSvcMap = setServices
            .GroupBy(e => e.Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var changed = false;

        // 使用可变列表保存合并结果
        var newServices = setServices.ToList();

        foreach (var mgrSvc in mgrServices)
        {
            if (setSvcMap.TryGetValue(mgrSvc.Name, out var setSvc))
            {
                // 已有服务：用管理器最新值替换（来自平台部署的值更权威）
                var idx = newServices.IndexOf(setSvc);
                if (idx >= 0)
                {
                    // 仅当实际有变化时才替换，避免不必要的写入
                    if (newServices[idx].ToJson() != mgrSvc.ToJson())
                    {
                        newServices[idx] = mgrSvc.Clone();
                        changed = true;
                    }
                }
            }
            else
            {
                // 新增服务：添加到配置，确保持久化
                newServices.Add(mgrSvc.Clone());
                changed = true;
            }
        }

        if (changed)
        {
            set.Services = newServices.ToArray();
            set.Save();
        }
    }

    /// <summary>服务停止</summary>
    /// <remarks>
    /// 安装Windows服务后，服务停止会执行该方法。
    /// 控制台菜单按5进入循环调试，任意键结束时也会执行该方法。
    /// </remarks>
    public override void StopWork(String reason)
    {
        base.StopWork(reason);

        // 停止插件
        WriteLog("Stopping plugin [{0}]", _PluginManager.Identity);
        foreach (var item in _PluginManager.Plugins)
        {
            if (item is IAgentPlugin plugin)
            {
                try
                {
                    plugin.Stop(reason);
                }
                catch (Exception ex)
                {
                    XTrace.WriteException(ex);
                }
            }
        }

        _timer.TryDispose();
        _timer = null;

        _AliyunDns?.Stop();
        _AliyunDns = null;

        StarAgentSetting.Provider.Changed -= OnSettingChanged;
        _Manager.Stop(reason);
        //_Manager.TryDispose();

        _Client?.Logout(reason);
        //_Client.TryDispose();
        _Client = null;

        _factory = null;

        _server.TryDispose();
        _server = null;
    }

    /// <summary>无控制台的前台运行。直接执行 StartWork 的业务主流程并保持进程运行</summary>
    /// <remarks>
    /// CI、SSH、面板与服务冒烟通常没有可读控制台，<see cref="Console.ReadKey(Boolean)"/> 会直接抛异常。
    /// 这类场景保持进程运行，由外部在命中首次心跳后终止；交互终端仍走 NewLife.Agent 的 RunSimulation。
    /// </remarks>
    private void RunForeground(String[] args)
    {
        if ("-delay".EqualIgnoreCase(args)) Thread.Sleep(5_000);

        try
        {
            WriteLog("Run mode: starting business logic");
            StartWork("Run");
            Running = true;

            WriteLog("Run mode: no interactive console; keep running until stopped");
            Thread.Sleep(Timeout.Infinite);
        }
        catch (Exception ex)
        {
            Environment.ExitCode = 1;
            XTrace.WriteException(ex);
        }
        finally
        {
            try
            {
                Running = false;
                StopWork("Run");
                FreeMemory();
            }
            catch (Exception ex)
            {
                XTrace.WriteException(ex);
            }
        }
    }

    protected override void ProcessCommand(String cmd, String[] args)
    {
        // 交互终端继续走 NewLife.Agent 的 RunSimulation（StartWork + DoLoop + 按键停止）；
        // 重定向输入/输出时没有可读控制台，改为直接执行 StartWork 并保持进程运行。
        if (cmd.EqualIgnoreCase("-run") && (Console.IsInputRedirected || Console.IsOutputRedirected))
        {
            RunForeground(args);
            return;
        }

        var source = new CancellationTokenSource();
        Task? task = null;

        // 命令参数包含-restart时，如果重启后还有其它StarAgent进程，则强行杀死
        if (cmd == "-restart" || cmd == "-run" && "-delay".EqualIgnoreCase(args))
        {
            // 异步执行，-run时会阻塞ProcessCommand，导致没有机会杀死僵尸进程
            task = Task.Run(() => DelayKill(source.Token));
        }

        base.ProcessCommand(cmd, args);

        // -restart已完成，通知异步任务执行下一步杀进程操作
        if (task != null)
        {
            // 这里不要取消，否则task内部的Task.Delay会抛出异常
            //source.Cancel();

            try
            {
                // 阻塞等待异步任务完成
                task.Wait(10_000);
            }
            catch { }

            source.Cancel();
        }
    }

    private async Task DelayKill(CancellationToken cancellationToken)
    {
        // 命令参数包含-restart时，如果重启后还有其它StarAgent进程，则强行杀死
        var olds = Process.GetProcessesByName("StarAgent").Select(e => e.Id).ToList();

        await Task.Delay(5_000, cancellationToken);

        var news = Process.GetProcessesByName("StarAgent");
        var pid = Process.GetCurrentProcess().Id;
        foreach (var p in news)
        {
            if (p.Id == pid) continue;

            // 如果该进程前面没有出现过，就是新进程，无需杀死
            if (!olds.Contains(p.Id)) continue;

            WriteLog("Residual process {0}/{1} found during restart; preparing to kill it", p.Id, p.ProcessName);
            try
            {
                p.SafetyKill();
                p.ForceKill();
            }
            catch { }
        }
    }
    #endregion

    /// <summary>自愈历史升级残局</summary>
    /// <remarks>
    /// 旧版代理升级失败后，部署目录会残留 *.del 备份、Update 目录残留旧升级包，服务入口也可能被指向备份文件。
    /// 新版进程启动时清理一次并上报节点事件，设备只需重启一次服务就能完成补升级，不必人工登录机器。
    /// </remarks>
    private void HealUpgrade()
    {
        try
        {
            var msg = UpgradeHealer.Heal(this, XTrace.Log);
            if (msg.IsNullOrEmpty()) return;

            WriteLog("Upgrade self-heal: {0}", msg);
            _Client?.WriteInfoEvent("Upgrade", L.TLog("Post-upgrade self-healing on startup: {0}", msg));
        }
        catch (Exception ex)
        {
            // 自愈失败不能影响服务启动
            XTrace.WriteException(ex);
        }
    }

    #region 客户端启动
    public void StartClient()
    {
        var server = StarSetting.Server;
        if (server.IsNullOrEmpty()) return;

        WriteLog("Initializing server address: {0}", server);

        var set = AgentSetting;
        var client = new MyStarClient(set)
        {
            Name = "Node",
            Server = server,
            //Code = set.Code,
            //Secret = set.Secret,
            ProductCode = "StarAgent",

            Log = XTrace.Log,

            //Manager = _Manager,
            //Host = Host,
            Service = this,
            //AgentSetting = AgentSetting,
        };

        //// 登录后保存证书
        //client.OnLogined += (s, e) =>
        //{
        //    var inf = e.Response;
        //    if (inf != null && !inf.Code.IsNullOrEmpty())
        //    {
        //        set.Code = inf.Code;
        //        set.Secret = inf.Secret;
        //        set.Save();
        //    }
        //};

        // 服务迁移
        client.OnMigration += OnMigration;
        client.OnMigrated += OnMigrated;

        // APM埋点。独立应用名
        client.Tracer = _factory?.Tracer;

        _Manager.Attach(client);

        //// 使用跟踪
        //client.UseTrace();

        _Client = client;
        _container.AddSingleton(client);
        _container.AddSingleton<ICommandClient>(client);
        _container.AddSingleton<IEventProvider>(client);

        // 可能需要多次尝试
        client.Open();
    }

    private void OnMigration(Object? sender, MigrationEventArgs e)
    {
        var svr = e.NewServer;
        // 迁移前只做校验，等新服务器登录成功后再持久化，避免新地址不可达时改坏本地配置
        if (svr.IsNullOrEmpty() || svr.EqualIgnoreCase(StarSetting.Server))
        {
            e.Cancel = true;
        }
        else
        {
            e.Cancel = false;
        }
    }

    private void OnMigrated(Object? sender, MigrationEventArgs e)
    {
        var svr = e.NewServer;
        if (svr.IsNullOrEmpty() || svr.EqualIgnoreCase(StarSetting.Server)) return;

        var setStar = StarSetting;
        setStar.Server = svr;
        setStar.Save();

        _factory?.SetServer(svr);
    }

    public void StartFactory()
    {
        if (_factory == null)
        {
            var server = StarSetting.Server;
            if (!server.IsNullOrEmpty())
            {
                // StarAgent 同时有节点客户端与内置应用客户端，平台默认语言只由节点客户端应用，
                // 避免两个客户端在登录/心跳时重复写入同一个进程级语言设置
                _factory = new StarFactory(new StarOptions
                {
                    Server = server,
                    AppId = "StarAgent",
                    Kind = AppKinds.Server,
                    AcceptPlatformLanguage = false,
                });
                _factory.Register(_container);

                // 激活配置中心，获取PluginServer
                var config = _factory.GetConfig();
                if (config != null) ThreadPoolX.QueueUserWorkItem(() => config.LoadAll());
            }
        }
    }

    public void StartLocalServer(Int32 port)
    {
        try
        {
            // 仅 Udp，局域网广播搜索 + 本地进程 UDP RPC；Tcp 由 HttpServer（Web 面板）接管
            var svr = LocalApiServer.CreateServer(new NetUri(NetType.Udp, IPAddress.Any.ToString(), port), _factory?.Tracer, XTrace.Log);

            // 控制器动作方法需要静态保留，才能被 NativeAOT 裁剪后继续分发。
            // 泛型入口 Register<T>() 会保留 StarService 的方法，并驱动 NewLife.Remoting 源生成器产出静态调用委托；
            // 实例化好再回填给每个动作，避免依赖容器反射构造与属性注入。
            svr.Register<StarService>();
            var service = new StarService
            {
                Provider = this,
                //Host = Host,
                Manager = _Manager,
                //PluginManager = _PluginManager,
                StarSetting = StarSetting,
                AgentSetting = AgentSetting,
                Log = XTrace.Log
            };
            foreach (var act in svr.Manager.Services.Values)
            {
                act.Controller = service;
            }
            _container.AddSingleton(service);

            _server = svr;
            _container.AddSingleton(svr);

            svr.Start();
        }
        catch (Exception ex)
        {
            XTrace.WriteException(ex);
        }
    }

    #endregion

    #region 自动更新
    /// <summary>修复模式启动StarAgent，以修复正式的StarAgent</summary>
    public void Repair()
    {
        WriteLog("Starting StarAgent in repair mode to repair the production StarAgent");

        // 校验当前程序的MD5，避免重复执行
        var mf = "data/repair.md5".GetBasePath();
        if (File.Exists(mf))
        {
            var old = File.ReadAllText(mf);
            // 单文件与 NativeAOT 下 Assembly.Location 恒为空串，改用进程可执行文件路径
#if NET6_0_OR_GREATER
            var binFile = Environment.ProcessPath;
#else
            var binFile = Assembly.GetExecutingAssembly().Location;
#endif
            var md5 = binFile.AsFile().MD5().ToHex();
            if (old == md5) return;

            File.WriteAllText(mf, md5);
        }

        // 查找正式目录
        DirectoryInfo di = null;

        // 初始化Host
        Init();

        var cfg = Host?.QueryConfig(ServiceName);
        if (cfg != null && !cfg.FilePath.IsNullOrEmpty())
        {
            var str = cfg.FilePath;
            var p = str.IndexOf(' ');
            if (p > 0) str = str.Substring(0, p);

            di = str.AsFile().Directory;
        }

        if (di == null || !di.Exists) di = "../agent".GetBasePath().AsDirectory();
        if (!di.Exists) di = "../Agent".GetBasePath().AsDirectory();
        if (!di.Exists) di = "../staragent".GetBasePath().AsDirectory();
        if (!di.Exists) di = "../StarAgent".GetBasePath().AsDirectory();
        if (!di.Exists)
        {
            WriteLog("Target does not exist: {0}", di.FullName);

            var cur = "./".GetBasePath().TrimEnd('/', '\\');
            WriteLog("Current directory: {0}", cur);

            // 遍历所有子目录，但跳过当前
            foreach (var item in "../".GetBasePath().AsDirectory().GetDirectories())
            {
                WriteLog("Check {0}", item.FullName);
                if (item.FullName.TrimEnd('/', '\\').EqualIgnoreCase(cur)) continue;

                var fi = item.GetFiles("StarAgent.dll").FirstOrDefault();
                if (fi != null && fi.Exists)
                {
                    di = fi.Directory;
                    break;
                }
            }
        }

        if (!di.Exists)
        {
            WriteLog("Could not locate the production StarAgent; repair failed.");
            Thread.Sleep(1_000);
            return;
        }

        WriteLog("Production StarAgent directory: {0}", di.FullName);

        // 等待一会，拉起修复进程的进程，可能还有别的善后工作
        Thread.Sleep(5_000);

        WriteLog("Stopping service...");
        //Init();
        Host.Stop(ServiceName);
        //Process.Start("net", $"stop {ServiceName}");
        Thread.Sleep(1_000);

        // 拷贝当前目录所有dll/exe/runtime.json到正式目录
        foreach (var fi in "./".GetBasePath().AsDirectory().GetAllFiles("*.dll;*.exe;*.runtimeconfig.json"))
        {
            try
            {
                WriteLog("Copy {0}", fi.Name);

                var dst = di.FullName.CombinePath(fi.Name);
                if (File.Exists(dst)) File.Move(dst, Path.GetTempFileName());

                fi.CopyTo(dst, true);
            }
            catch (Exception ex)
            {
                Log?.Error(ex.Message);
            }
        }

        WriteLog("Starting service...");
        Host.Start(ServiceName);
        //Process.Start("net", $"start {ServiceName}");
        Thread.Sleep(1_000);
    }
    #endregion

    #region 扩展功能
    protected override void ShowMenu()
    {
        base.ShowMenu();

        var set = StarSetting;
        if (!set.Server.IsNullOrEmpty()) Console.WriteLine(L.T("Server: {0}"), set.Server);
        Console.WriteLine();
    }

    public void SetServer(String[] args)
    {
        var set = StarSetting;
        var set2 = AgentSetting;

        // 处理 -server 参数，建议在-start启动时添加
        if (args != null && args.Length > 0)
        {
            for (var i = 0; i < args.Length - 1; i++)
            {
                if (args[i].EqualIgnoreCase("-server"))
                {
                    set.Server = args[i + 1];
                    set.Save();

                    XTrace.WriteLine("Server changed to: {0}", set.Server);

                    break;
                }
                else if (args[i].EqualIgnoreCase("-project"))
                {
                    set2.Project = args[i + 1];
                    set2.Save();

                    XTrace.WriteLine("Project changed to: {0}", set2.Project);

                    break;
                }
            }
        }
    }

    /// <summary>运行Zip发布文件</summary>
    /// <param name="args"></param>
    /// <returns>是否成功运行</returns>
    public Boolean RunZipDeploy(String[] args)
    {
        if (args == null || args.Length == 0) return false;

        var file = args.FirstOrDefault(e => e.EndsWithIgnoreCase(".zip"));
        if (file.IsNullOrEmpty()) return false;

        XTrace.WriteLine("Running zip deployment file {0}", file);

#pragma warning disable CS0618 // 暂时保留 ZipDeploy 兼容，后续迁移到 IDeployStrategy
        var deploy = new ZipDeploy
        {
            Tracer = _factory?.Tracer,
            Log = XTrace.Log
        };
#pragma warning restore CS0618
        if (!deploy.Parse(args)) return false;

        deploy.Execute();

        return true;
    }
    #endregion

    #region IServiceProvider 成员
    Object IServiceProvider.GetService(Type serviceType)
    {
        if (serviceType == typeof(ServiceManager)) return _Manager;
        if (serviceType == typeof(StarClient)) return _Client;
        if (serviceType == typeof(StarFactory)) return _factory;
        if (serviceType == typeof(ApiServer)) return _server;
        if (serviceType == typeof(ServiceBase)) return this;
        if (serviceType == typeof(IHost)) return Host;

        if (serviceType == typeof(ITracer)) return _factory?.Tracer;

        return Provider?.GetService(serviceType);
    }
    #endregion

    #region 辅助

    /// <summary>清理历史版本文件</summary>
    private void Fix()
    {
        foreach (var fi in "./".AsDirectory().GetFiles("*", SearchOption.TopDirectoryOnly))
        {
            var flag = false;
            if (fi.Name.EndsWithIgnoreCase(".deps.json", ".runtimeconfig.json") && !fi.Name.StartsWithIgnoreCase("StarAgent"))
                flag = true;
            else if (fi.Name.EndsWithIgnoreCase(".tar.gz") && fi.LastAccessTime.AddMonths(1) < DateTime.Now)
                flag = true;
            else if (fi.Name.EndsWithIgnoreCase(".exe") && !Runtime.Windows && !Runtime.Mono)
                flag = true;

            if (flag)
            {
                try
                {
                    _Client?.WriteInfoEvent("Delete", fi.FullName);
                    XTrace.WriteLine("Delete: {0}", fi.FullName);
                    fi.Delete();
                }
                catch (Exception ex)
                {
                    _Client?.WriteErrorEvent("Delete", ex.Message);
                    XTrace.Log.Error(ex.Message);
                }
            }
        }

        var di = "./runtimes".AsDirectory();
        if (di.Exists)
        {
            try
            {
                _Client?.WriteInfoEvent("Delete", di.FullName);
                XTrace.WriteLine("Delete: {0}", di.FullName);
                di.Delete(true);
            }
            catch (Exception ex)
            {
                _Client?.WriteErrorEvent("Delete", ex.Message);
                XTrace.Log.Error(ex.Message);
            }
        }
    }
    #endregion
}
