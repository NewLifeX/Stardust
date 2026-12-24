using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Stardust.Server.Controllers;

/// <summary>浏览器 SDK 静态资源。由服务端直接托管 loader.js 与 browser.js，不依赖外部 CDN</summary>
/// <remarks>
/// 仅开放两个固定文件，内容来自程序集内嵌资源，不读取磁盘，也不接受文件名参数。
/// 匿名访问，脚本位于根路径 /loader.js 与 /browser.js；两者统一缓存 4 小时，SDK 升级时随服务端程序集发布。
/// </remarks>
[AllowAnonymous]
[ApiController]
public class BrowserSdkController : ControllerBase
{
    private const String ContentType = "application/javascript; charset=utf-8";
    private const String CacheControl = "public, max-age=14400";

    private static readonly Lazy<Byte[]> _loader = new(() => ReadResource("sdk.loader.js"));
    private static readonly Lazy<Byte[]> _browser = new(() => ReadResource("sdk.browser.js"));

    /// <summary>获取浏览器 SDK 引导脚本 loader.js</summary>
    /// <returns>JavaScript 文件；HEAD 请求返回同样的响应头，无响应体</returns>
    [HttpGet("/loader.js")]
    [HttpHead("/loader.js")]
    public IActionResult GetLoader() => GetScript(_loader);

    /// <summary>获取浏览器 SDK 主脚本 browser.js</summary>
    /// <returns>JavaScript 文件；HEAD 请求返回同样的响应头，无响应体</returns>
    [HttpGet("/browser.js")]
    [HttpHead("/browser.js")]
    public IActionResult GetBrowser() => GetScript(_browser);

    /// <summary>返回脚本内容与缓存头。HEAD 只写响应头，避免输出响应体</summary>
    /// <param name="asset">脚本内容</param>
    /// <returns>文件结果</returns>
    private IActionResult GetScript(Lazy<Byte[]> asset)
    {
        var data = asset.Value;
        if (data == null) return NotFound();

        Response.Headers.CacheControl = CacheControl;

        if (HttpMethods.IsHead(Request.Method))
        {
            Response.ContentType = ContentType;
            Response.ContentLength = data.Length;
            return new EmptyResult();
        }

        return File(data, ContentType);
    }

    /// <summary>读取程序集内嵌的 SDK 静态资源</summary>
    /// <param name="name">资源逻辑名称</param>
    /// <returns>文件字节；资源缺失时返回 null</returns>
    private static Byte[] ReadResource(String name)
    {
        using var stream = typeof(BrowserSdkController).Assembly.GetManifestResourceStream(name);
        if (stream == null) return null;

        using var ms = new MemoryStream();
        stream.CopyTo(ms);
        return ms.ToArray();
    }
}
