using System;
using System.ComponentModel;
using System.Diagnostics;
using NewLife;
using NewLife.Agent.Windows;
using NewLife.Log;
using Stardust;
using Stardust.Models;

namespace StarAgent.Managers;

/// <summary>部署策略基类</summary>
/// <remarks>
/// 封装所有策略共用的解压和启动逻辑。
/// 子类通过重写方法来实现不同的部署行为。
/// </remarks>
public abstract class DeployStrategyBase : IDeployStrategy, ITracerFeature
{
    #region 属性
    /// <summary>部署模式</summary>
    public abstract DeployMode Mode { get; }

    /// <summary>是否需要守护进程</summary>
    public abstract Boolean NeedGuardian { get; }

    /// <summary>是否允许接管已存在的进程</summary>
    public virtual Boolean AllowTakeOver => true;

    /// <summary>跟踪器</summary>
    public ITracer? Tracer { get; set; }
    #endregion

    #region 核心方法
    /// <summary>解压部署包</summary>
    /// <param name="context">部署上下文</param>
    /// <returns>是否成功</returns>
    public abstract Boolean Extract(DeployContext context);

    /// <summary>执行应用</summary>
    /// <param name="context">部署上下文</param>
    /// <returns>启动的进程</returns>
    public abstract Process? Execute(DeployContext context);
    #endregion

    #region 辅助方法
    /// <summary>获取Zip文件</summary>
    /// <param name="context"></param>
    /// <returns></returns>
    protected FileInfo? RetrieveZip(DeployContext context)
    {
        var zipFile = context.ZipFile;
        if (zipFile.IsNullOrEmpty()) return null;

        var fi = zipFile.AsFile();
        if (fi != null && fi.Exists) return fi;

        var workDir = context.WorkingDirectory;
        fi = workDir.CombinePath(zipFile).AsFile();
        if (fi != null && fi.Exists) return fi;

        context.WriteLog("Zip file does not exist: {0}", zipFile);
        return null;
    }

    /// <summary>解压Zip文件到目标目录</summary>
    /// <param name="zipFile">Zip文件路径</param>
    /// <param name="targetDir">目标目录</param>
    /// <param name="deploy">部署信息</param>
    /// <param name="log">日志</param>
    /// <remarks>
    /// 先按 <see cref="DeployInfo.Mode"/> 清理目标目录，再解压：完整包清理可执行文件与配置文件，标准包只清理可执行文件，增量包不清理。
    /// 解压到临时目录后逐个文件决定是否覆盖：目标不存在的新文件总是拷贝；未配置 <see cref="DeployInfo.Overwrite"/> 清单时覆盖除配置文件以外的已有文件（保护部署时改过的本地配置）；
    /// 配置了清单时只有清单命中的文件或目录才覆盖。
    /// </remarks>
    protected void ExtractZip(String zipFile, String targetDir, DeployInfo? deploy, ILog log)
    {
        var fi = zipFile.AsFile();
        if (fi == null || !fi.Exists)
        {
            log?.Info(L.T("Zip file does not exist: {0}"), zipFile);
            return;
        }

        log?.Info("Extracting {0} to {1}", fi.Name, targetDir);

        targetDir.EnsureDirectory(false);

        var mode = deploy?.Mode ?? DeployModes.Partial;
        ClearBeforeExtract(targetDir, mode, log);

        var ovs = deploy?.Overwrite?.Split(';', StringSplitOptions.RemoveEmptyEntries);
        var list = ovs?.Select(e => e.Trim()).Where(e => e.Length > 0).ToArray();
        if (list != null && list.Length > 0) log?.Info("Overwrite file list: {0}", deploy?.Overwrite);

        // 先解压到临时目录，再逐个文件决定是否覆盖，避免清单外的已有文件被替换
        var temp = Path.Combine(Path.GetTempPath(), "stardust-extract-" + Guid.NewGuid().ToString("n")[..8]);
        try
        {
            Directory.CreateDirectory(temp);
            fi.Extract(temp, true);

            CopyExtracted(temp, temp, targetDir, list, log);
        }
        finally
        {
            try
            {
                if (Directory.Exists(temp)) Directory.Delete(temp, true);
            }
            catch (Exception ex)
            {
                log?.Warn("Failed to delete temporary directory {0}: {1}", temp, ex.Message);
            }
        }
    }

    /// <summary>按发布模式清理目标目录</summary>
    /// <param name="dir">目标目录</param>
    /// <param name="mode">发布模式</param>
    /// <param name="log">日志</param>
    private void ClearBeforeExtract(String dir, DeployModes mode, ILog? log)
    {
        // 增量包与未指定（0）不清理，保持历史行为
        if (mode != DeployModes.Standard && mode != DeployModes.Full) return;

        var rdi = dir.AsDirectory();
        if (rdi == null || !rdi.Exists) return;

        if (mode == DeployModes.Standard)
        {
            log?.Info("Standard package: clearing executable files in {0}", dir);
            foreach (var item in rdi.GetFiles("*", SearchOption.AllDirectories))
            {
                if (IsExe(item.Extension)) TryDelete(item, log);
            }

            return;
        }

        // 完整包：递归清理可执行文件与配置文件，再清理顶层全部文件，保留子目录中的数据
        log?.Info("Full package: clearing all files in {0}", dir);
        foreach (var item in rdi.GetFiles("*", SearchOption.AllDirectories))
        {
            if (IsExe(item.Extension) || IsConfig(item.Extension)) TryDelete(item, log);
        }
        foreach (var item in rdi.GetFiles())
        {
            TryDelete(item, log);
        }
    }

    /// <summary>删除文件，失败（如被占用）时只记日志</summary>
    /// <param name="fi">文件</param>
    /// <param name="log">日志</param>
    private static void TryDelete(FileInfo fi, ILog? log)
    {
        try
        {
            fi.Delete();
        }
        catch (Exception ex)
        {
            log?.Warn("Failed to delete {0}: {1}", fi.FullName, ex.Message);
        }
    }

    /// <summary>把临时目录中的解压结果按覆盖规则拷贝到目标目录</summary>
    /// <param name="root">解压根目录</param>
    /// <param name="dir">当前遍历目录</param>
    /// <param name="targetDir">目标目录</param>
    /// <param name="ovs">覆盖清单</param>
    /// <param name="log">日志</param>
    private void CopyExtracted(String root, String dir, String targetDir, String[]? ovs, ILog? log)
    {
        var di = dir.AsDirectory();
        if (di == null || !di.Exists) return;

        foreach (var item in di.GetFiles())
        {
            var rel = item.FullName[root.Length..].TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var dst = targetDir.CombinePath(rel);

            // 新文件直接拷贝；有覆盖清单时只覆盖清单命中的文件，否则覆盖除配置文件以外的已有文件
            var copy = !File.Exists(dst) || (ovs != null && ovs.Length > 0 ? IsOverwrite(rel, item.Name, ovs) : !IsConfig(item.Extension));
            if (copy)
            {
                dst.EnsureDirectory(true);
                item.CopyTo(dst, true);
            }
            else
                log?.Info("Skip existing file: {0}", rel);
        }

        foreach (var item in di.GetDirectories())
        {
            // 保留空目录结构
            var rel = item.FullName[root.Length..].TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            targetDir.CombinePath(rel).EnsureDirectory(false);

            CopyExtracted(root, item.FullName, targetDir, ovs, log);
        }
    }

    /// <summary>判断文件是否在覆盖清单内，支持通配符与目录（前缀）匹配</summary>
    /// <param name="rel">相对路径</param>
    /// <param name="name">文件名</param>
    /// <param name="ovs">覆盖清单</param>
    /// <returns>是否覆盖</returns>
    private static Boolean IsOverwrite(String rel, String name, String[]? ovs)
    {
        if (ovs == null || ovs.Length == 0) return false;

        var path = rel.Replace('\\', '/');
        foreach (var item in ovs)
        {
            var pattern = item.Replace('\\', '/');

            // 命中文件（相对路径或文件名），或命中目录前缀
            if (StringHelper.IsMatch(pattern, path, StringComparison.OrdinalIgnoreCase)) return true;
            if (StringHelper.IsMatch(pattern, name, StringComparison.OrdinalIgnoreCase)) return true;
            if (path.StartsWith(pattern.EnsureEnd("/"), StringComparison.OrdinalIgnoreCase)) return true;
        }

        return false;
    }

    /// <summary>判断是否为配置文件</summary>
    /// <param name="ext">文件扩展名</param>
    /// <returns>是否为配置文件</returns>
    protected Boolean IsConfig(String ext) => ext.EndsWithIgnoreCase(".json", ".config", ".xml", ".yml", ".ini");

    /// <summary>判断是否为可执行文件</summary>
    /// <param name="ext">文件扩展名</param>
    /// <returns>是否为可执行文件</returns>
    protected Boolean IsExe(String ext) => ext.EndsWithIgnoreCase(".exe", ".dll", ".pdb", ".jar", ".go", ".py", ".so") || Runtime.Linux && ext.IsNullOrEmpty();

    /// <summary>检索可执行文件，并设置到上下文</summary>
    /// <param name="context"></param>
    /// <param name="workDir"></param>
    /// <returns></returns>
    protected Boolean RetrieveExeFile(DeployContext context, String workDir)
    {
        var args = context.Arguments;

        // 如果没有zip包，直接按FileName处理，无需在工作目录中搜索
        // 此时FileName可能是系统命令（如ping），也可能是带路径的可执行文件
        if (context.ZipFile.IsNullOrEmpty())
        {
            var fileName = context.Service?.FileName;
            if (!fileName.IsNullOrEmpty())
            {
                if (!fileName.Contains('/') && !fileName.Contains('\\'))
                {
                    // 不含路径分隔符的简单命令名（如ping），直接作为系统命令通过PATH解析
                    context.WriteLog("Using system command: {0}", fileName);
                    context.ExecuteFile = fileName;
                    context.Arguments = args;
                    return true;
                }

                // 含路径的FileName，直接检查文件是否存在
                var fullPath = fileName.GetFullPath();
                var fi = fullPath.AsFile();
                if (fi != null && fi.Exists)
                {
                    context.ExecuteFile = fi.FullName;
                    context.Arguments = args;
                    return true;
                }
            }

            context.WriteLog("Unable to find the executable file");
            return false;
        }

        // 有zip包时，解压后在工作目录中查找可执行文件
        var runfile = FindExeFile(workDir, context.Name, ref args);

        if (runfile == null)
        {
            // 按服务名找不到时，检查FileName。有两种情况：
            // 1. 不含路径分隔符的简单命令名（如ping），直接作为系统命令通过PATH解析
            // 2. 含路径分隔符，直接检查文件是否存在
            var fileName = context.Service?.FileName;
            if (!fileName.IsNullOrEmpty())
            {
                if (!fileName.Contains('/') && !fileName.Contains('\\'))
                {
                    context.WriteLog("Using system command: {0}", fileName);
                    context.ExecuteFile = fileName;
                    context.Arguments = args;
                    return true;
                }

                // 含路径的FileName，直接检查文件是否存在
                var fullPath = fileName.GetFullPath();
                var fi = fullPath.AsFile();
                if (fi != null && fi.Exists)
                {
                    context.ExecuteFile = fi.FullName;
                    context.Arguments = args;
                    return true;
                }
            }

            context.WriteLog("Unable to find the executable file");
            return false;
        }

        context.ExecuteFile = runfile.FullName;
        context.Arguments = args;

        return true;
    }

    /// <summary>查找可执行文件</summary>
    /// <param name="path">搜索目录</param>
    /// <param name="name">应用名称</param>
    /// <param name="arguments">启动参数（可能被修改）</param>
    /// <returns>可执行文件</returns>
    protected FileInfo? FindExeFile(String path, String name, ref String? arguments)
    {
        var dir = path.AsDirectory();
        if (dir == null || !dir.Exists) return null;

        using var span = Tracer?.NewSpan("Deploy-FindExeFile", new { path, name, arguments });
        var fis = dir.GetFiles();

        var runfile = fis.FirstOrDefault(e => e.Name.EqualIgnoreCase(name));
        
        // 包名的后缀改为exe（仅 Windows）
        if (runfile == null && Runtime.Windows)
        {
            var exeName = $"{name}.exe";
            runfile = fis.FirstOrDefault(e => e.Name.EqualIgnoreCase(exeName));
        }

        // 第一个参数可能就是可执行文件（dll/jar/exe）
        if (runfile == null && !arguments.IsNullOrEmpty())
        {
            var p = arguments.IndexOf(' ');
            if (p > 0)
            {
                var first = arguments[..p];
                // 提取文件名（去除可能的路径前缀）
                var fileName = Path.GetFileName(first);
                runfile = fis.FirstOrDefault(e => e.Name.EqualIgnoreCase(fileName));
                if (runfile != null) 
                {
                    // 找到文件后，移除参数中的文件名
                    arguments = arguments[(p + 1)..].TrimStart();
                }
            }
            else
            {
                // 参数中只有一个词，可能就是文件名本身
                var fileName = Path.GetFileName(arguments);
                runfile = fis.FirstOrDefault(e => e.Name.EqualIgnoreCase(fileName));
                if (runfile != null)
                {
                    // 移除参数中的文件名
                    arguments = null;
                }
            }
        }

        // 如果当前目录有唯一exe文件，选择它（仅 Windows）
        if (runfile == null && Runtime.Windows)
        {
            var exes = fis.Where(e => e.Extension.EqualIgnoreCase(".exe")).ToList();
            if (exes.Count == 1) runfile = exes[0];
        }

        // 跟配置文件配套的dll
        if (runfile == null)
        {
            var ext = ".runtimeconfig.json";
            var cfg = fis.FirstOrDefault(e => e.Name.EndsWithIgnoreCase(ext));
            if (cfg != null)
            {
                var dllName = $"{cfg.Name[..^ext.Length]}.dll";
                runfile = fis.FirstOrDefault(e => e.Name.EqualIgnoreCase(dllName));
            }
        }

        // 指定名称dll
        if (runfile == null)
        {
            var dllName = $"{name}.dll";
            runfile = fis.FirstOrDefault(e => e.Name.EqualIgnoreCase(dllName));
        }

        // 指定名称jar
        if (runfile == null)
        {
            var jarName = $"{name}.jar";
            runfile = fis.FirstOrDefault(e => e.Name.EqualIgnoreCase(jarName));
        }

        if (runfile != null) span?.AppendTag($"runfile: {runfile.FullName}, args: {arguments}");

        return runfile;
    }

    /// <summary>构建进程启动信息</summary>
    /// <param name="context">部署上下文</param>
    /// <param name="runFile">可执行文件</param>
    /// <returns>进程启动信息</returns>
    protected ProcessStartInfo BuildProcessStartInfo(DeployContext context, FileInfo runFile)
    {
        var service = context.Service;
        var workDir = context.WorkingDirectory;
        var arguments = context.Arguments ?? "";

        // 确保工作目录存在，避免 Process.Start 在 Linux 上因 GetCwd() 失败而抛 FileNotFoundException
        if (!String.IsNullOrEmpty(workDir) && !Directory.Exists(workDir))
        {
            context.WriteLog("The working directory does not exist; attempting to create it: {0}", workDir);
            try
            {
                Directory.CreateDirectory(workDir);
            }
            catch (Exception ex)
            {
                context.WriteLog("Failed to create the working directory; using the current directory: {0}", ex.Message);
                workDir = Environment.CurrentDirectory;
            }
        }

        var si = new ProcessStartInfo
        {
            FileName = runFile.FullName,
            Arguments = arguments,
            WorkingDirectory = workDir,

            // false时目前控制台合并到当前控制台，一起退出；
            // true时目标控制台独立窗口，不会一起退出；
            UseShellExecute = false,
        };
        si.EnvironmentVariables["BasePath"] = workDir;

        // 初始化环境变量追踪字典
        context.EnvironmentVariables = new Dictionary<String, String>
        {
            ["BasePath"] = workDir
        };

        // 调试模式
        if (context.Debug)
        {
            si.UseShellExecute = false;
            si.RedirectStandardError = true;
            si.RedirectStandardOutput = true;
        }

        // 注入星尘监控
        if (context.StartupHook) SetStartupHook(context, runFile, service, si);

        // 设置应用标识。目标应用将使用该标识连接星尘服务端，实现一份应用程序以多个应用身份运行，比如魔方以cube/cube2/cube3等身份运行
        if (!context.AppId.IsNullOrEmpty())
        {
            si.EnvironmentVariables["StarAppId"] = context.AppId;
            context.EnvironmentVariables?["StarAppId"] = context.AppId;
        }

        // 处理dll和jar文件
        if (runFile.Extension.EqualIgnoreCase(".dll"))
        {
            si.FileName = "dotnet";
            si.Arguments = arguments.IsNullOrEmpty() ? runFile.FullName : $"{runFile.FullName} {arguments}";
        }
        else if (runFile.Extension.EqualIgnoreCase(".jar"))
        {
            si.FileName = "java";
            si.Arguments = arguments.IsNullOrEmpty() ? $"-jar {runFile.FullName}" : $"-jar {runFile.FullName} {arguments}";
        }
        else if (Runtime.Linux || Runtime.OSX)
        {
            // Linux/macOS 下，需要给予可执行权限
            Process.Start("chmod", $"+x {runFile.FullName}")?.WaitForExit(5_000);
        }

        // 环境变量。不能用于ShellExecute
        if (!service.Environments.IsNullOrEmpty() && !si.UseShellExecute)
        {
            foreach (var item in service.Environments.SplitAsDictionary("=", ";"))
            {
                if (!item.Key.IsNullOrEmpty())
                {
                    si.EnvironmentVariables[item.Key] = item.Value;
                    context.EnvironmentVariables?[item.Key] = item.Value;
                }
            }
        }

        // 根据 MaxMemory 设置 .NET GC 堆硬上限
        // DOTNET_GCHeapHardLimit 让 GC 主动控制堆大小不超过限制，跨平台有效
        if (service.MaxMemory > 0)
        {
            // 仅对 .NET 应用（dotnet 运行时 或 .dll 文件）
            if (si.FileName.EqualIgnoreCase("dotnet") ||
                (runFile.Extension?.EqualIgnoreCase(".dll") == true))
            {
                var bytes = (UInt64)service.MaxMemory * 1024 * 1024;
                si.EnvironmentVariables["DOTNET_GCHeapHardLimit"] = bytes.ToString("x");
                context.EnvironmentVariables?["DOTNET_GCHeapHardLimit"] = bytes.ToString("x");
            }
        }

        return si;
    }

    /// <summary>设置启动钩子。向目标进程注入星尘监控</summary>
    private static void SetStartupHook(DeployContext context, FileInfo runFile, ServiceInfo service, ProcessStartInfo si)
    {
        if (!service.UserName.IsNullOrEmpty() && service.UserName != Environment.UserName && !Runtime.Windows)
            return;

        var dir = runFile.Directory!.FullName;
        var targets = Directory.GetFiles(dir, "*", SearchOption.TopDirectoryOnly);
        if (targets.Any(e => e.EndsWithIgnoreCase(".runtimeconfig.json")) &&
            !targets.Any(e => e.EqualIgnoreCase("Stardust.dll")))
        {
            var dll = "Stardust.dll".GetFullPath();
            context.WriteLog("Execution directory: {0}, inject: {1}", dir, dll);
            si.EnvironmentVariables["DOTNET_STARTUP_HOOKS"] = dll;
            context.EnvironmentVariables?["DOTNET_STARTUP_HOOKS"] = dll;
        }
    }

    /// <summary>启动进程</summary>
    /// <param name="context">部署上下文</param>
    /// <param name="si">进程启动信息</param>
    /// <returns>启动的进程</returns>
    protected Process? StartProcess(DeployContext context, ProcessStartInfo si)
    {
        var service = context.Service;
        var user = service.UserName;

        context.WriteLog("Working directory: {0}", si.WorkingDirectory);
        context.WriteLog("Startup file: {0}", si.FileName);
        context.WriteLog("Startup arguments: {0}", si.Arguments);
        if (context.EnvironmentVariables is { Count: > 0 })
            context.WriteLog("Environment variables: {0}", context.EnvironmentVariables.Select(e => $"{e.Key}={e.Value}").Join("; "));
        if (!user.IsNullOrEmpty())
            context.WriteLog("Startup user: {0}", user);

        Process? p = null;

        // Windows桌面用户运行
#if NET5_0_OR_GREATER
        // OperatingSystem.IsWindows() 为平台分析器认可的守卫，Runtime.Windows 为业务级判定，两者与或后行为等价
        if (OperatingSystem.IsWindows() && Runtime.Windows && (user == "$" || user == "$$"))
#else
        if (Runtime.Windows && (user == "$" || user == "$$"))
#endif
        {
            // 交互模式直接运行
            if (Environment.UserInteractive)
            {
                si.UserName = null!;
                p = Process.Start(si);
            }
            else
            {
                // 桌面用户运行。$表示在用户桌面上启动进程，$$表示以用户身份启动进程（无需登录桌面）
                var desktop = new Desktop { Log = context.Log };
                var pid = 0u;
                if (user == "$")
                    pid = desktop.StartProcess(si.FileName, si.Arguments, si.WorkingDirectory, false, true);
                else
                    pid = desktop.StartProcessAsUser(si.FileName, si.Arguments, si.WorkingDirectory, null);
                p = Process.GetProcessById((Int32)pid);
            }
        }
        else if (Runtime.Windows && !user.IsNullOrEmpty())
        {
            context.WriteLog("Launching the process as user [{0}] on Windows is likely to fail because no password token is available", user);
            p = Process.Start(si);
        }
        else
        {
            // 指定用户时，以特定用户启动进程
            if (!user.IsNullOrEmpty())
            {
                si.UserName = user;

                // 在Linux系统中，改变目录所属用户
                if (Runtime.Linux)
                {
                    if (!user.Contains(':')) user = $"{user}:{user}";
                    Process.Start("chown", $"-R {user} {si.WorkingDirectory.CombinePath("../").GetBasePath()}")?.WaitForExit(5_000);
                }
            }

            try
            {
                p = Process.Start(si);
            }
            catch (Win32Exception ex)
            {
                context.LastError = ex.Message;
                context.WriteLog("Startup failed: Win32Exception={0} File={1}", ex.NativeErrorCode, si.FileName);
                context.WriteLog(ex.ToString());
                return null;
            }
        }

        if (p == null) return null;

        // 进程优先级
        if (service.Priority != ProcessPriority.Normal)
        {
            context.WriteLog("Priority: {0}", service.Priority);
            p.PriorityClass = service.Priority switch
            {
                ProcessPriority.Idle => ProcessPriorityClass.Idle,
                ProcessPriority.BelowNormal => ProcessPriorityClass.BelowNormal,
                ProcessPriority.Normal => ProcessPriorityClass.Normal,
                ProcessPriority.AboveNormal => ProcessPriorityClass.AboveNormal,
                ProcessPriority.High => ProcessPriorityClass.High,
                ProcessPriority.RealTime => ProcessPriorityClass.RealTime,
                _ => ProcessPriorityClass.Normal,
            };
        }

        // OOM分值。Linux下子进程默认继承父进程（StarAgent）的 -1000，需重置为普通进程
        if (Runtime.Linux && service.OomScoreAdjust != -1000)
        {
            StarClient.SetOomScoreAdj(p.Id, service.OomScoreAdjust);
            if (service.OomScoreAdjust != 0)
                context.WriteLog("OOM score: {0}", service.OomScoreAdjust);
        }

        // 等待启动
        if (context.StartWait > 0 && p.WaitForExit(context.StartWait) && p.ExitCode != 0)
        {
            context.WriteLog("Startup failed: PID={0} ExitCode={1}", p.Id, p.ExitCode);

            if (si.RedirectStandardError)
            {
                var rs = p.StandardOutput.ReadToEnd();
                if (!rs.IsNullOrEmpty()) context.WriteLog(rs);

                rs = p.StandardError.ReadToEnd();
                context.LastError = rs;
                if (!rs.IsNullOrEmpty()) context.WriteLog(rs);
            }

            return null;
        }

        context.WriteLog("Started successfully, PID={0}/{1}", p.Id, p.ProcessName);
        return p;
    }

    /// <summary>作为系统命令执行。文件不存在时通过PATH解析，如ping等系统命令</summary>
    /// <param name="context">部署上下文</param>
    /// <returns>启动的进程</returns>
    protected Process? ExecuteCommand(DeployContext context)
    {
        context.WriteLog("Executing command {0} {1}", context.ExecuteFile, context.Arguments);

        var psi = new ProcessStartInfo
        {
            FileName = context.ExecuteFile,
            Arguments = context.Arguments ?? "",
            WorkingDirectory = context.WorkingDirectory,
            UseShellExecute = false,
        };

        Process? p = null;
        try
        {
            p = Process.Start(psi);
            if (p != null)
            {
                context.WriteLog("Started successfully, PID={0}", p.Id);

                // OOM分值。Linux下子进程默认继承父进程（StarAgent）的 -1000，需重置为普通进程
                var oomScore = context.Service?.OomScoreAdjust ?? 0;
                if (Runtime.Linux && oomScore != -1000)
                    StarClient.SetOomScoreAdj(p.Id, oomScore);
            }
        }
        catch (Exception ex)
        {
            context.LastError = ex.Message;
            context.WriteLog("Command execution failed: {0}", ex.Message);
        }

        return p;
    }
    #endregion
}