using System.ComponentModel;
using Microsoft.AspNetCore.Mvc;
using NewLife;
using NewLife.Cube;
using NewLife.Cube.Extensions;
using NewLife.Cube.ViewModels;
using NewLife.Web;
using Stardust.Data.Deployment;
using Stardust.Web.Services;
using Stardust.Data.Platform;
using XCode.Membership;

namespace Stardust.Web.Areas.Deployment.Controllers;

/// <summary>应用部署节点。部署集在各节点的部署状态与操作</summary>
[Menu(88, false)]
[DeploymentArea]
public class AppDeployNodeController : DeploymentEntityController<AppDeployNode>
{
    static AppDeployNodeController()
    {
        ListFields.RemoveCreateField();
        AddFormFields.RemoveCreateField();
        ListFields.LocalizedTraceUrl();

        // 应用程序版本由心跳自动回填（AppDeployNode.Fill(AppOnline)/Fill(AppInfo)），install 发布回填部署版本（Version），均不开放手工编辑
        AddFormFields.RemoveField("AppVersion");
        EditFormFields.RemoveField("AppVersion");

        LogOnChange = true;

        {
            var df = ListFields.GetField("DeployName") as ListField;
            df.Url = "/Deployment/AppDeploy?deployId={DeployId}";
        }
        {
            var df = ListFields.AddListField("NodeOS", null, "NodeName");
            df.DisplayName = "操作系统";
            df.Header = "操作系统";
            df.GetValue = e => e is AppDeployNode entity && entity.Node != null ? PlatformHelper.GetNodePlatform(entity.Node).os.ToString() : null;
        }
        {
            var df = ListFields.AddListField("NodeArch", null, "NodeOS");
            df.DisplayName = "指令集";
            df.Header = "指令集";
            df.GetValue = e => e is AppDeployNode entity && entity.Node != null ? PlatformHelper.GetNodePlatform(entity.Node).arch.ToString() : null;
        }
        {
            var df = AddFormFields.GetField("NodeName") as FormField;
            df.GroupView = "_Form_SelectNode";
        }
        {
            var df = EditFormFields.GetField("NodeName") as FormField;
            df.GroupView = "_Form_SelectNode";
        }
        {
            var df = DetailFields.GetField("NodeName") as FormField;
            df.GroupView = "_Form_SelectNode";
        }
    }

    private readonly DeployService _deployService;
    public AppDeployNodeController(DeployService deployService)
    {
        _deployService = deployService;
    }

    /// <summary>高级搜索。按条件分页查询</summary>
    /// <param name="p">分页参数</param>
    /// <returns>实体列表</returns>
    protected override IEnumerable<AppDeployNode> Search(Pager p)
    {
        var id = p["id"].ToInt(-1);
        if (id > 0)
        {
            var entity = ProjectScopeRules.FilterVisible(AppDeployNode.FindById(id));
            if (entity != null) return [entity];
        }

        var deployId = p["deployId"].ToInt(-1);
        var appId = p["appId"].ToInt(-1);
        var nodeId = p["nodeId"].ToInt(-1);
        var enable = p["enable"]?.ToBoolean();

        PageSetting.EnableAdd = deployId > 0 || appId > 0;
        PageSetting.EnableNavbar = false;

        // 部署集优先：按部署集直接过滤其节点
        if (deployId > 0) return AppDeployNode.Search(deployId, nodeId, enable, p["Q"], p);

        // 按应用：先换取该应用全部部署集 Id，再按集合过滤；应用无部署集即无节点
        if (appId > 0)
        {
            var setIds = ProjectScopeRules.FilterVisible(AppDeploy.FindAllByAppId(appId)).Select(e => e.Id).ToArray();
            if (setIds.Length == 0) return [];

            return AppDeployNode.Search(setIds, nodeId, enable, p["Q"], p);
        }

        return AppDeployNode.Search(-1, nodeId, enable, p["Q"], p);
    }

    protected override Boolean Valid(AppDeployNode entity, DataObjectMethodType type, Boolean post)
    {
        if (!post) return base.Valid(entity, type, post);

        var node = entity.Node;
        if (node != null) entity.IP = node.IP;

        entity.FixOldUserName();
        entity.Deploy?.Fix();

        return base.Valid(entity, type, post);
    }

    protected override Int32 OnInsert(AppDeployNode entity)
    {
        var rs = base.OnInsert(entity);
        entity.Deploy?.Fix();
        return rs;
    }

    protected override Int32 OnUpdate(AppDeployNode entity)
    {
        var rs = base.OnUpdate(entity);
        entity.Deploy?.Fix();
        return rs;
    }

    protected override Int32 OnDelete(AppDeployNode entity)
    {
        var rs = base.OnDelete(entity);
        entity.Deploy?.Fix();
        return rs;
    }

    /// <summary>执行操作</summary>
    /// <param name="act">操作。install/start/stop/restart/uninstall</param>
    /// <param name="id">节点编号</param>
    /// <returns></returns>
    [EntityAuthorize(PermissionFlags.Update)]
    public async Task<ActionResult> Operate(String act, Int32 id)
    {
        var dn = ProjectScopeRules.FilterVisible(AppDeployNode.FindById(id));
        if (dn == null || dn.Node == null || dn.Deploy == null) return Json(500, $"[{id}]不存在");

        var deployName = dn.DeployName;
        if (deployName.IsNullOrEmpty()) deployName = dn.Deploy?.Name;
        await _deployService.Control(dn.Deploy, dn, act, UserHost, 0, 0, cancellationToken: HttpContext.RequestAborted);

        return JsonRefresh($"在节点[{dn.NodeName}]上对应用[{deployName}]执行[{act}]操作", 1);
    }

    /// <summary>批量执行操作</summary>
    /// <param name="act">操作。install/start/stop/restart/uninstall</param>
    /// <returns></returns>
    [EntityAuthorize(PermissionFlags.Update)]
    public async Task<ActionResult> BatchOperate(String act)
    {
        var ts = new List<Task>();
        var ids = SelectKeys.Select(e => e.ToInt()).Where(e => e > 0).Distinct().ToList();
        foreach (var id in ids)
        {
            var dn = ProjectScopeRules.FilterVisible(AppDeployNode.FindById(id));
            if (dn != null && dn.Node != null && dn.Deploy != null)
            {
                ts.Add(_deployService.Control(dn.Deploy, dn, act, UserHost, dn.Delay, 0, cancellationToken: HttpContext.RequestAborted));
            }
        }

        await Task.WhenAll(ts);

        return JsonRefresh($"批量执行[{act}]操作", 1);
    }

    /// <summary>列出节点上配置的日志文件</summary>
    [EntityAuthorize(PermissionFlags.Detail)]
    public async Task<ActionResult> LogFiles(Int32 id)
    {
        var dn = ProjectScopeRules.FilterVisible(AppDeployNode.FindById(id));
        if (dn == null || dn.Node == null) return Json(500, $"[{id}]不存在");

        try
        {
            var rs = await _deployService.ListLogFilesAsync(dn, HttpContext.RequestAborted);
            return Json(0, null, rs);
        }
        catch (Exception ex)
        {
            return Json(500, ex.Message);
        }
    }

    /// <summary>读取日志文件尾部</summary>
    [EntityAuthorize(PermissionFlags.Detail)]
    public async Task<ActionResult> LogTail(Int32 id, String file, Int64 offset = 0, Int32 maxBytes = 262144)
    {
        var dn = ProjectScopeRules.FilterVisible(AppDeployNode.FindById(id));
        if (dn == null || dn.Node == null) return Json(500, $"[{id}]不存在");
        if (file.IsNullOrEmpty()) return Json(500, "请指定日志文件名");

        try
        {
            var rs = await _deployService.TailLogFileAsync(dn, file, offset, maxBytes, HttpContext.RequestAborted);
            return Json(0, null, rs);
        }
        catch (Exception ex)
        {
            return Json(500, ex.Message);
        }
    }
}
