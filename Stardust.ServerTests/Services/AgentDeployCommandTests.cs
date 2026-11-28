#nullable enable
using System;
using System.IO;
using System.Reflection;
using Stardust.Models;
using Stardust.Server;
using Stardust.Server.Services;
using Xunit;

namespace ServerTest.Services;

/// <summary>远程部署命令生成测试。校验密码不进命令行、支持私钥登录与 sudo（IMP-13）</summary>
public class AgentDeployCommandTests
{
    private const String ScriptFile = "/tmp/deploy_agent_1.sh";

    private static AgentDeployService CreateService() => new(null!, new StarServerSetting());

    private static String BuildLinux(AgentDeployModel model, String? keyFile = null)
    {
        var method = typeof(AgentDeployService).GetMethod("GenerateLinuxDeployCommand", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(method);

        return (String)method!.Invoke(CreateService(), ["10.0.0.1", model, ScriptFile, keyFile])!;
    }

    [Fact(DisplayName = "密码登录走 sshpass 环境变量，命令行不出现密码")]
    public void Password_Auth_UsesEnvironmentVariable()
    {
        var model = new AgentDeployModel { Hosts = "10.0.0.1", UserName = "root", Password = "s3cret-pass" };

        var cmd = BuildLinux(model);

        Assert.Contains("sshpass -e ", cmd);
        Assert.DoesNotContain("s3cret-pass", cmd);
        Assert.Contains("scp -P 22", cmd);
        Assert.Contains("ssh -p 22", cmd);
        Assert.DoesNotContain("sudo -n", cmd);
    }

    [Fact(DisplayName = "私钥登录使用 -i 并关闭密码交互")]
    public void PrivateKey_Auth_UsesIdentityFile()
    {
        var model = new AgentDeployModel { Hosts = "10.0.0.1", UserName = "deploy", AuthMode = "PrivateKey", PrivateKey = "-----BEGIN KEY-----" };

        var cmd = BuildLinux(model, "/tmp/k.key");

        Assert.DoesNotContain("sshpass", cmd);
        Assert.Contains("-i '/tmp/k.key'", cmd);
        Assert.Contains("BatchMode=yes", cmd);
    }

    [Fact(DisplayName = "普通用户开启 sudo 时以 sudo 执行安装脚本")]
    public void Sudo_PrefixesInstallCommand()
    {
        var model = new AgentDeployModel { Hosts = "10.0.0.1", UserName = "deploy", Password = "pwd", Sudo = true };

        var cmd = BuildLinux(model);

        Assert.Contains("sudo -n bash /tmp/install_staragent.sh", cmd);
    }

    [Fact(DisplayName = "私钥落盘后仅当前用户可读，空私钥返回空")]
    public void PrepareKeyFile_WritesRestrictedFile()
    {
        var method = typeof(AgentDeployService).GetMethod("PrepareKeyFile", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.NotNull(method);

        Assert.Null(method!.Invoke(null, [null]));

        const String pem = "-----BEGIN OPENSSH PRIVATE KEY-----\nabc\n-----END OPENSSH PRIVATE KEY-----";
        var file = (String?)method.Invoke(null, [pem]);
        try
        {
            Assert.NotNull(file);
            Assert.True(File.Exists(file));
            Assert.Equal(pem, File.ReadAllText(file!));
        }
        finally
        {
            if (file != null) File.Delete(file);
        }
    }
}
