using System;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Stardust.Server.Services;

/// <summary>服务注册扩展</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>配置指定服务的启动延迟</summary>
    /// <typeparam name="TService">服务类型</typeparam>
    /// <param name="services">服务集合</param>
    /// <param name="configure">配置回调</param>
    /// <returns>服务集合，支持链式调用</returns>
    public static IServiceCollection Configure<TService>(this IServiceCollection services, Action<StartDelayOptions<TService>> configure) where TService : class
    {
        services.AddOptions<StartDelayOptions<TService>>().Configure(configure);

        return services;
    }
}
