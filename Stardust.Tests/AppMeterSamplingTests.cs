using System;
using NewLife.Security;
using Stardust.Data;
using Xunit;

namespace Stardust.Tests;

/// <summary>应用性能采样节流测试</summary>
public class AppMeterSamplingTests
{
    [Fact(DisplayName = "应用性能按采样周期落库，周期内重复心跳被丢弃")]
    public void TryAcquireSample_ThrottlesWithinPeriod()
    {
        var appId = Rand.Next(1_000_000, 2_000_000);
        var client = "client-" + Guid.NewGuid().ToString("n")[..8];

        Assert.True(AppMeter.TryAcquireSample(appId, client, 60, 1_000));
        Assert.False(AppMeter.TryAcquireSample(appId, client, 60, 2_000));
        Assert.False(AppMeter.TryAcquireSample(appId, client, 60, 60_999));
        Assert.True(AppMeter.TryAcquireSample(appId, client, 60, 61_000));
    }

    [Fact(DisplayName = "不同实例或不同应用的采样互不影响")]
    public void TryAcquireSample_SeparateKeys()
    {
        var appId = Rand.Next(1_000_000, 2_000_000);
        var other = Rand.Next(2_000_000, 3_000_000);

        Assert.True(AppMeter.TryAcquireSample(appId, "c1", 60, 1_000));
        Assert.True(AppMeter.TryAcquireSample(appId, "c2", 60, 1_000));
        Assert.True(AppMeter.TryAcquireSample(other, "c1", 60, 1_000));
    }

    [Fact(DisplayName = "性能主键按采集时间定位，同一实例与来源重复上报幂等，不同实例或来源不撞号")]
    public void BuildId_StablePerInstanceAndSource()
    {
        var dt = new DateTime(2026, 11, 30, 10, 24, 48);
        var id = AppMeter.BuildId(dt, 320, "192.168.0.121@10256", "Ping");

        // 完全相同的重复上报必须落到同一主键，批量插入时幂等去重而不是主键冲突
        Assert.Equal(id, AppMeter.BuildId(dt, 320, "192.168.0.121@10256", "Ping"));

        // 同一应用的不同来源、不同实例必须互不撞号（Ping/Trace 常常共用同一采集时刻）
        Assert.NotEqual(id, AppMeter.BuildId(dt, 320, "192.168.0.121@10256", "Trace"));
        Assert.NotEqual(id, AppMeter.BuildId(dt, 320, "192.168.0.122@10256", "Ping"));

        // 主键高位保持采集时间，按时间区间查询不受影响
        var snow = AppMeter.Meta.Factory.Snow;
        Assert.InRange(id, snow.GetId(dt), snow.GetId(dt.AddMilliseconds(1)) - 1);
    }
}
