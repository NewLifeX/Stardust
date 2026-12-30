using System.Text;
using Microsoft.AspNetCore.Http;
using NewLife;
using NewLife.Caching;
using Stardust.Data.Nodes;
using Stardust.Extensions;
using Stardust.Models;
using XCode;

namespace Stardust.Server.Services;

/// <summary>安装引导服务。为安装页面、安装脚本与原生 Agent 引导安装提供统一的选包与下载地址</summary>
/// <remarks>
/// 安装页面、安装脚本与 node/bootstrap 共用同一套选包逻辑：先取后台维护的产品版本与发布包，
/// 服务端未维护对应包时回退公共镜像（AgentDownloadBaseUrl），保证页面与引导安装开箱可用。
/// 对外的下载地址统一指回本站短链 /d/{kind}/{id}（kind 为 a/r），
/// 由服务端在用户点击或脚本执行时现场签发短时令牌，因此界面与脚本里不会出现会过期的签名地址。
/// </remarks>
public class InstallService
{
    /// <summary>完整版 StarAgent 的产品编码</summary>
    private const String AgentProductCode = "StarAgent";

    /// <summary>清单缓存时间（秒）。安装包变更不频繁，短时缓存避免公开页面频繁查库</summary>
    private const Int32 CatalogExpire = 60;

    private readonly StarServerSetting _setting;
    private readonly ICacheProvider _cacheProvider;
    private readonly DownloadTokenService _tokenService;

    #region 构造
    /// <summary>实例化安装引导服务</summary>
    /// <param name="setting">服务端配置</param>
    /// <param name="cacheProvider">缓存提供者，分布式部署时为 Redis</param>
    /// <param name="tokenService">下载令牌服务</param>
    public InstallService(StarServerSetting setting, ICacheProvider cacheProvider, DownloadTokenService tokenService)
    {
        _setting = setting;
        _cacheProvider = cacheProvider;
        _tokenService = tokenService;
    }
    #endregion

    #region 清单
    /// <summary>获取安装引导清单</summary>
    /// <param name="server">服务端地址，下发给客户端的注册地址</param>
    /// <returns>安装引导清单</returns>
    public InstallManifest GetManifest(String server)
    {
        var catalog = GetCatalog();
        var sections = GetSections();
        var versions = new List<InstallVersion>();
        if (sections.AgentPackages || sections.NativePackages)
        {
            foreach (var release in catalog.Versions)
            {
                var packages = release.Packages
                    .Where(e => e.Kind.EqualIgnoreCase("native") ? sections.NativePackages : sections.AgentPackages)
                    .ToList();
                if (packages.Count == 0) continue;

                versions.Add(new InstallVersion
                {
                    Id = release.Id,
                    Version = release.Version,
                    Force = release.Force,
                    Packages = packages,
                });
            }
        }

        return new InstallManifest
        {
            Server = server,
            UpdateTime = catalog.UpdateTime,
            Versions = versions,
            Runtimes = sections.Runtimes ? catalog.Runtimes : [],
            Mirror = sections.AgentPackages && sections.Mirror ? catalog.Mirror : [],
            Sections = sections,
        };
    }

    /// <summary>取得首页当前允许展示的功能模块</summary>
    /// <returns>功能开关</returns>
    private HomeSections GetSections() => new()
    {
        InstallCommand = _setting.HomeShowInstallCommand,
        AgentPackages = _setting.HomeShowAgentPackages,
        NativePackages = _setting.HomeShowNativePackages,
        Runtimes = _setting.HomeShowRuntimes,
        Mirror = _setting.HomeShowMirror,
        ConsoleLink = _setting.HomeShowConsoleLink,
        ServerInfo = _setting.HomeShowServerInfo,
    };

    /// <summary>获取安装引导页面内容</summary>
    /// <param name="language">界面语言，为空时按当前请求语言</param>
    /// <returns>页面HTML，读取失败时返回空</returns>
    public String? GetPage(String? language = null)
    {
        var html = ReadResource("install.html");
        if (html.IsNullOrEmpty()) return html;

        language ??= System.Globalization.CultureInfo.CurrentUICulture.Name;
        var isZh = language.StartsWithIgnoreCase("zh");
        return html
            .Replace("__HTML_LANG__", isZh ? "zh-CN" : "en")
            .Replace("__PAGE_LANG__", isZh ? "zh" : "en");
    }
    #endregion

    #region 引导安装
    /// <summary>获取原生 Agent 的引导安装信息（.NET 运行时 + 完整版 StarAgent）</summary>
    /// <remarks>原生 Agent 只做采集与指令响应，需要完整能力时由它下载安装运行时与 .NET 版 StarAgent。
    /// 选包规则与安装页一致：最新启用版本优先，按节点系统与架构匹配，忽略节点自身产品编码。</remarks>
    /// <param name="node">节点</param>
    /// <returns>引导安装信息；非原生 Agent，或服务端未维护对应安装包时返回null</returns>
    public BootstrapModel? GetBootstrap(Node node)
    {
        if (node == null || !IsNativeAgent(node.ProductCode)) return null;

        var os = OSKindHelper.ToOSKind(node.OSKind);
        if (!Enum.TryParse<CpuArch>(node.Architecture, true, out var arch)) arch = CpuArch.Any;

        // 产品编码固定为完整版 StarAgent：原生 Agent 的编码是 StarAgent-Go/Rust/Cpp，直接匹配会落空
        foreach (var release in QueryReleases(50))
        {
            var packages = ProductPackage.FindAllByReleaseId(release.Id);
            if (packages == null || packages.Count == 0) continue;

            var models = packages.Select(e => ToPackage(e, release.Version)).ToList();
            var pkg = SelectPackage(models, os, arch, null, os == OSKind.Windows);
            if (pkg == null) continue;

            var agent = packages.FirstOrDefault(e => e.Id == pkg.Id);
            if (agent == null) continue;

            var runtime = FindRuntimeEntity(os, arch, pkg.Runtime);

            return new BootstrapModel
            {
                Version = release.Version,
                Code = node.Code,
                // 运行时版本取自安装包自身，避免与完整版版本号混淆
                Runtime = ToBootstrapPackage(runtime),
                Agent = ToBootstrapPackage(agent, release.Version),
            };
        }

        return null;
    }
    #endregion

    #region 下载
    /// <summary>解析安装包下载地址。相对地址补全为绝对地址并附加短时令牌</summary>
    /// <param name="key">统一下载码（数字），或可读文件名（如 staragent-win-x64.zip、staragent-linux.tar.gz、StarServer.zip）</param>
    /// <param name="server">服务端基础地址</param>
    /// <returns>可直接302跳转的下载地址；包不存在、未启用或没有下载源时返回null</returns>
    public String? ResolveDownloadUrl(String? key, String server)
    {
        if (key.IsNullOrEmpty()) return null;

        // 数字下载码：Agent 包为 id×2，运行时包为 id×2+1。两张表主键各自编号，不能直接混用
        if (Int64.TryParse(key, out var code) && code > 0)
        {
            var id = (Int32)(code / 2);
            if (id <= 0 || code > (Int64)Int32.MaxValue * 2 + 1) return null;

            return ResolvePackageDownloadUrl((code & 1) == 0 ? "a" : "r", id, server, false);
        }

        return ResolveNamedDownloadUrl(key, server);
    }

    /// <summary>按编号解析单个安装包。allowOtherProducts 为 true 时允许启用的非 StarAgent 产品包</summary>
    /// <param name="kind">包类型。a 为产品发布包，r 为运行时包</param>
    /// <param name="id">包编号</param>
    /// <param name="server">服务端基础地址</param>
    /// <param name="allowOtherProducts">是否允许 StarAgent 系列之外的产品包</param>
    /// <returns>可直接跳转的下载地址</returns>
    private String? ResolvePackageDownloadUrl(String kind, Int32 id, String server, Boolean allowOtherProducts)
    {
        if (id <= 0) return null;

        var source = "";
        if (kind.EqualIgnoreCase("a"))
        {
            var pkg = ProductPackage.FindById(id);
            if (pkg == null) return null;

            // 只放行启用版本下的包，避免匿名下载入口被用来枚举附件
            var release = ProductRelease.FindById(pkg.ReleaseId);
            if (release == null || !release.Enable) return null;
            var agentFamily = IsAgentFamily(release.ProductCode);
            if (!allowOtherProducts && !agentFamily) return null;
            if (agentFamily && IsNative(pkg.TargetRuntime))
            {
                if (!_setting.HomeShowNativePackages) return null;
            }
            else if (agentFamily && !_setting.HomeShowAgentPackages && !_setting.HomeShowInstallCommand)
            {
                return null;
            }

            source = pkg.Source;
        }
        else if (kind.EqualIgnoreCase("r"))
        {
            var pkg = DotNetPackage.FindById(id);
            if (pkg == null || !pkg.Enable) return null;
            if (!_setting.HomeShowRuntimes && !_setting.HomeShowInstallCommand) return null;

            source = pkg.Source;
        }
        else
        {
            return null;
        }

        if (source.IsNullOrEmpty()) return null;

        return DownloadSourceHelper.Absolutize(source, server, url => _tokenService.AppendToken(url, _setting.AttachmentTokenExpire));
    }

    /// <summary>按可读文件名解析下载地址。优先取最新启用版本中的同名包，否则按 product-os[-arch].ext 匹配</summary>
    /// <param name="key">可读文件名，如 staragent-win-x64.zip、staragent-linux.tar.gz、StarServer.zip</param>
    /// <param name="server">服务端基础地址</param>
    /// <returns>可直接跳转的下载地址</returns>
    private String? ResolveNamedDownloadUrl(String key, String server)
    {
        var name = key.Trim();
        if (name.Length == 0 || name.Contains('/') || name.Contains('\\')) return null;

        var isTarGz = name.EndsWith(".tar.gz", StringComparison.OrdinalIgnoreCase);
        if (!isTarGz && !name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) return null;
        if (name.Length <= (isTarGz ? ".tar.gz".Length : ".zip".Length)) return null;

        var stem = name[..^(isTarGz ? ".tar.gz".Length : ".zip".Length)];
        var parts = stem.Split('-', StringSplitOptions.RemoveEmptyEntries).ToList();
        if (parts.Count == 0) return null;

        // 从右侧解析可选的架构与系统。staragent-linux.tar.gz 只声明系统、不声明架构，表示通用包
        var hasArch = false;
        var arch = CpuArch.Any;
        var hasOS = false;
        var os = OSKind.Any;
        if (parts.Count >= 3 && TryParseArch(parts[^1], out arch))
        {
            if (parts[^2].EqualIgnoreCase("musl") && parts.Count >= 4 && parts[^3].EqualIgnoreCase("linux"))
            {
                os = OSKind.LinuxMusl;
                hasOS = true;
                parts.RemoveRange(parts.Count - 3, 3);
            }
            else if (TryParseOS(parts[^2], out os))
            {
                hasOS = true;
                parts.RemoveRange(parts.Count - 2, 2);
            }
            else
            {
                arch = CpuArch.Any;
            }
            hasArch = hasOS;
        }
        if (!hasOS && parts.Count >= 3 && parts[^1].EqualIgnoreCase("musl") && parts[^2].EqualIgnoreCase("linux"))
        {
            os = OSKind.LinuxMusl;
            hasOS = true;
            parts.RemoveRange(parts.Count - 2, 2);
        }
        else if (!hasOS && parts.Count >= 2 && TryParseOS(parts[^1], out os))
        {
            hasOS = true;
            parts.RemoveAt(parts.Count - 1);
        }
        if (parts.Count == 0) return null;

        var productName = String.Join("-", parts);
        foreach (var release in ProductRelease.FindAll().Where(e => e.Enable).OrderByDescending(e => e.Id))
        {
            var packages = ProductPackage.FindAllByReleaseId(release.Id);
            if (packages == null || packages.Count == 0) continue;

            // 同名发布包优先，保证 StarServer.zip 这类实际文件名入口可用
            var exact = packages.FirstOrDefault(e => e.FileName.EqualIgnoreCase(name));
            if (exact != null) return ResolvePackageDownloadUrl("a", exact.Id, server, true);

            if (release.ProductCode.IsNullOrEmpty() || !release.ProductCode.EqualIgnoreCase(productName)) continue;

            var selected = packages
                .Where(e => e.FileName != null && e.FileName.EndsWith(isTarGz ? ".tar.gz" : ".zip", StringComparison.OrdinalIgnoreCase))
                .Where(e => IsPlatformMatch(e, hasOS, os, hasArch, arch))
                .OrderByDescending(e => hasArch && e.Architecture == arch)
                .ThenByDescending(e => hasOS && e.OSKind == os)
                .ThenByDescending(e => e.TargetRuntime.ToInt(-1))
                .ThenByDescending(e => e.Id)
                .FirstOrDefault();
            if (selected != null) return ResolvePackageDownloadUrl("a", selected.Id, server, true);
        }

        return null;
    }

    private static Boolean IsPlatformMatch(ProductPackage pkg, Boolean hasOS, OSKind os, Boolean hasArch, CpuArch arch)
    {
        if (!hasOS) return pkg.OSKind == OSKind.Any && pkg.Architecture == CpuArch.Any;
        if (pkg.OSKind != OSKind.Any && pkg.OSKind != os) return false;
        if (!hasArch) return pkg.Architecture == CpuArch.Any;

        return pkg.Architecture == arch;
    }

    private static Boolean TryParseOS(String token, out OSKind os)
    {
        switch (token.ToLowerInvariant())
        {
            case "win":
            case "windows":
                os = OSKind.Windows;
                return true;
            case "linux":
                os = OSKind.Linux;
                return true;
            case "linuxmusl":
            case "linux-musl":
            case "musl":
            case "alpine":
                os = OSKind.LinuxMusl;
                return true;
            case "osx":
            case "macos":
            case "mac":
            case "darwin":
                os = OSKind.OSX;
                return true;
            default:
                os = OSKind.Any;
                return false;
        }
    }

    private static Boolean TryParseArch(String token, out CpuArch arch)
    {
        switch (token.ToLowerInvariant())
        {
            case "x64":
            case "amd64":
            case "x86_64":
                arch = CpuArch.X64;
                return true;
            case "arm64":
            case "aarch64":
                arch = CpuArch.Arm64;
                return true;
            case "x86":
            case "i386":
                arch = CpuArch.X86;
                return true;
            case "arm":
            case "armv7":
                arch = CpuArch.Arm;
                return true;
            case "loongarch64":
            case "la64":
                arch = CpuArch.LA64;
                return true;
            case "riscv64":
                arch = CpuArch.RiscV64;
                return true;
            case "mips64":
                arch = CpuArch.Mips64;
                return true;
            default:
                arch = CpuArch.Any;
                return false;
        }
    }

    private static Boolean IsAgentFamily(String? productCode) =>
        productCode.IsNullOrEmpty() || productCode.EqualIgnoreCase(AgentProductCode, "StarAgent-Go", "StarAgent-Rust", "StarAgent-Cpp");
    #endregion

    #region 安装脚本
    /// <summary>生成安装脚本</summary>
    /// <param name="os">目标系统。linux/windows</param>
    /// <param name="arch">目标架构。x64/arm64/arm/loongarch64/mips64</param>
    /// <param name="runtime">.NET主版本号，如8/10；为空表示不限制</param>
    /// <param name="version">StarAgent版本，为空取最新版本</param>
    /// <param name="server">服务端地址，安装后注册的目标地址</param>
    /// <returns>脚本内容；没有可用安装包时返回null</returns>
    public String? BuildScript(String? os, String? arch, String? runtime, String? version, String server)
    {
        if (!_setting.HomeShowInstallCommand) return null;
        if (server.IsNullOrEmpty()) throw new ArgumentException("server is required");
        if (server.Contains('\'') || server.Contains('"') || server.Contains('\n') || server.Contains('\r'))
            throw new ArgumentException("Invalid server address");

        var osKind = ParseOS(os);
        if (osKind == OSKind.Any) return null;

        var cpuArch = ParseArch(arch);
        // 未知架构时下发自检脚本：由目标机自行识别架构后重新拉取对应脚本，页面无需选择架构
        if (cpuArch == CpuArch.Any) return BuildBootstrapScript(osKind, runtime, version, server);

        var isWindows = osKind == OSKind.Windows;
        var catalog = GetCatalog();

        var release = version.IsNullOrEmpty()
            ? catalog.Versions.FirstOrDefault()
            : catalog.Versions.FirstOrDefault(e => e.Version.EqualIgnoreCase(version));

        // 优先使用后台维护的安装包，缺失时回退公共镜像
        var pkg = release == null ? null : SelectPackage(release.Packages, osKind, cpuArch, runtime, isWindows);
        pkg ??= SelectMirrorPackage(catalog.Mirror, osKind, cpuArch, runtime, isWindows);
        if (pkg == null || pkg.Url.IsNullOrEmpty()) return null;

        // 运行时版本以安装包自身的运行时就近匹配，找不到则退回该平台最新运行时
        var runtimePkg = FindRuntimeEntity(osKind, cpuArch, pkg.Runtime);

        var values = new Dictionary<String, String>
        {
            ["server"] = server.TrimEnd('/'),
            ["version"] = pkg.Version ?? "",
            ["agentUrl"] = Absolutize(pkg.Url, server),
            ["agentFile"] = pkg.FileName ?? "staragent.tar.gz",
            ["agentHash"] = pkg.FileHash ?? "",
            ["runtimeUrl"] = runtimePkg == null ? "" : Absolutize(ToPackage(runtimePkg).Url + "", server),
            ["runtimeFile"] = runtimePkg?.FileName ?? "",
            ["runtimeHash"] = runtimePkg?.FileHash ?? "",
            ["runtimeBlock"] = BuildRuntimeBlock(runtimePkg, isWindows),
        };

        var template = ReadResource(isWindows ? "install-windows.tpl" : "install-linux.tpl");
        if (template.IsNullOrEmpty()) return null;

        var sb = new StringBuilder(template);
        foreach (var item in values) sb.Replace("{{" + item.Key + "}}", item.Value);

        return sb.ToString();
    }

    /// <summary>生成架构自检脚本。页面不选架构，脚本运行在目标机上再判断</summary>
    /// <param name="os">目标系统</param>
    /// <param name="runtime">.NET主版本号</param>
    /// <param name="version">StarAgent版本</param>
    /// <param name="server">服务端地址</param>
    /// <returns>脚本内容</returns>
    private static String BuildBootstrapScript(OSKind os, String? runtime, String? version, String server)
    {
        // 平台由 .ps1/.sh 区分，无需 os 参数；arch 留空交给脚本自检后回填
        var url = server.TrimEnd('/') + (os == OSKind.Windows ? "/install.ps1" : "/install.sh") + "?";
        if (!runtime.IsNullOrEmpty()) url += "runtime=" + runtime + "&";
        if (!version.IsNullOrEmpty()) url += "version=" + version + "&";
        url += "arch=";

        if (os == OSKind.Windows)
        {
            return $$"""
# 架构自检后拉取 Windows 安装脚本
$ErrorActionPreference = "Stop"
$arch = if ($env:PROCESSOR_ARCHITECTURE -match 'ARM64') { 'arm64' } else { 'x64' }
Write-Host "检测到架构：$arch"
$script = (Invoke-WebRequest -Uri ('{{url}}' + $arch) -UseBasicParsing).Content
Invoke-Expression $script
""";
        }

        return $$"""
#!/bin/bash
# 架构自检后拉取 Linux 安装脚本
set -e
ARCH="$(uname -m)"
case "$ARCH" in
    x86_64|amd64) ARCH=x64 ;;
    aarch64|arm64) ARCH=arm64 ;;
    armv7l|armv6l|arm) ARCH=arm ;;
    loongarch64) ARCH=loongarch64 ;;
    *) ARCH=x64 ;;
esac
echo "检测到架构：$ARCH"
curl -fsSL '{{url}}'"$ARCH" | bash
""";
    }

    /// <summary>生成运行时安装片段</summary>
    /// <param name="runtime">运行时安装包，为空表示无需安装</param>
    /// <param name="isWindows">是否Windows</param>
    /// <returns>脚本片段</returns>
    private static String BuildRuntimeBlock(DotNetPackage? runtime, Boolean isWindows)
    {
        if (runtime == null || runtime.Source.IsNullOrEmpty())
            return "# No .NET runtime installation required (self-contained package or already installed)";

        if (isWindows)
        {
            return """
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    $runtimePath = Join-Path $work $runtimeFile
    Get-File $runtimeUrl $runtimePath
    Test-Hash $runtimePath $runtimeHash
    Start-Process -FilePath $runtimePath -ArgumentList "/install","/quiet","/norestart" -Wait
}
""";
        }

        return """
if ! command -v dotnet >/dev/null 2>&1; then
    download "$RUNTIME_URL" "/tmp/$RUNTIME_FILE"
    verify "/tmp/$RUNTIME_FILE" "$RUNTIME_HASH"
    mkdir -p /usr/share/dotnet
    tar -xzf "/tmp/$RUNTIME_FILE" -C /usr/share/dotnet
    ln -sf /usr/share/dotnet/dotnet /usr/bin/dotnet
fi
""";
    }
    #endregion

    #region 辅助
    /// <summary>取得下发给客户端的服务端地址。配置为空时取请求地址</summary>
    /// <param name="request">当前请求</param>
    /// <param name="setting">服务端配置</param>
    /// <returns>不含结尾斜杠的服务端地址</returns>
    public static String GetServerUrl(HttpRequest request, StarServerSetting setting)
    {
        var url = setting.AgentServerUrl;
        if (!url.IsNullOrEmpty()) return url.TrimEnd('/');

        return request.GetSiteRoot();
    }

    private static String Absolutize(String url, String server) =>
        url.StartsWithIgnoreCase("http://", "https://") ? url : server.TrimEnd('/') + "/" + url.TrimStart('/');

    private static OSKind ParseOS(String? os) => os?.ToLowerInvariant() switch
    {
        "windows" or "win" => OSKind.Windows,
        "linux" => OSKind.Linux,
        "alpine" or "musl" => OSKind.LinuxMusl,
        "osx" or "macos" or "mac" => OSKind.OSX,
        _ => OSKind.Any,
    };

    private static CpuArch ParseArch(String? arch) => arch?.ToLowerInvariant() switch
    {
        "x86" or "x32" or "i386" => CpuArch.X86,
        "x64" or "x86_64" or "amd64" => CpuArch.X64,
        "arm" or "arm32" or "armv7" => CpuArch.Arm,
        "arm64" or "aarch64" => CpuArch.Arm64,
        "loongarch64" or "la64" => CpuArch.LA64,
        "riscv64" => CpuArch.RiscV64,
        "mips64" => CpuArch.Mips64,
        _ => CpuArch.Any,
    };

    /// <summary>按系统架构与运行时挑选首次安装包。Linux/macOS 取 tar.gz，Windows 取 zip，再精确匹配系统架构与运行时</summary>
    /// <param name="packages">候选包</param>
    /// <param name="os">目标系统</param>
    /// <param name="arch">目标架构</param>
    /// <param name="runtime">目标运行时主版本号</param>
    /// <param name="isWindows">是否Windows。用于优先挑选 zip 或 tar.gz，null表示不关心</param>
    /// <returns>匹配的安装包</returns>
    private static InstallPackage? SelectPackage(IEnumerable<InstallPackage> packages, OSKind os, CpuArch arch, String? runtime, Boolean? isWindows)
    {
        var osName = os + "";
        var archName = arch + "";

        return packages
            .Where(e => e.Kind.IsNullOrEmpty() || e.Kind.EqualIgnoreCase("agent"))
            .Where(e => e.OS.IsNullOrEmpty() || e.OS.EqualIgnoreCase("Any") || e.OS.EqualIgnoreCase(osName))
            .Where(e => e.Arch.IsNullOrEmpty() || e.Arch.EqualIgnoreCase("Any") || e.Arch.EqualIgnoreCase(archName))
            .Where(e => isWindows == null || IsZip(e.FileName) == isWindows)
            .OrderByDescending(e => os != OSKind.Any && e.OS.EqualIgnoreCase(osName))
            .ThenByDescending(e => arch != CpuArch.Any && e.Arch.EqualIgnoreCase(archName))
            .ThenByDescending(e => IsRuntimeMatch(e.Runtime, runtime))
            .FirstOrDefault();
    }

    /// <summary>从公共镜像中挑包。镜像里的包系统中立，格式分 tar.gz 与 zip，按目标系统取对应格式，并保持新版本在前</summary>
    /// <param name="packages">镜像包集合</param>
    /// <param name="os">目标系统</param>
    /// <param name="arch">目标架构</param>
    /// <param name="runtime">目标运行时主版本</param>
    /// <param name="isWindows">是否 Windows 系统</param>
    /// <returns>镜像安装包</returns>
    private static InstallPackage? SelectMirrorPackage(IEnumerable<InstallPackage> packages, OSKind os, CpuArch arch, String? runtime, Boolean isWindows)
    {
        var osName = os + "";
        var archName = arch + "";

        return packages
            .Where(e => e.Kind.IsNullOrEmpty() || e.Kind.EqualIgnoreCase("agent"))
            .Where(e => e.OS.IsNullOrEmpty() || e.OS.EqualIgnoreCase("Any") || e.OS.EqualIgnoreCase(osName))
            .Where(e => e.Arch.IsNullOrEmpty() || e.Arch.EqualIgnoreCase("Any") || e.Arch.EqualIgnoreCase(archName))
            .Where(e => IsZip(e.FileName) == isWindows)
            .OrderByDescending(e => IsRuntimeMatch(e.Runtime, runtime))
            .FirstOrDefault();
    }

    private static Boolean IsZip(String? fileName) => fileName != null && fileName.EndsWithIgnoreCase(".zip");

    private static Boolean IsRuntimeMatch(String? target, String? runtime)
    {
        if (target.IsNullOrEmpty() || target == "*") return true;
        if (runtime.IsNullOrEmpty()) return false;

        return target.EqualIgnoreCase(runtime) || (target + ".").StartsWithIgnoreCase(runtime + ".");
    }

    private static Boolean IsOSMatch(OSKind pkg, OSKind target) => pkg == OSKind.Any || target == OSKind.Any || pkg == target;

    private static Boolean IsArchMatch(CpuArch pkg, CpuArch target) => pkg == CpuArch.Any || target == CpuArch.Any || pkg == target;

    private static String? ReadResource(String name)
    {
        var assembly = typeof(InstallService).Assembly;
        using var stream = assembly.GetManifestResourceStream(name);
        if (stream == null) return null;

        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }
    #endregion

    #region 数据查询
    /// <summary>查询启用中的产品版本。直接查库而不是走实体缓存：后台发布后下一次刷新清单就应该看到</summary>
    /// <param name="max">最大条数</param>
    /// <returns>产品版本，新到旧</returns>
    private static IList<ProductRelease> QueryReleases(Int32 max)
    {
        return ProductRelease.FindAllEnabledByProductCode(AgentProductCode, max);
    }

    /// <summary>查询启用中的 .NET 运行时安装包</summary>
    /// <param name="max">最大条数</param>
    /// <returns>运行时安装包，新到旧</returns>
    private static IList<DotNetPackage> QueryRuntimes(Int32 max)
    {
        return DotNetPackage.FindAllEnabledByKind("runtime", max);
    }

    /// <summary>为指定系统架构与 .NET 主版本挑选运行时安装包。优先匹配主版本，缺失时退回该平台最新运行时</summary>
    /// <param name="os">目标系统</param>
    /// <param name="arch">目标架构</param>
    /// <param name="major">.NET主版本号</param>
    /// <returns>运行时安装包</returns>
    private static DotNetPackage? FindRuntimeEntity(OSKind os, CpuArch arch, String? major)
    {
        var list = QueryRuntimes(200)
            .Where(e => IsOSMatch(e.OSKind, os) && IsArchMatch(e.Architecture, arch))
            .OrderByDescending(e => e.OSKind != OSKind.Any && e.OSKind == os)
            .ThenByDescending(e => e.Architecture != CpuArch.Any && e.Architecture == arch)
            .ThenByDescending(e => e.Id)
            .ToList();

        if (!major.IsNullOrEmpty() && major != "*")
        {
            var hit = list.FirstOrDefault(e => e.Version != null && e.Version.StartsWithIgnoreCase(major + "."));
            if (hit != null) return hit;
        }

        return list.FirstOrDefault();
    }
    #endregion

    #region 清单构建
    private InstallManifest GetCatalog()
    {
        const String key = "install:catalog";
        var cache = _cacheProvider.Cache;
        var catalog = cache.Get<InstallManifest>(key);
        if (catalog == null)
        {
            catalog = BuildCatalog();
            cache.Set(key, catalog, CatalogExpire);
        }

        return catalog;
    }

    private InstallManifest BuildCatalog()
    {
        var model = new InstallManifest { UpdateTime = DateTime.Now };

        // 产品版本：只取完整版 StarAgent，新版本在前。通道不再参与展示，是否上架由 Enable 控制
        foreach (var release in QueryReleases(20))
        {
            var packages = ProductPackage.FindAllByReleaseId(release.Id);
            if (packages == null || packages.Count == 0) continue;

            var version = new InstallVersion
            {
                Id = release.Id,
                Version = release.Version,
                Force = release.Force,
            };
            foreach (var pkg in packages) version.Packages.Add(ToPackage(pkg, release.Version));

            model.Versions.Add(version);
        }

        model.Runtimes = BuildRuntimeList();
        model.Mirror = BuildMirror();

        return model;
    }

    /// <summary>页面展示的运行时平台优先级。常用平台在前，完整覆盖 Windows、Linux、musl Linux 与 macOS</summary>
    private static readonly (OSKind OS, CpuArch Arch)[] RuntimeTargets =
    [
        (OSKind.Windows, CpuArch.X64),
        (OSKind.Linux, CpuArch.X64),
        (OSKind.Linux, CpuArch.Arm64),
        (OSKind.OSX, CpuArch.Arm64),
        (OSKind.OSX, CpuArch.X64),
        (OSKind.Windows, CpuArch.Arm64),
        (OSKind.Linux, CpuArch.Arm),
        (OSKind.LinuxMusl, CpuArch.X64),
        (OSKind.LinuxMusl, CpuArch.Arm64),
    ];

    /// <summary>页面展示的运行时清单。按后台实际数据挑选重要平台，每个平台只保留最新版本</summary>
    /// <returns>运行时安装包</returns>
    private static List<InstallPackage> BuildRuntimeList()
    {
        var list = new List<InstallPackage>();

        var packages = QueryRuntimes(500)
            .Where(e => RuntimeTargets.Contains((e.OSKind, e.Architecture)))
            .GroupBy(e => new { e.OSKind, e.Architecture });

        foreach (var group in packages)
        {
            var newest = group
                .OrderByDescending(e => ParseVersion(e.Version))
                .ThenByDescending(e => e.Version)
                .ThenByDescending(e => e.Id)
                .First();
            list.Add(ToPackage(newest));
        }

        return list
            .OrderBy(e => TargetIndex(e.OS, e.Arch))
            .ThenByDescending(e => ParseVersion(e.Version))
            .ToList();
    }

    /// <summary>解析版本号用于数值排序，忽略前缀 v 与预发布后缀</summary>
    /// <param name="version">版本号</param>
    /// <returns>可比较的版本；无法解析时返回零版本</returns>
    private static Version ParseVersion(String? version)
    {
        if (version.IsNullOrEmpty()) return new Version();

        var text = version.Trim().TrimStart('v', 'V');
        var p = text.IndexOf('-');
        if (p > 0) text = text[..p];

        return Version.TryParse(text, out var ver) ? ver : new Version();
    }

    /// <summary>取平台在展示清单中的顺序，未配置的平台排在最后</summary>
    /// <param name="os">操作系统名称</param>
    /// <param name="arch">CPU架构名称</param>
    /// <returns>平台顺序</returns>
    private static Int32 TargetIndex(String? os, String? arch)
    {
        for (var i = 0; i < RuntimeTargets.Length; i++)
        {
            if (RuntimeTargets[i].OS.ToString().EqualIgnoreCase(os) && RuntimeTargets[i].Arch.ToString().EqualIgnoreCase(arch)) return i;
        }

        return RuntimeTargets.Length;
    }

    /// <summary>后台维护的安装包</summary>
    /// <param name="pkg">发布包</param>
    /// <param name="version">所属版本号</param>
    /// <returns>清单安装包</returns>
    private static InstallPackage ToPackage(ProductPackage pkg, String? version) => new()
    {
        Id = pkg.Id,
        Kind = IsNative(pkg.TargetRuntime) ? "native" : "agent",
        Version = version,
        OS = pkg.OSKind + "",
        Arch = pkg.Architecture + "",
        Runtime = pkg.TargetRuntime,
        FileName = pkg.FileName,
        Url = $"/d/{pkg.Id * 2L}",
        Size = pkg.Size,
        FileHash = pkg.FileHash,
        Origin = "db",
    };

    /// <summary>后台维护的.NET运行时包</summary>
    /// <param name="pkg">运行时包</param>
    /// <returns>清单安装包</returns>
    private static InstallPackage ToPackage(DotNetPackage pkg) => new()
    {
        Id = pkg.Id,
        Kind = "runtime",
        Version = pkg.Version,
        OS = pkg.OSKind + "",
        Arch = pkg.Architecture + "",
        Runtime = null,
        FileName = pkg.FileName,
        Url = $"/d/{pkg.Id * 2L + 1}",
        Size = pkg.Size,
        FileHash = pkg.FileHash,
        Origin = "db",
    };

    private static BootstrapPackage? ToBootstrapPackage(DotNetPackage? pkg) => pkg == null ? null : new BootstrapPackage
    {
        Version = pkg.Version,
        Kind = pkg.Kind,
        FileName = pkg.FileName,
        Source = pkg.Source,
        Size = pkg.Size,
        FileHash = pkg.FileHash,
    };

    private static BootstrapPackage? ToBootstrapPackage(ProductPackage? pkg, String? version) => pkg == null ? null : new BootstrapPackage
    {
        Version = version,
        FileName = pkg.FileName,
        Source = pkg.Source,
        Size = pkg.Size,
        FileHash = pkg.FileHash,
    };

    private static Boolean IsNativeAgent(String? productCode) =>
        productCode.EqualIgnoreCase("StarAgent-Go", "StarAgent-Rust", "StarAgent-Cpp");

    private static Boolean IsNative(String? runtime) =>
        runtime.EqualIgnoreCase("go", "rust", "cpp");

    /// <summary>公共镜像兜底清单。服务端未维护对应包时使用，文件名与官方下载目录约定一致</summary>
    /// <returns>镜像安装包</returns>
    private List<InstallPackage> BuildMirror()
    {
        var baseUrl = _setting.AgentDownloadBaseUrl;
        if (baseUrl.IsNullOrEmpty()) baseUrl = "https://x.newlifex.com/star/";
        baseUrl = baseUrl.EnsureEnd("/");

        var list = new List<InstallPackage>();

        void Add(String fileName, String version, String runtime, String os, String arch)
        {
            list.Add(new InstallPackage
            {
                Kind = "agent",
                Version = version,
                OS = os,
                Arch = arch,
                Runtime = runtime,
                FileName = fileName,
                Url = baseUrl + fileName,
                Origin = "mirror",
            });
        }

        // 只保留常用版本，新版本在前。staragent6/8/10 是框架依赖的 IL 包，系统与架构都中立（同一份 dll 任意平台可跑），
        // 只是压缩格式分 tar.gz 与 zip；仅 net45 版限 Windows。选包时按平台挑对应格式（见 SelectPackage）
        Add("staragent10.tar.gz", "net10.0", "10", "Any", "Any");
        Add("staragent10.zip", "net10.0", "10", "Any", "Any");
        Add("staragent80.tar.gz", "net8.0", "8", "Any", "Any");
        Add("staragent80.zip", "net8.0", "8", "Any", "Any");
        Add("staragent60.tar.gz", "net6.0", "6", "Any", "Any");
        Add("staragent60.zip", "net6.0", "6", "Any", "Any");
        Add("staragent45.zip", "net4.5", "4", "Windows", "Any");

        return list;
    }
    #endregion
}
