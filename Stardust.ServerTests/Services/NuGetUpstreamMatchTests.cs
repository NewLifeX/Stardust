#nullable enable
using System;
using Stardust.Server.Services;
using Xunit;

namespace ServerTest.Services;

/// <summary>上游 NuGet 通配符匹配测试。覆盖 NewLife.* 等模式、逗号/分号分隔与大小写不敏感</summary>
public class NuGetUpstreamMatchTests
{
    [Theory(DisplayName = "通配符匹配 NewLife 系列包")]
    [InlineData("NewLife.*", "NewLife.Core", true)]
    [InlineData("NewLife.*", "NewLife.XCode", true)]
    [InlineData("NewLife.*", "NewLifeXCode", false)]
    [InlineData("NewLife.*", "newlife.core", true)]
    [InlineData("NewLife.*", "MySql.Data", false)]
    [InlineData("NewLife.*;MySql.Data.*", "MySql.Data", false)]
    [InlineData("NewLife.*,MySql.Data.*", "MySql.Data", false)]
    [InlineData("NewLife.*,MySql.Data.*", "Dapper", false)]
    [InlineData("NewLife.*;MySql.Data.*", "MySql.Data.EntityFrameworkCore", true)]
    [InlineData("NewLife.*;MySql.Data.*", "NewLife.Core", true)]
    [InlineData("*", "anything", true)]
    [InlineData("New*", "NewLife.Core", true)]
    [InlineData("New*.core", "NewLife.Core", true)]
    [InlineData("New*.core", "NewLife.XCode", false)]
    public void Match_Patterns(String patterns, String id, Boolean expected)
    {
        Assert.Equal(expected, NuGetUpstreamService.Match(patterns, id));
    }

    [Fact(DisplayName = "未配置通配符时不缓存任何包")]
    public void Match_EmptyPatterns_MatchesNone()
    {
        Assert.False(NuGetUpstreamService.Match("", "NewLife.Core"));
        Assert.False(NuGetUpstreamService.Match(null, "NewLife.Core"));
    }

    [Fact(DisplayName = "空包名不匹配")]
    public void Match_EmptyId_ReturnsFalse() => Assert.False(NuGetUpstreamService.Match("NewLife.*", ""));
}
