using System;
using System.Collections.Generic;
using System.Linq;
using NewLife;
using NewLife.Caching;
using Stardust.Data.Nodes;
using Stardust.Models;
using Stardust.Server;
using Stardust.Server.Services;
using Xunit;

namespace ServerTest.Install;

/// <summary>安装引导服务测试。语义：清单优先取后台维护的包、缺失回退公共镜像；
/// 下载地址统一指回本站并在访问时现场签发令牌；安装脚本携带服务端地址且不含会过期的令牌。</summary>
public class InstallServiceTests
{
    private const String BaseUri = "https://star.example.com:6600";

    /// <summary>临时停用其它 StarAgent 发布版本与运行时包，避免共享测试库遗留数据干扰断言。</summary>
    private sealed class CatalogIsolation : IDisposable
    {
        private readonly List<ProductRelease> _releases = [];
        private readonly List<DotNetPackage> _packages = [];

        public CatalogIsolation()
        {
            foreach (var item in ProductRelease.FindAll().Where(e => e.Enable && e.ProductCode.EqualIgnoreCase("StarAgent")).ToList())
            {
                item.Enable = false;
                item.Update();
                _releases.Add(item);
            }

            foreach (var item in DotNetPackage.FindAll().Where(e => e.Enable).ToList())
            {
                item.Enable = false;
                item.Update();
                _packages.Add(item);
            }
        }

        public void Dispose()
        {
            foreach (var item in _packages)
            {
                item.Enable = true;
                item.Update();
            }

            foreach (var item in _releases)
            {
                item.Enable = true;
                item.Update();
            }
        }
    }

    /// <summary>测试用发布版本、安装包与运行时包，结束后清理。</summary>
    private sealed class CatalogScope : IDisposable
    {
        private readonly List<ProductPackage> _packages = [];
        private readonly List<DotNetPackage> _runtimes = [];

        public ProductRelease Release { get; }

        public CatalogScope(String version, Boolean enable = true, String productCode = "StarAgent")
        {
            Release = new ProductRelease
            {
                Version = version,
                ProductCode = productCode,
                Enable = enable,
                Force = false,
                Channel = NodeChannels.Release,
            };
            Release.Insert();
        }

        public ProductPackage AddPackage(OSKind os, CpuArch arch, String runtime = "*", String source = "/cube/file?id=123.zip", String fileName = null)
        {
            var pkg = new ProductPackage
            {
                ReleaseId = Release.Id,
                OSKind = os,
                Architecture = arch,
                TargetRuntime = runtime,
                FileName = fileName ?? $"staragent-{Guid.NewGuid():n}.tar.gz",
                Source = source,
                Size = 2048,
                FileHash = "0123456789abcdef0123456789abcdef",
            };
            pkg.Insert();
            _packages.Add(pkg);

            return pkg;
        }

        public DotNetPackage AddRuntime(String version, OSKind os, CpuArch arch, String source = "/cube/file?id=124.tar.gz")
        {
            var pkg = new DotNetPackage
            {
                Version = version,
                Kind = "runtime",
                OSKind = os,
                Architecture = arch,
                FileName = $"dotnet-runtime-{version}-linux.tar.gz",
                Source = source,
                Size = 1024,
                FileHash = "0123456789abcdef0123456789abcdef",
                Enable = true,
                // GetValids 会按通道过滤，必须显式指定 Release（枚举值不为 0）
                Channel = NodeChannels.Release,
            };
            pkg.Insert();
            _runtimes.Add(pkg);

            return pkg;
        }

        public void Dispose()
        {
            foreach (var pkg in _packages) pkg.Delete();
            foreach (var pkg in _runtimes) pkg.Delete();
            Release.Delete();
        }
    }

    private static (InstallService Service, DownloadTokenService Tokens) CreateService(StarServerSetting setting = null)
    {
        // CacheProvider 默认取全局共享缓存，测试内换成独立实例，避免用例之间互相污染清单缓存
        var provider = new CacheProvider { Cache = new MemoryCache(), InnerCache = new MemoryCache() };
        var tokens = new DownloadTokenService(provider);
        return (new InstallService(setting ?? StarServerSetting.Current, provider, tokens), tokens);
    }

    [Fact]
    [Trait("Category", "Install")]
    public void Manifest_ContainsReleasePackagesAndRuntime()
    {
        using var isolation = new CatalogIsolation();
        using var scope = new CatalogScope("9.9.9999." + Guid.NewGuid().ToString("n")[..8]);

        var agentPkg = scope.AddPackage(OSKind.Linux, CpuArch.Arm64, "10");
        scope.AddRuntime("10.0.9", OSKind.Linux, CpuArch.Arm64);

        var (service, _) = CreateService();
        var manifest = service.GetManifest(BaseUri);

        Assert.Equal(BaseUri, manifest.Server);

        var version = manifest.Versions.FirstOrDefault(e => e.Id == scope.Release.Id);
        Assert.NotNull(version);
        Assert.Equal(scope.Release.Version, version!.Version);

        var package = version.Packages.FirstOrDefault(e => e.Id == agentPkg.Id);
        Assert.NotNull(package);
        Assert.Equal("agent", package!.Kind);
        Assert.Equal("Linux", package.OS);
        Assert.Equal("Arm64", package.Arch);
        Assert.Equal("10", package.Runtime);
        Assert.Equal($"/d/{agentPkg.Id * 2L}", package.Url);
        Assert.Equal("db", package.Origin);

        Assert.Contains(manifest.Runtimes, e => e.Version == "10.0.9" && e.Kind == "runtime");
    }

    /// <summary>运行时只下发重要平台，不下发 Android、iOS 等非桌面目标。</summary>
    [Fact]
    [Trait("Category", "Install")]
    public void Manifest_RuntimesLimitedToCommonTargets()
    {
        using var isolation = new CatalogIsolation();

        var (service, _) = CreateService();
        var manifest = service.GetManifest(BaseUri);

        var targets = manifest.Runtimes.Select(e => e.OS + "/" + e.Arch).Distinct().ToList();
        Assert.All(targets, e => Assert.Contains(e, new[]
        {
            "Windows/X64", "Linux/X64", "Linux/Arm64", "OSX/Arm64", "OSX/X64",
            "Windows/Arm64", "Linux/Arm", "LinuxMusl/X64", "LinuxMusl/Arm64",
        }));
    }

    /// <summary>运行时清单随后台表自动挑选重要平台，每个平台只取最新 1 个版本。</summary>
    [Fact]
    [Trait("Category", "Install")]
    public void Manifest_RuntimesFollowTableTargetsAndLatestVersions()
    {
        using var isolation = new CatalogIsolation();
        using var scope = new CatalogScope("9.9.9999." + Guid.NewGuid().ToString("n")[..8]);

        scope.AddRuntime("10.0.9", OSKind.OSX, CpuArch.Arm64);
        var macLatest = scope.AddRuntime("10.0.10", OSKind.OSX, CpuArch.Arm64);
        scope.AddRuntime("8.0.22", OSKind.OSX, CpuArch.Arm64);
        scope.AddRuntime("7.0.20", OSKind.OSX, CpuArch.Arm64);
        scope.AddRuntime("6.0.36", OSKind.OSX, CpuArch.Arm64);
        var winX64 = scope.AddRuntime("10.0.10", OSKind.Windows, CpuArch.X64);
        var linuxX64 = scope.AddRuntime("10.0.10", OSKind.Linux, CpuArch.X64);
        var linuxArm64 = scope.AddRuntime("10.0.10", OSKind.Linux, CpuArch.Arm64);
        var winArm64 = scope.AddRuntime("10.0.10", OSKind.Windows, CpuArch.Arm64);
        var musl = scope.AddRuntime("10.0.10", OSKind.LinuxMusl, CpuArch.X64);
        var android = scope.AddRuntime("10.0.10", OSKind.Android, CpuArch.X64);

        var (service, _) = CreateService();
        var manifest = service.GetManifest(BaseUri);

        var ids = manifest.Runtimes.Select(e => e.Id).ToList();
        Assert.Contains(macLatest.Id, ids);
        Assert.DoesNotContain(manifest.Runtimes, e => e.Version == "8.0.22" || e.Version == "7.0.20");
        Assert.Contains(winX64.Id, ids);
        Assert.Contains(linuxX64.Id, ids);
        Assert.Contains(linuxArm64.Id, ids);
        Assert.Contains(winArm64.Id, ids);
        Assert.Contains(musl.Id, ids);
        Assert.DoesNotContain(android.Id, ids);

        // 每个平台只留最新 1 个版本，按版本号数值取最大补丁包（10.0.10 大于 10.0.9）
        var macVersions = manifest.Runtimes.Where(e => e.OS == "OSX" && e.Arch == "Arm64").Select(e => e.Version).ToList();
        Assert.Equal(["10.0.10"], macVersions);
        Assert.DoesNotContain(manifest.Runtimes, e => e.Version == "10.0.9" || e.Version == "6.0.36");

        // 页面按常用平台顺序展示：win-x64、linux-x64、linux-arm64 在前，macOS 紧随其后
        var targets = manifest.Runtimes.Select(e => e.OS + "/" + e.Arch).Distinct().ToList();
        Assert.Equal(["Windows/X64", "Linux/X64", "Linux/Arm64", "OSX/Arm64", "Windows/Arm64", "LinuxMusl/X64"], targets);
    }

    /// <summary>后台没有任何安装包时，公共镜像兜底必须仍然可用，保证页面开箱不为空。</summary>
    [Fact]
    [Trait("Category", "Install")]
    public void Manifest_AlwaysContainsMirror()
    {
        using var isolation = new CatalogIsolation();

        var (service, _) = CreateService();
        var manifest = service.GetManifest(BaseUri);

        Assert.NotEmpty(manifest.Mirror);
        Assert.All(manifest.Mirror, e => Assert.Equal("mirror", e.Origin));
        Assert.All(manifest.Mirror, e => Assert.True(e.Url!.StartsWithIgnoreCase("http://", "https://"), e.Url));
        Assert.All(manifest.Mirror, e => Assert.Equal("agent", e.Kind));

        // net6/8/10 是框架依赖包，系统与架构都中立；只有 net4.5 限 Windows
        Assert.All(manifest.Mirror.Where(e => e.Runtime != "4"), e =>
        {
            Assert.Equal("Any", e.OS);
            Assert.Equal("Any", e.Arch);
        });
        Assert.All(manifest.Mirror.Where(e => e.Runtime == "4"), e => Assert.Equal("Windows", e.OS));
    }

    /// <summary>Linux/macOS 首次安装取 tar.gz，Windows 首次安装取 zip，不能互相串用。</summary>
    [Fact]
    [Trait("Category", "Install")]
    public void BuildScript_FirstInstallUsesPlatformFormat()
    {
        using var isolation = new CatalogIsolation();
        using var scope = new CatalogScope("9.9.9999." + Guid.NewGuid().ToString("n")[..8]);

        var tar = scope.AddPackage(OSKind.Any, CpuArch.Any, "10", "/cube/file?id=123.tar.gz", "staragent10.tar.gz");
        var zip = scope.AddPackage(OSKind.Any, CpuArch.Any, "10", "/cube/file?id=123.zip", "staragent10.zip");
        var (service, _) = CreateService();

        var linux = service.BuildScript("linux", "x64", "10", null, BaseUri);
        Assert.NotNull(linux);
        Assert.Contains($"{BaseUri}/d/{tar.Id * 2L}", linux);
        Assert.DoesNotContain($"{BaseUri}/d/{zip.Id * 2L}", linux);

        var win = service.BuildScript("windows", "x64", "10", null, BaseUri);
        Assert.NotNull(win);
        Assert.Contains($"{BaseUri}/d/{zip.Id * 2L}", win);
        Assert.DoesNotContain($"{BaseUri}/d/{tar.Id * 2L}", win);
    }

    /// <summary>关闭首页模块后，清单不再下发对应内容，直接下载入口也同步拒绝；一键安装开启时仍可下载必需包。</summary>
    [Fact]
    [Trait("Category", "Install")]
    public void FeatureSwitches_FilterManifestAndBlockDownloads()
    {
        using var isolation = new CatalogIsolation();
        using var scope = new CatalogScope("9.9.9999." + Guid.NewGuid().ToString("n")[..8]);

        var agent = scope.AddPackage(OSKind.Any, CpuArch.Any, "10", "/cube/file?id=123.tar.gz", "staragent10.tar.gz");
        var native = scope.AddPackage(OSKind.Any, CpuArch.Any, "go", "/cube/file?id=125.zip", "staragent-go-linux-amd64.zip");
        var runtime = scope.AddRuntime("10.0.10", OSKind.Linux, CpuArch.X64);

        var hidden = new StarServerSetting
        {
            HomeShowInstallCommand = false,
            HomeShowAgentPackages = false,
            HomeShowNativePackages = false,
            HomeShowRuntimes = false,
            HomeShowMirror = false,
            HomeShowConsoleLink = false,
            HomeShowServerInfo = false,
        };
        var (service, _) = CreateService(hidden);
        var manifest = service.GetManifest(BaseUri);

        Assert.Empty(manifest.Versions);
        Assert.Empty(manifest.Runtimes);
        Assert.Empty(manifest.Mirror);
        Assert.False(manifest.Sections.InstallCommand);
        Assert.False(manifest.Sections.AgentPackages);
        Assert.False(manifest.Sections.NativePackages);
        Assert.False(manifest.Sections.Runtimes);
        Assert.False(manifest.Sections.Mirror);
        Assert.False(manifest.Sections.ConsoleLink);
        Assert.False(manifest.Sections.ServerInfo);
        Assert.Null(service.ResolveDownloadUrl($"{agent.Id * 2L}", BaseUri));
        Assert.Null(service.ResolveDownloadUrl($"{native.Id * 2L}", BaseUri));
        Assert.Null(service.ResolveDownloadUrl($"{runtime.Id * 2L + 1}", BaseUri));
        Assert.Null(service.BuildScript("linux", "x64", "10", null, BaseUri));

        // 只隐藏列表、保留一键安装时，脚本仍可拿到代理和运行时包
        var commandOnly = new StarServerSetting
        {
            HomeShowInstallCommand = true,
            HomeShowAgentPackages = false,
            HomeShowNativePackages = false,
            HomeShowRuntimes = false,
            HomeShowMirror = false,
        };
        var (service2, _) = CreateService(commandOnly);
        var manifest2 = service2.GetManifest(BaseUri);
        Assert.Empty(manifest2.Versions);
        Assert.Empty(manifest2.Runtimes);
        Assert.NotNull(service2.ResolveDownloadUrl($"{agent.Id * 2L}", BaseUri));
        Assert.NotNull(service2.ResolveDownloadUrl($"{runtime.Id * 2L + 1}", BaseUri));
        Assert.NotNull(service2.BuildScript("linux", "x64", "10", null, BaseUri));
    }

    /// <summary>可读文件名入口按最新版本匹配平台与格式；不写架构时只匹配通用包。</summary>
    [Fact]
    [Trait("Category", "Install")]
    public void ResolveNamedDownloadUrl_SelectsPlatformAndUniversalPackages()
    {
        using var isolation = new CatalogIsolation();
        using var scope = new CatalogScope("9.9.9999." + Guid.NewGuid().ToString("n")[..8]);

        scope.AddPackage(OSKind.Windows, CpuArch.X64, "10", "/cube/file?id=201.zip", "staragent10-win-x64-aot.zip");
        scope.AddPackage(OSKind.Linux, CpuArch.X64, "10", "/cube/file?id=202.tar.gz", "staragent10-linux-x64-aot.tar.gz");
        scope.AddPackage(OSKind.Any, CpuArch.Any, "10", "/cube/file?id=203.tar.gz", "staragent10.tar.gz");
        scope.AddPackage(OSKind.Any, CpuArch.Any, "8", "/cube/file?id=204.tar.gz", "staragent80.tar.gz");

        var (service, _) = CreateService();

        var win = service.ResolveDownloadUrl("staragent-win-x64.zip", BaseUri);
        Assert.NotNull(win);
        Assert.StartsWith($"{BaseUri}/cube/file?id=201.zip", win);
        Assert.Contains("token=", win);
        var winLower = service.ResolveDownloadUrl("StarAgent-Win-X64.ZIP", BaseUri);
        Assert.NotNull(winLower);
        Assert.StartsWith($"{BaseUri}/cube/file?id=201.zip", winLower);

        // 不写架构只取通用包，并优先同一通用目标下最新的运行时版本
        var linuxUniversal = service.ResolveDownloadUrl("staragent-linux.tar.gz", BaseUri);
        Assert.NotNull(linuxUniversal);
        Assert.StartsWith($"{BaseUri}/cube/file?id=203.tar.gz", linuxUniversal);

        var linuxX64 = service.ResolveDownloadUrl("staragent-linux-x64.tar.gz", BaseUri);
        Assert.NotNull(linuxX64);
        Assert.StartsWith($"{BaseUri}/cube/file?id=202.tar.gz", linuxX64);

        Assert.Null(service.ResolveDownloadUrl("staragent-linux.zip", BaseUri));
        Assert.Null(service.ResolveDownloadUrl("staragent-win-x64.tar.gz", BaseUri));
        Assert.Null(service.ResolveDownloadUrl("staragent-missing.zip", BaseUri));
    }

    /// <summary>可读文件名入口取最新启用版本；也支持实际文件名精确匹配已启用的其它产品包。</summary>
    [Fact]
    [Trait("Category", "Install")]
    public void ResolveNamedDownloadUrl_UsesNewestReleaseAndOtherProducts()
    {
        using var isolation = new CatalogIsolation();
        var suffix = Guid.NewGuid().ToString("n")[..8];
        using var oldScope = new CatalogScope("9.9.9999.old" + suffix);
        oldScope.AddPackage(OSKind.Windows, CpuArch.X64, "10", "/cube/file?id=301.zip", "staragent10-win-x64-aot.zip");
        using var newScope = new CatalogScope("9.9.9999.new" + suffix);
        newScope.AddPackage(OSKind.Windows, CpuArch.X64, "10", "/cube/file?id=302.zip", "staragent10-win-x64-aot.zip");
        using var serverScope = new CatalogScope("9.9.9999.srv" + suffix, true, "StarServer");
        serverScope.AddPackage(OSKind.Any, CpuArch.Any, "*", "/cube/file?id=401.zip", "StarServer.zip");

        var (service, _) = CreateService();

        var win = service.ResolveDownloadUrl("staragent-win-x64.zip", BaseUri);
        Assert.NotNull(win);
        Assert.StartsWith($"{BaseUri}/cube/file?id=302.zip", win);

        var server = service.ResolveDownloadUrl("StarServer.zip", BaseUri);
        Assert.NotNull(server);
        Assert.StartsWith($"{BaseUri}/cube/file?id=401.zip", server);
        Assert.Contains("token=", server);
        var serverLower = service.ResolveDownloadUrl("starserver.zip", BaseUri);
        Assert.NotNull(serverLower);
        Assert.StartsWith($"{BaseUri}/cube/file?id=401.zip", serverLower);
    }

    /// <summary>下载地址指向本站下载入口，访问时才签发短时令牌。</summary>
    [Fact]
    [Trait("Category", "Install")]
    public void ResolveDownloadUrl_SignsShortToken()
    {
        using var isolation = new CatalogIsolation();
        using var scope = new CatalogScope("9.9.9999." + Guid.NewGuid().ToString("n")[..8]);
        var pkg = scope.AddPackage(OSKind.Linux, CpuArch.X64, "10", "/cube/file?id=123.zip");

        var (service, tokens) = CreateService();
        var url = service.ResolveDownloadUrl($"{pkg.Id * 2L}", BaseUri);

        Assert.NotNull(url);
        Assert.StartsWith($"{BaseUri}/cube/file?id=123.zip", url);
        Assert.Contains("token=", url);

        var token = url!.Split("token=")[1];
        Assert.True(tokens.Valid(123, token));
    }

    /// <summary>停用版本下的安装包不对外开放下载，避免匿名入口被用来枚举附件。</summary>
    [Fact]
    [Trait("Category", "Install")]
    public void ResolveDownloadUrl_DisabledRelease_ReturnsNull()
    {
        using var isolation = new CatalogIsolation();
        using var scope = new CatalogScope("9.9.9999." + Guid.NewGuid().ToString("n")[..8], enable: false);
        var pkg = scope.AddPackage(OSKind.Linux, CpuArch.X64, "10");

        var (service, _) = CreateService();

        Assert.Null(service.ResolveDownloadUrl($"{pkg.Id * 2L}", BaseUri));
        Assert.Null(service.ResolveDownloadUrl("0", BaseUri));
        Assert.Null(service.ResolveDownloadUrl("agent", BaseUri));
        Assert.Null(service.ResolveDownloadUrl("unknown", BaseUri));
    }

    [Fact]
    [Trait("Category", "Install")]
    public void BuildScript_ContainsServerAndPackageUrl()
    {
        using var isolation = new CatalogIsolation();
        using var scope = new CatalogScope("9.9.9999." + Guid.NewGuid().ToString("n")[..8]);
        var pkg = scope.AddPackage(OSKind.Linux, CpuArch.X64, "10");
        var runtime = scope.AddRuntime("10.0.9", OSKind.Linux, CpuArch.X64);

        var (service, _) = CreateService();
        var script = service.BuildScript("linux", "x64", "10", null, BaseUri);

        Assert.NotNull(script);
        Assert.Contains($"SERVER=\"{BaseUri}\"", script);
        Assert.Contains($"{BaseUri}/d/{pkg.Id * 2L}", script);
        Assert.Contains($"{BaseUri}/d/{runtime.Id * 2L + 1}", script);
        Assert.Contains("StarAgent.dll -install -server", script);

        // 脚本里不允许出现会过期的签名地址
        Assert.DoesNotContain("token=", script);
    }

    /// <summary>服务端未维护安装包时，脚本退回公共镜像，仍然可安装。</summary>
    [Fact]
    [Trait("Category", "Install")]
    public void BuildScript_FallsBackToMirror()
    {
        using var isolation = new CatalogIsolation();

        var (service, _) = CreateService();
        var script = service.BuildScript("linux", "x64", null, null, BaseUri);

        Assert.NotNull(script);
        Assert.Contains("staragent10.tar.gz", script);
        Assert.Contains("StarAgent.dll -install -server", script);

        // Windows 回退镜像时取 zip，Linux 取 tar.gz
        var win = service.BuildScript("windows", "x64", null, null, BaseUri);
        Assert.NotNull(win);
        Assert.Contains("staragent10.zip", win);
    }

    /// <summary>未指定架构时下发自检脚本，架构由目标机识别，页面无需选择。</summary>
    [Fact]
    [Trait("Category", "Install")]
    public void BuildScript_WithoutArch_ReturnsBootstrap()
    {
        var (service, _) = CreateService();

        var script = service.BuildScript("linux", null, null, null, BaseUri);

        Assert.NotNull(script);
        Assert.Contains("uname -m", script);
        Assert.Contains("install.sh?arch=", script);
        Assert.DoesNotContain("os=linux", script);

        // Windows 自检脚本的 URI 必须加括号，否则 PowerShell 会把 + $arch 当成多余参数丢弃
        var win = service.BuildScript("windows", null, null, null, BaseUri);
        Assert.NotNull(win);
        Assert.Contains("install.ps1?arch=", win);
        Assert.Contains("-Uri ('", win);
    }

    [Fact]
    [Trait("Category", "Install")]
    public void BuildScript_RejectsInvalidServer()
    {
        var (service, _) = CreateService();

        Assert.Throws<ArgumentException>(() => service.BuildScript("linux", "x64", null, null, "https://evil.com'\nrm -rf /"));
        Assert.Throws<ArgumentException>(() => service.BuildScript("linux", "x64", null, null, ""));
    }

    /// <summary>无法识别的系统不生成脚本，避免把错误的包发给客户端。</summary>
    [Fact]
    [Trait("Category", "Install")]
    public void BuildScript_UnknownOS_ReturnsNull()
    {
        var (service, _) = CreateService();

        Assert.Null(service.BuildScript("plan9", "x64", null, null, BaseUri));
    }

    /// <summary>安装页面必须能从资源中读取到，避免根路径返回空。</summary>
    [Fact]
    [Trait("Category", "Install")]
    public void GetPage_ReturnsHtml()
    {
        var (service, _) = CreateService();
        var html = service.GetPage();

        Assert.NotNull(html);
        Assert.Contains("StarAgent", html);

        // 安装命令的平台语义来自 .ps1/.sh，不再附带冗余的 os 参数
        Assert.DoesNotContain("?os=", html);
    }

    [Theory]
    [Trait("Category", "Install")]
    [InlineData("en-US", "en", "en")]
    [InlineData("zh-CN", "zh", "zh-CN")]
    public void GetPage_UsesRequestedLanguage(String language, String pageLanguage, String htmlLanguage)
    {
        var (service, _) = CreateService();

        var html = service.GetPage(language);

        Assert.NotNull(html);
        Assert.Contains($"<html lang=\"{htmlLanguage}\">", html);
        Assert.Contains($"let lang = \"{pageLanguage}\";", html);
        Assert.DoesNotContain("__HTML_LANG__", html);
        Assert.DoesNotContain("__PAGE_LANG__", html);
    }
}
