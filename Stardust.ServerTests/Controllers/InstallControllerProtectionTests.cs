using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NewLife.Caching;
using Stardust.Server;
using Stardust.Server.Controllers;
using Stardust.Server.Services;
using Xunit;

namespace ServerTest.Controllers;

/// <summary>安装引导接口保护测试。验证下载签发限流与关闭首页功能后的入口禁用。</summary>
public class InstallControllerProtectionTests
{
    private static InstallController Create(StarServerSetting setting, String ip = "203.0.113.50")
    {
        var provider = new CacheProvider { Cache = new MemoryCache(), InnerCache = new MemoryCache() };
        var tokens = new DownloadTokenService(provider);
        var service = new InstallService(setting, provider, tokens);
        var limiter = new HomeDownloadLimiter(setting, provider);
        var controller = new InstallController(setting, service, limiter);
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse(ip);
        context.Request.Scheme = "https";
        context.Request.Host = new HostString("star.example.com");
        controller.ControllerContext = new ControllerContext { HttpContext = context };
        return controller;
    }

    [Fact(DisplayName = "同一IP超过每分钟签发阈值后返回429")]
    public void Download_OverIssueLimit_Returns429()
    {
        var controller = Create(new StarServerSetting { HomeDownloadLimit = 1 });

        var first = controller.Download("1999998");
        Assert.IsType<NotFoundResult>(first);

        var second = controller.Download("1999998");
        var limited = Assert.IsType<ObjectResult>(second);
        Assert.Equal(429, limited.StatusCode);
    }

    [Fact(DisplayName = "关闭一键安装后安装脚本入口返回404")]
    public void DisabledInstallCommand_ReturnsNotFound()
    {
        var controller = Create(new StarServerSetting { HomeShowInstallCommand = false, HomeDownloadLimit = 0 });

        Assert.IsType<NotFoundResult>(controller.Shell("x64", "10", null));
        Assert.IsType<NotFoundResult>(controller.PowerShell("x64", "10", null));
    }

    [Fact(DisplayName = "关闭安装包和运行时下载且未开启一键安装时，直接下载入口返回404")]
    public void DisabledDownloads_ReturnNotFound()
    {
        var controller = Create(new StarServerSetting
        {
            HomeShowInstallCommand = false,
            HomeShowAgentPackages = false,
            HomeShowNativePackages = false,
            HomeShowRuntimes = false,
            HomeShowMirror = false,
            HomeDownloadLimit = 0,
        });

        Assert.IsType<NotFoundResult>(controller.Download("24690"));
        Assert.IsType<NotFoundResult>(controller.Download("24691"));
    }
}
