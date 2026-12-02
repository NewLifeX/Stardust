using System;
using System.Linq;
using NewLife.Serialization;
using NewLife.Log;
using Stardust.Monitors;
using Xunit;

namespace Stardust.Tests.Monitors;

/// <summary>追踪上报模型序列化测试。保证异常采样能随上报报文完整传输</summary>
public class TraceModelSerializationTests
{
    [Fact(DisplayName = "追踪上报模型序列化保留异常采样")]
    public void Serialize_PreservesErrorSamples()
    {
        var tracer = new DefaultTracer { Period = 0, MaxErrors = 10 };
        using (var span = tracer.NewSpan("test-op"))
        {
            span.SetError(new InvalidOperationException("boom"), null);
        }

        var builders = tracer.TakeAll();
        var builder = builders.FirstOrDefault(e => e.ErrorSamples != null && e.ErrorSamples.Count > 0);
        Assert.NotNull(builder);
        Assert.Single(builder.ErrorSamples!);

        var model = new TraceModel { AppId = "test", Builders = builders };
        var json = model.ToJson();
        var model2 = json.ToJsonEntity<TraceModel>();

        Assert.NotNull(model2);
        var builder2 = model2.Builders!.FirstOrDefault(e => e.ErrorSamples != null && e.ErrorSamples.Count > 0);
        Assert.NotNull(builder2);
        Assert.Single(builder2.ErrorSamples!);
        Assert.Contains("boom", builder2.ErrorSamples![0].Error);
    }
}
