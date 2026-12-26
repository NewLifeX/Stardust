using System;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using NewLife;
using NewLife.Security;
using Stardust.Data;
using Stardust.Data.Nodes;
using Stardust.Models;
using Stardust.Server;
using Xunit;

namespace ServerTest.Controllers;

/// <summary>应用登录安全测试。验证已存在应用无法通过错误/空密钥触发动态注册冒用身份（安全扫描 V-1）</summary>
[Collection(StarTestServerCollection.Name)]
public class AppLoginSecurityTests : StarTestBase
{
    public AppLoginSecurityTests(StarTestServer fixture) : base(fixture) { }

    private Task<String> Login(String appId, String secret) => LoginWith(appId, secret, null, null, null);

    private async Task<String> LoginWith(String appId, String secret, String nodeCode, String uuid, String macs)
    {
        var client = _server.CreateClient();
        var model = new { AppId = appId, Secret = secret, NodeCode = nodeCode, UUID = uuid, Macs = macs };
        var content = JsonContent.Create(model);
        var response = await client.PostAsync("app/login", content);
        return await response.Content.ReadAsStringAsync();
    }

    [Fact(DisplayName = "已存在应用错误密钥登录被拒绝，不泄露令牌与真实密钥")]
    public async Task Login_ExistingApp_WrongSecret_Rejected()
    {
        var name = "sec_" + Rand.NextString(8);
        // 显式关闭重注册，验证安全加固（默认跟随全局，全局开放时不适用本断言）
        var app = new App { Name = name, Secret = "secret-abc-123", Enable = true, ReRegister = ReRegisterModes.Off };
        app.Insert();
        try
        {
            var body = await Login(name, "wrong-secret");

            // 不得泄露真实密钥
            Assert.DoesNotContain("secret-abc-123", body, StringComparison.OrdinalIgnoreCase);
            // 不得签发令牌，应返回业务错误
            Assert.Contains("\"code\"", body, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("\"token\"", body, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            app.Delete();
        }
    }

    [Fact(DisplayName = "已存在应用空密钥登录被拒绝")]
    public async Task Login_ExistingApp_EmptySecret_Rejected()
    {
        var name = "sec_" + Rand.NextString(8);
        // 显式关闭重注册，验证安全加固（默认跟随全局，全局开放时不适用本断言）
        var app = new App { Name = name, Secret = "secret-abc-456", Enable = true, ReRegister = ReRegisterModes.Off };
        app.Insert();
        try
        {
            var body = await Login(name, "");

            // 不得泄露真实密钥，应返回业务错误
            Assert.DoesNotContain("secret-abc-456", body, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("\"code\"", body, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            app.Delete();
        }
    }

    [Fact(DisplayName = "已存在应用正确密钥登录成功（回归保护）")]
    public async Task Login_ExistingApp_CorrectSecret_Ok()
    {
        var name = "sec_" + Rand.NextString(8);
        var app = new App { Name = name, Secret = "secret-ok-789", Enable = true };
        app.Insert();
        try
        {
            var body = await Login(name, "secret-ok-789");

            // 正确密钥应正常签发令牌
            Assert.Contains("\"token\"", body, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            app.Delete();
        }
    }

    [Fact(DisplayName = "全新应用自动注册仍可用（回归保护）")]
    public async Task Login_NewApp_AutoRegister_Ok()
    {
        var name = "sec_" + Rand.NextString(8);
        try
        {
            var body = await Login(name, "");

            // 新应用自动注册仍应签发令牌并下发新密钥
            Assert.Contains("\"token\"", body, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("\"secret\"", body, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            App.FindByName(name)?.Delete();
        }
    }

    [Fact(DisplayName = "临时放行模式下，空密钥登录恢复旧行为并下发密钥")]
    public async Task Login_ExistingApp_AutoMode_EmptySecret_Recover()
    {
        var name = "sec_" + Rand.NextString(8);
        var app = new App { Name = name, Secret = "secret-rec-001", Enable = true, ReRegister = ReRegisterModes.Temporary };
        app.Insert();
        try
        {
            var body = await Login(name, "");

            // 临时放行开启时按旧逻辑放行：签发令牌并回传真实密钥，供新实例自动接入
            Assert.Contains("\"token\"", body, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("secret-rec-001", body, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            app.Delete();
        }
    }

    [Fact(DisplayName = "临时放行模式下，错误密钥登录恢复旧行为并下发密钥")]
    public async Task Login_ExistingApp_AutoMode_WrongSecret_Recover()
    {
        var name = "sec_" + Rand.NextString(8);
        var app = new App { Name = name, Secret = "secret-rec-002", Enable = true, ReRegister = ReRegisterModes.Temporary };
        app.Insert();
        try
        {
            var body = await Login(name, "wrong-secret");

            // 临时放行开启时按旧逻辑放行：签发令牌并回传真实密钥
            Assert.Contains("\"token\"", body, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("secret-rec-002", body, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            app.Delete();
        }
    }

    [Fact(DisplayName = "临时放行模式下，错密钥登录不提前关窗，携带正确密钥后才收敛")]
    public async Task Login_ExistingApp_Temporary_WrongSecret_KeepsWindowOpen()
    {
        var name = "sec_" + Rand.NextString(8);
        var app = new App { Name = name, Secret = "secret-rec-004", Enable = true, ReRegister = ReRegisterModes.Temporary };
        app.Insert();
        try
        {
            // 旧客户端仍在用旧密钥：临时放行应继续有效，不能因首次放行就关闭窗口
            var body1 = await Login(name, "wrong-secret");
            Assert.Contains("\"token\"", body1, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("secret-rec-004", body1, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(ReRegisterModes.Temporary, App.FindByName(name)?.ReRegister);
            Assert.Contains(name, App.FindAllReRegisterWindow().Select(e => e.Name));

            // 客户端保存并改用新密钥后，下一次登录才完成收敛并关窗
            var body2 = await Login(name, "secret-rec-004");
            Assert.Contains("\"token\"", body2, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(ReRegisterModes.Off, App.FindByName(name)?.ReRegister);
            Assert.DoesNotContain(name, App.FindAllReRegisterWindow().Select(e => e.Name));
        }
        finally
        {
            app.Delete();
        }
    }

    [Fact(DisplayName = "已存在应用显式关闭重注册时，错误密钥登录被拒绝（回归保护）")]
    public async Task Login_ExistingApp_DefaultOff_Rejected()
    {
        var name = "sec_" + Rand.NextString(8);
        var app = new App { Name = name, Secret = "secret-rec-003", Enable = true, ReRegister = ReRegisterModes.Off };
        app.Insert();
        try
        {
            var body = await Login(name, "wrong-secret");

            // 显式关闭（ReRegister=关闭）维持安全收紧：不得泄露真实密钥，不得签发令牌
            Assert.DoesNotContain("secret-rec-003", body, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("\"code\"", body, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("\"token\"", body, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            app.Delete();
        }
    }

    [Fact(DisplayName = "应用跟随全局且全局开放时，错误密钥可按开放模式领取密钥")]
    public async Task Login_ExistingApp_DefaultGlobalOpen_WrongSecret_Allowed()
    {
        var name = "sec_" + Rand.NextString(8);
        var app = new App { Name = name, Secret = "secret-inherit-open", Enable = true, ReRegister = ReRegisterModes.Default };
        app.Insert();
        try
        {
            var body = await WithGlobalReRegister(ReRegisterModes.Open, () => Login(name, "wrong-secret"));

            // 全局开放：放行并回传真实密钥，应用自身配置不变（继续保持跟随全局）
            Assert.Contains("\"token\"", body, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("secret-inherit-open", body, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(ReRegisterModes.Default, App.FindByName(name)?.ReRegister);
        }
        finally
        {
            app.Delete();
        }
    }

    [Fact(DisplayName = "应用跟随全局且全局关闭时，错误密钥登录被拒绝")]
    public async Task Login_ExistingApp_DefaultGlobalOff_Rejected()
    {
        var name = "sec_" + Rand.NextString(8);
        var app = new App { Name = name, Secret = "secret-inherit-off", Enable = true, ReRegister = ReRegisterModes.Default };
        app.Insert();
        try
        {
            var body = await WithGlobalReRegister(ReRegisterModes.Off, () => Login(name, "wrong-secret"));

            // 全局关闭：不得泄露真实密钥，不得签发令牌
            Assert.DoesNotContain("secret-inherit-off", body, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("\"code\"", body, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("\"token\"", body, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            app.Delete();
        }
    }

    [Fact(DisplayName = "应用显式关闭时，全局开放也不能放行错误密钥")]
    public async Task Login_ExistingApp_ExplicitOff_GlobalOpen_Rejected()
    {
        var name = "sec_" + Rand.NextString(8);
        var app = new App { Name = name, Secret = "secret-explicit-off", Enable = true, ReRegister = ReRegisterModes.Off };
        app.Insert();
        try
        {
            var body = await WithGlobalReRegister(ReRegisterModes.Open, () => Login(name, "wrong-secret"));

            // 应用显式关闭优先于全局默认：仍不得放行
            Assert.DoesNotContain("secret-explicit-off", body, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("\"token\"", body, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            app.Delete();
        }
    }

    [Fact(DisplayName = "新应用自动注册后重注册模式默认为跟随全局")]
    public async Task Login_NewApp_DefaultsToDefault()
    {
        var name = "sec_" + Rand.NextString(8);
        try
        {
            var body = await Login(name, "");

            Assert.Contains("\"token\"", body, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(ReRegisterModes.Default, App.FindByName(name)?.ReRegister);
        }
        finally
        {
            App.FindByName(name)?.Delete();
        }
    }

    private static async Task<String> WithGlobalReRegister(ReRegisterModes mode, Func<Task<String>> action)
    {
        var set = StarServerSetting.Current;
        var old = set.ReRegister;
        set.ReRegister = mode;
        try
        {
            return await action();
        }
        finally
        {
            set.ReRegister = old;
        }
    }

    [Fact(DisplayName = "临时放行模式下，正确密钥登录成功自动关闭窗口")]
    public async Task Login_ExistingApp_AutoMode_CorrectSecret_AutoClose()
    {
        var name = "sec_" + Rand.NextString(8);
        var app = new App { Name = name, Secret = "secret-ok-acc", Enable = true, ReRegister = ReRegisterModes.Temporary };
        app.Insert();
        try
        {
            var body = await Login(name, "secret-ok-acc");

            // 正确密钥登录成功并下发令牌
            Assert.Contains("\"token\"", body, StringComparison.OrdinalIgnoreCase);

            // 密钥配对成功，临时放行自动关闭（不再出现在窗口集合）
            Assert.DoesNotContain(name, App.FindAllReRegisterWindow().Select(e => e.Name));
        }
        finally
        {
            app.Delete();
        }
    }

    [Fact(DisplayName = "开放模式下，空密钥登录领取密钥后仍保持开放")]
    public async Task Login_ExistingApp_Open_EmptySecret_StaysOpen()
    {
        var name = "sec_" + Rand.NextString(8);
        var app = new App { Name = name, Secret = "secret-open-001", Enable = true, ReRegister = ReRegisterModes.Open };
        app.Insert();
        try
        {
            var body = await Login(name, "");

            // 开放模式放行：签发令牌并回传真实密钥
            Assert.Contains("\"token\"", body, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("secret-open-001", body, StringComparison.OrdinalIgnoreCase);

            // 开放模式不自动关闭，仍保持开放
            Assert.Equal(ReRegisterModes.Open, App.FindByName(name)?.ReRegister);
        }
        finally
        {
            app.Delete();
        }
    }

    [Fact(DisplayName = "可信接入模式下，陌生机器（无节点无指纹）空密钥登录被拒绝")]
    public async Task Login_ExistingApp_Trusted_UnknownMachine_Denied()
    {
        var name = "sec_" + Rand.NextString(8);
        var app = new App { Name = name, Secret = "secret-trust-001", Enable = true, ReRegister = ReRegisterModes.Trusted };
        app.Insert();
        try
        {
            var body = await LoginWith(name, "", null, "uuid-unknown-001", null);

            // 非可信机器不得泄露真实密钥，不得签发令牌
            Assert.DoesNotContain("secret-trust-001", body, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("\"code\"", body, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("\"token\"", body, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            app.Delete();
        }
    }

    [Fact(DisplayName = "可信接入模式下，UUID命中该应用近期指纹的机器可自助接入")]
    public async Task Login_ExistingApp_Trusted_Fingerprint_Allowed()
    {
        var name = "sec_" + Rand.NextString(8);
        var app = new App { Name = name, Secret = "secret-trust-002", Enable = true, ReRegister = ReRegisterModes.Trusted };
        app.Insert();
        var uuid = "uuid-seen-" + Rand.NextString(8);
        var online = new AppOnline { AppId = app.Id, Name = name, Client = "t_" + Guid.NewGuid().ToString("N")[..6], Uuid = uuid };
        online.Insert();
        try
        {
            var body = await LoginWith(name, "", null, uuid, null);

            // 命中近期指纹：签发令牌并回传真实密钥
            Assert.Contains("\"token\"", body, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("secret-trust-002", body, StringComparison.OrdinalIgnoreCase);

            // 可信接入模式保持长期有效，不自动关闭
            Assert.Equal(ReRegisterModes.Trusted, App.FindByName(name)?.ReRegister);
        }
        finally
        {
            online.Delete();
            app.Delete();
        }
    }

    [Fact(DisplayName = "可信接入模式下，同项目受管节点可自助接入")]
    public async Task Login_ExistingApp_Trusted_Node_Allowed()
    {
        var name = "sec_" + Rand.NextString(8);
        var projectId = Rand.Next(1, 100000);
        var app = new App { Name = name, Secret = "secret-trust-003", Enable = true, ProjectId = projectId, ReRegister = ReRegisterModes.Trusted };
        app.Insert();
        var node = new Node { Code = "nt_" + Guid.NewGuid().ToString("N")[..6], Name = "trust-node", Enable = true, ProjectId = projectId };
        node.Insert();
        try
        {
            var body = await LoginWith(name, "", node.Code, null, null);

            // 同项目受管节点：签发令牌并回传真实密钥
            Assert.Contains("\"token\"", body, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("secret-trust-003", body, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            node.Delete();
            app.Delete();
        }
    }

    [Fact(DisplayName = "可信接入模式下，异项目节点被拒绝")]
    public async Task Login_ExistingApp_Trusted_Node_WrongProject_Denied()
    {
        var name = "sec_" + Rand.NextString(8);
        var app = new App { Name = name, Secret = "secret-trust-004", Enable = true, ProjectId = 900001, ReRegister = ReRegisterModes.Trusted };
        app.Insert();
        var node = new Node { Code = "nt_" + Guid.NewGuid().ToString("N")[..6], Name = "trust-node-other", Enable = true, ProjectId = 900002 };
        node.Insert();
        try
        {
            var body = await LoginWith(name, "", node.Code, null, null);

            // 异项目节点不算可信：不得泄露真实密钥，不得签发令牌
            Assert.DoesNotContain("secret-trust-004", body, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("\"code\"", body, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("\"token\"", body, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            node.Delete();
            app.Delete();
        }
    }
}
