using System;

namespace Stardust.Server.Services;

/// <summary>定时任务启动延迟配置</summary>
/// <typeparam name="TService">任务服务类型</typeparam>
public class StartDelayOptions<TService>
{
    /// <summary>首次执行前的延迟，毫秒</summary>
    public Int32 StartDelay { get; set; } = 60_000;
}

/// <summary>监控统计参数</summary>
public class MonitorOptions
{
    /// <summary>流计算周期，秒。默认5秒</summary>
    public Int32 FlowPeriod { get; set; } = 5;

    /// <summary>批计算周期，秒。默认30秒</summary>
    public Int32 BatchPeriod { get; set; } = 30;

    /// <summary>落盘保存周期，秒。默认300秒</summary>
    public Int32 SavePeriod { get; set; } = 300;

    /// <summary>统计巡检周期，秒。默认600秒</summary>
    public Int32 PatrolPeriod { get; set; } = 600;

    /// <summary>启用启动恢复补算。默认true</summary>
    public Boolean EnableRecovery { get; set; } = true;

    /// <summary>从服务端设置同步监控参数</summary>
    /// <param name="setting">服务端设置</param>
    public void Apply(StarServerSetting setting)
    {
        if (setting == null) return;

        FlowPeriod = setting.MonitorFlowPeriod;
        BatchPeriod = setting.MonitorBatchPeriod;
        SavePeriod = setting.MonitorSavePeriod;
        PatrolPeriod = setting.MonitorPatrolPeriod;
    }
}
