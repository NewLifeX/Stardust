#nullable enable
using System;
using System.Net;
using System.Threading.Tasks;
using NewLife.Security;
using Stardust.Data.Deployment;
using Xunit;

namespace ServerTest.Controllers;

/// <summary>NuGet 源接口测试。覆盖服务索引、版本列表、注册索引、搜索与下载重定向（匿名只读）</summary>
[Collection(StarTestServerCollection.Name)]
public class NuGetControllerTests : StarTestBase
{
    public NuGetControllerTests(StarTestServer fixture) : base(fixture) { }

    private static NuGetPackage CreatePackage(String? packageId = null, String version = "1.0.0", Boolean enable = true)
    {
        var entity = new NuGetPackage
        {
            PackageId = packageId ?? "nugettest" + Rand.NextString(8).ToLowerInvariant(),
            Version = version,
            Title = "Test Package",
            Description = "NuGet controller test",
            Tags = "test,nuget",
            Source = "/cube/file?id=1.nupkg",
            Enable = enable,
        };
        entity.Insert();

        return entity;
    }

    private static void Cleanup(params NuGetPackage[] items)
    {
        foreach (var item in items) NuGetPackage.DeleteWithAttachment(item);
    }

    [Fact(DisplayName = "服务索引返回 V3 资源地址")]
    public async Task Index_ReturnsResources()
    {
        var client = _server.CreateClient();

        var response = await client.GetAsync("/nuget/v3/index.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("3.0.0", body);
        Assert.Contains("PackageBaseAddress/3.0.0", body);
        Assert.Contains("/nuget/v3/package/", body);
    }

    [Fact(DisplayName = "版本列表只返回启用版本")]
    public async Task Versions_ReturnsEnabled()
    {
        var id = "nugettest" + Rand.NextString(8).ToLowerInvariant();
        var v1 = CreatePackage(id, "1.0.0");
        var v2 = CreatePackage(id, "2.0.0");
        var v3 = CreatePackage(id, "3.0.0", enable: false);

        try
        {
            var client = _server.CreateClient();
            var response = await client.GetAsync($"/nuget/v3/package/{id}/index.json");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var body = await response.Content.ReadAsStringAsync();
            Assert.Contains("1.0.0", body);
            Assert.Contains("2.0.0", body);
            Assert.DoesNotContain("3.0.0", body);
        }
        finally
        {
            Cleanup(v1, v2, v3);
        }
    }

    [Fact(DisplayName = "不存在的包返回 404")]
    public async Task Versions_Unknown_Returns404()
    {
        var client = _server.CreateClient();

        var response = await client.GetAsync("/nuget/v3/package/nonexistent" + Rand.NextString(8).ToLowerInvariant() + "/index.json");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact(DisplayName = "注册索引包含全部版本")]
    public async Task Registration_ReturnsAllVersions()
    {
        var id = "nugettest" + Rand.NextString(8).ToLowerInvariant();
        var v1 = CreatePackage(id, "1.0.0");
        var v2 = CreatePackage(id, "2.0.0");

        try
        {
            var client = _server.CreateClient();
            var response = await client.GetAsync($"/nuget/v3/registration/{id}/index.json");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var body = await response.Content.ReadAsStringAsync();
            Assert.Contains("\"count\":2", body.Replace(" ", ""));
            Assert.Contains("1.0.0", body);
            Assert.Contains("2.0.0", body);
        }
        finally
        {
            Cleanup(v1, v2);
        }
    }

    [Fact(DisplayName = "搜索按关键字返回包，每个包只取最新版本")]
    public async Task Search_ReturnsLatest()
    {
        var id = "nugettest" + Rand.NextString(8).ToLowerInvariant();
        var v1 = CreatePackage(id, "1.0.0");
        var v2 = CreatePackage(id, "2.0.0");

        try
        {
            var client = _server.CreateClient();
            var response = await client.GetAsync($"/nuget/v3/search?q={id}");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var body = await response.Content.ReadAsStringAsync();
            Assert.Contains(id, body);
            Assert.Contains("2.0.0", body);
            Assert.Contains("\"totalHits\":1", body.Replace(" ", ""));
        }
        finally
        {
            Cleanup(v1, v2);
        }
    }

    [Fact(DisplayName = "下载 nupkg 重定向到附件地址并累加计数")]
    public async Task Download_RedirectsAndCounts()
    {
        var id = "nugettest" + Rand.NextString(8).ToLowerInvariant();
        var entity = CreatePackage(id, "1.0.0");

        try
        {
            var client = _server.CreateClient();
            var response = await client.GetAsync($"/nuget/v3/package/{id}/1.0.0/{id}.1.0.0.nupkg");

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Equal("/cube/file?id=1.nupkg", response.Headers.Location?.OriginalString);

            // 计数由后台异步保存，稍作等待后校验
            await Task.Delay(200);
            var latest = NuGetPackage.FindById(entity.Id);
            Assert.True(latest!.Downloads >= 1);
            Assert.True(latest.LastDownload.Year >= 2000);
        }
        finally
        {
            Cleanup(entity);
        }
    }
}
