using System;
using System.Collections.Generic;
using System.Linq;
using NewLife.Data;

namespace Stardust.Data.Monitors;

/// <summary>追踪采样辅助。从统计时段定位可供展示调用链的采样数据</summary>
public static class TraceSampleHelper
{
    /// <summary>查找统计时段对应的采样数据</summary>
    /// <remarks>
    /// 先取少量追踪数据并按编号倒序，避免只看当天最早的一批记录而错过后来的异常；
    /// 最近若干条追踪数据仍可能没有携带采样，再按应用、跟踪项和时段兜底查询采样表。
    /// </remarks>
    /// <param name="appId">应用</param>
    /// <param name="itemId">跟踪项</param>
    /// <param name="kind">时间种类。day/hour/minute</param>
    /// <param name="time">统计时间</param>
    /// <param name="hasError">是否存在错误。存在时优先选择异常采样</param>
    /// <param name="filter">采样过滤。用于数据权限</param>
    /// <returns>采样数据，以及是否存在追踪数据</returns>
    public static (SampleData Sample, Boolean HasTrace) Find(Int32 appId, Int32 itemId, String kind, DateTime time, Boolean hasError, Func<SampleData, Boolean> filter = null)
    {
        var traces = FindTraces(appId, itemId, kind, time, hasError);
        if (traces.Count == 0) return (null, false);

        var ids = traces.Select(e => e.LinkId > 0 ? e.LinkId : e.Id).Distinct().ToArray();
        var samples = SampleData.FindAllByDataIds(ids, time);
        var sample = SelectSample(samples, traces);

        if (sample == null)
        {
            // 有错误时先只查异常采样，避免正常采样把分页占满
            if (hasError)
            {
                samples = SampleData.Search(appId, itemId, false, kind, time, null, new PageParameter { PageSize = 1000 });
                sample = SelectSample(samples, traces);
            }

            if (sample == null)
            {
                samples = SampleData.Search(appId, itemId, null, kind, time, null, new PageParameter { PageSize = 1000 });
                sample = SelectSample(samples, traces);
            }
        }

        // 统计行已通过数据权限校验，同应用下的采样本应可见；这里只对最终结果复核一次，避免逐条过滤放大查询
        if (sample != null && filter != null && !filter(sample)) sample = null;

        return (sample, true);
    }

    /// <summary>选择采样数据。优先与错误追踪行关联的异常采样</summary>
    /// <param name="samples">采样数据</param>
    /// <param name="traces">追踪数据</param>
    /// <param name="filter">采样过滤。用于数据权限</param>
    /// <returns>采样数据；没有可用采样时返回空</returns>
    public static SampleData SelectSample(IList<SampleData> samples, IList<TraceData> traces, Func<SampleData, Boolean> filter = null)
    {
        if (samples == null || samples.Count == 0) return null;

        if (filter != null) samples = samples.Where(filter).ToList();
        if (samples.Count == 0) return null;

        if (traces != null && traces.Count > 0)
        {
            var errorIds = traces.Where(e => e.Errors > 0).Select(e => e.LinkId > 0 ? e.LinkId : e.Id).ToHashSet();
            var sample = samples.FirstOrDefault(e => !e.Success && errorIds.Contains(e.DataId));
            if (sample != null) return sample;
        }

        return samples.FirstOrDefault(e => !e.Success) ?? samples[0];
    }

    private static IList<TraceData> FindTraces(Int32 appId, Int32 itemId, String kind, DateTime time, Boolean hasError)
    {
        if (appId <= 0 || itemId <= 0 || time.Year < 2000) return [];

        var page = new PageParameter { PageSize = 20, OrderBy = TraceData.__.Id + " Desc" };
        var list = TraceData.Search(appId, itemId, null, null, kind, hasError ? 1 : 0, false, time, time, null, page);
        if (list.Count == 0 && hasError)
            list = TraceData.Search(appId, itemId, null, null, kind, 0, false, time, time, null, page);

        return list;
    }
}
