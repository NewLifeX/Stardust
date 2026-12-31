using Microsoft.AspNetCore.Mvc;
using NewLife;
using NewLife.Cube;
using NewLife.Cube.Charts;
using NewLife.Web;
using Stardust.Data.Monitors;
using Stardust.Web.Services;
using Stardust.Data.Platform;
using XCode.Membership;
using static Stardust.Data.Monitors.TraceMinuteStat;

namespace Stardust.Web.Areas.Monitors.Controllers;

/// <summary>追踪分钟统计。按分钟汇总的接口调用指标</summary>
[Menu(0, false)]
[MonitorsArea]
public class TraceMinuteStatController : ProjectScopedReadOnlyEntityController<TraceMinuteStat>
{
    private readonly HotAppService _hotApp;

    public TraceMinuteStatController(HotAppService hotApp) => _hotApp = hotApp;

    /// <summary>高级搜索。按条件分页查询</summary>
    /// <param name="p">分页参数</param>
    /// <returns>实体列表</returns>
    protected override IEnumerable<TraceMinuteStat> Search(Pager p)
    {
        var appId = p["appId"].ToInt(-1);
        var itemId = p["itemId"].ToInt(-1);
        var name = p["name"];
        var minError = p["minError"].ToInt(-1);

        var start = p["dtStart"].ToDateTime();
        var end = p["dtEnd"].ToDateTime();
        var date = p["date"].ToDateTime();
        MonitorSearchHelper.ResolveDateRange(appId, itemId, date, ref start, ref end);

        // 选了应用，没有选时间，按照统计日期升序
        if (appId >= 0 && start.Year < 2000 && p.Sort.IsNullOrEmpty())
        {
            p.Sort = __.StatTime;
            p.Desc = true;
            p.PageSize = 24 * 60 / 5;
        }
        // 选了应用和时间，按照接口调用次数降序
        else if (appId >= 0 && itemId < 0 && start.Year > 2000 && p.Sort.IsNullOrEmpty())
        {
            p.Sort = __.Total;
            p.Desc = true;
            p.PageSize = 24 * 60 / 5;
        }

        if (MonitorSearchHelper.NeedState(appId)) p.RetrieveState = true;

        // 标记热门应用，缩短统计计算周期
        if (appId > 0) _hotApp.SetHotAppAsync(appId);

        var list = TraceMinuteStat.Search(appId, itemId, name, minError, start, end, p["Q"], p);

        if (list.Count > 0 && appId >= 0 && itemId > 0)
        {
            var list2 = list.OrderBy(e => e.StatTime).ToList();

            // 绘制日期曲线图
            if (appId >= 0)
            {
                var chart = new ECharts
                {
                    Height = 400,
                };
                chart.SetX4Time(list2, __.StatTime);
                chart.SetCompactTimeAxis();
                chart.AddDataZoom();
                chart.AddLineByField(list2, __.Total, null, true);

                var idx = 1;
                var ys = new List<String> { "调用次数" };
                if (list2.Any(e => e.Errors > 0))
                {
                    ys.Add("错误数");
                    var line = chart.AddByField(list2, __.Errors);
                    line.YAxisIndex = idx++;
                    line["itemStyle"] = new { color = "rgba(255, 0, 0, 0.5)", };
                }

                if (list2.Any(e => e.TotalValue > 0))
                {
                    ys.Add("数值");
                    var line = chart.AddByField(list2, __.TotalValue);
                    line.YAxisIndex = idx++;
                }

                chart.SetY(ys.ToArray(), "value");
                if (ys.Count == 1) chart.Grid.Right = -3;
                chart.SetTooltip();
                chart.OptimizeValueAxes();
                ViewBag.Charts = new[] { chart };
            }
            if (appId >= 0)
            {
                var chart = new ECharts
                {
                    Height = 400,
                };
                chart.SetX4Time(list2, __.StatTime);
                chart.SetCompactTimeAxis();
                chart.SetY(["耗时（ms）", "最大耗时（ms）"], "value", ["{value}ms", "{value}ms"]);
                //chart.YAxis = new[] {
                //    new { name = "耗时（ms）", type = "value" },
                //    new { name = "最大耗时（ms）", type = "value" }
                //};
                chart.AddDataZoom();
                chart.AddLineByField(list2, __.Cost, null, true);
                chart.AddByField(list2, __.MinCost);

                var line = chart.AddByField(list2, __.MaxCost);
                line.YAxisIndex = 1;

                chart.SetTooltip();
                chart.OptimizeValueAxes();
                ViewBag.Charts2 = new[] { chart };
            }
        }

        var ti = ProjectScopeRules.FilterVisible(TraceItem.FindById(itemId));
        if (ti != null)
            ViewBag.Title = $"{ti}每5分钟统计";
        else
        {
            var ar = ProjectScopeRules.FilterVisible(AppTracer.FindByID(appId));
            if (ar != null) ViewBag.Title = $"{ar}每5分钟统计";
        }

        return list;
    }

    [EntityAuthorize(PermissionFlags.Detail)]
    public ActionResult Trace(Int32 id)
    {
        var st = ProjectScopeRules.FilterVisible(FindByID(id));
        if (st == null) return Content("找不到统计数据");

        var traceId = st.TraceId;

        // 如果有新的TraceId，则直接使用，否则使用原来的
        try
        {
            var (sample, hasTrace) = TraceSampleHelper.Find(st.AppId, st.ItemId, "minute", st.StatTime, st.Errors > 0, e => ProjectScopeRules.FilterVisible(e) != null);
            if (!hasTrace) return Content("找不到追踪数据");
            if (sample == null) return Content(L.T("Sample data not found."));

            traceId = sample.TraceId;
            st.TraceId = traceId;

            st.Update();
        }
        catch
        {
            if (traceId.IsNullOrEmpty()) throw;
        }

        //return RedirectToAction("Index", "Trace", new { traceId });
        return Redirect($"/trace?id={traceId}");
    }
}
