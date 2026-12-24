using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Xunit;

namespace ServerTest.Controllers;

/// <summary>浏览器 SDK 静态资源端点测试。覆盖内嵌内容、匿名 GET/HEAD、缓存头与路径白名单</summary>
[Collection(StarTestServerCollection.Name)]
public class BrowserSdkEndpointsTests : StarTestBase
{
    private const String ExpectedCacheControl = "public, max-age=14400";

    public BrowserSdkEndpointsTests(StarTestServer fixture) : base(fixture) { }

    [Fact(DisplayName = "loader.js 匿名 GET 返回内嵌源文件且可缓存")]
    public async Task Loader_Get_ReturnsEmbeddedSource()
    {
        var expected = ReadSource("loader.js");

        var client = _server.CreateClient();
        var resp = await client.GetAsync("/loader.js");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        AssertAssetHeaders(resp, expected);

        var body = await resp.Content.ReadAsByteArrayAsync();
        Assert.Contains("Stardust Browser Loader", System.Text.Encoding.UTF8.GetString(body));
        Assert.True(expected.AsSpan().SequenceEqual(body), "loader.js 的响应内容应与 SDK 源文件一致");
    }

    [Fact(DisplayName = "browser.js 匿名 GET 返回内嵌源文件且可缓存")]
    public async Task Browser_Get_ReturnsEmbeddedSource()
    {
        var expected = ReadSource("browser.js");

        var client = _server.CreateClient();
        var resp = await client.GetAsync("/browser.js");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        AssertAssetHeaders(resp, expected);

        var body = await resp.Content.ReadAsByteArrayAsync();
        Assert.Contains("Stardust Browser SDK", System.Text.Encoding.UTF8.GetString(body));
        Assert.True(expected.AsSpan().SequenceEqual(body), "browser.js 的响应内容应与 SDK 源文件一致");
    }

    [Fact(DisplayName = "loader.js HEAD 返回同样的响应头且无响应体")]
    public async Task Loader_Head_ReturnsHeadersWithoutBody()
    {
        var expected = ReadSource("loader.js");

        var client = _server.CreateClient();
        var resp = await client.SendAsync(new HttpRequestMessage(HttpMethod.Head, "/loader.js"));

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        AssertAssetHeaders(resp, expected);
        Assert.Empty(await resp.Content.ReadAsByteArrayAsync());
    }

    [Fact(DisplayName = "browser.js HEAD 返回同样的响应头且无响应体")]
    public async Task Browser_Head_ReturnsHeadersWithoutBody()
    {
        var expected = ReadSource("browser.js");

        var client = _server.CreateClient();
        var resp = await client.SendAsync(new HttpRequestMessage(HttpMethod.Head, "/browser.js"));

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        AssertAssetHeaders(resp, expected);
        Assert.Empty(await resp.Content.ReadAsByteArrayAsync());
    }

    [Theory(DisplayName = "SDK 路径白名单之外的文件一律 404")]
    [InlineData("/stardust/sdk/loader.js")]
    [InlineData("/stardust/sdk/browser.js")]
    [InlineData("/stardust/sdk/")]
    [InlineData("/stardust/sdk/other.js")]
    [InlineData("/stardust/sdk/browser.js.map")]
    [InlineData("/stardust/sdk/loader.js/extra")]
    [InlineData("/stardust/sdk/npm/package.json")]
    [InlineData("/loader.js/extra")]
    [InlineData("/npm/loader.js")]
    public async Task UnknownPath_ReturnsNotFound(String path)
    {
        var client = _server.CreateClient();
        var resp = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
    }

    [Fact(DisplayName = "SDK 资源允许带查询串访问")]
    public async Task Loader_WithQueryString_ReturnsSameSource()
    {
        var expected = ReadSource("loader.js");

        var client = _server.CreateClient();
        var resp = await client.GetAsync("/loader.js?v=20261223");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        AssertAssetHeaders(resp, expected);
        var body = await resp.Content.ReadAsByteArrayAsync();
        Assert.True(expected.AsSpan().SequenceEqual(body));
    }

    [Fact(DisplayName = "SDK 资源不接受 POST 写请求")]
    public async Task Post_NotAllowed()
    {
        var client = _server.CreateClient();
        var resp = await client.PostAsync("/loader.js", new StringContent(""));

        Assert.Equal(HttpStatusCode.MethodNotAllowed, resp.StatusCode);
    }

    private static Byte[] ReadSource(String name) => File.ReadAllBytes(SourceRoot.FindPath("SDK/JavaScript/src/" + name));

    private static void AssertAssetHeaders(HttpResponseMessage resp, Byte[] expected)
    {
        Assert.Equal(expected.Length, resp.Content.Headers.ContentLength);
        Assert.Equal("application/javascript; charset=utf-8", resp.Content.Headers.ContentType + "");

        var cache = resp.Headers.CacheControl;
        Assert.NotNull(cache);
        Assert.True(cache.Public);
        Assert.Equal(TimeSpan.FromSeconds(14400), cache.MaxAge);
        Assert.Equal(ExpectedCacheControl, String.Join(",", resp.Headers.GetValues("Cache-Control")));
    }
}
