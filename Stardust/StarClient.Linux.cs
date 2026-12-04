using System.Diagnostics;
using System.Text.RegularExpressions;
using NewLife;
using NewLife.Log;
using Stardust.Models;

namespace Stardust;

/// <summary>星星客户端 - Linux平台信息采集</summary>
public partial class StarClient
{
    #region 磁盘采样缓存
    /// <summary>上次采样时间戳（毫秒）</summary>
    private static Int64 _lastDiskSampleTime;

    /// <summary>上次采样的磁盘读次数</summary>
    private static Int64 _lastDiskReads;

    /// <summary>上次采样的磁盘写次数</summary>
    private static Int64 _lastDiskWrites;

    /// <summary>上次采样的磁盘活动时间（毫秒）</summary>
    private static Int64 _lastDiskIoTicks;

    private static readonly Object _diskLock = new();
    #endregion

    /// <summary>填充Linux专属信息</summary>
    /// <param name="di">节点信息</param>
    public static void FillOnLinux(NodeInfo di)
    {
        di.MaxOpenFiles = Execute("bash", "-c \"ulimit -n\"")?.Trim().ToInt() ?? 0;

        // 获取GLIBC/musl版本
        di.CLibVersion = GetLibcVersion();

        // 采集桌面Linux的分辨率和DPI
        FillDisplayInfo(di);

        // GPU信息
        di.GPU = GetGpuInfoLinux();
    }

    /// <summary>填充Linux心跳专属信息</summary>
    /// <param name="request">心跳请求</param>
    public static void FillPingOnLinux(PingInfo request)
    {
        try
        {
            // 获取系统负载
            request.SystemLoad = GetLoad1();

            // 获取磁盘IOPS和活动时间
            var (iops, activeTime) = GetDiskStatsLinux();
            request.DiskIOPS = iops;
            request.DiskActiveTime = activeTime;
        }
        catch { }
    }

    private static Double GetLoad1()
    {
        try
        {
            // 读取 /proc/loadavg，格式: "0.00 0.01 0.05 1/156 1234"
            // 第一个数字是1分钟平均负载
            var file = "/proc/loadavg";
            if (File.Exists(file))
            {
                var content = File.ReadAllText(file);
                var parts = content.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length > 0)
                    return parts[0].ToDouble();
            }
        }
        catch { }
        return 0;
    }

    /// <summary>获取磁盘IOPS和活动时间百分比</summary>
    /// <returns>IOPS和活动时间百分比（0-100）</returns>
    private static (Int32 IOPS, Double ActiveTime) GetDiskStatsLinux()
    {
        try
        {
            var file = "/proc/diskstats";
            if (!File.Exists(file)) return (0, 0);

            var content = File.ReadAllText(file);
            var (totalReads, totalWrites, totalIoTicks) = ParseDiskStats(content);

            var now = Runtime.TickCount64;

            lock (_diskLock)
            {
                // 首次采样，保存数据并返回0
                if (_lastDiskSampleTime == 0)
                {
                    _lastDiskSampleTime = now;
                    _lastDiskReads = totalReads;
                    _lastDiskWrites = totalWrites;
                    _lastDiskIoTicks = totalIoTicks;
                    return (0, 0);
                }

                // 计算采样周期（毫秒）
                var elapsed = now - _lastDiskSampleTime;
                if (elapsed <= 0) return (0, 0);

                // 计算差值
                var deltaReads = totalReads - _lastDiskReads;
                var deltaWrites = totalWrites - _lastDiskWrites;
                var deltaIoTicks = totalIoTicks - _lastDiskIoTicks;

                // 处理计数器回绕或重置
                if (deltaReads < 0) deltaReads = totalReads;
                if (deltaWrites < 0) deltaWrites = totalWrites;
                if (deltaIoTicks < 0) deltaIoTicks = totalIoTicks;

                // 更新上次采样数据
                _lastDiskSampleTime = now;
                _lastDiskReads = totalReads;
                _lastDiskWrites = totalWrites;
                _lastDiskIoTicks = totalIoTicks;

                // 计算IOPS：差值除以时间（转换为秒）
                var elapsedSeconds = elapsed / 1000.0;
                var iops = (Int32)((deltaReads + deltaWrites) / elapsedSeconds);

                // 计算活动时间百分比：io_ticks（毫秒）除以采样周期（毫秒）
                // 如果有多块磁盘，totalIoTicks是所有磁盘中最大的io_ticks
                // 活动时间换算成 0~1 的比例：服务端 percent 字段按比例存储，展示时再乘 100
                var activeTime = deltaIoTicks * 1.0 / elapsed;
                if (activeTime > 1) activeTime = 1;

                return (iops, Math.Round(activeTime, 4));
            }
        }
        catch
        {
            return (0, 0);
        }
    }

    /// <summary>解析 /proc/diskstats 内容，提取读写完成次数和IO活动时间</summary>
    /// <param name="content">/proc/diskstats 原始内容</param>
    /// <returns>读次数、写次数和最大IO活动时间（毫秒）</returns>
    internal static (Int64 TotalReads, Int64 TotalWrites, Int64 MaxIoTicks) ParseDiskStats(String? content)
    {
        if (content.IsNullOrEmpty()) return (0, 0, 0);

        var totalReads = 0L;
        var totalWrites = 0L;
        var maxIoTicks = 0L;

        var lines = content.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
        foreach (var line in lines)
        {
            var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 14) continue;

            // parts[0]=major parts[1]=minor parts[2]=device
            var deviceName = parts[2];

            // 只统计主磁盘（如sda、nvme0n1等），跳过分区（如sda1）
            if (deviceName.StartsWith("loop") || deviceName.StartsWith("ram") || deviceName.StartsWith("dm-"))
                continue;
            if (Regex.IsMatch(deviceName, @"^[a-z]+\d+$") && !deviceName.StartsWith("nvme"))
                continue;
            if (Regex.IsMatch(deviceName, @"^nvme\d+n\d+p\d+$"))
                continue;

            // 第4列是读完成次数，第8列是写完成次数
            totalReads += parts[3].ToLong();
            totalWrites += parts[7].ToLong();

            // 第13列是io_ticks（磁盘活动时间，毫秒）
            // 对于多块磁盘，取最大值（因为任意一块磁盘忙碌就意味着系统可能受影响）
            var ioTicks = parts[12].ToLong();
            if (ioTicks > maxIoTicks) maxIoTicks = ioTicks;
        }

        return (totalReads, totalWrites, maxIoTicks);
    }

    private static String? GetGpuInfoLinux()
    {
        try
        {
            var gpuList = new List<String>();

            // 方式1：通过 nvidia-smi 获取NVIDIA显卡信息（包含显存）
            var nvidiaGpus = GetNvidiaGpuInfo();
            if (nvidiaGpus.Count > 0)
                gpuList.AddRange(nvidiaGpus);

            // 方式2：通过 lspci 获取其他显卡信息
            if (gpuList.Count == 0)
            {
                var rs = Execute("lspci", null);
                if (!rs.IsNullOrEmpty())
                {
                    var lines = rs.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
                    foreach (var line in lines)
                    {
                        // 查找 VGA compatible controller 或 3D controller
                        if (line.Contains("VGA compatible controller") || line.Contains("3D controller"))
                        {
                            // 格式: "00:02.0 VGA compatible controller: Intel Corporation ..."

                            var idx = line.IndexOf(':');
                            if (idx > 0)
                            {
                                idx = line.IndexOf(':', idx + 1);
                                if (idx > 0)
                                {
                                    var name = line[(idx + 1)..].Trim();
                                    // 移除括号中的详细型号，保留主要信息
                                    var bracketIdx = name.IndexOf('(');
                                    if (bracketIdx > 0) name = name[..bracketIdx].Trim();

                                    if (!name.IsNullOrEmpty() && !gpuList.Any(g => g.StartsWith(name)))
                                    {
                                        // 尝试获取显存
                                        var vram = GetVramByDrm();
                                        if (vram > 0)
                                            gpuList.Add($"{name}({vram.ToGMK("n0")})");
                                        else
                                            gpuList.Add(name);
                                    }
                                }
                            }
                        }
                    }
                }
            }

            return gpuList.Count > 0 ? gpuList.Join(",") : null;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>通过 nvidia-smi 获取 NVIDIA 显卡信息（包含显存）</summary>
    private static List<String> GetNvidiaGpuInfo()
    {
        var gpuList = new List<String>();

        // 使用 nvidia-smi 获取 GPU 名称和显存
        // 格式: name, memory.total [MiB]
        var rs = Execute("nvidia-smi", "--query-gpu=name,memory.total --format=csv,noheader,nounits");
        if (!rs.IsNullOrEmpty())
        {
            var lines = rs.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
            foreach (var line in lines)
            {
                // 格式: "NVIDIA GeForce RTX 3080, 10240"
                var parts = line.Split(',');
                if (parts.Length >= 2)
                {
                    var name = parts[0].Trim();
                    var vramMiB = parts[1].Trim().ToLong();

                    if (!name.IsNullOrEmpty())
                    {
                        // 将 MiB 转换为字节，然后格式化
                        if (vramMiB > 0)
                        {
                            var vramBytes = vramMiB * 1024 * 1024;
                            gpuList.Add($"{name}({vramBytes.ToGMK("n0")})");
                        }
                        else
                        {
                            gpuList.Add(name);
                        }
                    }
                }
            }
        }

        // 降级方案：只获取名称
        if (gpuList.Count == 0)
        {
            rs = Execute("nvidia-smi", "-L");
            if (!rs.IsNullOrEmpty())
            {
                var lines = rs.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
                foreach (var line in lines)
                {
                    // 格式: "GPU 0: NVIDIA GeForce RTX 3080 (UUID: ...)"

                    if (line.StartsWith("GPU"))
                    {
                        var match = Regex.Match(line, @"GPU \d+: (.+?)\s*\(");
                        if (match.Success)
                        {
                            var name = match.Groups[1].Value.Trim();
                            if (!name.IsNullOrEmpty() && !gpuList.Contains(name))
                                gpuList.Add(name);
                        }
                    }
                }
            }
        }

        return gpuList;
    }

    /// <summary>通过 /sys/class/drm 获取显存大小</summary>
    private static Int64 GetVramByDrm()
    {
        try
        {
            var drmPath = "/sys/class/drm";
            if (!Directory.Exists(drmPath)) return 0;

            // 查找显卡设备目录
            var cards = Directory.GetDirectories(drmPath, "card[0-9]");
            foreach (var card in cards)
            {
                // AMD 显卡显存路径
                var amdVramFile = Path.Combine(card, "device", "mem_info_vram_total");
                if (File.Exists(amdVramFile))
                {
                    var content = File.ReadAllText(amdVramFile).Trim();
                    var vram = content.ToLong();
                    if (vram > 0) return vram;
                }

                // Intel 显卡显存路径（某些驱动）
                var intelVramFile = Path.Combine(card, "device", "resource0_size");
                if (File.Exists(intelVramFile))
                {
                    var content = File.ReadAllText(intelVramFile).Trim();
                    // 可能是16进制格式
                    if (content.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                    {
                        if (Int64.TryParse(content[2..], System.Globalization.NumberStyles.HexNumber, null, out var vram) && vram > 0)
                            return vram;
                    }
                    else
                    {
                        var vram = content.ToLong();
                        if (vram > 0) return vram;
                    }
                }
            }
        }
        catch { }

        return 0;
    }

    #region 显示信息采集
    /// <summary>填充显示信息（分辨率和DPI）</summary>
    /// <param name="di">节点信息</param>
    private static void FillDisplayInfo(NodeInfo di)
    {
        try
        {
            // 方式1：通过 xrandr 获取分辨率
            if (di.Resolution.IsNullOrEmpty())
                di.Resolution = GetResolutionByXrandr();

            // 方式2：通过 /sys/class/drm 获取分辨率（无需X环境）
            if (di.Resolution.IsNullOrEmpty())
                di.Resolution = GetResolutionByDrm();

            // 方式1：通过 xdpyinfo 获取 DPI
            if (di.Dpi.IsNullOrEmpty())
                di.Dpi = NormalizeDpi(GetDpiByXdpyinfo());

            // 方式2：通过 xrdb 获取 Xft.dpi 设置
            if (di.Dpi.IsNullOrEmpty())
                di.Dpi = NormalizeDpi(GetDpiByXrdb());

            // 方式3：通过 GNOME/KDE 配置获取缩放比例推算 DPI
            if (di.Dpi.IsNullOrEmpty())
                di.Dpi = NormalizeDpi(GetDpiByGSettings());
        }
        catch { }
    }

    private static String? NormalizeDpi(String? dpi)
    {
        if (!TryParseDpi(dpi, out var dx, out var dy)) return null;

        // DPI 极值通常是采集/解析异常（如 CentOS 7.6 出现 3072*3072）
        // 常见 DPI：96/120/144/192/240/288 等，此处给一个宽松上限
        if (dx <= 0 || dy <= 0) return null;
        if (dx > 1000 || dy > 1000) return null;

        // 保持存储格式一致：x*y
        if (dx == dy) return $"{dx}*{dy}";

        // 少数环境会出现非等比例值（取平均更贴近 UI 缩放感知）
        var d = (Int32)Math.Round((dx + dy) / 2d);
        if (d <= 0 || d > 1000) return null;

        return $"{d}*{d}";
    }

    private static Boolean TryParseDpi(String? text, out Int32 dpiX, out Int32 dpiY)
    {
        dpiX = 0;
        dpiY = 0;

        if (text.IsNullOrEmpty()) return false;

        // 允许 "96*96" 或 "96x96"
        var m = Regex.Match(text.Trim(), @"^(\d+)\s*[*xX]\s*(\d+)$");
        if (!m.Success) return false;

        dpiX = m.Groups[1].Value.ToInt();
        dpiY = m.Groups[2].Value.ToInt();

        return dpiX > 0 && dpiY > 0;
    }

    /// <summary>通过 xrandr 获取当前分辨率</summary>
    private static String? GetResolutionByXrandr()
    {
        try
        {
            // 检查 DISPLAY 环境变量，没有则无法使用 X 命令
            var display = Environment.GetEnvironmentVariable("DISPLAY");
            if (display.IsNullOrEmpty()) return null;

            var output = Execute("xrandr", "--current");
            if (output.IsNullOrEmpty()) return null;

            // 解析 "current 1920 x 1080" 格式
            var match = Regex.Match(output, @"current\s+(\d+)\s*x\s*(\d+)", RegexOptions.IgnoreCase);
            if (match.Success)
            {
                var w = match.Groups[1].Value.ToInt();
                var h = match.Groups[2].Value.ToInt();
                if (w > 0 && h > 0) return $"{w}*{h}";
            }

            // 备选：解析带 "*" 标记的当前模式行，如 "1920x1080     60.00*+"
            var lines = output.Split('\n');
            foreach (var line in lines)
            {
                if (!line.Contains('*')) continue;

                match = Regex.Match(line.Trim(), @"^(\d+)x(\d+)", RegexOptions.IgnoreCase);
                if (match.Success)
                {
                    var w = match.Groups[1].Value.ToInt();
                    var h = match.Groups[2].Value.ToInt();
                    if (w > 0 && h > 0) return $"{w}*{h}";
                }
            }
        }
        catch { }

        return null;
    }

    /// <summary>通过 /sys/class/drm 获取分辨率（无需X环境）</summary>
    private static String? GetResolutionByDrm()
    {
        try
        {
            var drmPath = "/sys/class/drm";
            if (!Directory.Exists(drmPath)) return null;

            // 查找已连接的显示器
            var cards = Directory.GetDirectories(drmPath, "card*-*");
            foreach (var card in cards)
            {
                try
                {
                    var statusFile = Path.Combine(card, "status");
                    var modesFile = Path.Combine(card, "modes");

                    // 检查连接状态
                    if (File.Exists(statusFile))
                    {
                        var status = File.ReadAllText(statusFile).Trim();
                        if (!status.EqualIgnoreCase("connected")) continue;
                    }

                    // 读取支持的模式，第一行通常是当前/最佳模式
                    if (File.Exists(modesFile))
                    {
                        var modes = File.ReadAllLines(modesFile);
                        if (modes.Length > 0)
                        {
                            var mode = modes[0].Trim();
                            var match = Regex.Match(mode, @"^(\d+)x(\d+)");
                            if (match.Success)
                            {
                                var w = match.Groups[1].Value.ToInt();
                                var h = match.Groups[2].Value.ToInt();
                                if (w > 0 && h > 0) return $"{w}*{h}";
                            }
                        }
                    }
                }
                catch { }
            }
        }
        catch { }

        return null;
    }

    /// <summary>通过 xdpyinfo 获取 DPI</summary>
    private static String? GetDpiByXdpyinfo()
    {
        try
        {
            var display = Environment.GetEnvironmentVariable("DISPLAY");
            if (display.IsNullOrEmpty()) return null;

            var output = Execute("xdpyinfo", null);
            if (output.IsNullOrEmpty()) return null;

            // 解析 "resolution:    96x96 dots per inch" 格式
            var match = Regex.Match(output, @"resolution:\s*(\d+)x(\d+)\s*dots per inch", RegexOptions.IgnoreCase);
            if (match.Success)
            {
                var dpiX = match.Groups[1].Value.ToInt();
                var dpiY = match.Groups[2].Value.ToInt();
                if (dpiX > 0 && dpiY > 0) return $"{dpiX}*{dpiY}";
            }
        }
        catch { }

        return null;
    }

    /// <summary>通过 xrdb 获取 Xft.dpi 设置</summary>
    private static String? GetDpiByXrdb()
    {
        try
        {
            var display = Environment.GetEnvironmentVariable("DISPLAY");
            if (display.IsNullOrEmpty()) return null;

            var output = Execute("xrdb", "-query");
            if (output.IsNullOrEmpty()) return null;

            // 解析 "Xft.dpi:	96" 格式
            var lines = output.Split('\n');
            foreach (var line in lines)
            {
                if (!line.StartsWith("Xft.dpi", StringComparison.OrdinalIgnoreCase)) continue;

                var parts = line.Split(':', '\t');
                if (parts.Length >= 2)
                {
                    var dpi = parts[1].Trim().ToInt();
                    if (dpi > 0) return $"{dpi}*{dpi}";
                }
            }
        }
        catch { }

        return null;
    }

    /// <summary>通过 gsettings 获取 GNOME 缩放比例推算 DPI</summary>
    private static String? GetDpiByGSettings()
    {
        try
        {
            // 尝试 GNOME 的缩放因子
            var output = Execute("gsettings", "get org.gnome.desktop.interface scaling-factor");
            if (!output.IsNullOrEmpty())
            {
                // 返回格式: "uint32 1" 或 "1"
                var match = Regex.Match(output, @"(\d+)");
                if (match.Success)
                {
                    var scale = match.Groups[1].Value.ToInt();
                    if (scale > 0)
                    {
                        var dpi = 96 * scale;
                        return $"{dpi}*{dpi}";
                    }
                }
            }

            // 尝试 GNOME 文本缩放因子
            output = Execute("gsettings", "get org.gnome.desktop.interface text-scaling-factor");
            if (!output.IsNullOrEmpty())
            {
                // 返回格式: "1.0" 或 "1.25"
                var scale = output.Trim().Trim('\'').ToDouble();
                if (scale > 0)
                {
                    var dpi = (Int32)(96 * scale);
                    return $"{dpi}*{dpi}";
                }
            }
        }
        catch { }

        return null;
    }
    #endregion

    #region Libc版本检测
    /// <summary>获取GLIBC或musl libc版本</summary>
    /// <returns></returns>
    private static String? GetLibcVersion()
    {
        // libc（glibc/musl/uClibc）
        var libcVersion = GetLibcVersionCore();

        // libstdc++（GLIBCXX_）
        var glibcxxVersion = GetGlibcxxVersion();

        if (libcVersion.IsNullOrEmpty() && glibcxxVersion.IsNullOrEmpty()) return null;

        if (libcVersion.IsNullOrEmpty()) return glibcxxVersion;
        if (glibcxxVersion.IsNullOrEmpty()) return libcVersion;

        return libcVersion + ";" + glibcxxVersion;
    }

    private static String? GetLibcVersionCore()
    {
        // 方式1：尝试通过 ldd --version 获取版本
        var version = GetLibcVersionByLdd();
        if (!version.IsNullOrEmpty()) return version;

        // 方式2：尝试通过动态链接器获取 musl 版本
        version = GetMuslVersionByLoader();
        if (!version.IsNullOrEmpty()) return version;

        // 方式3：尝试通过 /lib 目录下的 libc 文件推断
        version = GetLibcVersionByLibrary();
        if (!version.IsNullOrEmpty()) return version;

        return null;
    }

    /// <summary>获取libstdc++支持的最高GLIBCXX版本</summary>
    /// <returns>如“glibcxx 3.4.19”</returns>
    private static String? GetGlibcxxVersion()
    {
        try
        {
            var libcxxPath = FindLibStdCpp();
            if (libcxxPath.IsNullOrEmpty()) return null;

            // 1) 优先通过软连接目标推断版本（无需 strings/binutils）
            var ver = GetGlibcxxVersionBySymlink(libcxxPath);
            if (!ver.IsNullOrEmpty()) return "glibcxx " + ver;

            // 2) 再尝试从同目录文件名推断最大版本
            ver = GetGlibcxxVersionByFileName(libcxxPath);
            if (!ver.IsNullOrEmpty()) return "glibcxx " + ver;

            // 3) 最后才尝试 strings（若系统具备）
            ver = GetGlibcxxVersionByStrings(libcxxPath);
            if (!ver.IsNullOrEmpty()) return "glibcxx " + ver;

            return null;
        }
        catch
        {
            return null;
        }
    }

    private static String? FindLibStdCpp()
    {
        var libPaths = new[]
        {
            "/lib64", "/usr/lib64", "/lib", "/usr/lib",
            "/usr/lib/x86_64-linux-gnu", "/lib/x86_64-linux-gnu",
            "/usr/lib/aarch64-linux-gnu", "/lib/aarch64-linux-gnu",
        };

        foreach (var libPath in libPaths)
        {
            if (!Directory.Exists(libPath)) continue;

            try
            {
                var file = Path.Combine(libPath, "libstdc++.so.6");
                if (File.Exists(file)) return file;

                // 有些发行版可能直接以版本文件存在
                var verFile = Directory.GetFiles(libPath, "libstdc++.so.6.0.*").FirstOrDefault();
                if (!verFile.IsNullOrEmpty()) return verFile;
            }
            catch { }
        }

        return null;
    }

    private static String? GetGlibcxxVersionBySymlink(String libcxxPath)
    {
        try
        {
#if NET6_0_OR_GREATER
            if (File.Exists(libcxxPath))
            {
                var fi = new FileInfo(libcxxPath);
                // LinkTarget 可能是相对路径
                var target = fi.LinkTarget;
                if (!target.IsNullOrEmpty())
                {
                    if (!Path.IsPathRooted(target))
                        target = Path.GetFullPath(Path.Combine(fi.DirectoryName!, target));

                    var ver = TryParseGlibcxxFromLibStdCppName(Path.GetFileName(target));
                    if (!ver.IsNullOrEmpty()) return ver;
                }
            }
#endif
        }
        catch { }

        return null;
    }

    private static String? GetGlibcxxVersionByFileName(String libcxxPath)
    {
        try
        {
            var dir = Path.GetDirectoryName(libcxxPath);
            if (dir.IsNullOrEmpty() || !Directory.Exists(dir)) return null;

            // 在同目录查找更精确的版本文件：libstdc++.so.6.0.xx
            Version? max = null;
            foreach (var item in Directory.GetFiles(dir, "libstdc++.so.6.0.*"))
            {
                var name = Path.GetFileName(item);
                var ver = TryParseGlibcxxFromLibStdCppName(name);
                if (ver.IsNullOrEmpty()) continue;

                if (Version.TryParse(ver, out var v) && (max == null || v > max))
                    max = v;
            }

            return max?.ToString();
        }
        catch
        {
            return null;
        }
    }

    private static String? TryParseGlibcxxFromLibStdCppName(String? fileName)
    {
        // 常见：libstdc++.so.6.0.30 -> GLIBCXX_3.4.30
        if (fileName.IsNullOrEmpty()) return null;

        var m = Regex.Match(fileName, @"libstdc\+\+\.so\.6\.0\.(\d+)");
        if (!m.Success) return null;

        var patch = m.Groups[1].Value.ToInt();
        if (patch <= 0) return null;

        return $"3.4.{patch}";
    }

    private static String? GetGlibcxxVersionByStrings(String libcxxPath)
    {
        // 没有 strings（binutils 未安装）时，直接放弃，不再用 Execute 探测
        if (!File.Exists("/usr/bin/strings") && !File.Exists("/bin/strings")) return null;

        // 取较多行，覆盖到更高版本号，再在代码中计算最大值
        var output = Execute("sh", $"-c \"strings '{libcxxPath}' 2>/dev/null | grep '^GLIBCXX_' | head -200\"");
        if (output.IsNullOrEmpty()) return null;

        Version? maxVersion = null;
        var lines = output.Split('\n');
        foreach (var line in lines)
        {
            // 示例：GLIBCXX_3.4.19
            var match = Regex.Match(line, @"GLIBCXX_(\d+\.\d+\.\d+)");
            if (match.Success)
            {
                // Version 能解析 3.4.19
                if (Version.TryParse(match.Groups[1].Value, out var ver))
                {
                    if (maxVersion == null || ver > maxVersion)
                        maxVersion = ver;
                }
            }
            else
            {
                // 兼容 GLIBCXX_3.4（无第三段）
                match = Regex.Match(line, @"GLIBCXX_(\d+\.\d+)");
                if (match.Success && Version.TryParse(match.Groups[1].Value, out var ver))
                {
                    if (maxVersion == null || ver > maxVersion)
                        maxVersion = ver;
                }
            }
        }

        return maxVersion?.ToString();
    }

    /// <summary>通过 ldd --version 获取 libc 版本</summary>
    private static String? GetLibcVersionByLdd()
    {
        // 检查 ldd 是否存在，避免报错
        if (!File.Exists("/usr/bin/ldd") && !File.Exists("/bin/ldd"))
        {
            // 尝试通过 which 命令检测
            var which = Execute("which", "ldd");
            if (which.IsNullOrEmpty()) return null;
        }

        var output = Execute("ldd", "--version");
        if (output.IsNullOrEmpty()) return null;

        // 解析第一行，提取版本号
        var line = output.Split('\n').FirstOrDefault();
        if (line.IsNullOrEmpty()) return null;

        // GNU libc / glibc 格式: ldd (Ubuntu GLIBC 2.31-0ubuntu9.9) 2.31
        // 或: ldd (GNU libc) 2.31
        if (line.Contains("GLIBC") || line.Contains("GNU libc"))
        {
            var parts = line.Split(' ');
            var ver = parts.LastOrDefault()?.Trim();
            if (!ver.IsNullOrEmpty() && Char.IsDigit(ver[0]))
                return $"glibc {ver}";
        }

        // musl libc 格式: musl libc (x86_64) Version 1.2.2
        if (line.Contains("musl"))
        {
            var ver = ExtractVersionNumber(line, "Version");
            if (!ver.IsNullOrEmpty())
                return $"musl {ver}";

            return "musl";
        }

        return null;
    }

    /// <summary>通过动态链接器获取 musl 版本</summary>
    private static String? GetMuslVersionByLoader()
    {
        // musl 动态链接器路径列表，覆盖常见架构
        var loaders = new[] {
            "/lib/ld-musl-x86_64.so.1",
            "/lib/ld-musl-aarch64.so.1",
            "/lib/ld-musl-armhf.so.1",
            "/lib/ld-musl-arm.so.1",
            "/lib/ld-musl-i386.so.1",
            "/lib/ld-musl-mips.so.1",
            "/lib/ld-musl-mipsel.so.1",
            "/lib/ld-musl-mips64.so.1",
            "/lib/ld-musl-riscv64.so.1",
        };

        foreach (var loader in loaders)
        {
            if (!File.Exists(loader)) continue;

            // 直接执行动态链接器，它会输出版本信息到 stderr
            var output = ExecuteWithStdErr(loader, "");
            if (!output.IsNullOrEmpty() && output.Contains("musl"))
            {
                // 查找包含 Version 的行
                var line = output.Split('\n').FirstOrDefault(e => e.Contains("Version"));
                if (!line.IsNullOrEmpty())
                {
                    var ver = ExtractVersionNumber(line, "Version");
                    if (!ver.IsNullOrEmpty())
                        return $"musl {ver}";
                }
            }
        }

        return null;
    }

    /// <summary>通过 /lib 目录下的 libc 文件推断版本</summary>
    private static String? GetLibcVersionByLibrary()
    {
        var libPaths = new[] { "/lib", "/lib64", "/lib/x86_64-linux-gnu", "/lib/aarch64-linux-gnu" };

        foreach (var libPath in libPaths)
        {
            if (!Directory.Exists(libPath)) continue;

            try
            {
                // 1. 查找 glibc: libc.so.6 或 libc-2.31.so
                var version = FindGlibcVersion(libPath);
                if (!version.IsNullOrEmpty()) return version;

                // 2. 查找 musl: libc.musl-*
                version = FindMuslVersion(libPath);
                if (!version.IsNullOrEmpty()) return version;

                // 3. 查找 uClibc: libuClibc-*
                version = FindUClibcVersion(libPath);
                if (!version.IsNullOrEmpty()) return version;
            }
            catch { }
        }

        return null;
    }

    /// <summary>在指定目录查找 glibc 版本</summary>
    /// <param name="libPath">库文件目录</param>
    private static String? FindGlibcVersion(String libPath)
    {
        var files = Directory.GetFiles(libPath, "libc.so*");
        foreach (var file in files)
        {
            var name = Path.GetFileName(file);

            // 从文件名提取版本: libc-2.31.so
            if (name.StartsWith("libc-") && name.EndsWith(".so"))
            {
                var ver = name[5..^3];
                if (!ver.IsNullOrEmpty() && Char.IsDigit(ver[0]))
                    return $"glibc {ver}";
            }

            // 从 libc.so.6 文件内容提取版本
            if (name == "libc.so.6" || name == "libc.so")
            {
                var ver = GetGlibcVersionByStrings(file);
                if (!ver.IsNullOrEmpty())
                    return $"glibc {ver}";
            }
        }

        return null;
    }

    /// <summary>在指定目录查找 musl 版本</summary>
    /// <param name="libPath">库文件目录</param>
    private static String? FindMuslVersion(String libPath)
    {
        var files = Directory.GetFiles(libPath, "libc.musl*");
        if (files.Length == 0) return null;

        // 尝试从文件内容提取版本
        var ver = GetMuslVersionByStrings(files[0]);
        if (!ver.IsNullOrEmpty())
            return $"musl {ver}";

        // 至少知道是 musl
        return "musl";
    }

    /// <summary>在指定目录查找 uClibc 版本</summary>
    /// <param name="libPath">库文件目录</param>
    private static String? FindUClibcVersion(String libPath)
    {
        var files = Directory.GetFiles(libPath, "libuClibc*");
        if (files.Length == 0) return null;

        var name = Path.GetFileName(files[0]);

        // 从文件名提取版本: libuClibc-1.0.34.so
        if (name.StartsWith("libuClibc-") && name.EndsWith(".so"))
        {
            var ver = name[10..^3];
            if (!ver.IsNullOrEmpty() && Char.IsDigit(ver[0]))
                return $"uClibc {ver}";
        }

        // 尝试从文件内容提取版本
        var version = GetUClibcVersionByStrings(files[0]);
        if (!version.IsNullOrEmpty())
            return $"uClibc {version}";

        return "uClibc";
    }
    #endregion

    #region Strings命令提取版本
    /// <summary>通过 strings 命令从 glibc 文件提取版本</summary>
    /// <param name="libcPath">libc文件路径</param>
    private static String? GetGlibcVersionByStrings(String libcPath)
    {
        // 使用简单的 grep 获取包含 GLIBC_ 的行，然后在代码中解析
        var output = Execute("sh", $"-c \"strings '{libcPath}' 2>/dev/null | grep GLIBC_ | head -50\"");

        if (output.IsNullOrEmpty()) return null;

        // 解析所有 GLIBC_x.xx 版本，取最大值
        Version? maxVersion = null;
        var lines = output.Split('\n');
        foreach (var line in lines)
        {
            // 匹配 GLIBC_2.38 格式
            var match = Regex.Match(line, @"GLIBC_(\d+\.\d+)");
            if (match.Success && Version.TryParse(match.Groups[1].Value, out var ver))
            {
                if (maxVersion == null || ver > maxVersion)
                    maxVersion = ver;
            }
        }

        return maxVersion?.ToString();
    }

    /// <summary>通过 strings 命令从 musl 文件提取版本</summary>
    /// <param name="libcPath">libc文件路径</param>
    private static String? GetMuslVersionByStrings(String libcPath)
    {
        // 获取包含 musl 或 Version 的行
        var output = Execute("sh", $"-c \"strings '{libcPath}' 2>/dev/null | grep -i version | head -20\"");

        if (output.IsNullOrEmpty()) return null;

        var lines = output.Split('\n');
        foreach (var line in lines)
        {
            // 查找 "Version x.x.x" 格式
            var ver = ExtractVersionNumber(line, "Version");
            if (!ver.IsNullOrEmpty())
                return ver;
        }

        return null;
    }

    /// <summary>通过 strings 命令从 uClibc 文件提取版本</summary>
    /// <param name="libcPath">libc文件路径</param>
    private static String? GetUClibcVersionByStrings(String libcPath)
    {
        // 获取包含 uClibc 的行
        var output = Execute("sh", $"-c \"strings '{libcPath}' 2>/dev/null | grep -i uclibc | head -10\"");

        if (output.IsNullOrEmpty()) return null;

        var lines = output.Split('\n');
        foreach (var line in lines)
        {
            // 匹配 uClibc-1.0.34 或 uClibc 1.0.34 格式
            var match = Regex.Match(line, @"uClibc[- ]?(\d+\.\d+\.?\d*)", RegexOptions.IgnoreCase);
            if (match.Success)
                return match.Groups[1].Value;
        }

        return null;
    }

    /// <summary>从文本中提取版本号</summary>
    /// <param name="text">包含版本信息的文本</param>
    /// <param name="prefix">版本号前缀关键字，如 "Version"</param>
    private static String? ExtractVersionNumber(String text, String prefix)
    {
        var idx = text.IndexOf(prefix, StringComparison.OrdinalIgnoreCase);
        if (idx < 0) return null;

        var ver = text[(idx + prefix.Length)..].Trim();

        // 取第一个空格或换行前的内容
        var endIdx = ver.IndexOfAny([' ', '\n', '\r', '\t']);
        if (endIdx > 0) ver = ver[..endIdx];

        // 验证是否为有效版本号
        if (!ver.IsNullOrEmpty() && Char.IsDigit(ver[0]))
            return ver;

        return null;
    }
    #endregion

    #region 进程执行
    /// <summary>执行命令并获取标准输出和错误输出</summary>
    /// <param name="cmd">命令</param>
    /// <param name="arguments">参数</param>
    private static String? ExecuteWithStdErr(String cmd, String? arguments)
    {
        try
        {
            var psi = new ProcessStartInfo(cmd, arguments ?? "")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            var process = Process.Start(psi);
            if (process == null) return null;

            if (!process.WaitForExit(3_000))
            {
                process.Kill();
                return null;
            }

            // musl 动态链接器将版本信息输出到 stderr
            var stdout = process.StandardOutput.ReadToEnd();
            var stderr = process.StandardError.ReadToEnd();

            return !stderr.IsNullOrEmpty() ? stderr : stdout;
        }
        catch
        {
            return null;
        }
    }
    #endregion

    #region OOM分值控制
    /// <summary>设置进程 OOM 优先级分值（仅 Linux 生效）</summary>
    /// <param name="pid">目标进程ID</param>
    /// <param name="score">OOM 分值，-1000（禁止被杀）到 1000（最先被杀），默认0为普通进程</param>
    /// <remarks>
    /// Linux 下 fork 子进程会继承父进程的 oom_score_adj。
    /// StarAgent 自身 OOMScoreAdjust=-1000 禁止被杀，但其拉起的应用应作为普通进程（0），允许 OOM Killer 在内存不足时选中。
    /// 写入 /proc/{pid}/oom_score_adj 需要 CAP_SYS_RESOURCE 或同用户权限。
    /// </remarks>
    public static void SetOomScoreAdj(Int32 pid, Int32 score = 0)
    {
        if (!Runtime.Linux) return;
        if (pid <= 0) return;

        try
        {
            var path = $"/proc/{pid}/oom_score_adj";
            File.WriteAllText(path, score.ToString());
        }
        catch (UnauthorizedAccessException) { }
        catch (Exception ex)
        {
            XTrace.WriteLine("Failed to set OOM score {1} for process [{0}]: {2}", pid, score, ex.Message);
        }
    }

    /// <summary>判断指定进程是否为当前进程的子进程（仅 Linux 生效）</summary>
    /// <param name="pid">目标进程ID</param>
    /// <returns>是子进程返回 true，否则返回 false</returns>
    /// <remarks>
    /// 通过读取 /proc/{pid}/stat 获取 PPID，判断是否等于当前进程 ID。
    /// 用于区分 StarAgent 自身启动的子进程和接管的外部进程，避免对非子进程执行无效操作。
    /// </remarks>
    public static Boolean IsChildProcess(Int32 pid)
    {
        if (!Runtime.Linux) return false;
        if (pid <= 0) return false;

        try
        {
            var stat = File.ReadAllText($"/proc/{pid}/stat");
            // Format: pid (name) state ppid ...
            // Process name may contain spaces but is enclosed in parentheses;
            // parse from the last ')' to avoid splitting on spaces inside the name.
            // After the last ')' and trim: parts[0]=state, parts[1]=ppid, ...
            var lastParen = stat.LastIndexOf(')');
            if (lastParen < 0) return false;

            var parts = stat[(lastParen + 1)..].Trim().Split(' ');
            // parts[0] is state (e.g. "S"), parts[1] is ppid
            if (parts.Length >= 2 && Int32.TryParse(parts[1], out var ppid))
                return ppid == Process.GetCurrentProcess().Id;
        }
        catch { }

        return false;
    }
    #endregion
}
