using System.IO;
using System.IO.Compression;
using System.Linq;
using Stardust.Data.Deployment;
using Xunit;

namespace Stardust.Tests.Deployment;

/// <summary>NuGet 包解析测试。覆盖 nuspec 元数据、依赖分组、目标框架与非法包</summary>
public class NuGetPackageHelperTests
{
    private const string Nuspec = """
        <?xml version="1.0" encoding="utf-8"?>
        <package>
          <metadata>
            <id>NewLife.Core</id>
            <version>21.0.2026.1210</version>
            <title>NewLife Core</title>
            <description>Core library</description>
            <authors>NewLife</authors>
            <tags>newlife,core</tags>
            <dependencies>
              <group targetFramework="net8.0">
                <dependency id="Newtonsoft.Json" version="13.0.1" />
              </group>
              <group targetFramework="netstandard2.0" />
            </dependencies>
          </metadata>
        </package>
        """;

    private static MemoryStream CreateNupkg(string? nuspec, string entryName = "NewLife.Core.nuspec", params string[] extraEntries)
    {
        var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, true))
        {
            if (nuspec != null)
            {
                var entry = zip.CreateEntry(entryName);
                using var writer = new StreamWriter(entry.Open());
                writer.Write(nuspec);
            }

            foreach (var name in extraEntries)
            {
                zip.CreateEntry(name);
            }
        }

        stream.Position = 0;
        return stream;
    }

    [Fact(DisplayName = "解析 nuspec 的包名、版本与元数据")]
    public void Parse_Valid_ReturnsMetadata()
    {
        using var stream = CreateNupkg(Nuspec);

        var info = NuGetPackageHelper.Parse(stream);

        Assert.Equal("NewLife.Core", info.Id);
        Assert.Equal("21.0.2026.1210", info.Version);
        Assert.Equal("NewLife Core", info.Title);
        Assert.Equal("Core library", info.Description);
        Assert.Equal("NewLife", info.Authors);
        Assert.Equal("newlife,core", info.Tags);
    }

    [Fact(DisplayName = "解析依赖分组与目标框架")]
    public void Parse_Dependencies_AndFrameworks()
    {
        using var stream = CreateNupkg(Nuspec, "NewLife.Core.nuspec", "lib/net8.0/NewLife.Core.dll", "lib/netstandard2.0/NewLife.Core.dll");

        var info = NuGetPackageHelper.Parse(stream);

        var dep = Assert.Single(info.Dependencies);
        Assert.Equal("NewLife.Core", info.Id);
        Assert.Equal("Newtonsoft.Json", dep.Id);
        Assert.Equal("13.0.1", dep.VersionRange);
        Assert.Equal("net8.0", dep.TargetFramework);

        Assert.NotNull(info.TargetFrameworks);
        var frameworks = info.TargetFrameworks!.Split(',');
        Assert.Contains("net8.0", frameworks);
        Assert.Contains("netstandard2.0", frameworks);
    }

    [Fact(DisplayName = "缺少 nuspec 时抛出异常")]
    public void Parse_WithoutNuspec_Throws()
    {
        using var stream = CreateNupkg(null, "NewLife.Core.nuspec", "lib/net8.0/x.dll");

        Assert.Throws<System.InvalidOperationException>(() => NuGetPackageHelper.Parse(stream));
    }

    [Fact(DisplayName = "缺少包名或版本时抛出异常")]
    public void Parse_WithoutId_Throws()
    {
        var nuspec = Nuspec.Replace("<id>NewLife.Core</id>", "");
        using var stream = CreateNupkg(nuspec);

        Assert.Throws<System.InvalidOperationException>(() => NuGetPackageHelper.Parse(stream));
    }

    [Fact(DisplayName = "依赖序列化与反序列化可往返")]
    public void Dependencies_RoundTrip()
    {
        using var stream = CreateNupkg(Nuspec);
        var info = NuGetPackageHelper.Parse(stream);

        var json = NuGetPackageHelper.SerializeDependencies(info.Dependencies);
        Assert.NotNull(json);

        var list = NuGetPackageHelper.DeserializeDependencies(json);
        var dep = Assert.Single(list);
        Assert.Equal("Newtonsoft.Json", dep.Id);
        Assert.Equal("net8.0", dep.TargetFramework);
    }

    [Fact(DisplayName = "文件名带版本号的顶格 nuspec 也能解析")]
    public void Parse_FlatNuspecName_Succeeds()
    {
        using var stream = CreateNupkg(Nuspec, "newlife.core.21.0.2026.1210.nuspec");

        var info = NuGetPackageHelper.Parse(stream);

        Assert.Equal("NewLife.Core", info.Id);
        Assert.Equal("21.0.2026.1210", info.Version);
    }
}
