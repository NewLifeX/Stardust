using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NewLife.Remoting.Clients;
using NewLife.Remoting.Models;
using Stardust;
using Stardust.Models;
using Xunit;

namespace Stardust.Tests;

/// <summary>服务端地址迁移测试。覆盖先探测、登录失败回退与成功后通知事件</summary>
public class StarClientMigrationTests
{
    private sealed class TestClient : StarClient
    {
        public Boolean ProbeResult { get; set; } = true;
        public List<String> ProbeCalls { get; } = [];
        public List<String> LoginCalls { get; } = [];
        public List<String> LogoutCalls { get; } = [];
        public HashSet<String> FailLoginServers { get; } = new(StringComparer.OrdinalIgnoreCase);

        public Task<Boolean> MigrateAsync(String newServer, CancellationToken cancellationToken = default) => MigrateServerAsync(newServer, cancellationToken);

        protected override Task<Boolean> ProbeServerAsync(String server, CancellationToken cancellationToken)
        {
            ProbeCalls.Add(server);
            return Task.FromResult(ProbeResult);
        }

        public override Task<ILoginResponse?> Login(String? source = null, CancellationToken cancellationToken = default)
        {
            LoginCalls.Add(Server ?? "");
            if (FailLoginServers.Contains(Server ?? "")) throw new InvalidOperationException("login failed");

            Status = LoginStatus.LoggedIn;
            return Task.FromResult<ILoginResponse?>(null);
        }

        public override Task<ILogoutResponse?> Logout(String? reason, CancellationToken cancellationToken = default)
        {
            LogoutCalls.Add(Server ?? "");
            Status = LoginStatus.Ready;
            return Task.FromResult<ILogoutResponse?>(null);
        }
    }

    private const String OldServer = "http://star.newlifex.com:6600";
    private const String NewServer = "https://ss.newlifex.com";

    [Fact(DisplayName = "新服务器探测失败时保持旧地址不变")]
    public async Task Migration_ProbeFails_KeepsOldServer()
    {
        var client = new TestClient { Server = OldServer, ProbeResult = false };
        var migrated = new List<MigrationEventArgs>();
        client.OnMigrated += (s, e) => migrated.Add(e);

        var rs = await client.MigrateAsync(NewServer);

        Assert.False(rs);
        Assert.Equal(OldServer, client.Server);
        Assert.Equal(new[] { NewServer }, client.ProbeCalls);
        Assert.Empty(client.LoginCalls);
        Assert.Empty(client.LogoutCalls);
        Assert.Empty(migrated);
    }

    [Fact(DisplayName = "探测和登录成功后才通知迁移成功")]
    public async Task Migration_Success_RaisesMigrated()
    {
        var client = new TestClient { Server = OldServer, ProbeResult = true };
        var migrated = new List<MigrationEventArgs>();
        client.OnMigrated += (s, e) => migrated.Add(e);

        var rs = await client.MigrateAsync(NewServer);

        Assert.True(rs);
        Assert.Equal(NewServer, client.Server);
        Assert.Equal(new[] { NewServer }, client.LoginCalls);
        Assert.Equal(new[] { OldServer }, client.LogoutCalls);
        Assert.Equal(LoginStatus.LoggedIn, client.Status);
        var arg = Assert.Single(migrated);
        Assert.Equal(OldServer, arg.OldServer);
        Assert.Equal(NewServer, arg.NewServer);
    }

    [Fact(DisplayName = "新服务器登录失败时回退旧地址且不触发迁移成功")]
    public async Task Migration_LoginFails_RollsBack()
    {
        var client = new TestClient { Server = OldServer, ProbeResult = true };
        client.FailLoginServers.Add(NewServer);
        var migrated = new List<MigrationEventArgs>();
        client.OnMigrated += (s, e) => migrated.Add(e);

        var rs = await client.MigrateAsync(NewServer);

        Assert.False(rs);
        Assert.Equal(OldServer, client.Server);
        Assert.Equal(new[] { NewServer, OldServer }, client.LoginCalls);
        Assert.Equal(new[] { OldServer, NewServer }, client.LogoutCalls);
        Assert.Empty(migrated);
        Assert.Equal(LoginStatus.LoggedIn, client.Status);
    }

    [Fact(DisplayName = "迁移前事件可以取消切换且不进行登录")]
    public async Task Migration_Cancelled_DoesNotSwitch()
    {
        var client = new TestClient { Server = OldServer, ProbeResult = true };
        client.OnMigration += (s, e) => e.Cancel = true;

        var rs = await client.MigrateAsync(NewServer);

        Assert.False(rs);
        Assert.Equal(OldServer, client.Server);
        Assert.Equal(new[] { NewServer }, client.ProbeCalls);
        Assert.Empty(client.LoginCalls);
        Assert.Empty(client.LogoutCalls);
    }
}
