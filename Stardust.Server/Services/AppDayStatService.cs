using System.Collections.Concurrent;
using NewLife.Log;
using NewLife.Threading;
using Stardust.Data.Monitors;
using XCode;

namespace Stardust.Server.Services;

/// <summary>应用统计服务</summary>
public interface IAppDayStatService
{
    /// <summary>添加需要统计的应用，去重</summary>
    /// <param name="date"></param>
    void Add(DateTime date);
}

/// <summary>应用统计服务</summary>
public class AppDayStatService : IAppDayStatService
{
    /// <summary>批计算周期。默认30秒</summary>
    /// <remarks>
    /// 从TraceDayStat聚合生成AppDayStat（应用天统计）的周期。
    /// 调小：应用统计数据更新更快，但CPU和数据库IO压力增大。
    /// 调大：减少CPU和IO压力，应用统计实时性要求不高，可适当调大。
    /// </remarks>
    public Int32 BatchPeriod { get => _options.BatchPeriod; set => _options.BatchPeriod = value; }

    /// <summary>长连接埋点类型。其“耗时”是连接存活时长，不是请求耗时</summary>
    public const String WebSocketKind = "ws";

    /// <summary>阻塞类命令埋点类型。其“耗时”是等待队列或键可用的时长，不是服务处理耗时</summary>
    public const String BlockingKind = "block";

    /// <summary>统计时排除长连接埋点。默认true，避免连接时长污染应用平均耗时与最大耗时</summary>
    public Boolean ExcludeWebSocket { get; set; } = true;

    /// <summary>统计时排除阻塞类命令埋点。默认true，避免等待时长污染应用平均耗时与最大耗时</summary>
    public Boolean ExcludeBlocking { get; set; } = true;

    private TimerX _timer;
    private readonly ConcurrentBag<DateTime> _bag = [];
    private readonly ITracer _tracer;
    private readonly MonitorOptions _options;

    /// <summary>实例化应用统计服务</summary>
    /// <param name="tracer">跟踪器</param>
    /// <param name="options">监控参数。为空时使用默认值</param>
    public AppDayStatService(ITracer tracer, MonitorOptions? options = null)
    {
        _tracer = tracer;
        _options = options ?? new MonitorOptions();
    }

    /// <summary>按埋点类型汇总应用日统计各分类的次数</summary>
    /// <remarks>未归入 api/http/db/mq/redis 五类主类型的语义类型统一计入“其它”，保证分类合计与总次数同口径。</remarks>
    /// <param name="stat">目标应用日统计</param>
    /// <param name="items">同一应用当天的日统计项，已按调用方策略排除不需要计入的类型</param>
    public static void AggregateCategories(AppDayStat stat, IList<TraceDayStat> items)
    {
        if (stat == null || items == null) return;

        stat.Apis = items.Where(e => e.Type == "api").Sum(e => e.Total);
        stat.Https = items.Where(e => e.Type == "http").Sum(e => e.Total);
        stat.Dbs = items.Where(e => e.Type == "db").Sum(e => e.Total);
        stat.Mqs = items.Where(e => e.Type == "mq").Sum(e => e.Total);
        stat.Redis = items.Where(e => e.Type == "redis").Sum(e => e.Total);
        stat.Others = items.Where(e => e.Type is not ("api" or "http" or "db" or "mq" or "redis")).Sum(e => e.Total);
    }

    /// <summary>添加需要统计的应用日期，去重</summary>
    /// <param name="date">统计日期</param>
    public void Add(DateTime date)
    {
        if (!_bag.Contains(date)) _bag.Add(date);

        // 初始化定时器
        if (_timer == null && BatchPeriod > 0)
        {
            lock (this)
            {
                if (_timer == null && BatchPeriod > 0) _timer = new TimerX(DoTraceStat, null, 5_000, BatchPeriod * 1000) { Async = true };
            }
        }
    }

    /// <summary>执行批计算。从 TraceDayStat 聚合生成 AppDayStat（应用天统计）</summary>
    /// <param name="state">定时器状态参数</param>
    private void DoTraceStat(Object state)
    {
        while (_bag.TryTake(out var time))
        {
            using var span = _tracer?.NewSpan("AppDayStat-Process", time.Date);
            try
            {
                Process(time.Date);
            }
            catch (Exception ex)
            {
                span.SetError(ex, null);
                throw;
            }
        }

        // 更新周期
        if (BatchPeriod > 0 && _timer != null) _timer.Period = BatchPeriod * 1000;
    }

    private void Process(DateTime date)
    {
        // 统计数据，每日追踪根据应用和类型分组
        var list = TraceDayStat.SearchGroupAppAndType(date);
        if (list.Count == 0) return;

        var ns = TraceDayStat.SearchGroupAppAndItem(date);

        // 统计对象
        var sts = AppDayStat.Search(date, null);
        var sts2 = AppDayStat.Search(date.AddDays(-1), null);

        // 聚合，按应用分组，每一组内每个类型一行
        var dic = list.GroupBy(e => e.AppId);
        foreach (var item in dic)
        {
            var appId = item.Key;
            if (appId <= 0) continue;

            // WebSocket 长连接与阻塞类命令的“耗时”都不是请求处理时长，计入应用平均值会掩盖真实接口耗时
            var ds = item.Where(e => !(ExcludeWebSocket && e.Type == WebSocketKind) && !(ExcludeBlocking && e.Type == BlockingKind)).ToList();
            if (ds.Count == 0) continue;
            var st = sts.FirstOrDefault(e => e.AppId == appId);
            if (st == null)
            {
                st = new AppDayStat { StatDate = date, AppId = appId };
                sts.Add(st);
            }

            st.Total = ds.Sum(e => e.Total);
            st.Errors = ds.Sum(e => e.Errors);
            st.TotalCost = ds.Sum(e => e.TotalCost);
            st.MaxCost = ds.Max(e => e.MaxCost);
            //st.MinCost = ds.Min(e => e.MinCost);
            var vs2 = ds.Where(e => e.MinCost > 0).ToList();
            if (vs2.Count > 0) st.MinCost = vs2.Min(e => e.MinCost);

            // 分类统计，应用有可能缺失某些类别
            AggregateCategories(st, ds);

            // 计算埋点个数
            st.Names = ns.Where(e => e.AppId == appId).Count();

            // 计算环比
            var st2 = sts2.FirstOrDefault(e => e.AppId == appId);
            if (st2 != null) st.RingRate = st2.Total <= 0 ? 1 : Math.Round((Double)st.Total / st2.Total, 4);

            st.Save();
        }

        //// 保存统计
        //sts.Save(false);
    }
}