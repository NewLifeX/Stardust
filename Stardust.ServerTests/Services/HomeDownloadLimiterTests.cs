using System;
using System.Net;
using Microsoft.AspNetCore.Http;
using NewLife.Caching;
using Stardust.Server;
using Stardust.Server.Services;
using Xunit;

namespace ServerTest.Services;

/// <summary>首页下载限流测试。按 IP 与计数范围独立统计，达到每分钟阈值后拒绝。</summary>
public class HomeDownloadLimiterTests
{
    private static (HomeDownloadLimiter Limiter, StarServerSetting Setting) Create(Int32 limit)
    {
        var provider = new CacheProvider { Cache = new MemoryCache(), InnerCache = new MemoryCache() };
        var setting = new StarServerSetting { HomeDownloadLimit = limit };
        return (new HomeDownloadLimiter(setting, provider), setting);
    }

    private static DefaultHttpContext CreateContext(String ip)
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse(ip);
        return context;
    }

    [Fact(DisplayName = "同一IP超过每分钟下载阈值后被拒绝")]
    public void OverLimit_Blocked()
    {
        var (limiter, _) = Create(2);
        var context = CreateContext("203.0.113.10");

        Assert.False(limiter.IsLimited(context, "issue"));
        Assert.False(limiter.IsLimited(context, "issue"));
        Assert.True(limiter.IsLimited(context, "issue"));
    }

    [Fact(DisplayName = "不同IP与不同计数范围互不影响")]
    public void DifferentIPAndScope_Independent()
    {
        var (limiter, _) = Create(1);
        var issue = CreateContext("203.0.113.20");
        var file = CreateContext("203.0.113.21");

        Assert.False(limiter.IsLimited(issue, "issue"));
        Assert.True(limiter.IsLimited(issue, "issue"));
        Assert.False(limiter.IsLimited(issue, "file"));
        Assert.False(limiter.IsLimited(file, "issue"));
    }

    [Fact(DisplayName = "限流为0时关闭限制")]
    public void ZeroLimit_Disabled()
    {
        var (limiter, _) = Create(0);
        var context = CreateContext("203.0.113.30");

        for (var i = 0; i < 10; i++) Assert.False(limiter.IsLimited(context, "issue"));
    }
}
