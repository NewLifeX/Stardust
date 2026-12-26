using System.ComponentModel;
using Stardust.Data.Monitors;
using Stardust.Server.Services;
using Xunit;

namespace ServerTest.Services;

/// <summary>应用日统计分类测试</summary>
public class AppDayStatServiceTests
{
    [Fact]
    [DisplayName("应用日统计按主类型分类，页面/错误/性能与自定义类型统一计入其它")]
    public void AggregateCategories_GroupsPrimaryAndOtherKinds()
    {
        var items = new List<TraceDayStat>
        {
            new() { Type = "api", Total = 1 },
            new() { Type = "http", Total = 2 },
            new() { Type = "db", Total = 3 },
            new() { Type = "mq", Total = 4 },
            new() { Type = "redis", Total = 5 },
            new() { Type = "other", Total = 6 },
            new() { Type = "page", Total = 7 },
            new() { Type = "error", Total = 8 },
            new() { Type = "vital", Total = 9 },
            new() { Type = "ai", Total = 10 },
        };
        var stat = new AppDayStat();

        AppDayStatService.AggregateCategories(stat, items);

        Assert.Equal(1, stat.Apis);
        Assert.Equal(2, stat.Https);
        Assert.Equal(3, stat.Dbs);
        Assert.Equal(4, stat.Mqs);
        Assert.Equal(5, stat.Redis);
        Assert.Equal(40, stat.Others);
        Assert.Equal(items.Sum(e => e.Total), stat.Apis + stat.Https + stat.Dbs + stat.Mqs + stat.Redis + stat.Others);
    }
}
