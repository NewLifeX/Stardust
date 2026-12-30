using System.Runtime.CompilerServices;
using NewLife;
using NewLife.Remoting.Models;
using Stardust.Data.Nodes;
using Stardust.Models;
using Stardust.Server.Services;
using Xunit;

namespace ServerTest.Nodes;

/// <summary>节点升级（NodeService.Upgrade）产品编码隔离测试。
/// 语义：升级只能使用通用版本或与节点产品编码一致的 ProductRelease，
/// .NET 包不得下发给 Go/Rust/C++ 原生 Agent。</summary>
public class NodeServiceUpgradeTests
{
    /// <summary>临时停用其它发布版本与升级策略，避免共享测试库中的遗留数据干扰断言。</summary>
    private sealed class UpgradeIsolation : IDisposable
    {
        private readonly List<ProductRelease> _releases = [];
        private readonly List<NodeVersion> _versions = [];

        public UpgradeIsolation()
        {
            foreach (var item in ProductRelease.FindAll().Where(e => e.Enable).ToList())
            {
                item.Enable = false;
                item.Update();
                _releases.Add(item);
            }

            foreach (var item in NodeVersion.FindAll().Where(e => e.Enable).ToList())
            {
                item.Enable = false;
                item.Update();
                _versions.Add(item);
            }
        }

        public void Dispose()
        {
            foreach (var item in _releases)
            {
                item.Enable = true;
                item.Update();
            }

            foreach (var item in _versions)
            {
                item.Enable = true;
                item.Update();
            }
        }
    }

    /// <summary>测试用发布版本、安装包与节点，结束后清理。</summary>
    private sealed class UpgradeScope : IDisposable
    {
        private readonly List<ProductPackage> _packages = [];

        public ProductRelease Release { get; }

        public Node Node { get; }

        public UpgradeScope(String releaseProductCode, String nodeProductCode, String runtime)
        {
            Release = new ProductRelease
            {
                Version = "9.9.9999." + Guid.NewGuid().ToString("n")[..8],
                ProductCode = releaseProductCode,
                Enable = true,
                Force = false,
                Channel = NodeChannels.Release,
            };
            Release.Insert();

            Node = new Node
            {
                Code = "test-up-" + Guid.NewGuid().ToString("n")[..8],
                Name = "test-up",
                ProductCode = nodeProductCode,
                Runtime = runtime,
                OSKind = OSKinds.Ubuntu,
                Architecture = "Arm64",
                Version = "3.6.2026.0104",
                Enable = true,
            };
            Node.Insert();
        }

        public ProductPackage AddPackage(String runtime)
        {
            var pkg = new ProductPackage
            {
                ReleaseId = Release.Id,
                TargetRuntime = runtime,
                FileName = $"pkg-{Guid.NewGuid():n}.zip",
                Source = "http://127.0.0.1/files/" + Guid.NewGuid().ToString("n") + ".zip",
                Size = 1024,
                FileHash = "0123456789abcdef0123456789abcdef",
            };
            pkg.Insert();
            _packages.Add(pkg);

            return pkg;
        }

        public void Dispose()
        {
            foreach (var pkg in _packages) pkg.Delete();
            Node.Delete();
            Release.Delete();
        }
    }

    private static NodeService CreateService() => (NodeService)RuntimeHelpers.GetUninitializedObject(typeof(NodeService));

    private static DeviceContext NewContext(Node node) => new() { Device = node, UserHost = "127.0.0.1" };

    /// <summary>只有 .NET 发布版本时，原生 Agent 不会拿到 .NET 安装包。</summary>
    [Fact]
    [Trait("Category", "Nodes")]
    public void NativeAgent_SkipsDotNetRelease()
    {
        using var isolation = new UpgradeIsolation();
        using var scope = new UpgradeScope("StarAgent", "StarAgent-Go", "go1.24.0");
        scope.AddPackage("8");

        var svc = CreateService();
        var info = svc.Upgrade(NewContext(scope.Node), "Release");

        Assert.Null(info);
        Assert.Null(scope.Node.LastVersion);
    }

    /// <summary>同时存在 .NET 与原生发布版本时，原生 Agent 命中自己的安装包。</summary>
    [Fact]
    [Trait("Category", "Nodes")]
    public void NativeAgent_GetsNativeRelease()
    {
        using var isolation = new UpgradeIsolation();
        using var dotnetScope = new UpgradeScope("StarAgent", "StarAgent-Go", "go1.24.0");
        dotnetScope.AddPackage("8");

        using var nativeScope = new UpgradeScope("StarAgent-Go", "StarAgent-Go", "go1.24.0");
        var pkg = nativeScope.AddPackage("go");

        var svc = CreateService();
        var info = svc.Upgrade(NewContext(nativeScope.Node), "Release");

        Assert.NotNull(info);
        Assert.Equal(nativeScope.Release.Version, info.Version);
        Assert.Equal(pkg.Source, info.Source);
        Assert.Equal(nativeScope.Release.Version, nativeScope.Node.LastVersion);
    }

    /// <summary>标准 .NET Agent 升级路径不受产品编码过滤影响。</summary>
    [Fact]
    [Trait("Category", "Nodes")]
    public void DotNetAgent_StillGetsRelease()
    {
        using var isolation = new UpgradeIsolation();
        using var scope = new UpgradeScope("StarAgent", "StarAgent", "8.0.6");
        var pkg = scope.AddPackage("8");

        var svc = CreateService();
        var info = svc.Upgrade(NewContext(scope.Node), "Release");

        Assert.NotNull(info);
        Assert.Equal(scope.Release.Version, info.Version);
        Assert.Equal(pkg.Source, info.Source);
        Assert.Equal(scope.Release.Version, scope.Node.LastVersion);
    }

    /// <summary>通用发布版本（产品编码为空）对 .NET 与原生 Agent 都生效。</summary>
    [Fact]
    [Trait("Category", "Nodes")]
    public void GenericRelease_AppliesToNativeAgent()
    {
        using var isolation = new UpgradeIsolation();
        using var scope = new UpgradeScope(null, "StarAgent-Rust", "rust1.83.0");
        var pkg = scope.AddPackage("rust");

        var svc = CreateService();
        var info = svc.Upgrade(NewContext(scope.Node), "Release");

        Assert.NotNull(info);
        Assert.Equal(scope.Release.Version, info.Version);
        Assert.Equal(pkg.Source, info.Source);
    }

    /// <summary>非强制升级下发一次即视为完成，同一份安装包不再重复下发。</summary>
    [Fact]
    [Trait("Category", "Nodes")]
    public void ForceFalse_DispatchedOnce()
    {
        using var isolation = new UpgradeIsolation();
        using var scope = new UpgradeScope("StarAgent", "StarAgent", "8.0.6");
        scope.AddPackage("8");

        var svc = CreateService();
        var info = svc.Upgrade(NewContext(scope.Node), "Release");

        Assert.NotNull(info);
        Assert.Equal(1, scope.Node.UpgradeAttempts);
        Assert.False(scope.Node.LastUpgradeKey.IsNullOrEmpty());

        Assert.Null(svc.Upgrade(NewContext(scope.Node), "Release"));
    }

    /// <summary>强制升级在节点确认前按退避间隔等待，退避到期后重新下发并累加次数。</summary>
    [Fact]
    [Trait("Category", "Nodes")]
    public void ForceTrue_RetriesAfterBackoff()
    {
        using var isolation = new UpgradeIsolation();
        using var scope = new UpgradeScope("StarAgent", "StarAgent", "8.0.6");
        scope.AddPackage("8");
        scope.Release.Force = true;
        scope.Release.Update();

        var svc = CreateService();
        Assert.NotNull(svc.Upgrade(NewContext(scope.Node), "Release"));

        // 退避未到期，不重复下发
        Assert.Null(svc.Upgrade(NewContext(scope.Node), "Release"));

        // 回拨下发时间，模拟退避到期
        scope.Node.LastUpgradeTime = DateTime.Now.AddMinutes(-20);
        scope.Node.Update();

        var info = svc.Upgrade(NewContext(scope.Node), "Release");
        Assert.NotNull(info);
        Assert.Equal(2, scope.Node.UpgradeAttempts);
    }

    /// <summary>同一份安装包连续下发达到上限后停止自动重试，等待人工介入。</summary>
    [Fact]
    [Trait("Category", "Nodes")]
    public void SamePackage_StopsAtMaxAttempts()
    {
        using var isolation = new UpgradeIsolation();
        using var scope = new UpgradeScope("StarAgent", "StarAgent", "8.0.6");
        scope.AddPackage("8");
        scope.Release.Force = true;
        scope.Release.Update();

        var svc = CreateService();
        Assert.NotNull(svc.Upgrade(NewContext(scope.Node), "Release"));

        scope.Node.UpgradeAttempts = Node.MaxUpgradeAttempts;
        scope.Node.LastUpgradeTime = DateTime.Now.AddDays(-1);
        scope.Node.Update();

        Assert.Null(svc.Upgrade(NewContext(scope.Node), "Release"));
    }

    /// <summary>同版本号重新打包后安装包哈希变化，视为新包并允许再次下发。</summary>
    [Fact]
    [Trait("Category", "Nodes")]
    public void SameVersion_NewPackage_Dispatched()
    {
        using var isolation = new UpgradeIsolation();
        using var scope = new UpgradeScope("StarAgent", "StarAgent", "8.0.6");
        var pkg = scope.AddPackage("8");

        var svc = CreateService();
        Assert.NotNull(svc.Upgrade(NewContext(scope.Node), "Release"));
        Assert.Null(svc.Upgrade(NewContext(scope.Node), "Release"));

        // 版本号不变，仅替换安装包内容
        pkg.FileHash = "fedcba9876543210fedcba9876543210";
        pkg.Update();

        Assert.NotNull(svc.Upgrade(NewContext(scope.Node), "Release"));
    }

    /// <summary>管理员清空最后版本后立即重新下发，无需改动其它字段。</summary>
    [Fact]
    [Trait("Category", "Nodes")]
    public void ClearLastVersion_DispatchesAgain()
    {
        using var isolation = new UpgradeIsolation();
        using var scope = new UpgradeScope("StarAgent", "StarAgent", "8.0.6");
        scope.AddPackage("8");

        var svc = CreateService();
        Assert.NotNull(svc.Upgrade(NewContext(scope.Node), "Release"));
        Assert.Null(svc.Upgrade(NewContext(scope.Node), "Release"));

        scope.Node.LastVersion = null;
        scope.Node.Update();

        Assert.NotNull(svc.Upgrade(NewContext(scope.Node), "Release"));
    }

    /// <summary>代理上报升级失败后解除去重，下一轮检查重新下发。</summary>
    [Fact]
    [Trait("Category", "Nodes")]
    public void UpgradeErrorEvent_ReleasesThrottle()
    {
        using var isolation = new UpgradeIsolation();
        using var scope = new UpgradeScope("StarAgent", "StarAgent", "8.0.6");
        scope.AddPackage("8");

        var svc = CreateService();
        var ctx = NewContext(scope.Node);
        Assert.NotNull(svc.Upgrade(ctx, "Release"));
        Assert.Null(svc.Upgrade(ctx, "Release"));

        svc.PostEvents(ctx, [new EventModel { Name = "Upgrade", Type = "error", Remark = "Update failed" }]);

        Assert.NotNull(svc.Upgrade(ctx, "Release"));
    }

    /// <summary>手工指定版本时绕过去重，即使同一份安装包已下发过也会重新下发。</summary>
    [Fact]
    [Trait("Category", "Nodes")]
    public void SpecifiedVersion_BypassesThrottle()
    {
        using var isolation = new UpgradeIsolation();
        using var scope = new UpgradeScope("StarAgent", "StarAgent", "8.0.6");
        scope.AddPackage("8");

        var svc = CreateService();
        var ctx = NewContext(scope.Node);
        Assert.NotNull(svc.Upgrade(ctx, "Release"));
        Assert.Null(svc.Upgrade(ctx, "Release"));

        var info = svc.Upgrade(ctx, "Release", scope.Release.Version);
        Assert.NotNull(info);
        Assert.Equal(scope.Release.Version, info.Version);
    }

    /// <summary>代理上报升级成功后停止重试，即使退避到期也不再下发。</summary>
    [Fact]
    [Trait("Category", "Nodes")]
    public void UpgradeSuccessEvent_StopsRetry()
    {
        using var isolation = new UpgradeIsolation();
        using var scope = new UpgradeScope("StarAgent", "StarAgent", "8.0.6");
        scope.AddPackage("8");
        scope.Release.Force = true;
        scope.Release.Update();

        var svc = CreateService();
        var ctx = NewContext(scope.Node);
        Assert.NotNull(svc.Upgrade(ctx, "Release"));

        svc.PostEvents(ctx, [new EventModel { Name = "Upgrade", Type = "success", Remark = "Upgrade finished" }]);

        scope.Node.LastUpgradeTime = DateTime.Now.AddDays(-1);
        scope.Node.Update();

        Assert.Null(svc.Upgrade(ctx, "Release"));
    }

    /// <summary>升级策略版本号是标签（如 agent60-1106）时，节点上报的是程序集文件版本（如 3.7.2026.1106）。
    /// 两者写法不同也必须识别升级生效，否则已经升级成功的节点会被反复重推直到次数用尽。</summary>
    [Fact]
    [Trait("Category", "Nodes")]
    public void StrategyLabelVersion_NodeUpgraded_StopsRetry()
    {
        using var isolation = new UpgradeIsolation();

        var nv = new NodeVersion
        {
            Version = "agent60-" + Guid.NewGuid().ToString("n")[..4],
            ProductCode = "StarAgent",
            Enable = true,
            Force = true,
            Channel = NodeChannels.Release,
            Strategy = "runtime=8.*;version<=3.7.2026.1106",
            Source = "http://127.0.0.1/files/agent.zip",
            Size = 1024,
            FileHash = "0123456789abcdef0123456789abcdef",
        };
        nv.Insert();

        var node = new Node
        {
            Code = "test-nvlabel-" + Guid.NewGuid().ToString("n")[..8],
            Name = "test-nvlabel",
            ProductCode = "StarAgent",
            Runtime = "8.0.6",
            OSKind = OSKinds.Ubuntu,
            Architecture = "Arm64",
            Version = "3.7.2026.0728",
            Enable = true,
        };
        node.Insert();

        try
        {
            var svc = CreateService();
            var ctx = NewContext(node);

            var info = svc.Upgrade(ctx, "Release");
            Assert.NotNull(info);
            Assert.Equal(nv.Version, node.LastVersion);

            // 模拟代理升级完成重启：上报的是程序集文件版本，与策略标签写法不同
            node.Fill(new NodeInfo { Version = "3.7.2026.1106" });
            node.Update();

            Assert.Equal(Node.MaxUpgradeAttempts, node.UpgradeAttempts);

            // 升级已经生效，不得继续重推
            Assert.Null(svc.Upgrade(ctx, "Release"));
        }
        finally
        {
            // 节点历史按时间分表且首次写入前分表不存在，删除会报 no such table，此时本就无数据可清
            try { NodeHistory.DeleteByNodeID(node.ID); } catch (XCode.Exceptions.XSqlException) { }
            node.Delete();
            nv.Delete();
        }
    }

    /// <summary>新发布版本已命中但被去重拦截时，不得回退到旧的 NodeVersion 规则，避免两个版本来回覆盖。</summary>
    [Fact]
    [Trait("Category", "Nodes")]
    public void ProductReleaseBlocked_DoesNotFallbackToNodeVersion()
    {
        using var isolation = new UpgradeIsolation();
        using var scope = new UpgradeScope("StarAgent", "StarAgent", "8.0.6");
        scope.AddPackage("8");

        var nv = new NodeVersion
        {
            Version = "legacy-8-" + Guid.NewGuid().ToString("n")[..4],
            ProductCode = "StarAgent",
            Enable = true,
            Force = true,
            Channel = NodeChannels.Release,
            Strategy = "runtime=8.*",
            Source = "http://127.0.0.1/files/legacy.zip",
            Size = 1024,
            FileHash = "fedcba9876543210fedcba9876543210",
        };
        nv.Insert();
        try
        {
            var svc = CreateService();
            var ctx = NewContext(scope.Node);

            var first = svc.Upgrade(ctx, "Release");
            Assert.NotNull(first);
            Assert.Equal(scope.Release.Version, first.Version);
            Assert.Equal(scope.Release.Version, scope.Node.LastVersion);

            // 同一份非强制发布版本，第二次被 AllowUpgrade 去重拦截
            var second = svc.Upgrade(ctx, "Release");
            Assert.Null(second);
            Assert.Equal(scope.Release.Version, scope.Node.LastVersion);
            Assert.NotEqual(nv.Version, scope.Node.LastVersion);
        }
        finally
        {
            try { NodeHistory.DeleteByNodeID(scope.Node.ID); } catch (XCode.Exceptions.XSqlException) { }
            nv.Delete();
        }
    }
}

