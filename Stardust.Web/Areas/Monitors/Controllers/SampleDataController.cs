using Microsoft.AspNetCore.Mvc.Filters;
using NewLife;
using NewLife.Cube;
using NewLife.Cube.ViewModels;
using NewLife.Web;
using Stardust.Data.Monitors;
using Stardust.Data.Platform;
using XCode;
using XCode.Membership;

namespace Stardust.Web.Areas.Monitors.Controllers;

/// <summary>采样数据。按采样率保留的链路明细</summary>
[Menu(0, false)]
[MonitorsArea]
public class SampleDataController : ProjectScopedReadOnlyEntityController<SampleData>
{
    static SampleDataController()
    {
        ListFields.RemoveField("Id", "DataId", "ItemId", "SpanId", "ParentId", "EndTime", "End");
        ListFields.AddListField("Tag", "CreateIP");

        {
            var df = ListFields.AddListField("AppName", "Name");
            df.Header = "应用";
            df.Text = "{AppName}";
            df.Title = "应用监控图表";
            df.Url = "/Monitors/appDayStat?monitorId={AppId}";
        }
        //{
        //    var df = ListFields.AddListField("Name", "Success");
        //    df.Header = "操作名";
        //    df.DisplayName = "{Name}";
        //    df.Title = "{Tag}";
        //    df.Url = "traceDayStat?appId={AppId}&itemId={ItemId}";
        //}
        {
            var df = ListFields.GetField("Name") as ListField;
            df.Header = "操作名";
            df.Text = "{Name}";
            df.Title = "{Tag}";
            df.Url = "/Monitors/traceDayStat?appId={AppId}&itemId={ItemId}";
        }
        //ListFields.TraceUrl();
        {
            var df = ListFields.GetField("TraceId") as ListField;
            df.GetValue = _ => L.T("追踪"); // ui
            df.Url = "/trace?id={TraceId}";
        }
    }

    protected override FieldCollection OnGetFields(ViewKinds kind, Object model)
    {
        var fields = base.OnGetFields(kind, model);

        if (kind == ViewKinds.List)
        {
            var appId = GetRequest("appId").ToInt(-1);
            if (appId > 0) fields.RemoveField("AppName");

            var itemId = GetRequest("itemId").ToInt(-1);
            if (itemId > 0) fields.RemoveField("ItemName", "Name");
        }

        return fields;
    }

    /// <summary>列表动作前判断是否需要总数。无筛选条件时采样分表极大，Select Count 会超时</summary>
    public override void OnActionExecuting(ActionExecutingContext filterContext)
    {
        base.OnActionExecuting(filterContext);

        var filtered = GetRequest("dataId").ToLong(-1) > 0
            || !GetRequest("traceId").IsNullOrEmpty()
            || GetRequest("appId").ToInt(-1) > 0
            || GetRequest("itemId").ToInt(-1) > 0
            || !GetRequest("Q").IsNullOrEmpty();
        if (!filtered) PageSetting.EnableTotalCount = false;
    }

    /// <summary>高级搜索。按条件分页查询</summary>
    /// <param name="p">分页参数</param>
    /// <returns>实体列表</returns>
    protected override IEnumerable<SampleData> Search(Pager p)
    {
        var dataId = p["dataId"].ToLong(-1);
        var traceId = p["traceId"];
        var appId = p["appId"].ToInt(-1);
        var itemId = p["itemId"].ToInt(-1);
        var success = p["success"]?.ToBoolean();

        // 指定追踪标识后，分页500
        if (!traceId.IsNullOrEmpty())
        {
            if (p.PageSize == 20) p.PageSize = 500;
        }
        if (p.Sort.IsNullOrEmpty()) p.OrderBy = SampleData.__.Id + " Desc";

        var start = DateTime.Today.AddDays(-30);
        var end = DateTime.Today;

        // 下钻查询
        if (dataId < 0 && appId > 0)
        {
            var kind = p["kind"];
            var date = p["date"].ToDateTime();
            var time = p["time"].ToDateTime();
            if (time.Year < 2000) time = date;

            return SampleData.Search(appId, itemId, success, kind, time, p["Q"], p);
        }

        return SampleData.Search(dataId, traceId, itemId, success, start, end, p["Q"], p);
    }

    protected override SampleData Find(Object key)
    {
        //var entity = base.Find(key);
        //var entity = SampleData.FindById(key.ToLong());
        var entity = SampleData.FindByKeyForEdit(key);
        if (entity != null) return entity;

        var entity2 = ProjectScopeRules.FilterVisible(SampleData2.FindById(key.ToLong()));
        if (entity2 != null)
        {
            entity = new SampleData();
            entity.CopyFrom(entity2, false, false);
            return entity;
        }

        throw new Exception(L.T("Data [{0}] not found.", key));
    }
}
