using System.ComponentModel;
using Stardust.Data.Nodes;
using Xunit;

namespace ServerTest.Nodes;

/// <summary>产品发布包目标运行时的界面显示名称测试</summary>
public class ProductPackageRuntimeDisplayTests
{
    [Theory]
    [DisplayName("目标运行时使用发布中心同款小写名称显示，内部匹配码保持不变")]
    [InlineData("4", "staragent45.zip", "net4.5")]
    [InlineData("4", "staragent461.zip", "net4.6.1")]
    [InlineData("4", "staragent462.zip", "net4.6.2")]
    [InlineData("4", "staragent481.zip", "net4.8.1")]
    [InlineData("4", null, "net4.x")]
    [InlineData("3", "staragent31.tar.gz", "netcoreapp3.1")]
    [InlineData("6", "staragent60.zip", "net6.0")]
    [InlineData("10", "staragent100.tar.gz", "net10.0")]
    [InlineData("11", "staragent11.zip", "net11.0")]
    [InlineData("go", "staragent-go-linux-amd64.zip", "Go")]
    [InlineData("rust", "staragent-rust-win-x64.zip", "Rust")]
    [InlineData("cpp", "staragent-cpp-osx-arm64.tar.gz", "C++")]
    [InlineData("*", "staragent10.zip", "Any")]
    [InlineData("", "staragent10.zip", "-")]
    [InlineData("net8.0", "staragent80.zip", "net8.0")]
    [Trait("Category", "Nodes")]
    public void GetRuntimeDisplayName_UsesStandardNames(String runtime, String fileName, String expected)
    {
        Assert.Equal(expected, ProductPackage.GetRuntimeDisplayName(runtime, fileName));
    }
}
