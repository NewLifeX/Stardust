using NewLife;
using NewLife.Log;
using NewLife.Remoting;
using NewLife.Remoting.Models;
using Stardust.Data;
using Stardust.Data.Deployment;
using Stardust.Data.Nodes;
using Stardust.Models;
using Stardust.Storages;

namespace Stardust.Server.Services;

/// <summary>文件上传服务。把中转节点取回的文件落库到附件表</summary>
/// <remarks>
/// 平台先插入停用附件再下发任务，因此“附件存在 + 停用 + 分类属于中转 + 派发节点一致”就构成上传授权，
/// 不需要任何白名单。没有中性上传入口，节点不能凭空往附件表写文件。
/// </remarks>
public class FileUploadService(StarServerSetting setting, RelayService relayService, IFileStorage fileStorage)
{
    /// <summary>允许上传的附件分类</summary>
    internal static readonly String[] RelayCategories = ["Relay", "RelayCache"];

    /// <summary>日志</summary>
    public ILog Log { get; set; } = XTrace.Log;

    #region 上传
    /// <summary>节点上传中转文件</summary>
    /// <param name="node">当前节点</param>
    /// <param name="attId">附件编号</param>
    /// <param name="commandId">命令编号</param>
    /// <param name="hash">期望的MD5</param>
    /// <param name="file">上传文件</param>
    /// <returns>附件摘要</returns>
    public async Task<Object> UploadAsync(Node? node, Int64 attId, Int32 commandId, String? hash, IFormFile file)
    {
        if (node == null) throw new ApiException(ApiCode.Unauthorized, L.T("Node authentication failed."));
        if (attId <= 0) throw new ApiException(ApiCode.BadRequest, L.T("The relay task does not exist."));
        if (file == null || file.Length == 0) throw new ApiException(ApiCode.BadRequest, L.T("The uploaded file cannot be empty."));
        if (file.Length > RelayService.MaxFileSize) throw new ApiException(ApiCode.BadRequest, L.T("The uploaded file exceeds the {0:n0} byte limit.", RelayService.MaxFileSize));

        var att = Attachment.Find(Attachment.__.Id, attId) ?? throw new ApiException(ApiCode.NotFound, L.T("The relay task does not exist."));

        // 附件表与 Cube 文件管理共用，只接受中转分类，避免误写其它停用附件
        if (!RelayCategories.Any(e => att.Category.EqualIgnoreCase(e)))
            throw new ApiException(ApiCode.BadRequest, L.T("The attachment is not a relay task."));

        var state = RelayService.GetState(att);
        if (state == null || state.Node.IsNullOrEmpty())
            throw new ApiException(ApiCode.BadRequest, L.T("The attachment is not a relay task."));
        if (!state.Node.EqualIgnoreCase(node.Code))
            throw new ApiException(ApiCode.Forbidden, L.T("The relay task is assigned to another node."));

        // 幂等：重复上传直接返回已有结果
        if (att.Enable) return new { id = att.Id, fileName = att.FileName, size = att.Size, hash = att.Hash };

        using (var stream = file.OpenReadStream())
        {
            await att.SaveFile(stream, setting.UploadPath).ConfigureAwait(false);
        }

        if (!hash.IsNullOrEmpty() && !att.Hash.EqualIgnoreCase(hash))
        {
            // 坏文件不留在上传目录，后续重试不会被误当成有效附件
            TryDelete(att.GetFilePath(setting.UploadPath));

            att.Enable = false;
            state.Msg = L.T("The uploaded file hash does not match.");
            RelayService.SetState(att, state);
            att.Update();

            throw new ApiException(ApiCode.BadRequest, L.T("The uploaded file hash does not match (expected {0}, actual {1}).", hash, att.Hash));
        }

        att.ContentType = file.ContentType.IsNullOrEmpty() ? att.ContentType : file.ContentType;
        att.Enable = true;
        state.Msg = null;
        RelayService.SetState(att, state);
        att.Update();

        // 缓存回源任务：上传成功后复制到文件缓存，后续请求直接命中
        if (att.Category.EqualIgnoreCase("RelayCache") && !state.Path.IsNullOrEmpty())
            relayService.CopyToCache(att, state.Path);

        if (commandId > 0)
        {
            var cmd = NodeCommand.Find(NodeCommand.__.Id, commandId);
            if (cmd != null && cmd.NodeID == node.ID)
            {
                cmd.Status = CommandStatus.已完成;
                cmd.Result = L.T("Relay fetch completed: {0} ({1:n0} bytes)", att.FileName, att.Size);
                cmd.Update();
            }
        }

        Log?.Info("Node [{0}] uploaded relay file [{1}] ({2:n0} bytes) for task [{3}]", node.Name, att.FileName, att.Size, att.Id);

        // 广播给集群：复用分布式文件存储的新文件通知，其它实例据此把附件同步到本地/共享上传目录
        PublishFileReady(att);

        return new { id = att.Id, fileName = att.FileName, size = att.Size, hash = att.Hash };
    }

    /// <summary>广播文件就绪消息。文件存储未启用或总线未就绪时静默降级</summary>
    /// <param name="att">附件</param>
    private void PublishFileReady(Attachment att)
    {
        try
        {
            if (fileStorage is DefaultFileStorage storage && storage.NewFileBus == null) return;

            _ = fileStorage.PublishNewFileAsync(att.Id, att.FilePath).ContinueWith(t => Log?.Warn("Failed to publish relay file [{0}]: {1}", att.Id, t.Exception?.GetBaseException().Message), TaskContinuationOptions.OnlyOnFaulted);
        }
        catch (Exception ex)
        {
            Log?.Warn("Failed to publish relay file [{0}]: {1}", att.Id, ex.Message);
        }
    }

    /// <summary>节点上报中转失败</summary>
    /// <param name="node">当前节点</param>
    /// <param name="attId">附件编号</param>
    /// <param name="commandId">命令编号</param>
    /// <param name="message">失败原因</param>
    /// <returns>处理条数</returns>
    public Int32 ReportFailure(Node? node, Int64 attId, Int32 commandId, String? message)
    {
        if (node == null) throw new ApiException(ApiCode.Unauthorized, L.T("Node authentication failed."));

        var att = Attachment.Find(Attachment.__.Id, attId);
        if (att == null) return 0;

        var state = RelayService.GetState(att);
        if (state == null || !state.Node.EqualIgnoreCase(node.Code)) throw new ApiException(ApiCode.Forbidden, L.T("The relay task is assigned to another node."));

        state.Msg = (message + "").Length > 100 ? (message + "")[..100] : message;
        RelayService.SetState(att, state);
        att.Enable = false;
        att.Update();

        if (commandId > 0)
        {
            var cmd = NodeCommand.Find(NodeCommand.__.Id, commandId);
            if (cmd != null && cmd.NodeID == node.ID)
            {
                cmd.Status = CommandStatus.错误;
                cmd.Result = (message + "").Length > 500 ? (message + "")[..500] : message;
                cmd.Update();
            }
        }

        return 1;
    }
    #endregion

    #region 辅助
    /// <summary>删除文件，失败只记日志</summary>
    /// <param name="file">文件路径</param>
    private void TryDelete(String? file)
    {
        if (file.IsNullOrEmpty() || !File.Exists(file)) return;

        try
        {
            File.Delete(file);
        }
        catch (Exception ex)
        {
            Log?.Warn("Failed to delete rejected file [{0}]: {1}", file, ex.Message);
        }
    }
    #endregion
}
