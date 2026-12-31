using NewLife;
using NewLife.Cube;
using NewLife.Cube.Charts;
using NewLife.Web;
using Stardust.Data.Monitors;
using Stardust.Web.Areas.Monitors.Charts;
using Stardust.Web.Services;
using Stardust.Data.Platform;
using static Stardust.Data.Monitors.AppMinuteStat;

namespace Stardust.Web.Areas.Monitors.Controllers;

/// <summary>应用分钟统计。按分钟汇总的应用性能指标</summary>
[Menu(0, false)]
[MonitorsArea]
public class AppMinuteStatController : ProjectScopedReadOnlyEntityController<AppMinuteStat>
{
    private readonly HotAppService _hotApp;

    public AppMinuteStatController(HotAppService hotApp) => _hotApp = hotApp;

    /// <summary>高级搜索。按条件分页查询</summary>
    /// <param name="p">分页参数</param>
    /// <returns>实体列表</returns>
    protected override IEnumerable<AppMinuteStat> Search(Pager p)
    {
        var appId = p["appId"].ToInt(-1);
        var minError = p["minError"].ToInt(-1);

        var start = p["dtStart"].ToDateTime();
        var end = p["dtEnd"].ToDateTime();

        // 监控视图按最近5分钟查询，其余列表页未选时间时默认只查当天
        if (p["t"] != "dash") MonitorSearchHelper.ResolveDateRange(appId, -1, default, ref start, ref end);

        // 选了应用，没有选时间，按照统计日期升序
        if (appId >= 0 && start.Year < 2000 && p.Sort.IsNullOrEmpty())
        {
            p.Sort = __.StatTime;
            p.Desc = true;
            p.PageSize = 2 * 60 / 5;
        }
        // 选了应用和时间，按照接口调用次数降序
        else if (appId >= 0 && start.Year > 2000 && p.Sort.IsNullOrEmpty())
        {
            p.Sort = __.Total;
            p.Desc = true;
            p.PageSize = 24 * 60 / 5;
        }
        // 监控视图，没有选应用
        else if (appId < 0 && p["t"] == "dash")
        {
            // 最近一段时间，5~10分钟
            if (start.Year < 2000)
            {
                var time = DateTime.Now;
                var minute = time.Date.AddHours(time.Hour).AddMinutes(time.Minute / 5 * 5);
                start = minute.AddMinutes(-5);
            }

            p.OrderBy = $"{__.Errors} desc, {__.Total} desc";
            p.PageSize = 20;

            PageSetting.EnableNavbar = false;
            PageSetting.EnableAdd = false;
            PageSetting.EnableKey = false;
            PageSetting.EnableSelect = false;
        }

        p.RetrieveState = true;

        // 标记热门应用，缩短统计计算周期
        if (appId > 0) _hotApp.SetHotAppAsync(appId);

        var list = AppMinuteStat.Search(appId, minError, start, end, p["Q"], p);

        if (list.Count > 0 && appId >= 0)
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
                chart.SetY(["调用次数", "错误数"], "value");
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
                    Height = 400,
                };
                chart.SetX4Time(list2, __.StatTime);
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
        else if (list.Count > 0 && appId < 0 && p["t"] == "dash")
        {
            var list2 = new List<AppMinuteStat>();
            foreach (var item in list)
            {
                var st = list2.FirstOrDefault(e => e.AppId == item.AppId);
                if (st == null) list2.Add(st = new AppMinuteStat { AppId = item.AppId });

                st.Total += item.Total;
                st.Errors += item.Errors;
            }
            list2 = list2.OrderBy(e => e.Errors).ThenBy(e => e.Total).ToList();

            // 绘制柱状图
            var chart = AppMinuteStatChart.BuildDashboard(list2);

            ViewBag.Charts = new[] { chart };
        }

        var ar = ProjectScopeRules.FilterVisible(AppTracer.FindByID(appId));
        if (ar != null) ViewBag.Title = $"{ar}分钟统计";

        return list;
    }
}
