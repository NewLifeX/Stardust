using Microsoft.AspNetCore.Mvc;
using NewLife;
using NewLife.Cube;
using NewLife.Cube.Charts;
using NewLife.Data;
using NewLife.Web;
using Stardust.Data.Monitors;
using Stardust.Web.Services;
using Stardust.Data.Platform;
using XCode;
using XCode.Membership;
using static Stardust.Data.Monitors.TraceData;

namespace Stardust.Web.Areas.Monitors.Controllers;

/// <summary>追踪数据。按应用与埋点项聚合的调用统计，支撑调用链可视化与性能分析</summary>
[Menu(0, false)]
[MonitorsArea]
public class TraceDataController : ProjectScopedReadOnlyEntityController<TraceData>
{
    private readonly HotAppService _hotApp;

    public TraceDataController(HotAppService hotApp) => _hotApp = hotApp;

    static TraceDataController() => ListFields.RemoveField("ID");

    /// <summary>高级搜索。按条件分页查询</summary>
    /// <param name="p">分页参数</param>
    /// <returns>实体列表</returns>
    protected override IEnumerable<TraceData> Search(Pager p)
    {
        var appId = p["appId"].ToInt(-1);
        var itemId = p["itemId"].ToInt(-1);
        var clientId = p["clientId"];
        var name = p["name"];
        var minError = p["minError"].ToInt(-1);
        var searchTag = p["searchTag"]?.Split(",").FirstOrDefault()?.ToBoolean() ?? false;

        var start = p["dtStart"].ToDateTime();
        var end = p["dtEnd"].ToDateTime();

        var kind = p["kind"];
        var date = p["date"].ToDateTime();
        if (start.Year < 2000 && end.Year < 2000) start = end = date;
        var time = p["time"].ToDateTime();
        if (start.Year < 2000 && end.Year < 2000) start = end = time;

        ////todo 待更新NewLife.Core修复雪花算法后，后面两行可以注释
        //if (start.Year > 2000) start = new DateTime(start.Year, start.Month, start.Day, start.Hour, start.Minute, start.Second, DateTimeKind.Local);
        //if (end.Year > 2000) end = new DateTime(end.Year, end.Month, end.Day, end.Hour, end.Minute, end.Second, DateTimeKind.Local);

        if (start.Year < 2000 && end.Year < 2000)
        {
            var dt = DateTime.Today;
            start = dt;
            end = dt;
            p["dtStart"] = start.ToString("yyyy-MM-dd");
            p["dtEnd"] = end.ToString("yyyy-MM-dd");
        }

        if (appId > 0 && p.PageSize == 20) p.PageSize = 100;
        if (p.Sort.IsNullOrEmpty()) p.OrderBy = __.Id + " Desc";

        // 标记热门应用，缩短统计计算周期
        if (appId > 0) _hotApp.SetHotAppAsync(appId);

        var list = TraceData.Search(appId, itemId, clientId, name, kind, minError, searchTag, start, end, p["Q"], p);

        if (list.Count > 1 && appId > 0 && itemId > 0)
        {
            var list2 = list.OrderBy(e => e.StartTime).ToList();

            // 绘制日期曲线图
            var app = ProjectScopeRules.FilterVisible(AppTracer.FindByID(appId));
            if (appId >= 0)
            {
                var chart = new ECharts
                {
                    //Title = new ChartTitle { Text = "调用次数" },
                    Height = 400,
                };
                chart.SetX4Time(list2, __.StartTime, e => e.StartTime.ToDateTime().ToLocalTime().ToFullString());
                chart.SetCompactTimeAxis();
                //chart.SetY("次数");
                chart.YAxis = [
                    new YAxis{ Name = "调用次数", Type = "value" },
                    new YAxis{ Name = "错误数", Type = "value" }
                ];
                chart.AddLineByField(list2, __.Total, null, true);

                var line = chart.AddByField(list2, __.Errors);
                line.YAxisIndex = 1;
                line["itemStyle"] = new { color = "rgba(255, 0, 0, 0.5)", };

                chart.SetTooltip();
                chart.OptimizeValueAxes();
                ViewBag.Charts = new[] { chart };
            }
            if (appId >= 0)
            {
                var chart = new ECharts
                {
                    //Title = new ChartTitle { Text = "耗时" },
                    Height = 400,
                };
                chart.SetX4Time(list2, __.StartTime, e => e.StartTime.ToDateTime().ToLocalTime().ToFullString());
                chart.SetCompactTimeAxis();
                //chart.SetY("耗时");
                chart.YAxis = [
                    new YAxis{ Name = "耗时（ms）", Type = "value" },
                    new YAxis{ Name = "最大耗时（ms）", Type = "value" }
                ];
                chart.AddLineByField(list2, __.Cost, null, true);
                chart.AddByField(list2, __.MinCost);

                var line = chart.AddByField(list2, __.MaxCost);
                line.YAxisIndex = 1;

                chart.SetTooltip();
                chart.OptimizeValueAxes();
                ViewBag.Charts2 = new[] { chart };
            }
        }

        var ar = ProjectScopeRules.FilterVisible(AppTracer.FindByID(appId));
        if (ar != null) ViewBag.Title = $"{ar}追踪";

        return list;
    }

    [EntityAuthorize(PermissionFlags.Detail)]
    public ActionResult Trace(Int64 id)
    {
        var td = ProjectScopeRules.FilterVisible(TraceData.FindById(id));
        if (td != null && td.LinkId > 0) id = td.LinkId;

        //var list = SampleData.FindAllByDataId(id);
        var start = DateTime.Today.AddDays(-30);
        var end = DateTime.Today;
        var list = SampleData.Search(id, "", null, start, end, new PageParameter { PageSize = 1000 });
        if (list.Count == 0) throw new InvalidDataException(L.T("Sample data not found."));

        //return RedirectToAction("Index", "SampleData", new { traceId = list[0].TraceId });
        return Redirect($"/trace?id={list[0].TraceId}");
    }

    [EntityAuthorize(PermissionFlags.Detail)]
    public ActionResult Exclude(Int64 id)
    {
        var td = ProjectScopeRules.FilterVisible(FindById(id));
        var app = td?.App;
        if (app != null && !td.Name.IsNullOrEmpty())
        {
            app.AddExclude(td.Name);

            app.Update();
        }

        var url = Request.Headers["Referer"].FirstOrDefault();
        if (!url.IsNullOrEmpty()) return Redirect(url);

        return RedirectToAction("Index");
    }
}
