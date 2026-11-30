using System.Text.Json;
using NewLife;
using NewLife.Data;
using Stardust.Data;
using Stardust.Data.Monitors;
using XCode;

using Stardust.Data.Platform;
namespace Stardust.Mcp.Tools.Trace;

public class TraceSearchTool : McpToolBase
{
    public override String Name => "stardust_trace_search";
    public override String Description => "Search trace summaries for one application (app_id or app_name). Filter by item_id or exact name. Optional min_cost milliseconds and error_only. Paged. Returns data_id for stardust_trace_detail.";
    public override McpRiskLevel Risk => McpRiskLevel.L0;
    public override String ScopeDomain => "monitor";

    public override JsonElement InputSchema => JsonSerializer.SerializeToElement(new
    {
        type = "object",
        properties = new
        {
            app_id = new { type = "integer", description = "注册应用编号，与 app_name 二选一" },
            app_name = new { type = "string", description = "应用名，如 MindHub.Api，与 app_id 二选一" },
            item_id = new { type = "integer", description = "埋点项编号（来自 stardust_trace_item_search）" },
            name = new { type = "string", description = "埋点名称，精确匹配，如 sys.sso.http.callback" },
            min_cost = new { type = "integer", description = "最小耗时毫秒" },
            error_only = new { type = "boolean", description = "只看错误" },
            since = new { type = "string", description = "时间窗，如 -24h 或 ISO 时间，默认最近24小时" },
            page_size = new { type = "integer", description = "每页条数，默认20，最大100" },
        },
    });

    public override Task<Object> InvokeAsync(JsonElement args, McpContext ctx)
    {
        var app = McpGuard.FindApp(ctx, GetInt32(args, "app_id"), GetString(args, "app_name"));
        var itemId = GetInt32(args, "item_id");
        var name = GetString(args, "name");
        var min = GetInt32(args, "min_cost");
        var errorOnly = GetBoolean(args, "error_only");
        var since = Since(args).Date;
        // F-MON-MCP-01（2026-11-30）：TraceData.AppId 是跟踪器 AppTracer.ID 空间，不是注册应用 App.ID。
        // 旧实现直接拿 app.Id 查，搜不到数据（212 实证：MindHub.Api 注册App=30、跟踪器=19）。
        // 先把注册应用解析为其全部跟踪器，再逐跟踪器逐天查询（TraceData 按天分片，跨天需逐日）。
        // 注意：TraceData/TraceItem 不能进 ProjectScopeRules.FilterVisible——EnsureAppIds 物化的是注册应用 ID，
        // 非管理员 scope 会把跟踪器 ID 全部误杀；项目隔离由「注册应用→跟踪器白名单」闭环保证。
        var trackers = AppTracer.FindAllByAppId(app.Id);
        if (trackers.Count == 0) throw new McpException(-32003, $"应用 {app.Name} 还没有监控跟踪器，无追踪数据。");

        var list = new List<TraceData>();
        for (var date = since; date <= DateTime.Today; date = date.AddDays(1))
        {
            foreach (var tracker in trackers)
            {
                var items = TraceData.Search(tracker.ID, itemId, null, name, null, errorOnly ? 1 : -1, false, date, date, null, null);
                if (items.Count > 0) list.AddRange(items);
            }
        }
        var rows = list.Where(e => e.Cost >= min)
            .OrderByDescending(e => e.Cost).Take(PageSize(args))
            .Select(e => new { data_id = e.Id, e.Name, item_id = e.ItemId, e.Cost, e.Errors, e.Total, start_time = e.StartTime, client = e.ClientId, node_id = e.NodeId }).ToArray();
        return Task.FromResult<Object>(McpResult.Ok($"{app.Name} 调用 {rows.Length} 条", new { records = rows }, ["stardust_trace_detail"]));
    }
}

public class TraceItemSearchTool : McpToolBase
{
    public override String Name => "stardust_trace_item_search";
    public override String Description => "Search trace items (instrumentation names, e.g. an API path or rpc name) by keyword within the token's project, optionally limited to one app. Returns item_id, name, kind, totals and owner app. Feed item_id or app_id into stardust_trace_search.";
    public override McpRiskLevel Risk => McpRiskLevel.L0;
    public override String ScopeDomain => "monitor";

    public override JsonElement InputSchema => JsonSerializer.SerializeToElement(new
    {
        type = "object",
        properties = new
        {
            q = new { type = "string", description = "埋点名称关键字，模糊匹配，如 sso" },
            app_id = new { type = "integer", description = "可选，限定注册应用编号" },
            app_name = new { type = "string", description = "可选，限定应用名，如 MindHub.Api" },
            kind = new { type = "string", description = "可选，埋点类别，如 api/sql/http" },
            page_size = new { type = "integer", description = "每页条数，默认20，最大100" },
        },
        required = new[] { "q" },
    });

    public override Task<Object> InvokeAsync(JsonElement args, McpContext ctx)
    {
        McpGuard.NeedProject(ctx);
        var q = GetString(args, "q");
        if (q.IsNullOrEmpty()) throw new McpException(-32602, "请传 q（埋点名称关键字）。");
        var kind = GetString(args, "kind");

        // 项目隔离：白名单=项目内注册应用 → 各自跟踪器（TraceItem.AppId=跟踪器 AppTracer.ID）。
        // 禁用 AppTracer.ProjectId 过滤：其与注册应用归属双轨可能不同步（2026-11-16 实证）。
        IEnumerable<App> apps;
        if (GetInt32(args, "app_id") > 0 || !GetString(args, "app_name").IsNullOrEmpty())
            apps = [McpGuard.FindApp(ctx, GetInt32(args, "app_id"), GetString(args, "app_name"))];
        else
            apps = App.FindAllByProjectId(ctx.ProjectId);

        var appById = apps.ToDictionary(e => e.Id);
        var trackerToApp = new Dictionary<Int32, Int32>();
        foreach (var a in appById.Values)
        {
            foreach (var tr in AppTracer.FindAllByAppId(a.Id))
                trackerToApp[tr.ID] = a.Id;
        }
        if (trackerToApp.Count == 0)
            return Task.FromResult<Object>(McpResult.Ok($"项目 {ctx.ProjectId} 内没有应用的监控跟踪器，无埋点项", new { records = Array.Empty<Object>() }));

        var page = new PageParameter { PageIndex = Page(args), PageSize = PageSize(args), OrderBy = TraceItem._.Total.Desc() };
        var exp = TraceItem._.AppId.In(trackerToApp.Keys) & TraceItem._.Name.Contains(q);
        if (!kind.IsNullOrEmpty()) exp &= TraceItem._.Kind == kind;
        var items = TraceItem.FindAll(exp, page);

        var rows = items.Select(e => new
        {
            item_id = e.Id,
            e.Name,
            display_name = e.DisplayName,
            e.Kind,
            tracer_id = e.AppId,
            app_id = trackerToApp.TryGetValue(e.AppId, out var aid) ? aid : 0,
            app_name = trackerToApp.TryGetValue(e.AppId, out var aid2) && appById.TryGetValue(aid2, out var a2) ? a2.Name : null,
            e.Total,
            e.Enable,
        }).ToArray();
        return Task.FromResult<Object>(McpResult.Ok($"埋点 {rows.Length} 项（共 {page.TotalCount}）", new { records = rows }, ["stardust_trace_search", "stardust_trace_detail"], pagination: McpResult.Paged((Int32)page.TotalCount, Page(args), PageSize(args))));
    }
}

public class TraceDetailTool : McpToolBase
{
    public override String Name => "stardust_trace_detail";
    public override String Description => "Read one trace waterfall by trace_id or data_id, including spans, cost and errors.";
    public override McpRiskLevel Risk => McpRiskLevel.L0;
    public override String ScopeDomain => "monitor";

    public override JsonElement InputSchema => JsonSerializer.SerializeToElement(new
    {
        type = "object",
        properties = new
        {
            data_id = new { type = "integer", description = "采样数据编号，与 trace_id 二选一" },
            trace_id = new { type = "string", description = "链路追踪Id，与 data_id 二选一" },
        },
    });

    public override Task<Object> InvokeAsync(JsonElement args, McpContext ctx)
    {
        McpGuard.NeedProject(ctx);
        var id = GetInt64(args, "data_id");
        var traceId = GetString(args, "trace_id");
        if (id <= 0 && traceId.IsNullOrEmpty()) throw new McpException(-32602, "请传 data_id 或 trace_id。");

        // SampleData/TraceData 按天分表（SQLite 下按天分库），都没有基础表。
        // 采样查询走 Biz.Search 的 AutoShard 逐分片扫描（与 Web 调用链页一致，覆盖最近30天），避免裸查基础表。
        var start = DateTime.Today.AddDays(-30);
        var end = DateTime.Today;
        var samples = SampleData.Search(id, traceId, null, start, end, new PageParameter { PageIndex = 1, PageSize = 10_000 });

        // 项目隔离：SampleData 本身无 AppId，需经 DataId 反查归属；TraceData 同样按天分表，复用实体 Biz 层的分片感知查询。
        // F-MON-MCP-01（2026-11-30）：TraceData.AppId 是跟踪器 AppTracer.ID 空间，不能直接对注册应用集合比对
        // （212 实证：工单系统跟踪器=19 不在注册应用集合，链路会被误杀），需经 AppTracer 映射回注册应用再判项目归属。
        // projectAppIds 走 FilterVisible 接数据权限（App 是注册空间，语义正确）；TraceData 不能包（同上铁律）。
        var projectAppIds = ProjectScopeRules.FilterVisible(App.FindAllByProjectId(ctx.ProjectId)).Select(e => e.Id).ToHashSet();
        var dataIds = samples.Select(e => e.DataId).Distinct().ToArray();
        var appIdByDataId = TraceData.FindAllByIds(dataIds).ToDictionary(e => e.Id, e => e.AppId);
        var tracerAppIds = AppTracer.FindAll(AppTracer._.ID.In(appIdByDataId.Values.Distinct().ToArray())).ToDictionary(e => e.ID, e => e.AppId);
        var filtered = samples.Where(e =>
            appIdByDataId.TryGetValue(e.DataId, out var tracerId) &&
            tracerAppIds.TryGetValue(tracerId, out var regAppId) &&
            projectAppIds.Contains(regAppId)).ToList();
        if (filtered.Count == 0) throw new McpException(-32003, "未找到该调用链，或它不属于当前令牌绑定的项目。");

        var rows = filtered.OrderBy(e => e.StartTime).Take(100)
            .Select(e => new { e.SpanId, e.ParentId, e.Cost, e.Success, error = e.Error, tag = e.Tag }).ToArray();
        return Task.FromResult<Object>(McpResult.Ok($"调用链片段 {rows.Length} 个", new { records = rows }));
    }
}
