using Stardust.Data.Monitors;
using Xunit;

namespace Stardust.Tests.Monitors;

/// <summary>追踪采样选择测试。验证错误场景优先返回异常采样</summary>
public class TraceSampleHelperTests
{
    [Fact(DisplayName = "优先选择与错误追踪行关联的异常采样")]
    public void SelectSample_PrefersErrorSampleOfErrorTrace()
    {
        var normalTrace = new TraceData { Id = 1 };
        var errorTrace = new TraceData { Id = 2, Errors = 1 };
        var otherError = new SampleData { DataId = 1, Success = false, TraceId = "other" };
        var normal = new SampleData { DataId = 1, Success = true, TraceId = "normal" };
        var error = new SampleData { DataId = 2, Success = false, TraceId = "error" };

        var sample = TraceSampleHelper.SelectSample([otherError, normal, error], [normalTrace, errorTrace]);

        Assert.NotNull(sample);
        Assert.Equal("error", sample.TraceId);
    }

    [Fact(DisplayName = "没有错误采样时回退到任意采样")]
    public void SelectSample_NoErrorSample_FallsBack()
    {
        var trace = new TraceData { Id = 1, Errors = 1 };
        var normal = new SampleData { DataId = 1, Success = true, TraceId = "normal" };

        var sample = TraceSampleHelper.SelectSample([normal], [trace]);

        Assert.NotNull(sample);
        Assert.Equal("normal", sample.TraceId);
    }

    [Fact(DisplayName = "空采样集合返回空")]
    public void SelectSample_Empty_ReturnsNull()
    {
        Assert.Null(TraceSampleHelper.SelectSample([], [new TraceData { Id = 1 }]));
        Assert.Null(TraceSampleHelper.SelectSample(null, [new TraceData { Id = 1 }]));
    }

    [Fact(DisplayName = "数据权限过滤后没有可用采样时返回空")]
    public void SelectSample_FilteredOut_ReturnsNull()
    {
        var sample = new SampleData { DataId = 1, Success = true, TraceId = "normal" };

        Assert.Null(TraceSampleHelper.SelectSample([sample], [new TraceData { Id = 1 }], _ => false));
    }
}
