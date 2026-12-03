using System.ComponentModel;
using Microsoft.AspNetCore.Mvc;
using NewLife;
using NewLife.Cube;
using NewLife.Cube.ViewModels;
using NewLife.Web;
using Stardust.Data.Deployment;
using Stardust.Models;
using Stardust.Server;
using Stardust.Server.Services;
using XCode.Membership;

namespace Stardust.Web.Areas.Nodes.Controllers;

/// <summary>资源中转。平台让可上外网的节点代取文件或网页，结果写入附件表</summary>
[DisplayName("资源中转")]
[Menu(56, true, Icon = "fa-exchange")]
[NodesArea]
public class RelayController : NodesEntityController<Attachment>
{
    private readonly RelayService _relayService;

    static RelayController()
    {
        var list = ListFields;
        list.Clear();
        var allows = new[] { "Id", "Category", "FileName", "Source", "Size", "Hash", "Enable", "UploadTime", "UpdateTime" };
        foreach (var item in allows)
        {
            list.AddListField(item);
        }

        {
            var df = ListFields.GetField("FileName") as ListField;
            df.Url = "/cube/file?id={Id}";
            df.Target = "_blank";
        }
        {
            var df = ListFields.AddListField("State", null, "Enable");
            df.DisplayName = "状态";
            df.Header = "状态";
            df.GetValue = e => e is Attachment att ? GetStateText(att) : null;
        }
        {
            var df = ListFields.AddListField("Mode", null, "State");
            df.DisplayName = "模式";
            df.Header = "模式";
            df.GetValue = e => e is Attachment att ? GetModeText(att) : null;
        }
        {
            var df = ListFields.AddListField("RelayNode", null, "Mode");
            df.DisplayName = "中转节点";
            df.Header = "中转节点";
            df.GetValue = e => e is Attachment att ? RelayService.GetState(att)?.Node : null;
        }
        {
            var df = ListFields.AddListField("Message", null, "UpdateTime");
            df.DisplayName = "消息";
            df.Header = "消息";
            df.GetValue = e => e is Attachment att ? RelayService.GetState(att)?.Msg : null;
        }
    }

    /// <summary>实例化</summary>
    /// <param name="relayService">资源中转服务</param>
    public RelayController(RelayService relayService) => _relayService = relayService;

    /// <summary>高级搜索。按条件分页查询</summary>
    /// <param name="p">分页参数</param>
    /// <returns>实体列表</returns>
    protected override IEnumerable<Attachment> Search(Pager p)
    {
        var category = p["category"];
        var enable = p["enable"]?.ToBoolean();
        var start = p["dtStart"].ToDateTime();
        var end = p["dtEnd"].ToDateTime();

        return Attachment.SearchRelay(category, enable, start, end, p["Q"], p);
    }

    /// <summary>新建文件下载任务</summary>
    /// <param name="url">源地址</param>
    /// <param name="fileName">文件名。可空，自动从地址推导</param>
    /// <returns></returns>
    [DisplayName("新建下载")]
    [EntityAuthorize(PermissionFlags.Update)]
    public async Task<ActionResult> CreateTask(String url, String? fileName)
    {
        if (url.IsNullOrEmpty()) return Json(400, "源地址不能为空");

        try
        {
            var att = await _relayService.CreateAsync(url.Trim(), fileName, RelayModes.File, cancellationToken: HttpContext.RequestAborted);
            return JsonRefresh($"任务已创建：{att.FileName}");
        }
        catch (Exception ex)
        {
            return Json(500, ex.Message);
        }
    }

    /// <summary>新建网页抓取任务</summary>
    /// <param name="url">源地址</param>
    /// <param name="fileName">保存文件名。可空</param>
    /// <returns></returns>
    [DisplayName("抓取网页")]
    [EntityAuthorize(PermissionFlags.Update)]
    public async Task<ActionResult> CreateText(String url, String? fileName)
    {
        if (url.IsNullOrEmpty()) return Json(400, "源地址不能为空");

        try
        {
            var att = await _relayService.CreateAsync(url.Trim(), fileName.IsNullOrEmpty() ? "page.html" : fileName, RelayModes.Text, cancellationToken: HttpContext.RequestAborted);
            return JsonRefresh($"抓取任务已创建：{att.FileName}");
        }
        catch (Exception ex)
        {
            return Json(500, ex.Message);
        }
    }

    /// <summary>重试失败任务</summary>
    /// <param name="id">附件编号</param>
    /// <returns></returns>
    [DisplayName("重试")]
    [EntityAuthorize(PermissionFlags.Update)]
    public async Task<ActionResult> Retry(Int64 id)
    {
        try
        {
            var rs = await _relayService.RetryAsync(id, HttpContext.RequestAborted);
            return rs ? JsonRefresh("已重新下发中转任务") : Json(500, "重试失败，请检查中转节点是否在线");
        }
        catch (Exception ex)
        {
            return Json(500, ex.Message);
        }
    }

    /// <summary>预览文本结果。仅文本附件可用</summary>
    /// <param name="id">附件编号</param>
    /// <returns></returns>
    [DisplayName("预览")]
    public async Task<ActionResult> Preview(Int64 id)
    {
        var att = Attachment.Find(Attachment.__.Id, id);
        if (att == null || !att.Enable) return NotFound();

        var file = att.GetFilePath(StarServerSetting.Current.UploadPath);
        if (file.IsNullOrEmpty() || !System.IO.File.Exists(file)) return NotFound();

        var text = await System.IO.File.ReadAllTextAsync(file, HttpContext.RequestAborted);
        return Content(text, att.ContentType.IsNullOrEmpty() ? "text/plain" : att.ContentType);
    }

    #region 辅助
    private static String? GetStateText(Attachment att)
    {
        if (att.Enable) return L.T("成功"); // ui

        // 停用态只有两种：有错误消息即失败，否则仍在下载
        var state = RelayService.GetState(att);
        return state?.Msg == null ? L.T("下载中") : L.T("失败"); // ui
    }

    private static String? GetModeText(Attachment att) => att.Category switch
    {
        "RelayText" => L.T("文本"), // ui
        "RelayCache" => L.T("缓存"), // ui
        _ => L.T("文件"), // ui
    };
    #endregion
}
