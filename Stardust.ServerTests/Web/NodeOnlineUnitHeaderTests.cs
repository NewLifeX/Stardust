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

        Assert.Equal("Free memory (M)", headers["AvailableMemory"]);
        Assert.Equal("Used memory (M)", headers["MemoryUsed"]);
        Assert.Equal("Free disk (M)", headers["AvailableFreeSpace"]);
        Assert.Equal("Used disk (M)", headers["SpaceUsed"]);
        Assert.Equal("Offset (ms)", headers["Offset"]);
        Assert.Equal("CPU usage (%)", headers["CpuRate"]);
    }

    [Fact(DisplayName = "单位表头按语言翻译，中文与英文都带单位")]
    public void UnitHeaders_Localized()
    {
        RuntimeHelpers.RunModuleConstructor(typeof(Stardust.Data.Configs.ConfigData).Module.ModuleHandle);

        var old = Localization.Culture;
        try
        {
            Localization.Culture = new CultureInfo("en");
            Assert.Equal("Free memory (M)", Localization.Translate("Free memory (M)"));
            Assert.Equal("Offset (ms)", Localization.Translate("Offset (ms)"));

            Localization.Culture = new CultureInfo("zh-Hans");
            Assert.Equal("可用内存(M)", Localization.Translate("Free memory (M)"));
            Assert.Equal("CPU率(%)", Localization.Translate("CPU usage (%)"));

            Localization.Culture = new CultureInfo("de");
            Assert.Equal("Verfügbarer Speicher (M)", Localization.Translate("Free memory (M)"));
        }
        finally
        {
            Localization.Culture = old;
        }
    }
}
