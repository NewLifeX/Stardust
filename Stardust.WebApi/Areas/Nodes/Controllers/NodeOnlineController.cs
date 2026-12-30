using System.ComponentModel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using NewLife;
using NewLife.Cube;
using NewLife.Cube.Extensions;
using NewLife.Cube.ViewModels;
using NewLife.Remoting.Models;
using NewLife.Serialization;
using NewLife.Web;
using Stardust.Data.Nodes;
using Stardust.Data.Platform;
using XCode.Membership;
using static Stardust.Data.Nodes.NodeOnline;
using Node = Stardust.Data.Nodes.Node;

namespace Stardust.Web.Areas.Nodes.Controllers;

/// <summary>节点在线。管理节点 WebSocket 长连接会话，查看各节点实时在线状态和性能指标</summary>
[Menu(80)]
[NodesArea]
public class NodeOnlineController : NodesEntityController<NodeOnline>
{
    private readonly StarFactory _starFactory;

    static NodeOnlineController()
    {
        //ListFields.RemoveField("SessionID", "IP", "ProvinceID", "CityID", "Macs", "Token");

        var list = ListFields;
        list.Clear();
        var allows = new[] { "ID", "ProjectName", "Name", "Category", "ProductCode", "CityName", "Address", "PingCount", "LongLink", "Version", "OSKind", "IP", "AvailableMemory", "MemoryUsed", "AvailableFreeSpace", "SpaceUsed", "CpuRate", "ProcessCount", __.Signal, __.Offset, "UplinkSpeed", "DownlinkSpeed", "IntranetScore", "InternetScore", "TraceId", "LocalTime", "CreateTime", "UpdateTime", "UpdateIP" };
        foreach (var item in allows)
        {
            list.AddListField(item);
        }

        {
            var df = ListFields.GetField("Name") as ListField;
            df.Text = "{Name}";
            df.Url = "/Nodes/Node/Detail?Id={NodeID}";
            df.Target = "_blank";
        }

        ListFields.TraceUrl();
    }

    public NodeOnlineController(StarFactory starFactory) => _starFactory = starFactory;

    /// <summary>高级搜索。按条件分页查询</summary>
    /// <param name="p">分页参数</param>
    /// <returns>实体列表</returns>
    protected override IEnumerable<NodeOnline> Search(Pager p)
    {
        var nodeId = p["nodeId"].ToInt(-1);
        var rids = p["areaId"].SplitAsInt("/");
        var provinceId = rids.Length > 0 ? rids[0] : -1;
        var cityId = rids.Length > 1 ? rids[1] : -1;

        var projectId = p["projectId"].ToInt(-1);
        var category = p["category"];
        var start = p["dtStart"].ToDateTime();
        var end = p["dtEnd"].ToDateTime();

        p.RetrieveState = true;

        return NodeOnline.Search(projectId, nodeId, provinceId, cityId, category, start, end, p["Q"], p);
    }

    /// <summary>行级掩码规则（声明式，替代分散的 CropRow，语义逐键保真）：
    /// 列表行/导出 Token 值级置 null（键不删，task-94 一期脱敏）；详情/写视图不掩码（原行为：无 override）。
    /// 注：ListFields 已显式重建且不含 Token，此掩码为纵深防御（未来 allows 变更时兜底）。</summary>
    private static readonly Dictionary<String, Object> _masks = new(StringComparer.OrdinalIgnoreCase) { ["Token"] = null };

    /// <summary>仅列表/导出掩码（导出经掩码视图回退=List），详情/写视图不掩码（原行为）。</summary>
    protected override IDictionary<String, Object> GetRowMasks(ViewKinds view) => view == ViewKinds.List ? _masks : null;

    public async Task<ActionResult> Trace(Int32 id)
    {
        var node = ProjectScopeRules.FilterVisible(Node.FindByID(id));
        if (node != null)
        {
            await _starFactory.SendNodeCommandAsync(node.Code, "截屏", cancellationToken: HttpContext.RequestAborted);
            await _starFactory.SendNodeCommandAsync(node.Code, "抓日志", cancellationToken: HttpContext.RequestAborted);
        }

        return JsonRefresh("已发送命令");
    }

    /// <summary>批量升级错峰间隔（秒）</summary>
    /// <remarks>
    /// 升级包约 2MB，文件服务出口带宽有限，几十个节点同时下载会互相挤占带宽。
    /// 把命令执行时间排到未来，接口立即返回，节点按各自时间点开始下载，避免并发送达引发集体超时。
    /// </remarks>
    private const Int32 UpgradeScheduleInterval = 3;

    [DisplayName("检查更新")]
    [EntityAuthorize((PermissionFlags)16)]
    public async Task<ActionResult> CheckUpgrade()
    {
        var ts = new List<(String name, Task<CommandReplyModel?> task)>();
        foreach (var item in SelectKeys)
        {
            var online = ProjectScopeRules.FilterVisible(NodeOnline.FindById(item.ToInt()));
            if (online?.Node != null)
            {
                // 错峰执行：每个节点依次延后 3 秒开始，接口本身不等待
                var startTime = (ts.Count + 1) * UpgradeScheduleInterval;

                ts.Add((online.Name, _starFactory.SendNodeCommandAsync(online.Node.Code, "node/upgrade", null, startTime, 3600, 3, HttpContext.RequestAborted)));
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

    [DisplayName("升级到版本")]
    [EntityAuthorize((PermissionFlags)16)]
    public async Task<ActionResult> UpgradeTo(String releaseId)
    {
        if (releaseId.IsNullOrEmpty()) throw new ArgumentNullException(nameof(releaseId));

        var release = ProjectScopeRules.FilterVisible(ProductRelease.FindById(releaseId.ToInt()));
        if (release == null) return JsonRefresh("指定版本不存在！");

        var ts = new List<(String name, Task<CommandReplyModel?> task)>();
        var skipCount = 0;
        foreach (var item in SelectKeys)
        {
            var online = ProjectScopeRules.FilterVisible(NodeOnline.FindById(item.ToInt()));
            if (online?.Node != null)
            {
                // 手动升级到指定版本，允许使用未启用自动升级的版本
                var pkg = release.MatchPackage(online.Node, false);
                if (pkg == null)
                {
                    skipCount++;
                    continue;
                }

                // 错峰执行：每个节点依次延后 3 秒开始，接口本身不等待
                var startTime = (ts.Count + 1) * UpgradeScheduleInterval;

                // 手工升级到指定版本：下发通道与版本，代理据此拉取指定版本，不受自动去重与通道限制
                var args = $"channel={release.Channel}&version={release.Version}";
                ts.Add((online.Name, _starFactory.SendNodeCommandAsync(online.Node.Code, "node/upgrade", args, startTime, 3600, 0, HttpContext.RequestAborted)));
            }
        }

        if (ts.Count == 0) return JsonRefresh($"选中节点均无匹配的包。跳过{skipCount}个");

        await Task.WhenAll(ts.Select(t => t.task));

        var success = ts.Count(t => t.task.Result != null);
        var timeout = ts.Count(t => t.task.Result == null);
        var msg = $"操作成功！下发{ts.Count}个，响应{success}个，超时{timeout}个，跳过{skipCount}个";
        foreach (var (name, task) in ts)
        {
            var reply = task.Result;
            if (reply != null)
                msg += $"\n{name}: {reply.Data ?? "(无返回数据)"}";
        }

        return JsonRefresh(msg);
    }

    [DisplayName("同步时间")]
    [EntityAuthorize((PermissionFlags)16)]
    public async Task<ActionResult> SyncTime()
    {
        var ts = new List<(String name, Task<CommandReplyModel?> task)>();
        foreach (var item in SelectKeys)
        {
            var online = ProjectScopeRules.FilterVisible(NodeOnline.FindById(item.ToInt()));
            if (online?.Node != null)
            {
                ts.Add((online.Name, _starFactory.SendNodeCommandAsync(online.Node.Code, "node/syncTime", null, 0, 600, 5, HttpContext.RequestAborted)));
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

    [DisplayName("重启服务")]
    [EntityAuthorize((PermissionFlags)32)]
    public async Task<ActionResult> Restart()
    {
        var ts = new List<(String name, Task<CommandReplyModel?> task)>();
        foreach (var item in SelectKeys)
        {
            var online = ProjectScopeRules.FilterVisible(NodeOnline.FindById(item.ToInt()));
            if (online?.Node != null)
            {
                ts.Add((online.Name, _starFactory.SendNodeCommandAsync(online.Node.Code, "node/restart", null, 0, 600, 5, HttpContext.RequestAborted)));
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

    [DisplayName("重启系统")]
    [EntityAuthorize((PermissionFlags)64)]
    public async Task<ActionResult> Reboot()
    {
        var ts = new List<(String name, Task<CommandReplyModel?> task)>();
        foreach (var item in SelectKeys)
        {
            var online = ProjectScopeRules.FilterVisible(NodeOnline.FindById(item.ToInt()));
            if (online?.Node != null)
            {
                ts.Add((online.Name, _starFactory.SendNodeCommandAsync(online.Node.Code, "node/reboot", null, 0, 600, 5, HttpContext.RequestAborted)));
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

    [DisplayName("执行命令")]
    [EntityAuthorize((PermissionFlags)16)]
    public async Task<ActionResult> Execute(String command, String argument)
    {
        if (GetRequest("keys") == null) throw new ArgumentNullException(nameof(SelectKeys));
        if (command.IsNullOrEmpty()) throw new ArgumentNullException(nameof(command));

        var ts = new List<(String name, Task<CommandReplyModel?> task)>();
        foreach (var item in SelectKeys)
        {
            var online = ProjectScopeRules.FilterVisible(NodeOnline.FindById(item.ToInt()));
            if (online != null && online.Node != null)
            {
                ts.Add((online.Name, _starFactory.SendNodeCommandAsync(online.Node.Code, command, argument, 0, 300, 0, HttpContext.RequestAborted)));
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
}
