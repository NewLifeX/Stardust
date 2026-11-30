using System.Text.Json;
using Stardust.Data.Deployment;
using Stardust.Models;
using Stardust.WebApiTests.Fixtures;
using Xunit;
using Xunit.Abstractions;

namespace Stardust.WebApiTests.Deployment;

/// <summary>
/// AppDeploy「发布参数」编辑链路契约（HTTP 集成式，2026-11-18）。
/// 背景：前端部署集编辑抽屉（StardustLayout2/DeployEditDrawer.vue）此前只有编译参数（仓库/编译/打包），
/// 发布参数（启动文件/启动参数/工作目录/执行用户/环境变量/内存/模式/优先级/多实例/自动停止/检测变动/健康检查）
/// 不可编辑——这些字段正是部署节点未填时继承的默认值（应用节点.Biz.cs BuildDeployInfo 节点回退部署集值）。
/// 契约三条（前端 deploy.logic.ts PUT 体的前提，此处用真实 HTTP 管道锁定）：
/// ① 详情投影（DetailFields∪EditFormFields）必须带发布参数键与值，前端才能回显；
/// ② PUT 提交发布参数键经 GetSubmittedFields→SyncSubmitted 落库（部分更新语义）；
/// ③ PUT 体**缺键**的字段保持库值不动——repoUserName/userName 后端全视图脱敏不回显，
///    前端「留空不修改」=缺键提交，若后端把缺键当清空就会清库（回归锁）。
/// userName 明文断言两型兼容：键级缺席（meta 已裁剪）或键在值 null（掩码层）均算过，出现明文即红。
/// </summary>
[Collection(WebApiCollection.Name)]
public class AppDeployPublishParamsApiTests
{
    private readonly ApiClient _api;

    public AppDeployPublishParamsApiTests(WebApiTestFactory factory, ITestOutputHelper output) =>
        _api = new(factory, output);

    private static AppDeploy SeedDeploy(String name)
    {
        var e = new AppDeploy
        {
            Name = name, AppId = 42, ProjectId = 0, Category = "unit", Enable = true,
            RepoUserName = "ru-" + name,
            UserName = "un-" + name,
            FileName = "dotnet",
            Arguments = "App.dll --urls=http://0.0.0.0:9001",
            WorkingDirectory = "apps/" + name,
            Environments = "K1=V1;K2=V2",
            MaxMemory = 512,
            Mode = (DeployMode)11,               // 影子模式
            Priority = (ProcessPriority)2,       // 高
            AllowMultiple = true,
            AutoStop = true,
            ReloadOnChange = true,
            HealthCheck = "http://localhost:9001/health",
            LogDirectory = "logs/" + name,
            LogFilePattern = "app-*.log",
            UpdateUserId = 1,
            UpdateIP = "10.188.82.141",
        };
        e.Insert();
        return e;
    }

    /// <summary>GET 详情面读回（服务端按主键加载，回包=字段集合投影）。</summary>
    private async Task<JsonElement> DetailAsync(Int32 id)
    {
        var api = await _api.GetJsonAsync($"Deployment/AppDeploy/{id}");
        Assert.Equal(0, api.Code);
        Assert.Equal(JsonValueKind.Object, api.Data.ValueKind);
        return api.Data;
    }

    /// <summary>userName/repoUserName 明文禁止出现在详情：键级缺席或键在值 null 都算脱敏达标。</summary>
    private static void AssertMaskedOrAbsent(JsonElement data, String key, String plain, String ctx)
    {
        if (!data.TryGetProperty(key, out var v)) return;
        Assert.True(v.ValueKind == JsonValueKind.Null,
            $"{ctx}: 详情 JSON '{key}' 值未脱敏（期望 null/缺席，实际 {v.ValueKind}:{v}，明文应为 {plain}）");
    }

    [Fact(DisplayName = "AppDeploy 详情投影含发布参数键与值；userName/repoUserName 不得出现明文")]
    public async Task Detail_Should_Carry_PublishParams_And_Mask_UserNames()
    {
        var tag = "appub-" + Guid.NewGuid().ToString("N")[..8];
        var e = SeedDeploy(tag + "-d1");
        try
        {
            var data = await DetailAsync(e.Id);

            Assert.Equal("dotnet", data.GetProperty("fileName").GetString());
            Assert.Equal("App.dll --urls=http://0.0.0.0:9001", data.GetProperty("arguments").GetString());
            Assert.Equal("apps/" + e.Name, data.GetProperty("workingDirectory").GetString());
            Assert.Equal("K1=V1;K2=V2", data.GetProperty("environments").GetString());
            Assert.Equal(512, data.GetProperty("maxMemory").GetInt32());
            Assert.Equal(11, data.GetProperty("mode").GetInt32());
            Assert.Equal(2, data.GetProperty("priority").GetInt32());
            Assert.True(data.GetProperty("allowMultiple").GetBoolean());
            Assert.True(data.GetProperty("autoStop").GetBoolean());
            Assert.True(data.GetProperty("reloadOnChange").GetBoolean());
            Assert.Equal("http://localhost:9001/health", data.GetProperty("healthCheck").GetString());
            Assert.Equal("logs/" + e.Name, data.GetProperty("logDirectory").GetString());
            Assert.Equal("app-*.log", data.GetProperty("logFilePattern").GetString());

            AssertMaskedOrAbsent(data, "userName", "un-" + e.Name, "详情");
            AssertMaskedOrAbsent(data, "repoUserName", "ru-" + e.Name, "详情");
        }
        finally { e.Delete(); }
    }

    [Fact(DisplayName = "AppDeploy PUT 发布参数真实落库，详情读回新值")]
    public async Task Put_PublishParams_Should_Persist()
    {
        var tag = "appub-" + Guid.NewGuid().ToString("N")[..8];
        var e = SeedDeploy(tag + "-d2");
        try
        {
            var api = await _api.PutApiAsync<JsonElement>($"Deployment/AppDeploy/{e.Id}", new
            {
                fileName = "App2.exe",
                arguments = "-p 9002",
                workingDirectory = "apps/renamed",
                environments = "K=V9",
                maxMemory = 1024,
                mode = 10,
                priority = 1,
                allowMultiple = false,
                autoStop = false,
                reloadOnChange = false,
                healthCheck = "http://localhost:9002/health",
                logDirectory = "logs/renamed",
                logFilePattern = "*.log",
            });
            Assert.Equal(0, api.Code);

            var data = await DetailAsync(e.Id);
            Assert.Equal("App2.exe", data.GetProperty("fileName").GetString());
            Assert.Equal("-p 9002", data.GetProperty("arguments").GetString());
            Assert.Equal("apps/renamed", data.GetProperty("workingDirectory").GetString());
            Assert.Equal("K=V9", data.GetProperty("environments").GetString());
            Assert.Equal(1024, data.GetProperty("maxMemory").GetInt32());
            Assert.Equal(10, data.GetProperty("mode").GetInt32());
            Assert.Equal(1, data.GetProperty("priority").GetInt32());
            Assert.False(data.GetProperty("allowMultiple").GetBoolean());
            Assert.False(data.GetProperty("autoStop").GetBoolean());
            Assert.False(data.GetProperty("reloadOnChange").GetBoolean());
            Assert.Equal("http://localhost:9002/health", data.GetProperty("healthCheck").GetString());
            Assert.Equal("logs/renamed", data.GetProperty("logDirectory").GetString());
        }
        finally { e.Delete(); }
    }

    [Fact(DisplayName = "AppDeploy PUT 缺键字段不清库值（脱敏字段留空不修改=缺键提交），提交新 userName 才更新")]
    public async Task Put_OmittedKeys_Should_Keep_StoredValues()
    {
        var tag = "appub-" + Guid.NewGuid().ToString("N")[..8];
        var e = SeedDeploy(tag + "-d3");
        try
        {
            // 前端 deployPutBody 契约形态：repoUserName/userName 留空=键缺席（连 repoPassword 一起不提交）
            var api = await _api.PutApiAsync<JsonElement>($"Deployment/AppDeploy/{e.Id}", new
            {
                name = e.Name,
                enable = true,
                fileName = "dotnet",
            });
            Assert.Equal(0, api.Code);

            // 直查库（绕开实体缓存）核对脱敏字段的落盘值
            var row = AppDeploy.Find(AppDeploy._.Id == e.Id);
            Assert.NotNull(row);
            Assert.Equal("ru-" + e.Name, row.RepoUserName);
            Assert.Equal("un-" + e.Name, row.UserName);

            // 提交新 userName（前端表单输入新值的唯一路径）→ 落库
            var api2 = await _api.PutApiAsync<JsonElement>($"Deployment/AppDeploy/{e.Id}", new { userName = "svc-new" });
            Assert.Equal(0, api2.Code);
            var row2 = AppDeploy.Find(AppDeploy._.Id == e.Id);
            Assert.NotNull(row2);
            Assert.Equal("svc-new", row2.UserName);
        }
        finally { e.Delete(); }
    }
}
