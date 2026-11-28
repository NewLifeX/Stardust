using System.Text;
using System.Text.RegularExpressions;
using NewLife;
using NewLife.Log;
using Stardust.Deployment;

namespace StarAgent.Managers;

/// <summary>发布站点到nginx</summary>
/// <remarks>
/// 根据部署上下文生成或改写站点配置文件，并通知 nginx 重载。
/// 配置文件路径与站点名由 nginx 配置目录推导，多站点场景下按站点名区分文件。
/// </remarks>
internal class NginxDeploy
{
    #region 属性
    /// <summary>nginx配置文件</summary>
    public String SiteFile { get; set; } = String.Empty;

    /// <summary>nginx配置路径</summary>
    public String ConfigPath { get; set; } = String.Empty;

    /// <summary>配置文件扩展名</summary>
    public String Extension { get; set; } = String.Empty;

    private static String _nginxConfig = String.Empty;
    private static String _nginxExtension = ".conf";
    #endregion

    #region 构造
    static NginxDeploy()
    {
        try
        {
            Init();
        }
        catch (Exception ex)
        {
            XTrace.WriteException(ex);
        }
    }

    public NginxDeploy()
    {
        // 初始化时，nginx配置目录和扩展名已经确定
        ConfigPath = _nginxConfig;
        Extension = _nginxExtension;
    }

    private static void Init()
    {
        // 初始化nginx配置
        var output = "nginx".Execute("-t", 5_000);
        if (!output.IsNullOrEmpty())
        {
            // 匹配nginx.conf路径
            var match = Regex.Match(output, @"nginx: configuration file (.+nginx\.conf) ");
            if (match.Success)
            {
                var nginxConfPath = match.Groups[1].Value.Trim();

                // 2. 读取nginx.conf，查找include行
                if (!String.IsNullOrEmpty(nginxConfPath) && File.Exists(nginxConfPath))
                {
                    var lines = File.ReadAllLines(nginxConfPath);
                    foreach (var line in lines)
                    {
                        var trimmed = line.Trim();
                        if (!trimmed.StartsWith("#") && trimmed.StartsWith("include"))
                        {
                            // 解析include路径
                            var parts = trimmed.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
                            if (parts.Length >= 2)
                            {
                                var includePath = parts[1].TrimEnd(';');
                                // 例如 include /etc/nginx/conf.d/*.conf
                                var dir = Path.GetDirectoryName(includePath);
                                var ext = Path.GetExtension(includePath);
                                if (!String.IsNullOrEmpty(dir) && Directory.Exists(dir))
                                {
                                    _nginxConfig = dir;
                                    _nginxExtension = String.IsNullOrEmpty(ext) ? ".conf" : ext;
                                    break;
                                }
                            }
                        }
                    }

                    if (!_nginxConfig.IsNullOrEmpty()) return;
                }
            }
        }

        // 这里可以加载默认的nginx配置模板

        // 常见nginx配置文件路径
        var commonPaths = new[]
        {
            "/etc/nginx/conf.d",
            "/etc/nginx/sites-enabled",
            "/usr/local/nginx/conf/vhost",
            "/usr/local/nginx/conf.d",
            "C:\\nginx\\conf\\vhost",
            "C:\\nginx\\conf\\sites-enabled",
            "C:\\nginx\\conf\\conf.d",
            "D:\\nginx\\conf\\vhost",
            "D:\\nginx\\conf\\sites-enabled",
            "D:\\nginx\\conf\\conf.d"
        };


        String? bestDir = null;
        String? bestExt = null;
        var maxCount = 0;

        foreach (var path in commonPaths)
        {
            if (Directory.Exists(path))
            {
                // 查找所有配置文件
                var files = Directory.GetFiles(path, "*.*", SearchOption.TopDirectoryOnly)
                    .Where(f => f.EndsWithIgnoreCase(".conf", ".nginx"))
                    .ToList();

                if (files.Count > 0)
                {
                    // 统计后缀名出现次数
                    var extGroup = files.GroupBy(f => Path.GetExtension(f).ToLower())
                        .OrderByDescending(g => g.Count())
                        .FirstOrDefault();

                    if (extGroup != null && extGroup.Count() > maxCount)
                    {
                        bestDir = path;
                        bestExt = extGroup.Key;
                        maxCount = extGroup.Count();
                    }
                }
            }
        }

        if (!String.IsNullOrEmpty(bestDir))
        {
            _nginxConfig = bestDir!;
            _nginxExtension = bestExt ?? ".conf";
        }
        else
        {
            // 没有找到站点配置文件，使用默认
            _nginxConfig = commonPaths.FirstOrDefault(Directory.Exists) ?? "";
            _nginxExtension = ".conf";
        }
    }
    #endregion

    #region 方法
    /// <summary>检测nginx配置文件</summary>
    /// <remarks>
    /// 检测nginx配置文件是否存在nginx配置文件，以.nginx或者.conf结尾，且内部内容包含nginx特征
    /// 目录下可能有多个nginx配置文件，返回所有符合条件的配置文件
    /// </remarks>
    public static IEnumerable<NginxDeploy> DetectNginxConfig(String path)
    {
        //todo: 检测nginx配置文件是否存在nginx配置文件，以.nginx或者.conf结尾，且内部内容包含nginx特征
        // 目录下可能有多个nginx配置文件，返回所有符合条件的配置文件
        if (String.IsNullOrEmpty(path) || !Directory.Exists(path)) yield break;

        var files = Directory.GetFiles(path, "*.*", SearchOption.AllDirectories)
            .Where(f => f.EndsWithIgnoreCase(".nginx", ".conf"));

        foreach (var file in files)
        {
            // 简单判断是否为nginx配置文件
            var content = File.ReadAllText(file);
            if (content.Contains("server") && content.Contains("listen") && content.Contains("location"))
            {
                yield return new NginxDeploy { SiteFile = file, };
            }
        }
    }

    /// <summary>发布站点到nginx</summary>
    public Boolean Publish()
    {
        // 判断配置文件是否存在，然后拷贝到nginx配置目录，并重新加载nginx配置
        if (String.IsNullOrEmpty(SiteFile) || String.IsNullOrEmpty(ConfigPath))
            throw new InvalidOperationException(Localization.Translate("The configuration file or nginx path is not set."));

        if (!File.Exists(SiteFile))
            throw new FileNotFoundException(Localization.Translate("The configuration file does not exist."), SiteFile);

        // 目标nginx配置目录
        var targetDir = ConfigPath;
        if (String.IsNullOrEmpty(targetDir) || !Directory.Exists(targetDir))
            throw new DirectoryNotFoundException(Localization.Translate("The nginx configuration directory does not exist."));

        // 拷贝配置文件
        var targetFile = targetDir.CombinePath(Path.GetFileName(SiteFile));
        if (!Extension.IsNullOrEmpty()) targetFile = Path.ChangeExtension(targetFile, Extension);

        // 解析证书路径。应用包里的证书占位符在这里替换为本机绝对路径，缺少证书指令时自动补全
        var text = CertManager.Current.ResolveConfig(File.ReadAllText(SiteFile));

        // 目标文件不存在，或者内容不一致时，才进行拷贝
        if (File.Exists(targetFile) && File.ReadAllText(targetFile) == text) return false;

        WriteLog("Publishing site configuration to nginx: {0} => {1}", SiteFile, targetFile);

        // 先备份旧配置，nginx -t 校验失败时回滚，避免把可用站点改坏
        var backup = targetFile + ".bak";
        var existed = File.Exists(targetFile);
        if (existed) File.Copy(targetFile, backup, true);

        try
        {
            File.WriteAllText(targetFile, text);

            var (code, output) = ExecuteNginx("-t");
            if (code != 0)
            {
                if (existed)
                    File.Copy(backup, targetFile, true);
                else if (File.Exists(targetFile))
                    File.Delete(targetFile);

                WriteLog("Nginx configuration test failed, the previous configuration has been restored: {0}", output);
                throw new InvalidOperationException(L.T("Nginx configuration test failed, the previous configuration has been restored."));
            }
        }
        finally
        {
            try
            {
                if (File.Exists(backup)) File.Delete(backup);
            }
            catch { }
        }

        // 重新加载nginx配置
        WriteLog("Reloading nginx configuration...");
        ExecuteNginx("-s reload");
        WriteLog("nginx configuration reloaded.");

        return true;
    }

    /// <summary>重新加载 Nginx 配置。证书下发后调用，使新证书立即生效</summary>
    /// <returns>是否执行了重载</returns>
    public static Boolean Reload()
    {
        if (_nginxConfig.IsNullOrEmpty()) return false;

        var (code, output) = ExecuteNginx("-t");
        if (code != 0)
        {
            XTrace.WriteLine("Nginx configuration test failed, reload skipped: {0}", output);
            return false;
        }

        var (code2, output2) = ExecuteNginx("-s reload");
        if (code2 != 0) XTrace.WriteLine("Nginx reload failed: {0}", output2);

        return code2 == 0;
    }

    /// <summary>执行 nginx 命令，合并标准输出与错误输出</summary>
    private static (Int32 code, String output) ExecuteNginx(String arguments)
    {
        var sb = new StringBuilder();

        var exe = "nginx";
        if (Runtime.Windows)
        {
            var path = _nginxConfig.CombinePath("../nginx.exe");
            exe = File.Exists(path) ? path : "nginx.exe";
        }

        var code = exe.Run(arguments, 10_000, line =>
        {
            if (!line.IsNullOrEmpty()) lock (sb) sb.AppendLine(line);
        });

        return (code, sb.ToString().Trim());
    }

    /// <summary>
    /// 重新加载nginx配置
    /// </summary>
    private void ReloadNginx(String nginxDir)
    {
        // 尝试查找nginx可执行文件
        var exeNames = new[] { "nginx.exe", "nginx" };
        String? exePath = null;
        foreach (var exe in exeNames)
        {
            var path = Path.Combine(nginxDir, exe);
            if (File.Exists(path))
            {
                exePath = path;
                break;
            }
        }

        if (exePath == null)
        {
            // 可能nginx在PATH中，尝试直接调用
            exePath = exeNames.First();
        }

        try
        {
            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = exePath,
                Arguments = "-s reload",
                WorkingDirectory = nginxDir,
                CreateNoWindow = true,
                UseShellExecute = false
            };
            using (var proc = System.Diagnostics.Process.Start(psi))
            {
                proc?.WaitForExit(5000);
            }
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(L.T("Failed to reload nginx configuration: ") + ex.Message, ex);
        }
    }
    #endregion

    #region 日志
    public ILog Log { get; set; } = XTrace.Log;

    public void WriteLog(String format, params Object[] args) => Log?.Info(format, args);
    #endregion
}
