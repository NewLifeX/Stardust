using System.ComponentModel;
using Microsoft.AspNetCore.Mvc;
using NewLife;
using NewLife.Cube;
using NewLife.Cube.ViewModels;
using NewLife.Serialization;
using NewLife.Web;
using Stardust.Data.Nodes;
using NewLife.Remoting.Models;
using Stardust.Models;
using Stardust.Server;
using Stardust.Server.Services;
using XCode;
using XCode.Membership;
using XCode.Model;

using Stardust.Data.Platform;
namespace Stardust.Web.Areas.Nodes.Controllers;

/// <summary>节点框架。管理各节点上的 .NET 运行时版本，支持安装新版框架和卸载旧版框架</summary>
[DisplayName("节点框架")]
[Menu(70)]
[NodesArea]
public class NodeFrameworkController : ProjectScopedEntityController<Node>
{
    private readonly StarFactory _starFactory;
    private readonly DownloadTokenService _downloadTokenService;

    static NodeFrameworkController()
    {
        // 节点框架页只保留框架相关列，其余信息进入节点详情，避免三十列横向滚动
        var list = ListFields;
        list.Clear();
        var allows = new[] { "ID", "Name", "Code", "ProductCode", "Category", "CityName", "Enable", "Version", "OSKind", "Runtime", "Framework", "Frameworks", "LastActive" };
        foreach (var item in allows)
        {
            list.AddListField(item);
        }

        var df = ListFields.GetField("Name") as ListField;
        df.Url = "/Nodes/Node/Detail?Id={ID}";
        df.Target = "_blank";
    }

    public NodeFrameworkController(StarFactory starFactory, DownloadTokenService downloadTokenService)
    {
        _starFactory = starFactory;
        _downloadTokenService = downloadTokenService;
    }

    /// <summary>高级搜索。按条件分页查询</summary>
    /// <param name="p">分页参数</param>
    /// <returns>实体列表</returns>
    protected override IEnumerable<Node> Search(Pager p)
    {
        var rids = p["areaId"].SplitAsInt("/");
        var provinceId = rids.Length > 0 ? rids[0] : -1;
        var cityId = rids.Length > 1 ? rids[1] : -1;

        var projectId = p["projectId"].ToInt(-1);
        var category = p["category"];
        var product = p["product"];
        var osKind = p["osKind"];
        var version = p["version"];
        var runtime = p["runtime"];
        var framework = p["framework"];
        var arch = p["arch"];
        var enable = p["enable"]?.ToBoolean();

        var start = p["dtStart"].ToDateTime();
        var end = p["dtEnd"].ToDateTime();

        var kind = (OSKinds)osKind.ToInt(-1);
        if (kind < 0)
        {
            if (!Enum.TryParse(osKind, out kind)) kind = (OSKinds)(-1);
        }

        return Node.Search(projectId, provinceId, cityId, category, product, kind, version, runtime, framework, arch, enable, start, end, p["Q"], p);
    }

    [DisplayName("安装")]
    [EntityAuthorize((PermissionFlags)16)]
    public async Task<ActionResult> InstallFramework(String ver, String kind)
    {
        if (GetRequest("keys") == null) throw new ArgumentNullException(nameof(SelectKeys));

        ver = ver?.Trim();
        kind = kind?.Trim();

        var bf = new BatchFinder<Int32, Node>();
        bf.Add(SelectKeys.Select(e => e.ToInt()));

        var ts = new List<(String name, Task<CommandReplyModel?> task)>();
        var skips = new List<String>();
        foreach (var item in SelectKeys)
        {
            var node = ProjectScopeRules.FilterVisible(bf.FindByKey(item.ToInt()));
            if (node == null || node.Code.IsNullOrEmpty()) continue;

            // 为每个节点按 OS/Arch 解析匹配的安装包，并检查操作系统与GLIBC兼容性。
            // 版本留空或auto时，自动匹配最新的启用安装包
            var pkg = DotNetPackage.ResolveForPush(node, ver, kind, out var reason);
            if (pkg == null)
            {
                skips.Add($"{node.Name}：{reason}");
                continue;
            }

            var source = pkg.Source;
            // 配置了中转节点说明平台出不了外网：外网安装包改走平台文件缓存地址，
            // 首次下载由中转节点回源并缓存。其余来源统一补成绝对地址，附件地址再附加短时下载令牌
            if (!pkg.FileName.IsNullOrEmpty() && source.StartsWithIgnoreCase("http://", "https://") &&
                !StarServerSetting.Current.RelayNodes.IsNullOrEmpty())
                source = "/files/dotnet/" + pkg.FileName;
            if (!source.IsNullOrEmpty())
                source = DownloadSourceHelper.Absolutize(source, GetBaseUri(), s => _downloadTokenService.AppendToken(s, StarServerSetting.Current.AttachmentTokenExpire));

            var fmodel = new FrameworkModel
            {
                Version = $"{pkg.Version}-{pkg.Kind}",
                BaseUrl = source,
                Force = true,
            };

            ts.Add((node.Name, _starFactory.SendNodeCommandAsync(node.Code, "framework/install", fmodel.ToJson(), 0, 30 * 24 * 3600, 0, HttpContext.RequestAborted)));
        }

        if (ts.Count == 0)
        {
            if (skips.Count > 0) return JsonRefresh("没有可推送的节点！\n" + String.Join("\n", skips));
            return JsonRefresh("没有找到匹配的安装包，请检查版本和安装类型");
        }

        await Task.WhenAll(ts.Select(t => t.task));
        var success = ts.Count(t => t.task.Result != null);
        var timeout = ts.Count(t => t.task.Result == null);
        var msg = $"操作成功！下发{ts.Count}个，响应{success}个，超时{timeout}个";
        foreach (var (name, task) in ts)
        {
            var reply = task.Result;
            if (reply != null)
                msg += $"\n{name}: {reply.Data ?? "(无返回数据)"}";
        }
        if (skips.Count > 0) msg += $"\n跳过{skips.Count}个：\n" + String.Join("\n", skips);
        return JsonRefresh(msg);
    }

    [DisplayName("卸载")]
    [EntityAuthorize((PermissionFlags)16)]
    public async Task<ActionResult> UninstallFramework(String ver)
    {
        if (GetRequest("keys") == null) throw new ArgumentNullException(nameof(SelectKeys));
        if (ver.IsNullOrEmpty()) throw new ArgumentNullException(nameof(ver));

        ver = ver.Trim();

        var bf = new BatchFinder<Int32, Node>();
        bf.Add(SelectKeys.Select(e => e.ToInt()));

        var model = new FrameworkModel { Version = ver, BaseUrl = null, Force = true };
        var args = model.ToJson();

        var ts = new List<(String name, Task<CommandReplyModel?> task)>();
        foreach (var item in SelectKeys)
        {
            var node = ProjectScopeRules.FilterVisible(bf.FindByKey(item.ToInt()));
            if (node != null && !node.Code.IsNullOrEmpty())
            {
                ts.Add((node.Name, _starFactory.SendNodeCommandAsync(node.Code, "framework/uninstall", args, 0, 30 * 24 * 3600, 0, HttpContext.RequestAborted)));
            }
        }

        await Task.WhenAll(ts.Select(t => t.task));
        var success = ts.Count(t => t.task.Result != null);
        var timeout = ts.Count(t => t.task.Result == null);
        var msg = $"操作成功！下发{ts.Count}个，响应{success}个，超时{timeout}个";
        foreach (var (name, task) in ts)
        {
            var reply = task.Result;
            if (reply != null)
                msg += $"\n{name}: {reply.Data ?? "(无返回数据)"}";
        }

        return JsonRefresh(msg);
    }

    /// <summary>取当前请求的服务端基础地址，用于把安装包相对路径补成绝对地址</summary>
    /// <returns>如 http://10.0.0.2:6601</returns>
    private String GetBaseUri()
    {
        var uri = Request.GetRawUrl().ToString();
        var p = uri.IndexOf('/', "https://".Length);
        if (p > 0) uri = uri[..p];

        return uri;
    }
}
