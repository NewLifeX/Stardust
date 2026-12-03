namespace Stardust.Models;

/// <summary>资源中转模式</summary>
public enum RelayModes
{
    /// <summary>文件。下载完成后上传到平台附件</summary>
    File = 0,

    /// <summary>文本。直接通过命令回包返回内容</summary>
    Text = 1,

    /// <summary>缓存文件。下载完成后由平台写入文件缓存目录</summary>
    Cache = 2,
}

/// <summary>资源中转指令参数。平台随 relay/fetch 一起下发，节点无需回查</summary>
/// <remarks>
/// 平台先插入停用附件拿到编号，再把地址与种类内联进命令；
/// 参数整体受 NodeCommand.Argument 500 字符限制，因此创建任务时地址上限 400。
/// </remarks>
public class RelayCommandModel
{
    /// <summary>附件编号。上传时的任务标识</summary>
    public Int64 AttId { get; set; }

    /// <summary>源地址</summary>
    public String? Url { get; set; }

    /// <summary>模式。下发只会是 File 或 Text，Cache 由平台按附件分类推导</summary>
    public RelayModes Mode { get; set; }

    /// <summary>预期哈希。可带 <c>sha512:</c> 前缀，缺省按 MD5；为空表示不校验</summary>
    public String? Hash { get; set; }

    /// <summary>最大字节数。0 表示不限制</summary>
    public Int64 MaxSize { get; set; }
}

/// <summary>文本抓取回包。放在命令回包的 Data 字段中</summary>
public class RelayTextReply
{
    /// <summary>状态。ok/error</summary>
    public String? State { get; set; }

    /// <summary>内容类型</summary>
    public String? ContentType { get; set; }

    /// <summary>内容长度。字符数</summary>
    public Int32 Length { get; set; }

    /// <summary>内容</summary>
    public String? Content { get; set; }

    /// <summary>错误消息</summary>
    public String? Message { get; set; }
}

/// <summary>中转失败上报</summary>
public class RelayFailureModel
{
    /// <summary>附件编号</summary>
    public Int64 AttId { get; set; }

    /// <summary>命令编号</summary>
    public Int32 CommandId { get; set; }

    /// <summary>失败原因</summary>
    public String? Message { get; set; }
}
