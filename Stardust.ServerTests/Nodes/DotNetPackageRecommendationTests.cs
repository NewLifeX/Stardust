using System;
using System.Collections.Generic;
using System.ComponentModel;
using Stardust.Data.Nodes;
using Stardust.Models;
using Xunit;

namespace ServerTest.Nodes;

/// <summary>节点框架推荐测试。每个类别只应返回最新且可安装的运行时或 SDK。</summary>
public class DotNetPackageRecommendationTests
{
    private static DotNetPackage AddPackage(List<DotNetPackage> created, String version, String kind, OSKind os,
        CpuArch arch, String fileName, Boolean enable = true)
    {
        var pkg = new DotNetPackage
        {
            Version = version,
            Kind = kind,
            OSKind = os,
            Architecture = arch,
            FileName = fileName,
            Source = "https://example.com/" + fileName,
            Enable = enable,
            Channel = NodeChannels.Release,
        };
        pkg.Insert();
        created.Add(pkg);

        return pkg;
    }

    private static void DeletePackages(List<DotNetPackage> created)
    {
        foreach (var pkg in created)
        {
            try { pkg.Delete(); } catch { }
        }
    }

    private static Node NewUbuntuNode(String framework = "10.0.99", String os = "Ubuntu 22.04.3 LTS", String glibc = "glibc 2.35") => new()
    {
        Code = "test-rec-" + Guid.NewGuid().ToString("n")[..8],
        Name = "test-rec",
        OS = os,
        OSKind = OSKinds.Ubuntu,
        Architecture = "X64",
        CLibVersion = glibc,
        Framework = framework,
        Frameworks = framework,
        Enable = true,
    };

    [Fact]
    [DisplayName("只推荐最新兼容的运行时和 SDK，并忽略禁用包与错误架构")]
    public void GetRecommendation_ReturnsOnlyLatestCompatible()
    {
        var created = new List<DotNetPackage>();
        try
        {
            AddPackage(created, "733.0.1", "aspnet", OSKind.Linux, CpuArch.X64, "aspnetcore-runtime-733.0.1-linux-x64.tar.gz");
            AddPackage(created, "733.0.2", "aspnet", OSKind.Linux, CpuArch.X64, "aspnetcore-runtime-733.0.2-linux-x64.tar.gz");
            AddPackage(created, "733.0.9", "aspnet", OSKind.Linux, CpuArch.Arm64, "aspnetcore-runtime-733.0.9-linux-arm64.tar.gz");
            AddPackage(created, "799.0.1", "aspnet", OSKind.Linux, CpuArch.X64, "aspnetcore-runtime-799.0.1-linux-x64.tar.gz", false);
            AddPackage(created, "733.0.401", "sdk", OSKind.Linux, CpuArch.X64, "dotnet-sdk-733.0.401-linux-x64.tar.gz");
            AddPackage(created, "733.0.402", "sdk", OSKind.Linux, CpuArch.X64, "dotnet-sdk-733.0.402-linux-x64.tar.gz");

            var node = NewUbuntuNode();
            var rec = DotNetPackage.GetRecommendation(node);

            Assert.NotNull(rec.Runtime);
            Assert.Equal("733.0.2", rec.Runtime.Version);
            Assert.Equal("aspnet", rec.Runtime.Kind);
            Assert.Equal("733.0.2", rec.RuntimeVersion.ToString());
            Assert.True(rec.RuntimeUpdateAvailable);

            Assert.NotNull(rec.Sdk);
            Assert.Equal("733.0.402", rec.Sdk.Version);
            Assert.Equal("733.0.402", rec.SdkVersion.ToString());

            var upgrades = DotNetPackage.GetRecommendations(node);
            Assert.Equal(2, upgrades.Count);
            Assert.Contains(upgrades, e => e.Package.Kind == "aspnet" && e.Package.Version == "733.0.2");
            Assert.Contains(upgrades, e => e.Package.Kind == "sdk" && e.Package.Version == "733.0.402");
        }
        finally
        {
            DeletePackages(created);
        }
    }

    [Fact]
    [DisplayName("运行时已是最新时不推荐升级，但 SDK 仍单独推荐")]
    public void GetRecommendation_RuntimeUpToDate_OnlySdkListed()
    {
        var created = new List<DotNetPackage>();
        try
        {
            AddPackage(created, "734.0.2", "aspnet", OSKind.Linux, CpuArch.X64, "aspnetcore-runtime-734.0.2-linux-x64.tar.gz");
            AddPackage(created, "734.0.401", "sdk", OSKind.Linux, CpuArch.X64, "dotnet-sdk-734.0.401-linux-x64.tar.gz");

            var node = NewUbuntuNode("734.0.2");
            var rec = DotNetPackage.GetRecommendation(node);

            Assert.NotNull(rec.Runtime);
            Assert.False(rec.RuntimeUpdateAvailable);
            Assert.Equal("734.0.2", rec.CurrentRuntimeVersion.ToString());
            Assert.NotNull(rec.Sdk);

            var upgrades = DotNetPackage.GetRecommendations(node);
            var only = Assert.Single(upgrades);
            Assert.Equal("sdk", only.Package.Kind);
            Assert.Equal("734.0.401", only.Package.Version);
        }
        finally
        {
            DeletePackages(created);
        }
    }

    [Fact]
    [DisplayName("节点未上报框架集合时，当前版本回退读取 Runtime 字段")]
    public void GetRecommendation_CurrentVersion_FallsBackToRuntime()
    {
        var node = NewUbuntuNode();
        node.Framework = null;
        node.Frameworks = null;
        node.Runtime = "10.0.99";

        var rec = DotNetPackage.GetRecommendation(node);

        Assert.Equal("10.0.99", rec.CurrentRuntimeVersion.ToString());
    }

    [Fact]
    [DisplayName("系统版本不支持最新 .NET 时回退到最近兼容版本")]
    public void GetRecommendation_OSIncompatible_FallsBackToCompatibleVersion()
    {
        var created = new List<DotNetPackage>();
        try
        {
            AddPackage(created, "735.0.1", "aspnet", OSKind.Linux, CpuArch.X64, "aspnetcore-runtime-735.0.1-linux-x64.tar.gz");
            AddPackage(created, "8.735.1", "aspnet", OSKind.Linux, CpuArch.X64, "aspnetcore-runtime-8.735.1-linux-x64.tar.gz");
            AddPackage(created, "6.735.1", "aspnet", OSKind.Linux, CpuArch.X64, "aspnetcore-runtime-6.735.1-linux-x64.tar.gz");
            AddPackage(created, "735.0.401", "sdk", OSKind.Linux, CpuArch.X64, "dotnet-sdk-735.0.401-linux-x64.tar.gz");
            AddPackage(created, "8.735.401", "sdk", OSKind.Linux, CpuArch.X64, "dotnet-sdk-8.735.401-linux-x64.tar.gz");
            AddPackage(created, "6.735.401", "sdk", OSKind.Linux, CpuArch.X64, "dotnet-sdk-6.735.401-linux-x64.tar.gz");

            var node = NewUbuntuNode("6.0.1", "Ubuntu 18.04.5 LTS", "glibc 2.27");
            var rec = DotNetPackage.GetRecommendation(node);

            Assert.NotNull(rec.Runtime);
            Assert.Equal("6.735.1", rec.Runtime.Version);
            Assert.NotNull(rec.Sdk);
            Assert.Equal("6.735.401", rec.Sdk.Version);
        }
        finally
        {
            DeletePackages(created);
        }
    }

    [Fact]
    [DisplayName("Windows 7 只推荐最后支持的 .NET 6 运行时与 SDK")]
    public void GetRecommendation_Windows7_FallsBackToNet6()
    {
        var created = new List<DotNetPackage>();
        try
        {
            AddPackage(created, "10.736.1", "desktop", OSKind.Windows, CpuArch.X64, "windowsdesktop-runtime-10.736.1-win-x64.exe");
            AddPackage(created, "6.736.1", "desktop", OSKind.Windows, CpuArch.X64, "windowsdesktop-runtime-6.736.1-win-x64.exe");
            AddPackage(created, "10.736.1", "sdk", OSKind.Windows, CpuArch.X64, "dotnet-sdk-10.736.1-win-x64.exe");
            AddPackage(created, "6.736.1", "sdk", OSKind.Windows, CpuArch.X64, "dotnet-sdk-6.736.1-win-x64.exe");

            var node = new Node
            {
                Code = "test-rec-win7",
                Name = "test-rec-win7",
                OS = "Windows 7",
                OSKind = OSKinds.Win7,
                Architecture = "X64",
                Framework = "4.8",
                Enable = true,
            };
            var rec = DotNetPackage.GetRecommendation(node);

            Assert.NotNull(rec.Runtime);
            Assert.Equal("6.736.1", rec.Runtime.Version);
            Assert.Equal("desktop", rec.Runtime.Kind);
            Assert.NotNull(rec.Sdk);
            Assert.Equal("6.736.1", rec.Sdk.Version);
            Assert.False(DotNetPackage.IsOSCompatible(new Node { OSKind = OSKinds.Win7, OS = "" }, "10.0.1"));
        }
        finally
        {
            DeletePackages(created);
        }
    }

    [Fact]
    [DisplayName("Windows 服务器优先推荐托管捆绑包，而不是 ASP.NET 运行时")]
    public void GetRecommendation_WindowsServer_PrefersHostingBundle()
    {
        var created = new List<DotNetPackage>();
        try
        {
            AddPackage(created, "737.0.1", "host", OSKind.Windows, CpuArch.Any, "dotnet-hosting-737.0.1-win.exe");
            AddPackage(created, "737.0.3", "aspnet", OSKind.Windows, CpuArch.X64, "aspnetcore-runtime-737.0.3-win-x64.exe");

            var node = new Node
            {
                Code = "test-rec-winserver",
                Name = "test-rec-winserver",
                OS = "Windows Server 2022",
                OSKind = OSKinds.Win2022,
                Architecture = "X64",
                Framework = "10.0.10",
                Enable = true,
            };
            var rec = DotNetPackage.GetRecommendation(node);

            Assert.NotNull(rec.Runtime);
            Assert.Equal("host", rec.Runtime.Kind);
            Assert.Equal("737.0.1", rec.Runtime.Version);
        }
        finally
        {
            DeletePackages(created);
        }
    }

    [Fact]
    [DisplayName("Alpine 节点匹配 musl 安装包，不匹配 Windows 安装包")]
    public void GetRecommendation_Alpine_MatchesMuslPackage()
    {
        var created = new List<DotNetPackage>();
        try
        {
            AddPackage(created, "739.0.1", "aspnet", OSKind.Windows, CpuArch.X64, "aspnetcore-runtime-739.0.1-win-x64.exe");
            AddPackage(created, "739.0.1", "aspnet", OSKind.LinuxMusl, CpuArch.X64, "aspnetcore-runtime-739.0.1-linux-musl-x64.tar.gz");

            var node = new Node
            {
                Code = "test-rec-alpine",
                Name = "test-rec-alpine",
                OS = "Alpine Linux 3.20",
                OSKind = OSKinds.Alpine,
                Architecture = "X64",
                Framework = "8.0.31",
                Enable = true,
            };
            var rec = DotNetPackage.GetRecommendation(node);

            Assert.NotNull(rec.Runtime);
            Assert.Equal(OSKind.LinuxMusl, rec.Runtime.OSKind);
            Assert.Equal("aspnet", rec.Runtime.Kind);
            Assert.True(rec.RuntimeUpdateAvailable);
        }
        finally
        {
            DeletePackages(created);
        }
    }

    [Fact]
    [DisplayName("SDK 版本以安装包文件名为准，兼容同步历史数据")]
    public void GetRecommendation_SdkVersion_PrefersFileName()
    {
        var created = new List<DotNetPackage>();
        try
        {
            AddPackage(created, "738.0.0", "sdk", OSKind.Linux, CpuArch.X64, "dotnet-sdk-738.0.405-linux-x64.tar.gz");

            var rec = DotNetPackage.GetRecommendation(NewUbuntuNode());

            Assert.NotNull(rec.Sdk);
            Assert.Equal("738.0.0", rec.Sdk.Version);
            Assert.Equal("738.0.405", rec.SdkVersion.ToString());
        }
        finally
        {
            DeletePackages(created);
        }
    }
}
