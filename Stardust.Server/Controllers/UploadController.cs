using Microsoft.AspNetCore.Mvc;
using NewLife.Remoting.Extensions;
using Stardust.Data.Nodes;
using Stardust.Models;
using Stardust.Server.Services;

namespace Stardust.Server.Controllers;

/// <summary>文件上传接口。中转节点把平台派发的任务文件写回附件表</summary>
/// <remarks>
/// 控制器不叫 File，避免与静态文件缓存路径 /files 冲突（路径段不区分大小写）。
/// 平台随 relay/fetch 内联下发地址与种类，节点无需回查任务详情。
/// </remarks>
[ApiFilter]
[Route("[controller]/[action]")]
public class UploadController(NodeService nodeService, FileUploadService uploadService, IServiceProvider serviceProvider) : BaseController(nodeService, null, serviceProvider)
{
    /// <summary>上传中转任务文件。只能上传平台派给当前节点的任务</summary>
    /// <param name="attId">附件编号</param>
    /// <param name="commandId">命令编号</param>
    /// <param name="hash">期望的MD5</param>
    /// <param name="file">上传文件</param>
    /// <returns>附件摘要</returns>
    [HttpPost]
    // 实际上限由 Startup 中间件按 RelayService.MaxFileSize 控制，这里作为 multipart 解析的兜底
    [RequestFormLimits(MultipartBodyLengthLimit = 1L * 1024 * 1024 * 1024)]
    public Task<Object> File(Int64 attId, Int32 commandId, String? hash, [FromForm] IFormFile file)
        => uploadService.UploadAsync(Context.Device as Node, attId, commandId, hash, file);

    /// <summary>上报中转失败</summary>
    /// <param name="model">失败信息</param>
    /// <returns>处理条数</returns>
    [HttpPost]
    public Int32 Fail([FromBody] RelayFailureModel model) => uploadService.ReportFailure(Context.Device as Node, model?.AttId ?? 0, model?.CommandId ?? 0, model?.Message);
}
