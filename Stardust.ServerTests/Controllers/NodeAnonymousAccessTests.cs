using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using NewLife;
using NewLife.Security;
using NewLife.Web;
using Stardust.Data.Nodes;
using Stardust.Models;
using Stardust.Server;
using Xunit;

namespace ServerTest.Controllers;

/// <summary>节点心跳/升级临时免鉴权放行测试。全局开关打开后，令牌校验失败的节点可继续 Ping/Upgrade；关闭时仍拒绝</summary>
[Collection(StarTestServerCollection.Name)]
public class NodeAnonymousAccessTests : StarTestBase
{
    private static readonly DateTime RecentCompileTime = new(2026, 11, 29);

    public NodeAnonymousAccessTests(StarTestServer fixture) : base(fixture) { }

    /// <summary>测试节点，结束后清理</summary>
    private sealed class NodeScope : IDisposable
    {
        public Node Node { get; }

        public NodeScope(DateTime compileTime)
        {
            Node = new Node
            {
                Code = "anon-" + Guid.NewGuid().ToString("n")[..8],
                Name = "anon-node",
                ProductCode = "StarAgent",
                Runtime = "8.0.6",
                OSKind = OSKinds.Ubuntu,
                Architecture = "Arm64",
                Version = "1.0.0.1",
                CompileTime = compileTime,
                Enable = true,
            };
            Node.Insert();
        }

        public void Dispose()
        {
            try { NodeHistory.DeleteByNodeID(Node.ID); } catch (XCode.Exceptions.XSqlException) { }
            Node.Delete();
        }
    }

    private static String CreateExpiredToken(Node node)
    {
        var ss = StarServerSetting.Current.TokenSecret.Split(':', 2);
        var jwt = new JwtBuilder
        {
            Algorithm = ss[0],
            Secret = ss[1],
            Subject = node.Code,
            Id = "anon-" + Rand.NextString(8),
            Expire = DateTime.Now.AddMinutes(-5),
        };

        return jwt.Encode(new { kind = "access", sid = Rand.NextString(8), rexp = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 7200 });
    }

    private async Task<String> RequestAsync(String token, HttpMethod method, String path, Object body = null)
    {
        var client = _server.CreateClient();
        if (!token.IsNullOrEmpty()) client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var resp = body == null
            ? await client.GetAsync(path)
            : await client.PostAsync(path, JsonContent.Create(body));

        return await resp.Content.ReadAsStringAsync();
    }

    private static void AssertUnauthorized(String body)
    {
        using var doc = JsonDocument.Parse(body);
        Assert.True(doc.RootElement.TryGetProperty("code", out var code) && code.GetInt32() == 401, "应因令牌鉴权失败被拒绝：" + body);
    }

    private static void AssertSuccess(String body)
    {
        using var doc = JsonDocument.Parse(body);
        Assert.True(doc.RootElement.TryGetProperty("code", out var code) && code.GetInt32() == 0, "应通过鉴权并返回成功：" + body);
    }

    private static Boolean SetSwitch(Boolean value)
    {
        var old = StarServerSetting.Current.AllowAnonymousNodeAccess;
        StarServerSetting.Current.AllowAnonymousNodeAccess = value;
        return old;
    }

    [Fact(DisplayName = "临时放行开关关闭时：过期令牌的心跳与升级仍被拒绝，旧版本节点也不再例外")]
    public async Task SwitchOff_ExpiredToken_Rejected()
    {
        using var recent = new NodeScope(RecentCompileTime);
        using var old = new NodeScope(new DateTime(2025, 1, 1));
        var previous = SetSwitch(false);
        try
        {
            var token = CreateExpiredToken(recent.Node);

            AssertUnauthorized(await RequestAsync(token, HttpMethod.Get, "Node/Upgrade?channel=Release"));
            AssertUnauthorized(await RequestAsync(token, HttpMethod.Post, "Node/Ping", new { MachineName = recent.Node.MachineName, Macs = recent.Node.MACs }));

            // 原来的“编译时间早于 2025-08-26 直接匿名放行”已由全局开关取代
            AssertUnauthorized(await RequestAsync(CreateExpiredToken(old.Node), HttpMethod.Get, "Node/Upgrade?channel=Release"));
        }
        finally
        {
            StarServerSetting.Current.AllowAnonymousNodeAccess = previous;
        }
    }

    [Fact(DisplayName = "临时放行开关开启时：过期令牌节点可继续心跳与升级")]
    public async Task SwitchOn_ExpiredToken_Allowed()
    {
        using var scope = new NodeScope(RecentCompileTime);
        var previous = SetSwitch(true);
        try
        {
            var token = CreateExpiredToken(scope.Node);

            AssertSuccess(await RequestAsync(token, HttpMethod.Post, "Node/Ping", new { MachineName = scope.Node.MachineName, Macs = scope.Node.MACs }));
            AssertSuccess(await RequestAsync(token, HttpMethod.Get, "Node/Upgrade?channel=Release"));
        }
        finally
        {
            StarServerSetting.Current.AllowAnonymousNodeAccess = previous;
        }
    }

    [Fact(DisplayName = "临时放行开关开启时：无令牌、已禁用节点和未知节点仍被拒绝")]
    public async Task SwitchOn_MissingDisabledOrUnknownNode_Rejected()
    {
        using var scope = new NodeScope(RecentCompileTime);
        using var disabled = new NodeScope(RecentCompileTime);
        var previous = SetSwitch(true);
        try
        {
            AssertUnauthorized(await RequestAsync(null, HttpMethod.Get, "Node/Upgrade?channel=Release"));

            disabled.Node.Enable = false;
            disabled.Node.Update();
            AssertUnauthorized(await RequestAsync(CreateExpiredToken(disabled.Node), HttpMethod.Get, "Node/Upgrade?channel=Release"));

            var unknown = new Node { Code = "missing-" + Rand.NextString(6), CompileTime = RecentCompileTime, Enable = false };
            AssertUnauthorized(await RequestAsync(CreateExpiredToken(unknown), HttpMethod.Get, "Node/Upgrade?channel=Release"));
        }
        finally
        {
            StarServerSetting.Current.AllowAnonymousNodeAccess = previous;
        }
    }
}
