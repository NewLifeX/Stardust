extern alias web;
#nullable enable
using System;
using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using NewLife;
using Xunit;

namespace ServerTest.Web;

/// <summary>节点在线列表单位表头测试。校验内存/磁盘/偏移/处理器列带单位，且单位词条随语言翻译</summary>
[Collection("Localization")]
public class NodeOnlineUnitHeaderTests
{
    [Fact(DisplayName = "节点在线列表的内存磁盘偏移处理器列带单位")]
    public void NodeOnline_MetricHeaders_HaveUnit()
    {
        RuntimeHelpers.RunClassConstructor(typeof(web::Stardust.Web.Areas.Nodes.Controllers.NodeOnlineController).TypeHandle);

        var prop = typeof(web::Stardust.Web.Areas.Nodes.Controllers.NodeOnlineController)
            .GetProperty("ListFields", BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.FlattenHierarchy);
        Assert.NotNull(prop);

        var fields = prop!.GetValue(null) as IEnumerable;
        Assert.NotNull(fields);

        var headers = new System.Collections.Generic.Dictionary<String, String?>();
        foreach (var item in fields!)
        {
            if (item == null) continue;
            var t = item.GetType();
            var name = t.GetProperty("Name")?.GetValue(item) as String;
            if (name == null) continue;
            headers[name] = t.GetProperty("Header")?.GetValue(item) as String;
        }

        Assert.Equal("可用内存(M)", headers["AvailableMemory"]);
        Assert.Equal("已用内存(M)", headers["MemoryUsed"]);
        Assert.Equal("可用磁盘(M)", headers["AvailableFreeSpace"]);
        Assert.Equal("已用磁盘(M)", headers["SpaceUsed"]);
        Assert.Equal("偏移(ms)", headers["Offset"]);
        Assert.Equal("CPU率(%)", headers["CpuRate"]);
    }

    [Fact(DisplayName = "单位表头提供英文译文而不是原样中文")]
    public void UnitHeaders_Localized()
    {
        RuntimeHelpers.RunModuleConstructor(typeof(Stardust.Data.Configs.ConfigData).Module.ModuleHandle);

        var old = Localization.Culture;
        try
        {
            Localization.Culture = new CultureInfo("en");

            Assert.Equal("Free memory (M)", Localization.Translate("可用内存(M)"));
            Assert.Equal("Used disk (M)", Localization.Translate("已用磁盘(M)"));
            Assert.Equal("Offset (ms)", Localization.Translate("偏移(ms)"));
            Assert.Equal("CPU usage (%)", Localization.Translate("CPU率(%)"));
        }
        finally
        {
            Localization.Culture = old;
        }
    }
}
