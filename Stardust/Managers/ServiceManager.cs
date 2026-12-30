using System.Net.Http;
using NewLife;
using NewLife.Http;
using NewLife.IO;
using NewLife.Log;
using NewLife.Remoting.Clients;
using NewLife.Remoting.Models;
using NewLife.Serialization;
using NewLife.Threading;
using StarAgent.Managers;
using Stardust.Deployment;
using Stardust.Models;

namespace Stardust.Managers;

/// <summary>应用服务管理</summary>
public class ServiceManager : DisposeBase
{
    #region 属性
    /// <summary>应用服务集合</summary>
    public ServiceInfo[]? Services { get; private set; }

    /// <summary>正在运行的应用服务信息</summary>
    public ProcessInfo[] RunningServices
    {
        get
        {
            lock (this)
                return _controllers.Select(e => e.ToModel()).ToArray();
        }
    }

    /// <summary>延迟时间。重启进程或服务的延迟时间，默认3000ms</summary>
    public Int32 Delay { get; set; } = 3000;

    /// <summary>启动挂钩。拉起目标进程时，对dotNet应用注入星尘监控钩子，默认false</summary>
    public Boolean StartupHook { get; set; }

    /// <summary>部署备份目录。为空时使用 Core.config 的 BackupPath</summary>
    public String? BackupPath { get; set; }

    /// <summary>稳定运行多少分钟后保存为回滚包，默认10分钟</summary>
    public Int32 StableMinutes { get; set; } = 10;

    /// <summary>是否启用启动失败自动回滚，默认true</summary>
    public Boolean AutoRollback { get; set; } = true;

    ///// <summary>星尘服务地址</summary>
    //public String Server { get; set; }

    /// <summary>服务改变事件</summary>
    public event EventHandler? ServiceChanged;

    ///// <summary>事件客户端</summary>
    //public IEventProvider EventProvider { get; set; }

    /// <summary>正在运行的应用服务信息</summary>
    internal readonly List<ServiceController> _controllers = [];
    private CsvDb<ProcessInfo>? _db;
    private StarClient? _client;
    private Boolean _backupCleaned;
    #endregion

    #region 构造
    /// <summary>实例化应用服务管理</summary>
    public ServiceManager() { }

    /// <summary>销毁</summary>
    /// <param name="disposing"></param>
    protected override void Dispose(Boolean disposing)
    {
        base.Dispose(disposing);

        Stop(disposing ? "Dispose" : "GC");
    }
    #endregion

    #region 方法
    /// <summary>添加应用服务，或替换同名服务</summary>
    /// <param name="services">应用服务集合</param>
    public Int32 Add(params ServiceInfo[] services)
    {
        var count = 0;
        var list = Services?.ToList() ?? [];
        foreach (var item in services)
        {
            if (item.Name.IsNullOrEmpty()) continue;

            var flag = false;
            for (var i = 0; i < list.Count; i++)
            {
                // 替换更新已有项
                if (list[i].Name.EqualIgnoreCase(item.Name))
                {
                    list[i] = item;
                    flag = true;
                }
            }
            if (!flag)
            {
                list.Add(item);
                count++;
            }
        }

        Services = list.ToArray();

        //_timer?.SetNext(-1);
        CheckNow();

        RaiseServiceChanged();

        return count;
    }

    /// <summary>删除应用服务</summary>
    /// <param name="serviceName"></param>
    /// <returns></returns>
    public Int32 Remove(String serviceName)
    {
        if (serviceName.IsNullOrEmpty()) return 0;

        var count = 0;
        var list = Services?.ToList() ?? [];
        for (var i = list.Count - 1; i >= 0; i--)
        {
            var item = list[i];
            if (item.Name.EqualIgnoreCase(serviceName))
            {
                list.RemoveAt(i);
                count++;
            }
        }

        if (count > 0)
        {
            Services = list.ToArray();

            RaiseServiceChanged();
        }

        return count;
    }

    /// <summary>根据进程查找应用服务控制器</summary>
    /// <param name="processId"></param>
    /// <returns></returns>
    public ServiceController QueryByProcess(Int32 processId)
    {
        if (processId <= 0) return null;

        lock (this)
            return _controllers.FirstOrDefault(e => e.ProcessId == processId);
    }

    /// <summary>开始管理，拉起应用进程</summary>
    public void Start()
    {
        if (_timer != null) return;

        using var span = Tracer?.NewSpan("ServiceManager-Start");

        WriteLog("Starting application service management");

        var data = Setting.Current.DataPath;
        var db = new CsvDb<ProcessInfo>((x, y) => x?.Name == y?.Name) { FileName = data.CombinePath("Service.csv") };
        db.Remove(e => e.UpdateTime.AddDays(1) < DateTime.Now);
        _db = db;

        // 从数据库加载应用状态
        foreach (var item in db.FindAll())
        {
            var controller = new ServiceController
            {
                Manager = this,
                Delay = Delay,

                BackupPath = GetBackupPath(),
                StableMinutes = StableMinutes,
                AutoRollback = AutoRollback,

                EventProvider = _client,
                Tracer = Tracer,
                Log = Log,
            };
            controller.LoadModel(item);
            _controllers.Add(controller);
        }

        _timer = new TimerX(DoWork, null, 1000, 30_000) { Async = true };
    }

    /// <summary>停止管理，按需杀掉进程</summary>
    /// <param name="reason"></param>
    public void Stop(String reason)
    {
        using var span = Tracer?.NewSpan("ServiceManager-Stop", reason);

        WriteLog("Stopping application service management: {0}", reason);

        _timer?.TryDispose();
        _timer = null;

        // 伴随服务停止一起退出
        var svcs = _controllers;
        for (var i = svcs.Count - 1; i >= 0; i--)
        {
            var ctrl = svcs[i];
            if (ctrl.Info != null && ctrl.Info.AutoStop)
            {
                ctrl.Stop(reason);
                svcs.RemoveAt(i);
            }
        }

        SaveDb();
    }

    /// <summary>
    /// 启动所有应用
    /// </summary>
    public void StartAll()
    {
        Start();

        var svcs = Services;
        if (svcs == null) return;

        var changed = false;
        foreach (var item in svcs)
        {
            if (item != null && item.Enable)
            {
                changed |= StartService(item, null);
            }
        }

        // 保存状态
        if (changed) SaveDb();
    }

    /// <summary>
    /// 停止所有应用
    /// </summary>
    /// <param name="reason"></param>
    public void StopAll(String reason)
    {
        List<ServiceController> svcs;
        lock (this)
        {
            svcs = [.. _controllers];
            _controllers.Clear();
        }

        foreach (var ctrl in svcs)
        {
            if (ctrl.Running)
            {
                ctrl.Stop(reason);
            }
        }

        SaveDb();
    }

    /// <summary>启动指定服务</summary>
    /// <param name="serviceName">服务名称</param>
    /// <returns>是否成功启动</returns>
    public Boolean Start(String serviceName)
    {
        if (serviceName.IsNullOrEmpty()) return false;

        var service = Services?.FirstOrDefault(e => e.Name.EqualIgnoreCase(serviceName));
        if (service == null) return false;

        service.Enable = true;
        var result = StartService(service, null);
        RaiseServiceChanged();
        return result;
    }

    /// <summary>停止指定服务</summary>
    /// <param name="serviceName">服务名称</param>
    /// <param name="reason">停止原因</param>
    /// <returns>是否成功停止</returns>
    public Boolean Stop(String serviceName, String reason)
    {
        if (serviceName.IsNullOrEmpty()) return false;

        var service = Services?.FirstOrDefault(e => e.Name.EqualIgnoreCase(serviceName));
        if (service == null) return false;

        // 禁用服务，防止自动重启
        service.Enable = false;
        var result = StopService(serviceName, reason);
        RaiseServiceChanged();
        return result;
    }

    /// <summary>保存应用状态到数据库</summary>
    private void SaveDb()
    {
        var db = _db;
        if (db == null) return;

        List<ProcessInfo> list;
        lock (this)
        {
            list = _controllers.Select(e => e.ToModel()).ToList();
        }

        if (list.Count == 0)
            db.Clear();
        else
            db.Write(list, false);
    }

    /// <summary>检查服务。一般用于改变服务后，让其即时生效</summary>
    //public void CheckService() => DoWork(null);

    private void RaiseServiceChanged() => ServiceChanged?.Invoke(this, EventArgs.Empty);
    #endregion

    #region 服务控制
    /// <summary>检查并启动服务</summary>
    /// <param name="service"></param>
    /// <param name="deploy"></param>
    /// <param name="isCheck">仅检查时，不记录埋点</param>
    /// <returns>本次是否成功启动，原来已启动返回false</returns>
    private Boolean StartService(ServiceInfo service, DeployInfo? deploy, Boolean isCheck = false)
    {
        using var span = isCheck ? null : Tracer?.NewSpan("ServiceManager-StartService", service);
        if (deploy != null) span?.AppendTag(deploy);

        lock (this)
        {
            var controller = _controllers.FirstOrDefault(e => e.Name.EqualIgnoreCase(service.Name));
            if (controller != null)
            {
                controller.EventProvider = _client;
                controller.BackupPath = GetBackupPath();
                controller.StableMinutes = StableMinutes;
                controller.AutoRollback = AutoRollback;
                controller.SetInfo(service);

                if (deploy != null)
                {
                    // 新包到达时给控制器一个全新的失败计数，避免沿用上一个版本的失败次数。
                    // 刚刚回滚掉的版本重复下发时不清零，否则新旧包都失败后会一直重试停不下来
                    var changed = controller.DeployInfo == null;
                    if (!changed)
                    {
                        var old = controller.DeployInfo!;
                        changed = !deploy.Hash.IsNullOrEmpty()
                            ? !deploy.Hash.EqualIgnoreCase(old.Hash)
                            : !deploy.Version.IsNullOrEmpty() && deploy.Version != old.Version;
                    }
                    if (changed)
                    {
                        // 同一失败版本只更新部署信息，不清零失败计数
                        if (!controller.IsFailedVersion(deploy)) controller.ResetErrors();
                        controller.DeployInfo = deploy;
                    }
                    controller.AppId = deploy.Name;
                }

                return controller.Check();
            }

            controller = new ServiceController
            {
                Manager = this,
                Name = service.Name,
                AppId = deploy?.Name,
                //Info = service,
                DeployInfo = deploy,

                BackupPath = GetBackupPath(),
                StableMinutes = StableMinutes,
                AutoRollback = AutoRollback,

                EventProvider = _client,
                Tracer = Tracer,
                Log = Log,
            };
            controller.SetInfo(service);
            _controllers.Add(controller);


            Fix(service);
            if (controller.Start())
            {
                var svc = controller.Info;
                // 任务模式（新版13或旧版3）运行后禁用
                if (svc != null && DeployStrategyFactory.GetActualMode(svc.Mode) == DeployMode.Task && !svc.Enable) RaiseServiceChanged();

                return true;
            }
        }


        return false;
    }

    /// <summary>停止服务</summary>
    /// <param name="serviceName"></param>
    /// <param name="reason"></param>
    /// <returns></returns>
    private Boolean StopService(String serviceName, String reason)
    {
        using var span = Tracer?.NewSpan("ServiceManager-StopService", serviceName);

        ServiceController? controller;
        lock (this)
        {
            controller = _controllers.FirstOrDefault(e => e.Name.EqualIgnoreCase(serviceName));
            if (controller != null)
                _controllers.Remove(controller);
        }

        if (controller != null)
        {
            controller.Stop(reason);
            controller.TryDispose();

            return true;
        }
        else
        {
            span?.AppendTag(L.TLog("Controller for service [{0}] not found", serviceName));
        }

        return false;
    }

    /// <summary>
    /// 设置服务集合，常用于读取配置文件后设置
    /// </summary>
    /// <param name="services"></param>
    public void SetServices(ServiceInfo[] services)
    {
        // 一般由外部配置文件改变而驱动，所以本方法不会引发ServiceChanged事件

        var svcs = Services;
        // 首次加载只是初始化，不存在“变更”，不写变更日志，避免每次启动都误报配置变更
        var loaded = svcs != null;
        var flag = svcs == null || svcs.Length != services.Length;
        if (!flag)
        {
            foreach (var item in services)
            {
                // 如果新服务在原列表里不存在，或者数值不同，则认为有改变
                var s = svcs?.FirstOrDefault(e => e.Name == item.Name);
                if (s == null || s != item && s.ToJson() != item.ToJson())
                {
                    flag = true;
                    break;
                }
            }
        }

        if (flag)
        {
            using var span = Tracer?.NewSpan("ServiceManager-SetServices", services);

            if (loaded) WriteLog("Application service configuration changed");

            // 拷贝，避免应用后无法及时感知变化。具体ServiceInfo也要克隆，否则上面对比service配置信息时永远失败
            Services = services.Select(e => e.Clone()).ToArray();

            _status = 0;
            //_timer?.SetNext(-1);
            CheckNow();
        }
    }

    private async Task UploadService(ServiceInfo[] svcs)
    {
        if (svcs == null) return;
        if (_client == null) return;

        svcs = svcs.Where(e => !e.Name.IsNullOrEmpty()).ToArray();
        if (svcs.Length == 0) return;

        using var span = Tracer?.NewSpan(nameof(UploadService), svcs);
        WriteLog("Reporting application services {0}", svcs.Join(",", e => e.Name));

        await _client.UploadDeploy(svcs);
    }

    private async Task<DeployInfo[]> PullService(Int32 deployId, String deployName, String appName)
    {
        if (Services == null) return null;
        if (_client == null) return null;

        using var span = Tracer?.NewSpan(nameof(PullService), new { deployId, deployName, appName });
        WriteLog("Pulling application services: {0}", appName ?? L.TLog("(all)"));

        var rs = await _client.GetDeploy(deployId, deployName, appName);
        if (rs == null) return null;

        // 数据修正，特别是部署名
        foreach (var deploy in rs)
        {
            var svc = deploy.Service ??= new ServiceInfo();
            if (svc.Name.IsNullOrEmpty())
                svc.Name = deploy.Name!;
        }

        // 过滤应用
        if (deployId > 0 && rs.All(e => e.Id > 0))
            rs = rs.Where(e => e.Id == deployId).ToArray();
        else if (!deployName.IsNullOrEmpty())
            rs = rs.Where(e => e.Service.Name.EqualIgnoreCase(deployName)).ToArray();
        else if (!appName.IsNullOrEmpty())
            rs = rs.Where(e => e.Name.EqualIgnoreCase(appName)).ToArray();

        if (rs.Length > 0)
        {
            WriteLog("Retrieved application services: {0}", rs.Join(",", e => e.Name));
            WriteLog("Available: {0}", rs.Where(e => e.Service != null && e.Service.Enable).Join(",", e => e.Service.Name));
        }

        // 旧版服务
        var svcs = Services.ToList();
        span?.AppendTag("Legacy service: " + svcs.Select(e => e.Name).Join(","));

        var applied = new List<DeployInfo>();

        // 合并
        foreach (var item in rs)
        {
            var svc = item.Service;
            if (svc == null || svc.Name.IsNullOrEmpty()) continue;

            // 外层应用名，内层部署名。主要用于单应用多部署场景
            deployName = svc.Name;

            Fix(svc);
            if (svc.Enable && !item.Url.IsNullOrEmpty()) await Download(item, svc);

            var old = svcs.FirstOrDefault(e => e.Name.EqualIgnoreCase(deployName));
            if (old == null)
            {
                WriteLog("Added [{0}]: Enable={1}", deployName, svc.Enable);

                old = svc;
                //svc.ReloadOnChange = true;

                svcs.Add(old);
            }
            else
            {
                if (!old.Enable && svc.Enable)
                    WriteLog("Enable [{0}]", deployName);
                else if (old.Enable && !svc.Enable)
                    WriteLog("Disable [{0}]", deployName);

                old.FileName = svc.FileName;
                old.Arguments = svc.Arguments;
                old.WorkingDirectory = svc.WorkingDirectory;
                old.UserName = svc.UserName;
                old.Environments = svc.Environments;
                old.Enable = svc.Enable;
                old.AutoStop = svc.AutoStop;
                old.ReloadOnChange = svc.ReloadOnChange;
                old.MaxMemory = svc.MaxMemory;
                old.Mode = svc.Mode;
                old.AllowMultiple = svc.AllowMultiple;
                old.ZipFile = svc.ZipFile;
            }

            applied.Add(item);
        }

        // 新版服务
        span?.AppendTag(svcs);

        Services = svcs.ToArray();

        if (!_backupCleaned)
        {
            _backupCleaned = true;
            try
            {
                CreateBackupStore().Cleanup(Services.Select(e => e.Name), TimeSpan.FromDays(30));
            }
            catch (Exception ex)
            {
                WriteLog("Failed to clean deploy backups: {0}", ex.Message);
            }
        }

        RaiseServiceChanged();

        return applied.ToArray();
    }

    void Fix(ServiceInfo svc)
    {
        var name = svc.Name;
        if (!name.IsNullOrEmpty())
        {
            if (svc.FileName.IsNullOrEmpty()) svc.FileName = $"{name}.zip";

            // 如果没有设置工作目录，默认工作目录是上一级的apps子目录，按应用放置
            if (svc.WorkingDirectory.IsNullOrEmpty()) svc.WorkingDirectory = $"../apps/{name}";
        }
    }

    private String GetBackupPath()
    {
        var path = BackupPath;
        if (path.IsNullOrEmpty()) path = Setting.Current.BackupPath;
        if (path.IsNullOrEmpty()) path = "Backup";

        return path.GetBasePath();
    }

    private DeployBackupStore CreateBackupStore() => new(GetBackupPath())
    {
        Log = Log,
        Tracer = Tracer,
    };

    async Task Download(DeployInfo info, ServiceInfo svc)
    {
        var url = info.Url;
        if (url.IsNullOrEmpty()) return;

        using var span = Tracer?.NewSpan("ServiceManager-Download", info.Url);

        // 下载的文件名必须是压缩包
        var zipName = svc.FileName;
        if (!zipName.EndsWithIgnoreCase(".zip")) zipName = $"{svc.Name}.zip";

        var dst = svc.WorkingDirectory.CombinePath(zipName).AsFile();
        span?.AppendTag(dst.FullName);

        var flag = false;
        if (!dst.Exists)
        {
            WriteLog("File not found: {0}", dst);
            flag = true;
        }
        else if (!info.Hash.IsNullOrEmpty())
        {
            var hash = dst.MD5().ToHex();
            if (!hash.EqualIgnoreCase(info.Hash))
            {
                WriteLog("File hash mismatch: {0} (local) != {1} (remote)", hash, info.Hash);
                flag = true;
            }
        }
        if (!flag)
        {
            var hash = dst.MD5().ToHex();
            WriteLog("File already exists: {0} MD5: {1}", dst, hash);

            svc.ZipFile = dst.FullName;
        }
        if (flag)
        {
            if (_client != null) url = _client.BuildUrl(url);

            WriteLog("Download [{0}]: {1} {2}", svc.Name, info.Version, TrimUrlQuery(url));

            // 先下载到临时目录，再整体拷贝，避免进程退出
            var tmp = Path.GetTempFileName();

            // 下载交给核心库：响应头 15 秒、响应体 300 秒，失败重试 2 次。
            // AB 双机部署时，附件同步存在延迟，首次请求可能命中尚未同步完成的节点（404 或半截文件），
            // 重试时通过工厂重建连接，新连接大概率路由到另一台，同时给附件同步留出时间。
            // 哈希与 Content-Length 不完整校验也由核心库完成，校验失败同样触发重试。
            var options = new HttpDownloadOptions
            {
                HeaderTimeout = TimeSpan.FromSeconds(15),
                DownloadTimeout = TimeSpan.FromSeconds(300),
                RetryCount = 2,
                RetryDelay = TimeSpan.FromSeconds(2),
                ExpectedHash = info.Hash,
                // 目标文件名由调用方决定，避免响应头 Content-Disposition 把文件写到临时目录的另一个文件名
                UseContentDispositionFileName = false,
                ClientFactory = () => new HttpClient(),
            };
            span?.AppendTag($"retry={options.RetryCount}");

            try
            {
                // 超时完全由下载选项分段控制，客户端自身不再设置整体超时
                using var http = new HttpClient { Timeout = System.Threading.Timeout.InfiniteTimeSpan };
                await http.DownloadFileAsync(url, tmp, options).ConfigureAwait(false);

                WriteLog("Download completed; ready to overwrite: {0}", dst.FullName);

                // 覆盖前先尝试提升已经稳定运行满阈值的旧包，避免旧 zip 被新包覆盖后失去回滚目标
                ServiceController? oldController;
                lock (this)
                {
                    oldController = _controllers.FirstOrDefault(e => e.Name.EqualIgnoreCase(svc.Name));
                }
                oldController?.TryMarkGood();

                // 下载覆盖与备份提升/回滚共用同一把锁，避免并发操作同一个 zip
                lock (DeployBackupStore.SyncRoot)
                {
                    var bak = dst.FullName + ".del";
                    var existed = dst.Exists;
                    var moved = false;
                    try
                    {
                        if (existed)
                        {
                            if (File.Exists(bak)) File.Delete(bak);
                            File.Move(dst.FullName, bak);
                            moved = true;
                        }

                        dst.FullName.EnsureDirectory(true);
                        File.Copy(tmp, dst.FullName, true);

                        try { File.Delete(tmp); } catch { }
                        try { if (File.Exists(bak)) File.Delete(bak); } catch { }
                    }
                    catch
                    {
                        // 覆盖失败时尽量恢复原包，避免既没有新包也没有旧包
                        if (moved)
                        {
                            try { if (File.Exists(dst.FullName)) File.Delete(dst.FullName); } catch { }
                            if (File.Exists(bak)) File.Move(bak, dst.FullName);
                        }
                        else if (!existed)
                        {
                            try { if (File.Exists(dst.FullName)) File.Delete(dst.FullName); } catch { }
                        }
                        throw;
                    }
                }

                svc.ZipFile = dst.FullName;
            }
            catch (Exception ex)
            {
                span?.SetError(ex, null);
                WriteLog("Download failed: {0}", ex.Message);

                try
                {
                    File.Delete(tmp);
                }
                catch { }
            }
        }
    }

    /// <summary>去掉下载地址中的查询串，避免把短时下载令牌写入日志</summary>
    /// <param name="url">原始地址</param>
    /// <returns>不含查询串的地址</returns>
    private static String TrimUrlQuery(String? url)
    {
        if (url.IsNullOrEmpty()) return "";

        var p = url.IndexOf('?');
        return p >= 0 ? url[..p] : url;
    }

    Int32 _status;
    Boolean _busy;
    private TimerX? _timer;
    private async Task DoWork(Object state)
    {
        // 如果其它任务正在使用管理器，则跳过这一次检查
        if (_busy) return;

        var svcs = Services;
        if (svcs == null) return;

        using var span = Tracer?.NewSpan("ServiceManager-DoWork", svcs.Length);

        // 应用服务的上报和拉取
        DeployInfo[]? deploys = null;
        if (_client != null && _client.Logined)
        {
            // 上传失败不应该影响本地拉起服务
            try
            {
                //if (_status == 0 && svcs.Length > 0)
                if (_status == 0)
                {
                    var svcs2 = svcs.Where(e => e.Enable || !e.Name.EqualIgnoreCase("test", "test2")).ToArray();
                    if (svcs2.Length > 0) await UploadService(svcs2);

                    _status = 1;
                }

                if (_status == 1)
                {
                    deploys = await PullService(-1, null, null);

                    _status = 2;
                }
            }
            catch (Exception ex)
            {
                XTrace.WriteException(ex);
            }
        }

        // 检查应用服务变化，先停止再启动
        var changed = false;
        svcs = Services ?? [];

        // 停止不再使用的服务 - 在锁内获取快照
        ServiceController[] needStop;
        lock (this)
        {
            needStop = _controllers.Where(c =>
            {
                var service = svcs.FirstOrDefault(e => e.Name.EqualIgnoreCase(c.Name));
                return service == null || !service.Enable;
            }).ToArray();
        }

        foreach (var controller in needStop)
        {
            controller.Stop(L.TLog("Service removed or disabled"));
            lock (this)
            {
                _controllers.Remove(controller);
            }
            changed = true;
        }

        // 停止配置改变的服务
        ServiceController[] needRestart;
        lock (this)
        {
            needRestart = _controllers.Where(c =>
            {
                if (!c.Running || c.Info == null) return false;
                var service = svcs.FirstOrDefault(e => e.Name.EqualIgnoreCase(c.Name));
                if (service == null) return false;
                // 启动成功的短时间内，不认可配置改变
                if (c.StartTime.Year > 2000 && c.StartTime.AddSeconds(5) < DateTime.Now &&
                    service.ToJson() != c.Info.ToJson())
                    return true;
                return false;
            }).ToArray();
        }

        foreach (var controller in needRestart)
        {
            controller.Stop(L.TLog("Configuration changed"));
            lock (this)
            {
                _controllers.Remove(controller);
            }
            changed = true;
        }

        // 检查并启动服务
        foreach (var svc in svcs)
        {
            if (svc != null && svc.Enable)
            {
                changed |= StartService(svc, deploys?.FirstOrDefault(e => e.Service.Name == svc.Name), true);
            }
        }

        // 保存状态
        if (changed) SaveDb();
    }

    /// <summary>马上检查应用服务</summary>
    public void CheckNow() => _timer?.SetNext(-1);

    private IDisposable CreateBusy()
    {
        _busy = true;

        return new MyBusy(this);
    }

    class MyBusy : IDisposable
    {
        private ServiceManager _mgr;
        public MyBusy(ServiceManager mgr) => _mgr = mgr;

        public void Dispose() => _mgr._busy = false;
    }
    #endregion

    #region 安装卸载
    /// <summary>安装服务，添加后启动</summary>
    /// <param name="service"></param>
    /// <returns></returns>
    public ProcessInfo? Install(ServiceInfo service)
    {
        using var span = Tracer?.NewSpan("ServiceManager-Install", service);

        // 设置繁忙，避免同步进行健康检查
        using var busy = CreateBusy();

        Add(service);

        if (!StartService(service, null)) return null;

        SaveDb();

        lock (this)
            return _controllers.FirstOrDefault(e => e.Name.EqualIgnoreCase(service.Name))?.ToModel();
    }

    /// <summary>卸载服务</summary>
    /// <param name="name"></param>
    /// <param name="reason"></param>
    /// <returns></returns>
    public Boolean Uninstall(String name, String reason)
    {
        using var span = Tracer?.NewSpan("ServiceManager-Uninstall", new { name, reason });

        var svc = Services?.FirstOrDefault(e => e.Name.EqualIgnoreCase(name));
        if (svc == null) return false;

        // 设置繁忙，避免同步进行健康检查
        using var busy = CreateBusy();

        StopService(svc.Name, reason);

        SaveDb();

        Remove(svc.Name);

        return true;
    }
    #endregion

    #region 发布事件
    /// <summary>关联订阅事件</summary>
    /// <param name="client"></param>
    public void Attach(StarClient client)
    {
        _client = client;

        // 设置繁忙，避免同步进行健康检查
        using var busy = CreateBusy();

        client.RegisterCommand("deploy/publish", DoControl);
        client.RegisterCommand("deploy/install", DoControl);
        client.RegisterCommand("deploy/start", DoControl);
        client.RegisterCommand("deploy/stop", DoControl);
        client.RegisterCommand("deploy/restart", DoControl);
        client.RegisterCommand("deploy/uninstall", DoControl);
        client.RegisterCommand("deploy/log/list", DeployLogCommands.ListAsync);
        client.RegisterCommand("deploy/log/tail", DeployLogCommands.TailAsync);
        client.RegisterCommand("cert/sync", cmd => CertSyncCommand.SyncAsync(cmd, client));

        //_timer?.SetNext(-1);
        CheckNow();
    }

    private async Task<CommandReplyModel> DoControl(CommandModel cmd)
    {
        using var span = Tracer?.NewSpan("ServiceManager-DoControl", $"{cmd.Command} {cmd.Argument}");

        var my = cmd.Argument?.ToJsonEntity<MyApp>();
        var serviceName = my?.DeployName ?? my?.AppName;
        if (my == null || serviceName.IsNullOrEmpty())
            return new CommandReplyModel { Status = CommandStatus.错误, Data = L.T("Invalid parameter.") };

        var appName = my.AppName;
        WriteLog("{0} Id={1} ServiceName={2} AppName={3}", cmd.Command, my.Id, serviceName, appName);

        var changed = cmd.Command switch
        {
            "deploy/publish" => await OnInstall(my.Id, serviceName, appName, cmd),
            "deploy/install" => await OnInstall(my.Id, serviceName, appName, cmd),
            "deploy/start" => OnStart(serviceName, cmd),
            "deploy/stop" => OnStop(serviceName, cmd),
            "deploy/restart" => OnRestart(serviceName, cmd),
            "deploy/uninstall" => OnUninstall(serviceName, cmd),
            _ => throw new Exception(L.T("Unsupported command [{0}]", cmd.Command)),
        };

        // 保存状态
        if (changed) SaveDb();

        return new CommandReplyModel { Data = L.T("Succeeded") };
    }

    private class MyApp
    {
        public Int32 Id { get; set; }

        public String DeployName { get; set; } = null!;

        public String AppName { get; set; } = null!;
    }

    async Task<Boolean> OnInstall(Int32 deployId, String serviceName, String appName, CommandModel cmd)
    {
        using var span = Tracer?.NewSpan("ServiceManager-Install", cmd.Argument);

        var dis = await PullService(deployId, serviceName, appName).ConfigureAwait(false);
        if (dis == null || dis.Length == 0)
            throw new Exception(L.T("Failed to obtain application information from the server; installation of {0} failed.", serviceName));

        // 马上停止并拉起应用服务，定时器只用于双保险
        var svc = dis[0]?.Service;
        if (svc != null)
        {
            var rs = StopService(svc.Name, cmd.Command);
            //if (rs) Thread.Sleep(Delay);
            StartService(svc, dis[0]);
        }
        else
        {
            span?.AppendTag(L.TLog("Service {0} not found", dis[0]));
        }

        // 尽快调度一次，拉起服务
        //_timer?.SetNext(-1);
        CheckNow();

        return true;
    }

    Boolean OnStart(String serviceName, CommandModel cmd)
    {
        using var span = Tracer?.NewSpan("ServiceManager-Start", cmd);

        var svc = (Services?.FirstOrDefault(e => e.Name.EqualIgnoreCase(serviceName)))
            ?? throw new Exception(L.T("Service [{0}] not found", serviceName));

        var changed = false;
        svc.Enable = true;
        changed |= StartService(svc, null);

        RaiseServiceChanged();

        return changed;
    }

    Boolean OnStop(String serviceName, CommandModel cmd)
    {
        using var span = Tracer?.NewSpan("ServiceManager-Stop", cmd);

        var svc = (Services?.FirstOrDefault(e => e.Name.EqualIgnoreCase(serviceName)))
            ?? throw new Exception(L.T("Service [{0}] not found", serviceName));

        var changed = false;
        svc.Enable = false;
        changed |= StopService(svc.Name, cmd.Command);

        RaiseServiceChanged();

        return changed;
    }

    Boolean OnRestart(String serviceName, CommandModel cmd)
    {
        using var span = Tracer?.NewSpan("ServiceManager-Restart", cmd);

        var svc = (Services?.FirstOrDefault(e => e.Name.EqualIgnoreCase(serviceName)))
            ?? throw new Exception(L.T("Service [{0}] not found", serviceName));

        var changed = false;
        svc.Enable = false;
        changed |= StopService(svc.Name, cmd.Command);
        //if (changed) Thread.Sleep(Delay);
        svc.Enable = true;
        changed |= StartService(svc, null);

        RaiseServiceChanged();

        return changed;
    }

    Boolean OnUninstall(String serviceName, CommandModel cmd)
    {
        using var span = Tracer?.NewSpan("ServiceManager-Uninstall", cmd);

        var svc = (Services?.FirstOrDefault(e => e.Name.EqualIgnoreCase(serviceName)))
            ?? throw new Exception(L.T("Service [{0}] not found", serviceName));

        var changed = false;
        svc.Enable = false;
        changed |= StopService(svc.Name, cmd.Command);

        Remove(serviceName);

        //RaiseServiceChanged();

        return changed;
    }
    #endregion

    #region 日志
    /// <summary>性能追踪</summary>
    public ITracer? Tracer { get; set; }

    /// <summary>日志</summary>
    public ILog Log { get; set; } = Logger.Null;

    /// <summary>写日志</summary>
    /// <param name="format"></param>
    /// <param name="args"></param>
    public void WriteLog(String format, params Object?[] args)
    {
        Log?.Info(format, args);

        var msg = L.TLog(format, args);
        DefaultSpan.Current?.AppendTag(msg);

        if (format.Contains("错误") || format.Contains("失败") || format.Contains("error", StringComparison.OrdinalIgnoreCase) || format.Contains("fail", StringComparison.OrdinalIgnoreCase) || format.Contains("exception", StringComparison.OrdinalIgnoreCase))
            _client?.WriteErrorEvent(nameof(ServiceManager), msg);
        else
            _client?.WriteInfoEvent(nameof(ServiceManager), msg);
    }
    #endregion
}