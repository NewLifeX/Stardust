using System.Text;
using NewLife;
using NewLife.Remoting.Models;
using NewLife.Serialization;
using Stardust.Models;

namespace Stardust.Managers;

/// <summary>部署应用日志文件读取（节点本地）。由 ServiceManager 注册 deploy/log/* 指令。</summary>
public static class DeployLogCommands
{
    /// <summary>单次最多列出的日志文件数</summary>
    public const Int32 MaxListFiles = 100;
    /// <summary>单次最多读取的日志字节数</summary>
    public const Int32 MaxTailBytes = 512 * 1024;

    /// <summary>列出日志目录下的日志文件</summary>
    /// <param name="cmd">指令，参数为日志目录、工作目录与文件名模式</param>
    /// <returns>指令回复，数据为文件清单</returns>
    public static Task<CommandReplyModel> ListAsync(CommandModel cmd)
    {
        try
        {
            var arg = cmd.Argument?.ToJsonEntity<DeployLogListArg>();
            if (arg == null) return Task.FromResult(Error(L.T("Invalid parameter.")));

            var root = ResolveLogRoot(arg.LogDirectory, arg.WorkingDirectory);
            if (root.IsNullOrEmpty()) return Task.FromResult(Error(L.T("Log directory is not configured.")));
            if (!Directory.Exists(root)) return Task.FromResult(Error(L.T("Log directory not found: {0}", root)));

            var pattern = arg.Pattern.IsNullOrEmpty() ? "*.log" : arg.Pattern!;
            var files = new List<DeployLogFileInfo>();
            foreach (var fi in new DirectoryInfo(root).EnumerateFiles(pattern, SearchOption.TopDirectoryOnly)
                         .OrderByDescending(e => e.LastWriteTimeUtc)
                         .Take(MaxListFiles))
            {
                files.Add(new DeployLogFileInfo
                {
                    Name = fi.Name,
                    Size = fi.Length,
                    LastWriteUtc = fi.LastWriteTimeUtc,
                });
            }

            return Task.FromResult(Ok(new DeployLogListResult { Files = files }));
        }
        catch (Exception ex)
        {
            return Task.FromResult(Error(ex.Message));
        }
    }

    /// <summary>读取日志文件尾部内容</summary>
    /// <param name="cmd">指令，参数为日志目录、工作目录、文件名与读取偏移</param>
    /// <returns>指令回复，数据为文件内容与截断标记</returns>
    public static Task<CommandReplyModel> TailAsync(CommandModel cmd)
    {
        try
        {
            var arg = cmd.Argument?.ToJsonEntity<DeployLogTailArg>();
            if (arg == null || arg.File.IsNullOrEmpty()) return Task.FromResult(Error(L.T("Invalid parameter.")));

            if (arg.File.Contains("..", StringComparison.Ordinal) ||
                arg.File.Contains('/') ||
                arg.File.Contains('\\'))
                return Task.FromResult(Error(L.T("Invalid log file name.")));

            var root = ResolveLogRoot(arg.LogDirectory, arg.WorkingDirectory);
            if (root.IsNullOrEmpty()) return Task.FromResult(Error(L.T("Log directory is not configured.")));

            var full = Path.GetFullPath(Path.Combine(root, arg.File!));
            var rootFull = Path.GetFullPath(root);
            if (!full.StartsWith(rootFull, Runtime.Windows ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
                return Task.FromResult(Error(L.T("Access denied.")));

            if (!File.Exists(full)) return Task.FromResult(Error(L.T("Log file not found: {0}", arg.File)));

            var maxBytes = arg.MaxBytes <= 0 ? 256 * 1024 : Math.Min(arg.MaxBytes, MaxTailBytes);
            var fi = new FileInfo(full);
            var readLen = (Int32)Math.Min(maxBytes, fi.Length);
            var offset = arg.Offset;
            if (offset < 0) offset = 0;
            if (offset >= fi.Length) offset = Math.Max(0, fi.Length - readLen);

            var start = fi.Length > readLen ? fi.Length - readLen : 0;
            if (offset > 0 && offset < fi.Length) start = offset;

            var toRead = (Int32)Math.Min(maxBytes, fi.Length - start);
            var buff = new Byte[toRead];
            using (var fs = new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                fs.Seek(start, SeekOrigin.Begin);
                var read = 0;
                while (read < toRead)
                {
                    var n = fs.Read(buff, read, toRead - read);
                    if (n <= 0) break;
                    read += n;
                }
            }

            var content = Encoding.UTF8.GetString(buff);
            var truncated = start > 0 || fi.Length > start + toRead;

            return Task.FromResult(Ok(new DeployLogTailResult
            {
                Content = content,
                Offset = start,
                FileSize = fi.Length,
                Truncated = truncated,
            }));
        }
        catch (Exception ex)
        {
            return Task.FromResult(Error(ex.Message));
        }
    }

    /// <summary>解析日志根目录：绝对路径直接用；否则相对 WorkingDirectory。</summary>
    public static String? ResolveLogRoot(String? logDirectory, String? workingDirectory)
    {
        if (logDirectory.IsNullOrEmpty()) return null;

        var log = logDirectory!.Trim();
        if (Path.IsPathRooted(log)) return Path.GetFullPath(log);

        if (workingDirectory.IsNullOrEmpty()) return Path.GetFullPath(log);

        return Path.GetFullPath(Path.Combine(workingDirectory.Trim(), log));
    }

    static CommandReplyModel Ok(Object data) => new() { Status = CommandStatus.已完成, Data = data.ToJson() };

    static CommandReplyModel Error(String message) => new() { Status = CommandStatus.错误, Data = message };
}

/// <summary>列出日志文件的参数</summary>
public class DeployLogListArg
{
    /// <summary>日志目录。绝对路径，或相对工作目录</summary>
    public String? LogDirectory { get; set; }
    /// <summary>应用工作目录。日志目录为相对路径时以它为准</summary>
    public String? WorkingDirectory { get; set; }
    /// <summary>文件名模式，默认 *.log</summary>
    public String? Pattern { get; set; }
}

/// <summary>读取日志尾部的参数</summary>
public class DeployLogTailArg
{
    /// <summary>日志目录。绝对路径，或相对工作目录</summary>
    public String? LogDirectory { get; set; }
    /// <summary>应用工作目录。日志目录为相对路径时以它为准</summary>
    public String? WorkingDirectory { get; set; }
    /// <summary>日志文件名。仅允许文件名，不允许路径穿越</summary>
    public String? File { get; set; }
    /// <summary>读取偏移。0 表示从尾部开始</summary>
    public Int64 Offset { get; set; }
    /// <summary>本次最多读取字节数</summary>
    public Int32 MaxBytes { get; set; }
}

/// <summary>日志文件清单</summary>
public class DeployLogListResult
{
    /// <summary>日志文件列表，按最后写入时间倒序</summary>
    public IList<DeployLogFileInfo> Files { get; set; } = [];
}

/// <summary>日志文件信息</summary>
public class DeployLogFileInfo
{
    /// <summary>文件名</summary>
    public String Name { get; set; } = null!;
    /// <summary>文件大小（字节）</summary>
    public Int64 Size { get; set; }
    /// <summary>最后写入时间（UTC）</summary>
    public DateTime LastWriteUtc { get; set; }
}

/// <summary>日志尾部内容</summary>
public class DeployLogTailResult
{
    /// <summary>日志文本</summary>
    public String Content { get; set; } = "";
    /// <summary>读取偏移。0 表示从尾部开始</summary>
    public Int64 Offset { get; set; }
    /// <summary>文件总大小（字节）</summary>
    public Int64 FileSize { get; set; }
    /// <summary>是否因超出上限而截断</summary>
    public Boolean Truncated { get; set; }
}
