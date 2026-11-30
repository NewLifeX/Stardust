using System;
using System.Reflection;
using StarAgent;
using Xunit;

namespace Stardust.Tests;

/// <summary>升级重启入口名解析测试</summary>
/// <remarks>
/// mono 节点升级时拿不到入口程序集，进程名会退化为宿主 /usr/bin/mono-sgen，
/// 旧实现据此拼出 /usr/bin/mono-sgen.exe，升级后拉不起新进程并报“未找到可执行文件”。
/// </remarks>
public class AgentExecutableNameTests
{
    private static String? Normalize(String? name)
    {
        var mi = typeof(MyStarClient).GetMethod("NormalizeExecutableName", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(mi);

        return mi!.Invoke(null, [name]) as String;
    }

    [Fact(DisplayName = "mono 宿主名归一为 StarAgent，不再拼出不存在的 mono-sgen.exe")]
    public void Normalize_MonoHost_FallsBackToAgent()
    {
        Assert.Equal("StarAgent", Normalize("mono-sgen"));
        Assert.Equal("StarAgent", Normalize("/usr/bin/mono-sgen"));
        Assert.Equal("StarAgent", Normalize("/usr/bin/mono-sgen.exe"));
        Assert.Equal("StarAgent", Normalize("mono"));
        Assert.Equal("StarAgent", Normalize("dotnet"));
    }

    [Fact(DisplayName = "命令行入口与改名后的 exe 均能还原出真正的入口名")]
    public void Normalize_EntryPaths()
    {
        Assert.Equal("StarAgent", Normalize("/opt/star/StarAgent.exe"));
        Assert.Equal("StarAgent", Normalize("\"D:\\agent\\StarAgent.dll\""));
        Assert.Equal("StarAgent", Normalize("StarAgent.exe.del"));
        Assert.Equal("MyAgent", Normalize("MyAgent.exe"));

        Assert.Equal("StarAgent", Normalize(null));
        Assert.Equal("StarAgent", Normalize(""));
    }
}
