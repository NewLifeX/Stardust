using Microsoft.AspNetCore.Http;
using Stardust.Server;
using Stardust.Server.Services;
using Xunit;

namespace ServerTest.Install;

/// <summary>安装引导的对外服务端地址测试。反向代理终止 TLS 时安装脚本应给出 https 地址</summary>
public class InstallServerUrlTests
{
    [Fact(DisplayName = "反向代理终止 TLS 时安装地址使用 https")]
    public void GetServerUrl_UsesForwardedProto()
    {
        var ctx = new DefaultHttpContext();
        ctx.Request.Scheme = "http";
        ctx.Request.Host = new HostString("ss.newlifex.com");
        ctx.Request.Headers["X-Forwarded-Proto"] = "https";

        var url = InstallService.GetServerUrl(ctx.Request, new StarServerSetting());

        Assert.Equal("https://ss.newlifex.com", url);
    }

    [Fact(DisplayName = "显式配置的服务端地址优先于转发头")]
    public void GetServerUrl_PrefersConfiguredAddress()
    {
        var ctx = new DefaultHttpContext();
        ctx.Request.Scheme = "http";
        ctx.Request.Host = new HostString("ss.newlifex.com");
        ctx.Request.Headers["X-Forwarded-Proto"] = "https";

        var url = InstallService.GetServerUrl(ctx.Request, new StarServerSetting { AgentServerUrl = "https://star.example.com:6600/" });

        Assert.Equal("https://star.example.com:6600", url);
    }
}
