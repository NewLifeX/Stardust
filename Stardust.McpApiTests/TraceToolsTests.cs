using System.Text.Json;
using ModelContextProtocol.Client;
using Xunit;
using Xunit.Abstractions;

namespace Stardust.McpApiTests;

/// <summary>调用链 MCP 工具集成测试（2026-11-05 分表路由回归）。
/// 回归背景：远端 stardust_trace_detail 报 -32000 Invalid object name 'TraceData'——
/// TraceData/SampleData 是按天分表实体、没有基础表；单 DataId 的 Id.In(...) 会退化为等于，
/// XCode 能自动定位分片，只有「同一条 TraceId 关联多个 DataId」时才会裸查基础表。
/// 因此初始化器特意造了两个 DataId 共用一个 TraceId，本组用例锁三件事：
/// ① trace_id 入口能跨多个 DataId 返回完整片段；② data_id 入口可用；③ trace_search 默认 24h 窗口能查到当天数据。</summary>
[Collection(nameof(McpApiTestCollection))]
public class TraceToolsTests : McpSdkTestBase
{
    public TraceToolsTests(ITestOutputHelper output) : base(output) { }

    [Fact(DisplayName = "调用链-1：trace_detail 按 trace_id 返回多 DataId 的全部片段")]
    public async Task TraceDetail_ByTraceId_MultiDataIds()
    {
        var traceId = McpTestDataInitializer.TraceId;
        Assert.False(String.IsNullOrEmpty(traceId));

        await RunSdkAsync(McpTestDataInitializer.Tokens["mcpapi-full"], async client =>
        {
            var content = AssertOk(await client.CallToolAsync("stardust_trace_detail",
                new Dictionary<String, Object?> { ["trace_id"] = traceId }));
            var records = content.GetProperty("data").GetProperty("records");
            Assert.Equal(JsonValueKind.Array, records.ValueKind);
            Assert.True(records.GetArrayLength() >= 2,
                $"同一 TraceId 应返回两个 DataId 对应的片段，实际 {records.GetArrayLength()} 个（多值 Id In 分表路由回归）");
            Output.WriteLine($"✅ trace_detail 返回 {records.GetArrayLength()} 个片段");
        });
    }

    [Fact(DisplayName = "调用链-2：trace_detail 按 data_id 返回对应片段")]
    public async Task TraceDetail_ByDataId()
    {
        var dataId = McpTestDataInitializer.TraceDataId;
        await RunSdkAsync(McpTestDataInitializer.Tokens["mcpapi-full"], async client =>
        {
            var content = AssertOk(await client.CallToolAsync("stardust_trace_detail",
                new Dictionary<String, Object?> { ["data_id"] = dataId }));
            var records = content.GetProperty("data").GetProperty("records");
            Assert.True(records.GetArrayLength() >= 1,
                $"data_id={dataId} 应返回至少 1 个片段，实际 {records.GetArrayLength()} 个");
            Output.WriteLine($"✅ trace_detail(data_id) 返回 {records.GetArrayLength()} 个片段");
        });
    }

    [Fact(DisplayName = "调用链-3：trace_search 默认 24h 窗口能看到当天造数")]
    public async Task TraceSearch_DefaultWindow_SeesToday()
    {
        var appId = McpTestDataInitializer.AppId;
        await RunSdkAsync(McpTestDataInitializer.Tokens["mcpapi-full"], async client =>
        {
            var content = AssertOk(await client.CallToolAsync("stardust_trace_search",
                new Dictionary<String, Object?> { ["app_id"] = appId }));
            var records = content.GetProperty("data").GetProperty("records");
            Assert.True(records.GetArrayLength() >= 1,
                $"默认 24h 窗口应至少看到初始化器造的当天 TraceData，实际 {records.GetArrayLength()} 条（跨天分片回归）");
            Output.WriteLine($"✅ trace_search 默认窗口返回 {records.GetArrayLength()} 条");
        });
    }

    [Fact(DisplayName = "调用链-4：trace_search 按埋点名称精确过滤命中（ID 空间修复回归）")]
    public async Task TraceSearch_ByName_Hits()
    {
        // F-MON-MCP-01 回归：app_id 传注册应用编号，内部解析跟踪器 ID 查 TraceData；
        // 旧实现直接拿注册 App.Id 查（错空间）必然空手而归（212 实证 MindHub.Api 30≠19）
        var appId = McpTestDataInitializer.AppId;
        var name = McpTestDataInitializer.Prefix + "trace";
        await RunSdkAsync(McpTestDataInitializer.Tokens["mcpapi-full"], async client =>
        {
            var content = AssertOk(await client.CallToolAsync("stardust_trace_search",
                new Dictionary<String, Object?> { ["app_id"] = appId, ["name"] = name }));
            var records = content.GetProperty("data").GetProperty("records");
            Assert.True(records.GetArrayLength() >= 1,
                $"按埋点名 {name} 应至少命中初始化器造的 TraceData，实际 {records.GetArrayLength()} 条");
            Assert.Equal(name, records[0].GetProperty("Name").GetString());
            Assert.Equal((Int64)McpTestDataInitializer.TraceDataId, records[0].GetProperty("data_id").GetInt64());
            Output.WriteLine($"✅ trace_search(app_id+name) 命中 {records.GetArrayLength()} 条，data_id={records[0].GetProperty("data_id")}");
        });
    }

    [Fact(DisplayName = "调用链-5：trace_search 用 app_name 入口同样命中")]
    public async Task TraceSearch_ByAppName_Hits()
    {
        var appName = McpTestDataInitializer.Prefix + "app";
        await RunSdkAsync(McpTestDataInitializer.Tokens["mcpapi-full"], async client =>
        {
            var content = AssertOk(await client.CallToolAsync("stardust_trace_search",
                new Dictionary<String, Object?> { ["app_name"] = appName }));
            var records = content.GetProperty("data").GetProperty("records");
            Assert.True(records.GetArrayLength() >= 1,
                $"app_name={appName} 入口应同样命中当天造数，实际 {records.GetArrayLength()} 条");
            Output.WriteLine($"✅ trace_search(app_name) 返回 {records.GetArrayLength()} 条");
        });
    }

    [Fact(DisplayName = "埋点-1：trace_item_search 按关键字搜到埋点项并回填应用归属")]
    public async Task TraceItemSearch_ByKeyword_Hits()
    {
        var q = McpTestDataInitializer.Prefix + "item";
        await RunSdkAsync(McpTestDataInitializer.Tokens["mcpapi-full"], async client =>
        {
            var content = AssertOk(await client.CallToolAsync("stardust_trace_item_search",
                new Dictionary<String, Object?> { ["q"] = q }));
            var records = content.GetProperty("data").GetProperty("records");
            Assert.True(records.GetArrayLength() >= 1,
                $"关键字 {q} 应至少命中初始化器造的 TraceItem，实际 {records.GetArrayLength()} 项");
            var hit = records.EnumerateArray().FirstOrDefault(e => e.GetProperty("item_id").GetInt32() == McpTestDataInitializer.TraceItemId);
            Assert.True(hit.ValueKind == JsonValueKind.Object, "应命中初始化器造的埋点项");
            Assert.Equal(q + ".sso", hit.GetProperty("Name").GetString());
            Assert.Equal(McpTestDataInitializer.AppId, hit.GetProperty("app_id").GetInt32());
            Assert.False(String.IsNullOrEmpty(hit.GetProperty("app_name").GetString()), "应回填注册应用名");
            Output.WriteLine($"✅ trace_item_search({q}) 命中 {records.GetArrayLength()} 项，item_id={hit.GetProperty("item_id")} app={hit.GetProperty("app_name")}");
        });
    }
}
