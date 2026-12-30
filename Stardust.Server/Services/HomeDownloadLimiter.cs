using Microsoft.AspNetCore.Http;
using NewLife;
using NewLife.Caching;
using NewLife.Remoting.Extensions;

namespace Stardust.Server.Services;

/// <summary>首页安装包下载限流。按 IP 分钟窗口限制下载签发与实际附件下载次数</summary>
/// <remarks>
/// 计数放在 <see cref="ICacheProvider.Cache"/>，单机为内存缓存，多实例配置 Redis 后共享。
/// 签发入口和实际文件下载分别计数，避免只限制跳转仍可反复下载已签发的附件。
/// </remarks>
public class HomeDownloadLimiter
{
    private readonly StarServerSetting _setting;
    private readonly ICacheProvider _cacheProvider;

    /// <summary>实例化首页下载限流</summary>
    /// <param name="setting">服务端配置</param>
    /// <param name="cacheProvider">缓存提供者</param>
    public HomeDownloadLimiter(StarServerSetting setting, ICacheProvider cacheProvider)
    {
        _setting = setting;
        _cacheProvider = cacheProvider;
    }

    /// <summary>判断当前请求是否超出首页下载限制</summary>
    /// <param name="context">HTTP上下文</param>
    /// <param name="scope">计数范围。issue表示下载签发，file表示实际附件下载</param>
    /// <returns>超出限制返回 true</returns>
    public Boolean IsLimited(HttpContext context, String scope)
    {
        var limit = _setting.HomeDownloadLimit;
        if (limit <= 0) return false;

        var ip = context?.GetUserHost();
        if (ip.IsNullOrEmpty()) ip = "unknown";

        var bucket = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 60;
        var key = $"home:download:{scope}:{bucket}:{ip}";
        var cache = _cacheProvider.Cache;
        var count = cache.Increment(key, 1);
        if (count <= 1) cache.SetExpire(key, TimeSpan.FromSeconds(70));

        return count > limit;
    }
}
