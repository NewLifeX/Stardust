using NewLife;
using NewLife.Cube;
using NewLife.Cube.Charts;
using NewLife.Web;
using Stardust.Data.Nodes;
using Stardust.Data.Platform;
using XCode;
using static Stardust.Data.Nodes.RedisData;

namespace Stardust.Web.Areas.Redis.Controllers;

/// <summary>Redis 数据。浏览监控实例中的键值数据</summary>
[Menu(40, false)]
[RedisArea]
public class RedisDataController : ProjectScopedReadOnlyEntityController<RedisData>
{
    static RedisDataController()
    {
        ListFields.RemoveField("Id");
        ListFields.RemoveField("TopCommand");
    }

    /// <summary>高级搜索。按条件分页查询</summary>
    /// <param name="p">分页参数</param>
    /// <returns>实体列表</returns>
    protected override IEnumerable<RedisData> Search(Pager p)
    {
        PageSetting.EnableAdd = false;

        var redisId = p["redisId"].ToInt(-1);

        var start = p["dtStart"].ToDateTime();
        var end = p["dtEnd"].ToDateTime();

        if (redisId > 0)
        {
            // 最近10小时
            if (p.PageSize == 20 && redisId > 0) p.PageSize = 24 * 60;

            PageSetting.EnableNavbar = false;
        }

        if (p.Sort.IsNullOrEmpty()) p.OrderBy = __.Id + " Desc";

        var list = RedisData.Search(redisId, start, end, p["Q"], p);

        if (list.Count > 0)
        {
            // 绘制日期曲线图
            var node = ProjectScopeRules.FilterVisible(RedisNode.FindById(redisId));
            if (redisId >= 0 && node != null)
            {
                var list2 = list.OrderBy(e => e.Id).ToList();

                var chart = new ECharts
                {
                    Title = new ChartTitle { Text = node.Name },
                    Height = 400,
                };
                chart.SetX(list2, __.CreateTime);
                chart.SetY("指标");
                chart.AddDataZoom();

                chart.AddLineByField(list2, __.Speed, null, true);
                chart.AddByField(list2, __.InputKbps);
                chart.AddByField(list2, __.OutputKbps);
                chart.AddByField(list2, __.ConnectedClients);
                chart.AddByField(list2, __.UsedMemory);
                chart.AddByField(list2, __.Keys);
                chart.SetTooltip();
                ViewBag.Charts = new[] { chart };
            }
        }

        return list;
    }
}
