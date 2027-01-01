extern alias web;
#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Stardust.Data.Nodes;
using Xunit;

namespace ServerTest.Web;

/// <summary>产品发布包入口与列表展示测试。校验侧栏不再单列、从产品版本跳转，以及列表字段和运行时显示</summary>
public class ProductPackageMenuTests
{
    private static Type PackageControllerType => typeof(web::Stardust.Web.Areas.Nodes.Controllers.ProductPackageController);

    private static IList<Object> GetListFields(Type controllerType)
    {
        RuntimeHelpers.RunClassConstructor(controllerType.TypeHandle);

        var prop = controllerType.GetProperty("ListFields", BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.FlattenHierarchy);
        Assert.NotNull(prop);

        var fields = prop!.GetValue(null) as IEnumerable;
        Assert.NotNull(fields);

        return fields!.Cast<Object>().ToList();
    }

    [Fact(DisplayName = "产品发布包不占左侧菜单，由产品版本列表跳转进入")]
    public void ProductPackage_HiddenFromMenu_AndOpenedFromRelease()
    {
        var attr = PackageControllerType.GetCustomAttributes(false).FirstOrDefault(e => e.GetType().Name == "MenuAttribute");
        Assert.NotNull(attr);

        var type = attr!.GetType();
        Assert.Equal(false, type.GetProperty("Visible")?.GetValue(attr));
        // Cube 6.17.2026.1202 正式版尚无 MenuAttribute.Searchable，待上游下一正式版提供后恢复“不参与全局菜单搜索”的断言。
        Assert.Equal("fa-table", type.GetProperty("Icon")?.GetValue(attr));
        Assert.False(String.IsNullOrEmpty(type.GetProperty("LastUpdate")?.GetValue(attr) as String));

        var fields = GetListFields(typeof(web::Stardust.Web.Areas.Nodes.Controllers.ProductReleaseController));
        var link = fields.FirstOrDefault(e => (e.GetType().GetProperty("Url")?.GetValue(e) as String)?.Contains("ProductPackage?releaseId=") == true);
        Assert.NotNull(link);
        Assert.Equal("_frame", link!.GetType().GetProperty("Target")?.GetValue(link));
    }

    [Fact(DisplayName = "产品发布包列表隐藏升级源与文件哈希，目标运行时按标准名称显示")]
    public void ProductPackage_ListFields_HideTechnicalColumns_AndFormatRuntime()
    {
        var fields = GetListFields(PackageControllerType);
        var names = fields.Select(e => e.GetType().GetProperty("Name")?.GetValue(e) as String).ToList();

        Assert.DoesNotContain("Source", names);
        Assert.DoesNotContain("FileHash", names);
        Assert.Contains("TargetRuntime", names);
        Assert.Contains("FileName", names);

        var runtime = fields.First(e => (e.GetType().GetProperty("Name")?.GetValue(e) as String) == "TargetRuntime");
        var getter = runtime.GetType().GetProperty("GetValue")?.GetValue(runtime) as Delegate;
        Assert.NotNull(getter);

        var package = new ProductPackage { TargetRuntime = "4", FileName = "staragent461.zip" };
        Assert.Equal("net4.6.1", getter!.DynamicInvoke(package));
    }
}
