using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using NewLife;
using NewLife.Remoting.Models;
using NewLife.Security;
using NewLife.Web;
using Stardust.Data;
using Stardust.Data.Nodes;
using Stardust.Models;
using Stardust.Server;
using Stardust.Server.Services;
using Xunit;

namespace ServerTest.Controllers;

/// <summary>节点心跳/升级/长连接临时免鉴权放行测试。全局开关打开后，令牌校验失败的节点可继续 Ping/Upgrade/Notify；关闭时仍拒绝</summary>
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
            foreach (var online in NodeOnline.FindAllByNodeId(Node.ID)) online.Delete();
            NodeCommand.DeleteByNodeID(Node.ID);
            try { NodeHistory.DeleteByNodeID(Node.ID); } catch (XCode.Exceptions.XSqlException) { }
            Node.Delete();
        }
    }

    private static String CreateExpiredToken(Node node, String kind = "access", String secret = null)
    {
        var ss = StarServerSetting.Current.TokenSecret.Split(':', 2);
        var jwt = new JwtBuilder
        {
            Algorithm = ss[0],
            Secret = secret ?? ss[1],
            Subject = node.Code,
            Id = "anon-" + Rand.NextString(8),
            Expire = DateTime.Now.AddMinutes(-5),
        };

        return jwt.Encode(new { kind, sid = Rand.NextString(8), rexp = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 7200 });
    }

    private static String CreateNearExpiryToken(Node node)
    {
        var ss = StarServerSetting.Current.TokenSecret.Split(':', 2);
        var jwt = new JwtBuilder
        {
            Algorithm = ss[0],
            Secret = ss[1],
            Subject = node.Code,
            Id = "anon-" + Rand.NextString(8),
            Expire = DateTime.Now.AddMinutes(5),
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

    private async Task<(HttpStatusCode Status, String Body)> GetNotifyAsync(String token)
    {
        var client = _server.CreateClient();
        if (!token.IsNullOrEmpty()) client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var resp = await client.GetAsync("node/notify");
        return (resp.StatusCode, await resp.Content.ReadAsStringAsync());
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

    private static String ExtractToken(String body)
    {
        using var doc = JsonDocument.Parse(body);
        if (doc.RootElement.ValueKind != JsonValueKind.Object || !doc.RootElement.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Object) return null;
        if (!data.TryGetProperty("token", out var token) || token.ValueKind != JsonValueKind.String) return null;

        return token.GetString();
    }

    private static Boolean SetSwitch(Boolean value)
    {
        var old = StarServerSetting.Current.AllowAnonymousNodeAccess;
        StarServerSetting.Current.AllowAnonymousNodeAccess = value;
        return old;
    }

    [Fact(DisplayName = "临时放行开关关闭时：过期令牌的心跳、升级与长连接仍被拒绝，旧版本节点也不再例外")]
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
            AssertUnauthorized((await GetNotifyAsync(token)).Body);
            Assert.Null(NodeOnline.FindByNodeId(recent.Node.ID));

            // 原来的“编译时间早于 2025-08-26 直接匿名放行”已由全局开关取代
            AssertUnauthorized(await RequestAsync(CreateExpiredToken(old.Node), HttpMethod.Get, "Node/Upgrade?channel=Release"));
        }
        finally
        {
            StarServerSetting.Current.AllowAnonymousNodeAccess = previous;
        }
    }

    [Fact(DisplayName = "临时放行开关开启时：过期令牌节点可继续心跳、升级与长连接")]
    public async Task SwitchOn_ExpiredToken_Allowed()
    {
        using var scope = new NodeScope(RecentCompileTime);
        var previous = SetSwitch(true);
        try
        {
            var token = CreateExpiredToken(scope.Node);

            AssertSuccess(await RequestAsync(token, HttpMethod.Post, "Node/Ping", new { MachineName = scope.Node.MachineName, Macs = scope.Node.MACs }));
            AssertSuccess(await RequestAsync(token, HttpMethod.Get, "Node/Upgrade?channel=Release"));
            Assert.Equal(HttpStatusCode.BadRequest, (await GetNotifyAsync(token)).Status);
            AssertUnauthorized(await RequestAsync(token, HttpMethod.Get, "Node/Logout?reason=test"));
        }
        finally
        {
            StarServerSetting.Current.AllowAnonymousNodeAccess = previous;
        }
    }

    [Fact(DisplayName = "临时放行开关开启时：过期有效访问令牌的心跳补发新令牌并写刷新历史")]
    public async Task SwitchOn_ExpiredToken_PingRenewsTokenAndWritesHistory()
    {
        using var scope = new NodeScope(RecentCompileTime);
        var previous = SetSwitch(true);
        try
        {
            var token = CreateExpiredToken(scope.Node);
            var body = await RequestAsync(token, HttpMethod.Post, "Node/Ping", new { MachineName = scope.Node.MachineName, Macs = scope.Node.MACs });
            AssertSuccess(body);

            var newToken = ExtractToken(body);
            Assert.False(newToken.IsNullOrEmpty(), "过期令牌经临时放行心跳后应补发新令牌：" + body);
            Assert.NotEqual(token, newToken);

            var history = Assert.Single(NodeHistory.FindAllByNodeIDAndAction(scope.Node.ID, HistoryAction.RefreshToken));
            Assert.True(history.Success);
            Assert.Contains("temporaryAccess=true", history.Remark);

            // 新令牌可独立通过正常鉴权，且仍有余量不会再次续期
            StarServerSetting.Current.AllowAnonymousNodeAccess = false;
            var next = await RequestAsync(newToken, HttpMethod.Post, "Node/Ping", new { MachineName = scope.Node.MachineName, Macs = scope.Node.MACs });
            AssertSuccess(next);
            Assert.True(ExtractToken(next).IsNullOrEmpty(), "新令牌仍有余量，不应再次续期：" + next);
            Assert.Single(NodeHistory.FindAllByNodeIDAndAction(scope.Node.ID, HistoryAction.RefreshToken));
        }
        finally
        {
            StarServerSetting.Current.AllowAnonymousNodeAccess = previous;
        }
    }

    [Fact(DisplayName = "临时放行开关开启时：签名无效的过期令牌只放行心跳、不补发新令牌")]
    public async Task SwitchOn_InvalidSignature_ExpiredToken_NoToken()
    {
        using var scope = new NodeScope(RecentCompileTime);
        var previous = SetSwitch(true);
        try
        {
            var token = CreateExpiredToken(scope.Node, secret: "wrong-" + Rand.NextString(8));
            var body = await RequestAsync(token, HttpMethod.Post, "Node/Ping", new { MachineName = scope.Node.MachineName, Macs = scope.Node.MACs });
            AssertSuccess(body);
            Assert.True(ExtractToken(body).IsNullOrEmpty(), "签名无效的过期令牌不得换发新令牌：" + body);
            Assert.Empty(NodeHistory.FindAllByNodeIDAndAction(scope.Node.ID, HistoryAction.RefreshToken));
        }
        finally
        {
            StarServerSetting.Current.AllowAnonymousNodeAccess = previous;
        }
    }

    [Fact(DisplayName = "临时放行开关开启时：过期的刷新令牌不得换发访问令牌")]
    public async Task SwitchOn_ExpiredRefreshToken_DoesNotRenew()
    {
        using var scope = new NodeScope(RecentCompileTime);
        var previous = SetSwitch(true);
        try
        {
            var token = CreateExpiredToken(scope.Node, kind: "refresh");
            var body = await RequestAsync(token, HttpMethod.Post, "Node/Ping", new { MachineName = scope.Node.MachineName, Macs = scope.Node.MACs });
            AssertSuccess(body);
            Assert.True(ExtractToken(body).IsNullOrEmpty(), "刷新令牌不得换发访问令牌：" + body);
            Assert.Empty(NodeHistory.FindAllByNodeIDAndAction(scope.Node.ID, HistoryAction.RefreshToken));
        }
        finally
        {
            StarServerSetting.Current.AllowAnonymousNodeAccess = previous;
        }
    }

    [Fact(DisplayName = "常规到期前续期正常补发令牌，但不写刷新历史")]
    public async Task NearExpiry_PingRenewsWithoutHistory()
    {
        using var scope = new NodeScope(RecentCompileTime);
        var previous = SetSwitch(false);
        try
        {
            var token = CreateNearExpiryToken(scope.Node);
            var body = await RequestAsync(token, HttpMethod.Post, "Node/Ping", new { MachineName = scope.Node.MachineName, Macs = scope.Node.MACs });
            AssertSuccess(body);
            Assert.False(ExtractToken(body).IsNullOrEmpty(), "到期前10分钟内的令牌应正常续期：" + body);
            Assert.Empty(NodeHistory.FindAllByNodeIDAndAction(scope.Node.ID, HistoryAction.RefreshToken));
        }
        finally
        {
            StarServerSetting.Current.AllowAnonymousNodeAccess = previous;
        }
    }

    [Fact(DisplayName = "临时放行开关开启时：过期令牌可通过 Notify 建立 WebSocket 连接并补建在线记录")]
    public async Task SwitchOn_ExpiredToken_NotifyWebSocketConnected()
    {
        using var scope = new NodeScope(RecentCompileTime);
        var previous = SetSwitch(true);
        try
        {
            var token = CreateExpiredToken(scope.Node);
            var client = _server.CreateWebSocketClient();
            client.ConfigureRequest = request => request.Headers["Authorization"] = "Bearer " + token;

            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            using var socket = await client.ConnectAsync(new Uri("http://localhost:6600/node/notify"), cts.Token);
            Assert.Equal(WebSocketState.Open, socket.State);

            var manager = _server.Services.GetRequiredService<NodeSessionManager>();
            for (var i = 0; i < 50 && manager.Get(scope.Node.Code) == null; i++)
                await Task.Delay(20, cts.Token);
            Assert.NotNull(manager.Get(scope.Node.Code));

            for (var i = 0; i < 50 && NodeOnline.FindByNodeId(scope.Node.ID) == null; i++)
                await Task.Delay(20, cts.Token);
            var online = NodeOnline.FindByNodeId(scope.Node.ID);
            Assert.NotNull(online);
            Assert.True(online.LongLink);

            var command = new NodeCommand { NodeID = scope.Node.ID, Command = "node/restart", Status = CommandStatus.就绪 };
            command.Insert();
            await manager.PublishAsync(scope.Node.Code, command.ToModel(), null, 0, cts.Token);

            var buf = new Byte[4096];
            var data = await socket.ReceiveAsync(buf, cts.Token);
            var message = Encoding.UTF8.GetString(buf, 0, data.Count);
            Assert.Contains("node/restart", message);

            await Task.Delay(50, cts.Token);
            Assert.Equal(WebSocketState.Open, socket.State);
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
            AssertUnauthorized((await GetNotifyAsync(null)).Body);

            disabled.Node.Enable = false;
            disabled.Node.Update();
            AssertUnauthorized(await RequestAsync(CreateExpiredToken(disabled.Node), HttpMethod.Get, "Node/Upgrade?channel=Release"));
            AssertUnauthorized((await GetNotifyAsync(CreateExpiredToken(disabled.Node))).Body);

            var unknown = new Node { Code = "missing-" + Rand.NextString(6), CompileTime = RecentCompileTime, Enable = false };
            AssertUnauthorized(await RequestAsync(CreateExpiredToken(unknown), HttpMethod.Get, "Node/Upgrade?channel=Release"));
            AssertUnauthorized((await GetNotifyAsync(CreateExpiredToken(unknown))).Body);
        }
        finally
        {
            StarServerSetting.Current.AllowAnonymousNodeAccess = previous;
        }
    }
}
