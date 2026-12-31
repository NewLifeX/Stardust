using Microsoft.AspNetCore.Mvc.Filters;
using NewLife;
using NewLife.Cube;
using NewLife.Cube.Charts;
using NewLife.Cube.ViewModels;
using NewLife.Web;
using Stardust.Data;
using Stardust.Data.Platform;
using XCode;
using XCode.Membership;
using static Stardust.Data.AppMeter;

namespace Stardust.Web.Areas.Registry.Controllers;

/// <summary>应用性能。按应用客户端维度展示性能指标面板（吞吐量/响应时间/错误率）</summary>
[RegistryArea]
[Menu(0, false)]
public class AppMeterController : RegistryEntityController<AppMeter>
{
    static AppMeterController()
    {
        ListFields.RemoveField("Id");

        {
            var df = ListFields.GetField("ClientId") as ListField;
            df.Url = "/Registry/AppMeter?appId={AppId}&clientId={ClientId}";
        }
        {
            var df = ListFields.GetField("Source") as ListField;
            df.Url = "/Registry/AppMeter?appId={AppId}&clientId={ClientId}&source={Source}";
        }
    }

    /// <summary>列表动作前判断是否需要总数。未指定应用时性能表全表计数会超时</summary>
    public override void OnActionExecuting(ActionExecutingContext filterContext)
    {
        base.OnActionExecuting(filterContext);

        if (GetRequest("appId").ToInt(-1) <= 0) PageSetting.EnableTotalCount = false;
    }

    /// <summary>高级搜索。按条件分页查询</summary>
    /// <param name="p">分页参数</param>
    /// <returns>实体列表</returns>
    protected override IEnumerable<AppMeter> Search(Pager p)
    {
        PageSetting.EnableAdd = false;

        var appId = p["appId"].ToInt(-1);
        var clientId = p["clientId"];
        var source = p["source"];

        // 应用在线多IP时，只取第一个
        if (!clientId.IsNullOrEmpty())
        {
            var idx = clientId.IndexOf(',');
            if (idx > 0) clientId = clientId[..idx];
        }

        var start = p["dtStart"].ToDateTime();
        var end = p["dtEnd"].ToDateTime();

        if (appId > 0)
        {
            // 最近24小时，但限制最大点数，避免短周期应用一次渲染上万行
            if (p.PageSize == 20 && appId > 0)
            {
                p.PageSize = 1440;

                // 默认查询最近24小时。如果指定了应用，还需要根据应用心跳间隔来调整
                var app = ProjectScopeRules.FilterVisible(App.FindById(appId));
                if (app != null)
                {
                    p.PageSize = Math.Min(24 * 3600 / app.EffectivePeriod, 1000);
                }
            }

            //// 自动客户端
            //if (clientId.IsNullOrEmpty())
            //{
            //    var clients = GetClientIds(appId);
            //    if (clients != null && clients.Count > 0) clientId = clients.FirstOrDefault(e => e.Key != "null").Key;
            //}

            PageSetting.EnableNavbar = false;

            if (start.Year < 2000)
            {
                start = DateTime.Today;
                p["dtStart"] = start.ToFullString();
            }
        }

        if (p.Sort.IsNullOrEmpty()) p.OrderBy = __.Id + " Desc";

        var list = AppMeter.Search(appId, clientId, source, start, end, p["Q"], p);

        // 如果没有clientId，则可能列表数据里面只有一个，选择它，便于展示图表
        if (list.Count > 0 && clientId.IsNullOrEmpty())
        {
            var cs = list.Where(e => !e.ClientId.IsNullOrEmpty()).Select(e => e.ClientId).Distinct().ToList();
            if (cs.Count == 1) clientId = cs[0];
        }

        if (list.Count > 0 && !clientId.IsNullOrEmpty())
        {
            // 绘制日期曲线图
            var app = ProjectScopeRules.FilterVisible(App.FindById(appId));
            if (appId >= 0 && app != null)
            {
                var list2 = list.OrderBy(e => e.Id).ToList();

                var charts = new List<ECharts>();

                // 内存与 CPU：MB 与百分比分开，CPU 走右轴并显示百分比提示
                var chart = new ECharts
                {
                    Title = new ChartTitle { Text = app.Name + "#" + clientId + " · 内存与 CPU" },
                    Height = 400,
                    Grid = new ChartGrid { Left = 8, Right = 8 },
                };
                chart.SetX4Time(list2, __.Time, e => (e.Time.Year > 2000 ? e.Time : e.CreateTime).ToFullString());
                chart.SetCompactTimeAxis();
                chart.SetY(["内存(M)", "CPU（%）"], "value");
                chart.AddDataZoom();
                chart.AddLineByField(list2, __.Memory, null, true);

                var line = chart.AddLineByField(list2, __.CpuUsage, null, true);
                line.YAxisIndex = 1;
                chart.AddLineByField(list2, __.HeapSize);

                chart.SetTooltip();
                chart.OptimizeValueAxes();
                charts.Add(chart);

                // 线程与连接：计数指标单独成图，避免与 MB / 百分比混轴
                var chart2 = new ECharts
                {
                    Title = new ChartTitle { Text = app.Name + "#" + clientId + " · 线程与连接" },
                    Height = 400,
                };
                chart2.SetX4Time(list2, __.Time, e => (e.Time.Year > 2000 ? e.Time : e.CreateTime).ToFullString());
                chart2.SetCompactTimeAxis();
                //chart.SetY("指标");
                chart2.SetY("数量", "value");
                chart2.AddDataZoom();
                chart2.AddByField(list2, __.Threads);
                chart2.AddByField(list2, __.AvailableThreads);
                chart2.AddByField(list2, __.PendingItems);
                chart2.AddByField(list2, __.CompletedItems);
                chart2.AddByField(list2, __.Handles);
                chart2.AddByField(list2, __.Connections);
                chart2.AddByField(list2, __.GCCount);

                chart2.SetTooltip();
                chart2.OptimizeValueAxes();
                charts.Add(chart2);

                ViewBag.Charts = charts.ToArray();
            }
        }

        return list;
    }
}
