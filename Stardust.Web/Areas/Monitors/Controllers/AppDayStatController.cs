using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using NewLife;
using NewLife.Cube;
using NewLife.Cube.Charts;
using NewLife.Log;
using NewLife.Web;
using Stardust.Data.Monitors;
using Stardust.Server.Services;
using Stardust.Web.Services;
using Stardust.Data.Platform;
using XCode.Membership;
using static Stardust.Data.Monitors.AppDayStat;

namespace Stardust.Web.Areas.Monitors.Controllers;

/// <summary>应用天统计。按天汇总的应用性能指标</summary>
[Menu(80)]
[MonitorsArea]
public class AppDayStatController : MonitorsEntityController<AppDayStat>
{
    private readonly IAppDayStatService _appStat;
    private readonly ITraceStatService _traceStat;
    private readonly HotAppService _hotApp;

    public AppDayStatController(IAppDayStatService appStat, ITraceStatService traceStat, HotAppService hotApp)
    {
        _appStat = appStat;
        _traceStat = traceStat;
        _hotApp = hotApp;
    }

    public override void OnActionExecuting(ActionExecutingContext filterContext)
    {
        base.OnActionExecuting(filterContext);

        PageSetting.EnableAdd = false;
    }

    /// <summary>高级搜索。按条件分页查询</summary>
    /// <param name="p">分页参数</param>
    /// <returns>实体列表</returns>
    protected override IEnumerable<AppDayStat> Search(Pager p)
    {
        var appId = p["monitorId"].ToInt(-1);
        if (appId <= 0) appId = p["appId"].ToInt(-1);

        var start = p["dtStart"].ToDateTime();
        var end = p["dtEnd"].ToDateTime();
        MonitorSearchHelper.ResolveDateRange(appId, -1, default, ref start, ref end);

        // 默认排序
        if (appId >= 0 && start.Year < 2000 && p.Sort.IsNullOrEmpty())
        {
            p.Sort = __.StatDate;
            p.Desc = true;
            p.PageSize = 30;
        }

        p.RetrieveState = true;
        PageSetting.EnableSelect = true;

        // 标记热门应用，缩短统计计算周期
        if (appId > 0) _hotApp.SetHotAppAsync(appId);

        var list = AppDayStat.Search(appId, start, end, p["Q"], p);

        if (list.Count > 0 && appId > 0)
        {
            var list2 = list.OrderBy(e => e.StatDate).ToList();

            // 绘制日期曲线图
            if (appId >= 0)
            {
                var chart = new ECharts
                {
                    Height = 400,
                };
                chart.SetX4Time(list2, __.StatDate);
                chart.SetCompactTimeAxis();
                chart.SetY(["调用次数", "错误数"], "value");
                chart.AddDataZoom();
                chart.Grid.Left = -5;
                chart.Grid.Right = -5;
                chart.AddLineByField(list2, __.Total, null, true);

                chart.AddByField(list2, __.Apis);
                chart.AddByField(list2, __.Https);
                chart.AddByField(list2, __.Dbs);
                chart.AddByField(list2, __.Mqs);
                chart.AddByField(list2, __.Redis);
                chart.AddByField(list2, __.Others);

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
                    Height = 400,
                };
                chart.SetX4Time(list2, __.StatDate);
                chart.SetCompactTimeAxis();
                //chart.SetY("耗时");
                chart.YAxis = [
                    new YAxis{ Name = "耗时（ms）", Type = "value" },
                    new YAxis{ Name = "最大耗时（ms）", Type = "value" }
                ];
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

        var ar = ProjectScopeRules.FilterVisible(AppTracer.FindByID(appId));
        if (ar != null) ViewBag.Title = $"{ar}每日统计";

        return list;
    }

    [EntityAuthorize(PermissionFlags.Detail)]
    public ActionResult RetryStat()
    {
        foreach (var item in SelectKeys)
        {
            var stat = ProjectScopeRules.FilterVisible(FindByID(item.ToInt()));
            if (stat != null)
            {
                XTrace.WriteLine("Recomputing statistics {0}/{1} {2}", stat.AppName, stat.AppId, stat.StatDate);

                _appStat.Add(stat.StatDate);
                //TraceStat.Add(stat.AppId, stat.StatDate);
                //TraceStat.Add(stat.AppId, stat.StatDate.AddDays(1));
                //TraceStat.Add(stat.AppId, stat.StatDate.AddDays(1).AddSeconds(-1));
                for (var time = stat.StatDate; time < stat.StatDate.AddDays(1); time = time.AddMinutes(5))
                {
                    _traceStat.Add(stat.AppId, time);
                }
            }
        }

        return JsonRefresh("成功！");
    }
}
