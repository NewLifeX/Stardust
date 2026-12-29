using System;
using System.Collections.Generic;
using NewLife;
using NewLife.Data;
using NewLife.Log;
using Stardust.Data;
using Stardust.Data.Monitors;
using Xunit;

namespace ServerTest.Monitors;

/// <summary>采样数据单元测试。覆盖 SampleData.Create 的跨度映射与空集合防御</summary>
public class SampleDataTests
{
    public SampleDataTests() => StarDataHelper.SplitSqliteTables();

    [Fact]
    public void Create_MapsSpanFields()
    {
        var data = new TraceData
        {
            AppId = 998002,
            ItemId = 888002,
            Name = "test-sample-" + Guid.NewGuid().ToString("n")[..8],
            ClientId = "sample-client",
        };

        var tracer = new DefaultTracer { Period = 0 };
        var span = tracer.NewSpan("sample-op");
        span.SetTag("v");

        var list = SampleData.Create(data, [span], true);

        Assert.Single(list);
        var sd = list[0];
        Assert.Equal(data.Id, sd.DataId);
        Assert.Equal(data.ItemId, sd.ItemId);
        Assert.Equal(data.ClientId, sd.ClientId);
        Assert.Equal(span.Id, sd.SpanId);
        Assert.Equal(span.TraceId, sd.TraceId);
        Assert.Equal(span.ParentId, sd.ParentId);
        Assert.Equal(span.Value, sd.Value);
        Assert.Equal(span.Tag, sd.Tag);
        Assert.Equal(span.Error, sd.Error);
        Assert.Equal(span.StartTime, sd.StartTime);
        Assert.True(sd.Success);
        Assert.True(sd.Id > 0);
    }

    [Fact]
    public void Create_EmptySpans_ReturnsEmptyList()
    {
        var data = new TraceData { AppId = 998003, ItemId = 888003, Name = "test-sample-empty" };

        Assert.Empty(SampleData.Create(data, null, true));
        Assert.Empty(SampleData.Create(data, new List<ISpan>(), false));
    }

    [Fact(DisplayName = "按数据编号查询直接定位雪花编号所在分表")]
    public void Search_ByDataId_UsesSnowflakeDay()
    {
        var snow = SampleData.Meta.Factory.Snow;
        // 取 30 天前的日期，分表日期与今天同号；旧的 30 天窗口会把当天分表排到最后
        var date = DateTime.Today.AddDays(-30);
        var dataId = snow.GetId(date.AddHours(12));
        var traceId = "dataid-" + Guid.NewGuid().ToString("n")[..12];
        var sample = new SampleData
        {
            Id = snow.GetId(date.AddHours(12)),
            DataId = dataId,
            TraceId = traceId,
            SpanId = "span",
            Success = false,
            StartTime = DateTime.Now.ToLong(),
            EndTime = DateTime.Now.ToLong(),
            CreateTime = DateTime.Now,
        };
        using (var split = SampleData.Meta.CreateShard(date))
        {
            sample.Insert();
        }

        try
        {
            var list = SampleData.Search(dataId, "", false, DateTime.Today.AddDays(-30), DateTime.Today, new PageParameter { RetrieveTotalCount = true, PageSize = 20 });

            Assert.Single(list);
            Assert.Equal(traceId, list[0].TraceId);
        }
        finally
        {
            using var split = SampleData.Meta.CreateShard(date);
            sample.Delete();
        }
    }

    [Fact(DisplayName = "按数据编号查询未命中时回查次日分表，覆盖跨零点写入")]
    public void Search_ByDataId_FallsBackToNextDayShard()
    {
        var snow = SampleData.Meta.Factory.Snow;
        var date = DateTime.Today.AddDays(-2);
        var dataId = snow.GetId(date.AddHours(23).AddMinutes(59).AddSeconds(59));
        var next = date.AddDays(1);
        var traceId = "dataid-next-" + Guid.NewGuid().ToString("n")[..12];
        var sample = new SampleData
        {
            Id = snow.GetId(next.AddSeconds(1)),
            DataId = dataId,
            TraceId = traceId,
            SpanId = "span",
            Success = true,
            StartTime = DateTime.Now.ToLong(),
            EndTime = DateTime.Now.ToLong(),
            CreateTime = DateTime.Now,
        };
        using (var split = SampleData.Meta.CreateShard(next))
        {
            sample.Insert();
        }

        try
        {
            var list = SampleData.Search(dataId, "", null, DateTime.Today.AddDays(-30), DateTime.Today, new PageParameter { RetrieveTotalCount = true, PageSize = 20 });

            Assert.Single(list);
            Assert.Equal(traceId, list[0].TraceId);
        }
        finally
        {
            using var split = SampleData.Meta.CreateShard(next);
            sample.Delete();
        }
    }
}
