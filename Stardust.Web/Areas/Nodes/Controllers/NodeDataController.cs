using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using NewLife;
using NewLife.Cube;
using NewLife.Cube.Charts;
using NewLife.Cube.Extensions;
using NewLife.Web;
using Stardust.Data.Nodes;
using Stardust.Data.Platform;
using XCode;
using static Stardust.Data.Nodes.NodeData;

namespace Stardust.Web.Areas.Nodes.Controllers;

/// <summary>节点数据。查看节点上报的详细性能数据（CPU/内存/磁盘/网络），支持时序图表展示</summary>
[Menu(60, false)]
[NodesArea]
public class NodeDataController : NodesEntityController<NodeData>
{
    static NodeDataController()
    {
        ListFields.RemoveField("Id", "*Latency", "*LossRate");
        ListFields.LocalizedTraceUrl();
    }

    /// <summary>列表动作前判断是否需要总数。未指定节点且无时间区间时全表计数很慢</summary>
    public override void OnActionExecuting(ActionExecutingContext filterContext)
    {
        base.OnActionExecuting(filterContext);

        var filtered = GetRequest("nodeId").ToInt(-1) > 0 || GetRequest("dtStart").ToDateTime().Year > 2000;
        if (!filtered) PageSetting.EnableTotalCount = false;
    }

    /// <summary>高级搜索。按条件分页查询</summary>
    /// <param name="p">分页参数</param>
    /// <returns>实体列表</returns>
    protected override IEnumerable<NodeData> Search(Pager p)
    {
        PageSetting.EnableAdd = false;

        var nodeId = p["nodeId"].ToInt(-1);

        var start = p["dtStart"].ToDateTime();
        var end = p["dtEnd"].ToDateTime();

        if (nodeId > 0)
        {
            // 最近10小时
            if (p.PageSize == 20 && nodeId > 0)
            {
                // 默认查询最近24小时，但限制最大点数，避免高频心跳节点一次渲染上万行
                p.PageSize = 1440;

                // 默认查询最近24小时。如果指定了应用，还需要根据节点心跳间隔来调整
                var node = ProjectScopeRules.FilterVisible(Node.FindByID(nodeId));
                if (node != null && node.Period > 0)
                {
                    p.PageSize = Math.Min(24 * 3600 / node.Period, 1000);
                }
            }

            PageSetting.EnableNavbar = false;

            //if (start.Year < 2000)
            //{
            //    start = DateTime.Today;
            //    p["dtStart"] = start.ToFullString();
            //}
        }

        if (p.Sort.IsNullOrEmpty()) p.OrderBy = __.Id + " Desc";

        return NodeData.Search(nodeId, start, end, p["Q"], p);
    }

    protected override ActionResult IndexView(Pager p)
    {
        var result = base.IndexView(p);

        if (result is ViewResult rs && rs.Model is IList<NodeData> list && list.Count > 0)
        {
            var nodeId = p["nodeId"].ToInt(-1);

            // 绘制日期曲线图
            var node = ProjectScopeRules.FilterVisible(Node.FindByID(nodeId));
            if (nodeId >= 0 && node != null)
            {
                var list2 = list.OrderBy(e => e.LocalTime).ToList();

                var chart = new ECharts
                {
                    Title = new ChartTitle { Text = node.Name },
                    Height = 400,
                    Grid = new ChartGrid { Left = 8, Right = 8 },
                };
                chart.SetX(list2, __.LocalTime);
                //chart.SetY("指标");
                chart.YAxis = [
                    new YAxis{ Name = "指标", Type = "value" },
                    new YAxis{ Name = "网络", Type = "value" }
                ];
                chart.AddDataZoom();
                // 系统负载是负载值/队列长度，不是百分比，不能乘 100
                chart.AddLineByField(list2, __.SystemLoad, e => Math.Round(e.SystemLoad, 2), true);
                chart.AddLineByField(list2, __.CpuRate, e => Math.Round(e.CpuRate * 100), true);

                var series = chart.Add(list2, __.AvailableMemory, "line", e => node.Memory == 0 ? 0 : (100 - ((e.FreeMemory > 0 ? e.FreeMemory : e.AvailableMemory) * 100 / node.Memory)));
                series.Name = L.T("已用内存"); // ui
                series = chart.Add(list2, __.AvailableFreeSpace, "line", e => node.TotalSize == 0 ? 0 : (100 - (e.AvailableFreeSpace * 100 / node.TotalSize)));
                series.Name = L.T("已用磁盘"); // ui

                chart.AddLineByField(list2, __.DiskIOPS);
                chart.AddLineByField(list2, __.DiskActiveTime, e => Math.Round(e.DiskActiveTime * 100));

                if (list2.Any(e => e.Temperature > 0))
                    chart.AddLineByField(list2, __.Temperature, e => Math.Round(e.Temperature, 2), true);
                if (list2.Any(e => e.Battery > 0))
                    chart.AddLineByField(list2, __.Battery, e => Math.Round(e.Battery * 100), true);

                if (list2.Any(e => e.UplinkSpeed > 0))
                {
                    var line = chart.Add(list2, __.UplinkSpeed, "line", e => e.UplinkSpeed / 1000);
                    line.Name = "网络上行";
                    line.YAxisIndex = 1;
                }
                if (list2.Any(e => e.DownlinkSpeed > 0))
                {
                    var line = chart.Add(list2, __.DownlinkSpeed, "line", e => e.DownlinkSpeed / 1000);
                    line.Name = "网络下行";
                    line.YAxisIndex = 1;
                }

                if (list2.Any(e => e.TcpConnections > 0))
                {
                    var line = chart.AddByField(list2, __.TcpConnections);
                    line.YAxisIndex = 1;
                }
                //if (list2.Any(e => e.TcpTimeWait > 0))
                //{
                //    var line = chart.Add(list2, _.TcpTimeWait);
                //    line.YAxisIndex = 1;
                //}
                //if (list2.Any(e => e.TcpCloseWait > 0))
                //{
                //    var line = chart.Add(list2, _.TcpCloseWait);
                //    line.YAxisIndex = 1;
                //}

                chart.AddLineByField(list2, __.IntranetScore, e => Math.Round(e.IntranetScore * 100));
                chart.AddLineByField(list2, __.InternetScore, e => Math.Round(e.InternetScore * 100));

                //chart.Add(list2, _.Offset);
                chart.SetTooltip();
                ViewBag.Charts = new[] { chart };
            }
        }

        return result;
    }
}
