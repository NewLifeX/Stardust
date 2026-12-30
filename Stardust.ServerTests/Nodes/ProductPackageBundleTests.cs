using System;
using System.Collections.Generic;
using System.Linq;
using Stardust.Data.Nodes;
using Stardust.Models;
using Xunit;

namespace ServerTest.Nodes;

/// <summary>StarAgent 发布总包文件名解析测试。
/// 语义：支持框架依赖包、按 RID 命名的 AOT 包与原生 Agent 包，并忽略总包内的说明文件与 macOS 元数据。</summary>
public class ProductPackageBundleTests
{
    [Theory]
    [InlineData("staragent10.zip", "10", OSKind.Any, CpuArch.Any)]
    [InlineData("staragent11.zip", "11", OSKind.Any, CpuArch.Any)]
    [InlineData("staragent11.tar.gz", "11", OSKind.Linux, CpuArch.Any)]
    [InlineData("staragent90.zip", "9", OSKind.Any, CpuArch.Any)]
    [InlineData("staragent80.tar.gz", "8", OSKind.Linux, CpuArch.Any)]
    [InlineData("staragent70.zip", "7", OSKind.Any, CpuArch.Any)]
    [InlineData("staragent60.tar.gz", "6", OSKind.Linux, CpuArch.Any)]
    [InlineData("staragent45.zip", "4", OSKind.Windows, CpuArch.Any)]
    [InlineData("staragent461.zip", "4", OSKind.Windows, CpuArch.Any)]
    [InlineData("staragent31.tar.gz", "3", OSKind.Linux, CpuArch.Any)]
    [InlineData("staragent10-win-x64-aot.zip", "10", OSKind.Windows, CpuArch.X64)]
    [InlineData("staragent10-linux-x64-aot.tar.gz", "10", OSKind.Linux, CpuArch.X64)]
    [InlineData("staragent10-linux-arm64-aot.zip", "10", OSKind.Linux, CpuArch.Arm64)]
    [InlineData("staragent10-osx-arm64.zip", "10", OSKind.OSX, CpuArch.Arm64)]
    [InlineData("staragent10-darwin-x64.tar.gz", "10", OSKind.OSX, CpuArch.X64)]
    [InlineData("staragent10-linux-musl-x64.tar.gz", "10", OSKind.LinuxMusl, CpuArch.X64)]
    [InlineData("staragent10-win-x64.zip", "10", OSKind.Windows, CpuArch.X64)]
    [InlineData("staragent-go-linux-amd64.zip", "go", OSKind.Linux, CpuArch.X64)]
    [InlineData("staragent-rust-win-x64.zip", "rust", OSKind.Windows, CpuArch.X64)]
    [InlineData("staragent-cpp-osx-arm64.tar.gz", "cpp", OSKind.OSX, CpuArch.Arm64)]
    [InlineData("StarAgent10-Win-X64-AOT.ZIP", "10", OSKind.Windows, CpuArch.X64)]
    [Trait("Category", "Nodes")]
    public void ParseFileName_RecognizesReleasePackages(String fileName, String runtime, OSKind os, CpuArch arch)
    {
        var item = ProductPackageBundle.ParseFileName(fileName);

        Assert.NotNull(item);
        Assert.Equal(fileName, item!.FileName);
        Assert.Equal(runtime, item.TargetRuntime);
        Assert.Equal(os, item.OSKind);
        Assert.Equal(arch, item.Architecture);
    }

    [Fact]
    [Trait("Category", "Nodes")]
    public void Parse_CollectsNestedPackagesAndIgnoresOtherFiles()
    {
        var result = ProductPackageBundle.Parse(new[]
        {
            "release/",
            "release/BUILD-INFO.json",
            "release/README.txt",
            "release/staragent10.zip",
            "release/staragent10-linux-arm64-aot.tar.gz",
            "release/staragent80.tar.gz",
            "__MACOSX/release/._staragent10.zip",
            "notes/nested/staragent10-win-x64-aot.zip",
        });

        Assert.Null(result.Error);
        Assert.Equal(4, result.Packages.Count);

        var first = result.Packages.Single(e => e.FileName == "staragent10.zip");
        Assert.Equal("release/staragent10.zip", first.EntryName);
        Assert.Equal("10", first.TargetRuntime);
        Assert.Equal(OSKind.Any, first.OSKind);
        Assert.Equal(CpuArch.Any, first.Architecture);

        var arm = result.Packages.Single(e => e.FileName == "staragent10-linux-arm64-aot.tar.gz");
        Assert.Equal(OSKind.Linux, arm.OSKind);
        Assert.Equal(CpuArch.Arm64, arm.Architecture);

        var net8 = result.Packages.Single(e => e.FileName == "staragent80.tar.gz");
        Assert.Equal(OSKind.Linux, net8.OSKind);
        Assert.Equal(CpuArch.Any, net8.Architecture);

        var win = result.Packages.Single(e => e.FileName == "staragent10-win-x64-aot.zip");
        Assert.Equal("notes/nested/staragent10-win-x64-aot.zip", win.EntryName);
    }

    [Fact]
    [Trait("Category", "Nodes")]
    public void Parse_EmptyBundle_ReturnsEmptyError()
    {
        var result = ProductPackageBundle.Parse(new[] { "BUILD-INFO.json", "README.md", "__MACOSX/._staragent10.zip" });

        Assert.Equal(ProductPackageBundle.ErrorEmpty, result.Error);
        Assert.Empty(result.Packages);
    }

    [Theory]
    [InlineData("staragent10-aot.zip")]
    [InlineData("staragent-random.zip")]
    [InlineData("staragent10-win.zip")]
    [Trait("Category", "Nodes")]
    public void Parse_UnsupportedName_ReturnsUnsupportedError(String fileName)
    {
        var result = ProductPackageBundle.Parse(new[] { fileName });

        Assert.Equal(ProductPackageBundle.ErrorUnsupported, result.Error);
        Assert.Equal(fileName, result.Detail);
        Assert.Empty(result.Packages);
    }

    [Fact]
    [Trait("Category", "Nodes")]
    public void Parse_DuplicateNamesInDifferentFolders_ReturnsDuplicateError()
    {
        var result = ProductPackageBundle.Parse(new[] { "a/staragent10.zip", "b/staragent10.zip" });

        Assert.Equal(ProductPackageBundle.ErrorDuplicate, result.Error);
        Assert.Equal("staragent10.zip", result.Detail);
        Assert.Empty(result.Packages);
    }

    [Theory]
    [InlineData("staragent10.zip")]
    [InlineData("staragent10-linux-arm64-aot.tar.gz")]
    [InlineData("staragent-go-linux-amd64.zip")]
    [Trait("Category", "Nodes")]
    public void IsCandidate_AcceptsStarAgentArchives(String fileName)
    {
        Assert.True(ProductPackageBundle.IsCandidate(fileName));
        Assert.False(ProductPackageBundle.IsCandidate("BUILD-INFO.json"));
        Assert.False(ProductPackageBundle.IsCandidate("staragent10.txt"));
    }

    [Theory]
    [InlineData("v2.0.2026.1230.zip", "v2.0.2026.1230")]
    [InlineData("StarAgent_v2.0.2026.1230B.zip", "v2.0.2026.1230B")]
    [InlineData("staragent-3.7.2026.1230.zip", "3.7.2026.1230")]
    [InlineData("StarAgent2.0.2026.1230C.zip", "2.0.2026.1230C")]
    [Trait("Category", "Nodes")]
    public void ParseReleaseVersion_UsesOuterFileName(String fileName, String expected)
    {
        Assert.Equal(expected, ProductPackageBundle.ParseReleaseVersion(fileName));
    }

    [Theory]
    [InlineData("StarAgent.zip")]
    [InlineData("StarAgent_latest.zip")]
    [InlineData("v2.0 package.zip")]
    [InlineData("staragent10.tar.gz")]
    [Trait("Category", "Nodes")]
    public void ParseReleaseVersion_InvalidName_ReturnsNull(String fileName)
    {
        Assert.Null(ProductPackageBundle.ParseReleaseVersion(fileName));
    }

    [Theory]
    [InlineData("StarAgent.dll")]
    [InlineData("release/StarAgent.exe")]
    [InlineData("StarServer.dll")]
    [InlineData("StarWeb.dll")]
    [Trait("Category", "Nodes")]
    public void Parse_SingleProductPackage_ReturnsSingleError(String entry)
    {
        var result = ProductPackageBundle.Parse(new[] { entry, "StarAgent.deps.json" });

        Assert.Equal(ProductPackageBundle.ErrorSinglePackage, result.Error);
        Assert.Empty(result.Packages);
    }

    [Fact]
    [Trait("Category", "Nodes")]
    public void NextVersion_AppendsLettersAndRollsOver()
    {
        Assert.Equal("v2.0.2026.1230", ProductPackageBundle.NextVersion("v2.0.2026.1230", []));
        Assert.Equal("v2.0.2026.1230B", ProductPackageBundle.NextVersion("v2.0.2026.1230", ["v2.0.2026.1230"]));
        Assert.Equal("v2.0.2026.1230D", ProductPackageBundle.NextVersion("v2.0.2026.1230", ["v2.0.2026.1230", "v2.0.2026.1230B", "v2.0.2026.1230C"]));

        var occupied = new List<String> { "v2.0.2026.1230" };
        for (var c = 'B'; c <= 'Z'; c++) occupied.Add("v2.0.2026.1230" + c);
        Assert.Equal("v2.0.2026.1230AA", ProductPackageBundle.NextVersion("v2.0.2026.1230", occupied));
    }

    [Fact]
    [Trait("Category", "Nodes")]
    public void GetProductCode_DetectsFamilyAndRejectsMixedBundle()
    {
        var net = ProductPackageBundle.Parse(new[] { "staragent10.zip", "staragent80.tar.gz" });
        Assert.Equal("StarAgent", ProductPackageBundle.GetProductCode(net.Packages));

        var go = ProductPackageBundle.Parse(new[] { "staragent-go-linux-amd64.zip", "staragent-go-windows-amd64.zip" });
        Assert.Equal("StarAgent-Go", ProductPackageBundle.GetProductCode(go.Packages));

        var rust = ProductPackageBundle.Parse(new[] { "staragent-rust-linux-arm64.zip" });
        Assert.Equal("StarAgent-Rust", ProductPackageBundle.GetProductCode(rust.Packages));

        var cpp = ProductPackageBundle.Parse(new[] { "staragent-cpp-osx-arm64.zip" });
        Assert.Equal("StarAgent-Cpp", ProductPackageBundle.GetProductCode(cpp.Packages));

        var mixed = ProductPackageBundle.Parse(new[] { "staragent10.zip", "staragent-go-linux-amd64.zip" });
        Assert.Null(ProductPackageBundle.GetProductCode(mixed.Packages));
        Assert.Null(ProductPackageBundle.GetProductCode(null));
    }
}
