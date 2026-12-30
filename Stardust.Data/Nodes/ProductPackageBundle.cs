#nullable enable
using System;
using System.Collections.Generic;
using Stardust.Models;

namespace Stardust.Data.Nodes;

/// <summary>发布总包中的一个产品发布包</summary>
public sealed class ProductPackageBundleItem
{
    /// <summary>总包内的条目路径</summary>
    public String EntryName { get; set; } = "";

    /// <summary>发布包文件名</summary>
    public String FileName { get; set; } = "";

    /// <summary>目标操作系统</summary>
    public OSKind OSKind { get; set; }

    /// <summary>目标CPU架构</summary>
    public CpuArch Architecture { get; set; }

    /// <summary>目标运行时。.NET为主版本号，原生Agent为go/rust/cpp</summary>
    public String TargetRuntime { get; set; } = "";
}

/// <summary>发布总包解析结果</summary>
public sealed class ProductPackageBundleResult
{
    /// <summary>识别出的产品发布包</summary>
    public IList<ProductPackageBundleItem> Packages { get; } = [];

    /// <summary>错误代码。空表示解析成功</summary>
    public String? Error { get; set; }

    /// <summary>出错的文件名</summary>
    public String? Detail { get; set; }
}

/// <summary>StarAgent 发布总包文件名校验与元数据解析</summary>
/// <remarks>
/// 总包只接受 zip，内部识别 staragent*.zip 与 staragent*.tar.gz。
/// 既支持 staragent10.zip 这类框架依赖通用包，也支持 staragent10-win-x64-aot.zip、
/// staragent10-linux-arm64-aot.tar.gz、staragent-go-linux-amd64.zip 等按平台命名的包。
/// 该类型只做文件名解析，不读写文件或数据库，便于上传入口与验收测试复用。
/// </remarks>
public static class ProductPackageBundle
{
    /// <summary>总包内没有识别到发布包</summary>
    public const String ErrorEmpty = "empty";

    /// <summary>总包内存在重名发布包</summary>
    public const String ErrorDuplicate = "duplicate";

    /// <summary>总包内存在无法识别的 StarAgent 发布包名</summary>
    public const String ErrorUnsupported = "unsupported";

    /// <summary>上传的其实是单个产品包，而不是包含多个发布包的总包</summary>
    public const String ErrorSinglePackage = "single";

    /// <summary>解析总包内的条目列表</summary>
    /// <param name="entryNames">总包内的条目路径</param>
    /// <returns>解析结果；失败时 Packages 为空并设置 Error</returns>
    public static ProductPackageBundleResult Parse(IEnumerable<String>? entryNames)
    {
        var result = new ProductPackageBundleResult();
        if (entryNames == null)
        {
            result.Error = ErrorEmpty;
            return result;
        }

        var names = new HashSet<String>(StringComparer.OrdinalIgnoreCase);
        var hasSinglePackage = false;
        foreach (var raw in entryNames)
        {
            if (String.IsNullOrEmpty(raw)) continue;

            var path = raw.Replace('\\', '/');
            if (path.EndsWith("/", StringComparison.Ordinal)) continue;
            if (path.StartsWith("__MACOSX/", StringComparison.OrdinalIgnoreCase)) continue;

            var fileName = path[(path.LastIndexOf('/') + 1)..];
            if (fileName.StartsWith("._", StringComparison.Ordinal)) continue;
            if (IsSinglePackageFile(fileName)) hasSinglePackage = true;
            if (!IsCandidate(fileName)) continue;

            if (!names.Add(fileName))
            {
                result.Error = ErrorDuplicate;
                result.Detail = fileName;
                result.Packages.Clear();
                return result;
            }

            var item = ParseFileName(fileName);
            if (item == null)
            {
                result.Error = ErrorUnsupported;
                result.Detail = fileName;
                result.Packages.Clear();
                return result;
            }

            item.EntryName = raw;
            result.Packages.Add(item);
        }

        if (result.Packages.Count == 0) result.Error = hasSinglePackage ? ErrorSinglePackage : ErrorEmpty;

        return result;
    }

    /// <summary>从上传的总包文件名解析产品版本号</summary>
    /// <param name="fileName">总包文件名，如 StarAgent_v2.0.2026.1230B.zip</param>
    /// <returns>版本号，如 v2.0.2026.1230B；文件名不含合法版本号时返回 null</returns>
    /// <remarks>
    /// 先去掉 .zip 与可选 StarAgent 前缀，剩余部分必须是以数字开头（或 v/V + 数字）的版本串。
    /// 版本号是上传时的权威值，不读取包内文件；版本冲突时由上传入口自动追加 B/C 后缀。
    /// </remarks>
    public static String? ParseReleaseVersion(String? fileName)
    {
        if (String.IsNullOrEmpty(fileName)) return null;

        var name = NormalizeFileName(fileName);
        if (!name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) return null;

        var version = name[..^".zip".Length].Trim();
        if (version.StartsWith("staragent", StringComparison.OrdinalIgnoreCase))
            version = version["staragent".Length..].TrimStart('-', '_');
        if (version.Length == 0 || version.Length > 50) return null;

        var first = version[0];
        if (first == 'v' || first == 'V')
        {
            if (version.Length < 2 || !Char.IsDigit(version[1])) return null;
        }
        else if (!Char.IsDigit(first)) return null;

        foreach (var c in version)
        {
            if (!(Char.IsLetterOrDigit(c) || c == '.' || c == '-' || c == '_' || c == '+')) return null;
        }

        return version;
    }

    /// <summary>为上传批次分配唯一版本号。已存在时依次追加 B、C、D…，用完后继续 AA、AB…</summary>
    /// <param name="baseVersion">总包文件名解析出的基础版本号</param>
    /// <param name="existingVersions">数据库中已有版本号</param>
    /// <returns>可直接写入数据库的唯一版本号</returns>
    public static String NextVersion(String baseVersion, IEnumerable<String>? existingVersions)
    {
        var existing = new HashSet<String>(existingVersions ?? [], StringComparer.OrdinalIgnoreCase);
        if (!existing.Contains(baseVersion)) return baseVersion;

        for (var i = 2; i < 100_000; i++)
        {
            var candidate = baseVersion + ToLetters(i);
            if (!existing.Contains(candidate)) return candidate;
        }

        throw new InvalidOperationException("Unable to allocate a unique version for " + baseVersion);
    }

    /// <summary>根据内部包自动判断产品编码。同一总包混放多个产品族时返回 null</summary>
    /// <param name="packages">解析出的发布包</param>
    /// <returns>StarAgent、StarAgent-Go、StarAgent-Rust 或 StarAgent-Cpp；混族时返回 null</returns>
    public static String? GetProductCode(IEnumerable<ProductPackageBundleItem>? packages)
    {
        if (packages == null) return null;

        String? productCode = null;
        foreach (var item in packages)
        {
            var current = GetProductCodeOfItem(item);
            if (productCode == null)
                productCode = current;
            else if (!String.Equals(productCode, current, StringComparison.OrdinalIgnoreCase))
                return null;
        }

        return productCode;
    }

    private static String GetProductCodeOfItem(ProductPackageBundleItem item) => item.TargetRuntime.ToLowerInvariant() switch
    {
        "go" => "StarAgent-Go",
        "rust" => "StarAgent-Rust",
        "cpp" => "StarAgent-Cpp",
        _ => "StarAgent",
    };

    /// <summary>判断文件名是否为总包需要识别的发布包</summary>
    /// <param name="fileName">文件名，可包含目录</param>
    /// <returns>是 StarAgent 的 zip 或 tar.gz 包时返回 true</returns>
    public static Boolean IsCandidate(String? fileName)
    {
        if (fileName == null || fileName.Length == 0) return false;

        var name = NormalizeFileName(fileName);
        if (!name.StartsWith("staragent", StringComparison.OrdinalIgnoreCase)) return false;

        return name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) ||
            name.EndsWith(".tar.gz", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>从发布包文件名解析目标平台与运行时</summary>
    /// <param name="fileName">发布包文件名</param>
    /// <returns>解析出的发布包；不是可识别的 StarAgent 包名时返回 null</returns>
    public static ProductPackageBundleItem? ParseFileName(String? fileName)
    {
        if (fileName == null || !IsCandidate(fileName)) return null;

        var name = NormalizeFileName(fileName);
        var isTarGz = name.EndsWith(".tar.gz", StringComparison.OrdinalIgnoreCase);
        var extensionLength = isTarGz ? ".tar.gz".Length : ".zip".Length;
        var stem = name[..^extensionLength];
        var rest = stem["staragent".Length..];
        if (rest.Length == 0) return null;

        var item = new ProductPackageBundleItem { FileName = name };

        // 原生 Agent：staragent-go-linux-amd64.zip / staragent-rust-win-x64.zip / staragent-cpp-osx-arm64.tar.gz
        foreach (var runtime in NativeRuntimes)
        {
            var prefix = "-" + runtime + "-";
            if (!rest.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;

            if (!TryParseRid(rest[prefix.Length..], out var nativeOS, out var nativeArch)) return null;

            item.TargetRuntime = runtime;
            item.OSKind = nativeOS;
            item.Architecture = nativeArch;
            return item;
        }

        // .NET Agent：staragent10.zip / staragent90.zip / staragent461.zip / staragent10-win-x64-aot.zip
        var digits = 0;
        while (digits < rest.Length && Char.IsDigit(rest[digits])) digits++;
        if (digits == 0) return null;

        var code = rest[..digits];
        var tail = rest[digits..];
        if (tail.Length > 0 && tail[0] != '-') return null;

        var targetRuntime = MapRuntimeCode(code);
        if (String.IsNullOrEmpty(targetRuntime)) return null;

        item.TargetRuntime = targetRuntime;
        if (tail.Length == 0)
        {
            // 无平台后缀时按分发格式识别：net4x 仅 Windows，tar.gz 作为 Linux 分发格式，zip 保持通用。
            // tar.gz 本身是压缩格式而非 Linux 专用，包内容可跨平台；带明确 OS/RID 的平台后缀仍以上面解析结果为准。
            item.OSKind = targetRuntime == "4" ? OSKind.Windows : isTarGz ? OSKind.Linux : OSKind.Any;
            item.Architecture = CpuArch.Any;
            return item;
        }

        if (!TryParseRid(tail[1..], out var os, out var arch)) return null;

        item.OSKind = os;
        item.Architecture = arch;
        return item;
    }

    private static readonly String[] NativeRuntimes = ["go", "rust", "cpp"];

    private static readonly String[] SinglePackageFiles =
    [
        "StarAgent.dll", "StarAgent.exe", "StarAgent",
        "StarServer.dll", "StarServer.exe",
        "StarWeb.dll", "StarWeb.exe",
        "staragent.exe",
    ];

    private static Boolean IsSinglePackageFile(String fileName)
    {
        foreach (var item in SinglePackageFiles)
        {
            if (String.Equals(fileName, item, StringComparison.OrdinalIgnoreCase)) return true;
        }

        return false;
    }

    private static String ToLetters(Int32 number)
    {
        var chars = new List<Char>();
        while (number > 0)
        {
            number--;
            chars.Add((Char)('A' + number % 26));
            number /= 26;
        }

        chars.Reverse();
        return new String(chars.ToArray());
    }

    /// <summary>把包名中的运行时编号换算成产品发布包的目标运行时</summary>
    /// <param name="code">如 10、90、80、461、31</param>
    /// <returns>目标运行时主版本号；无法识别时为空</returns>
    private static String MapRuntimeCode(String code)
    {
        if (code == "10") return "10";
        if (code.Length == 1) return code;
        if (code.Length == 2 && code[0] == '1' && code[1] != '0') return code;
        if (code.StartsWith("4", StringComparison.Ordinal)) return "4";
        if (code == "31") return "3";
        if (code.EndsWith("0", StringComparison.Ordinal)) return code[..^1];

        return "";
    }

    /// <summary>解析 RID 片段。支持 win/linux/linux-musl/osx/darwin 与常见 CPU 架构</summary>
    /// <param name="rid">RID 片段，如 win-x64-aot、linux-arm64、osx-arm64</param>
    /// <param name="os">解析出的操作系统</param>
    /// <param name="arch">解析出的 CPU 架构</param>
    /// <returns>同时识别出系统与架构时返回 true</returns>
    private static Boolean TryParseRid(String rid, out OSKind os, out CpuArch arch)
    {
        os = OSKind.Any;
        arch = CpuArch.Any;
        foreach (var token in rid.Split('-', StringSplitOptions.RemoveEmptyEntries))
        {
            var (tokenOS, tokenArch) = token.ToLowerInvariant() switch
            {
                "win" or "windows" => (OSKind.Windows, CpuArch.Any),
                "linux" => (OSKind.Linux, CpuArch.Any),
                "linuxmusl" or "musl" or "alpine" => (OSKind.LinuxMusl, CpuArch.Any),
                "osx" or "macos" or "mac" or "darwin" => (OSKind.OSX, CpuArch.Any),
                "x64" or "amd64" or "x86_64" => (OSKind.Any, CpuArch.X64),
                "arm64" or "aarch64" => (OSKind.Any, CpuArch.Arm64),
                "x86" or "i386" or "386" => (OSKind.Any, CpuArch.X86),
                "arm" or "arm32" or "armv7" => (OSKind.Any, CpuArch.Arm),
                "loongarch64" or "la64" => (OSKind.Any, CpuArch.LA64),
                "riscv64" => (OSKind.Any, CpuArch.RiscV64),
                "mips64" => (OSKind.Any, CpuArch.Mips64),
                _ => (OSKind.Any, CpuArch.Any),
            };

            if (tokenOS != OSKind.Any)
            {
                // 单独的 linux 可被后续 musl 细化为 LinuxMusl；其它系统冲突视为无法识别
                if (os != OSKind.Any && !(os == OSKind.Linux && tokenOS == OSKind.LinuxMusl)) return false;
                os = tokenOS;
            }

            if (tokenArch != CpuArch.Any)
            {
                if (arch != CpuArch.Any && arch != tokenArch) return false;
                arch = tokenArch;
            }
        }

        return os != OSKind.Any && arch != CpuArch.Any;
    }

    private static String NormalizeFileName(String fileName)
    {
        var path = fileName.Replace('\\', '/');
        return path[(path.LastIndexOf('/') + 1)..];
    }
}
