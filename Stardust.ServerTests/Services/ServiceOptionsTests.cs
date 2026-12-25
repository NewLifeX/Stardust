using System;
using System.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Stardust.Server.Services;
using Xunit;

namespace ServerTest.Services;

/// <summary>服务选项测试。验证链式启动延迟配置和默认值</summary>
public class ServiceOptionsTests
{
    [Fact]
    [DisplayName("Configure 链式配置可写入对应服务的启动延迟选项")]
    public void ConfigureStartDelay_WritesOptions()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ApolloService>().Configure<ApolloService>(opt => opt.StartDelay = 123_456);
        using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<StartDelayOptions<ApolloService>>>();

        Assert.Equal(123_456, options.Value.StartDelay);
    }

    [Fact]
    [DisplayName("未配置时使用默认启动延迟")]
    public void DefaultStartDelay_Is60Seconds()
    {
        var options = Options.Create(new StartDelayOptions<ApolloService>());

        Assert.Equal(60_000, options.Value.StartDelay);
    }
}
