extern alias web;
#nullable enable
using System;
using System.IO;
using System.Reflection;
using Xunit;

namespace ServerTest.Web;

/// <summary>节点升级入口测试。校验产品版本页提供升级入口，节点在线页接收预置目标版本</summary>
public class NodeUpgradeEntryTests
{
    [Fact(DisplayName = "产品版本列表提供升级到该版本的入口")]
    public void ProductRelease_HasUpgradeLink()
    {
        // ListFields 是基类泛型静态属性，必须先跑控制器静态构造，否则拿到未定制的默认集合
        System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(web::Stardust.Web.Areas.Nodes.Controllers.ProductReleaseController).TypeHandle);

        var prop = typeof(web::Stardust.Web.Areas.Nodes.Controllers.ProductReleaseController)
            .GetProperty("ListFields", BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.FlattenHierarchy);
        Assert.NotNull(prop);

        var fields = prop!.GetValue(null);
        Assert.NotNull(fields);

        String? upgradeUrl = null;
        if (fields is System.Collections.IEnumerable items)
        {
            foreach (var item in items)
            {
                if (item == null) continue;
                var url = item.GetType().GetProperty("Url")?.GetValue(item) as String;
                if (url != null && url.Contains("NodeOnline?releaseId=")) upgradeUrl = url;
            }
        }

        Assert.NotNull(upgradeUrl);
    }

    [Fact(DisplayName = "节点在线回调产品版本跳转的目标版本并调用升级动作")]
    public void NodeOnline_Toolbar_PassesReleaseId()
    {
        var root = FindRepoRoot();
        Assert.NotNull(root);

        var controller = File.ReadAllText(Path.Combine(root!, "Stardust.Web", "Areas", "Nodes", "Controllers", "NodeOnlineController.cs"));
        Assert.Contains("ViewBag.UpgradeRelease", controller);

        var view = File.ReadAllText(Path.Combine(root!, "Stardust.Web", "Areas", "Nodes", "Views", "NodeOnline", "_List_Toolbar_Batch.cshtml"));
        Assert.Contains("ViewBag.UpgradeRelease", view);
        Assert.Contains("UpgradeTo", view);
        Assert.Contains("releaseId", view);
    }

    private static String? FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        for (var i = 0; dir != null && i < 10; i++, dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "星尘.slnx"))) return dir.FullName;
        }

        return null;
    }
}
