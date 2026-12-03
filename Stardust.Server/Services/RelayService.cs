using System.Text;
using NewLife;
using NewLife.Log;
using NewLife.Remoting.Models;
using NewLife.Serialization;
using Stardust.Data.Deployment;
using Stardust.Data.Nodes;
using Stardust.Models;

namespace Stardust.Server.Services;

/// <summary>资源中转任务状态。存于附件 Remark，避免新增任务表</summary>
/// <remarks>
/// 是否成功只看附件 Enable；失败看 Msg 非空；下载中的判断依据 UpdateTime 与超时常量。
/// 因此这里只保留派发节点、缓存路径、重试次数与错误消息。
/// </remarks>
public class RelayTaskState
{
    /// <summary>派发节点编码。只有该节点可以交付任务</summary>
    public String? Node { get; set; }

    /// <summary>缓存相对路径。仅缓存回源任务使用</summary>
    public String? Path { get; set; }

    /// <summary>已重试次数</summary>
    public Int32 Retry { get; set; }

    /// <summary>消息。非空表示失败原因</summary>
    public String? Msg { get; set; }

    /// <summary>预期哈希。可带 sha512: 前缀，为空表示不校验</summary>
    public String? Hash { get; set; }

    /// <summary>预期大小。0 表示不限制</summary>
    public Int64 Size { get; set; }
}

/// <summary>资源中转服务。平台让配置的中转节点代取外网文件或网页，并写回附件</summary>
/// <remarks>
/// 不新增任务表：任务状态放在附件 Remark 的 JSON 中，执行记录复用 NodeCommand。
/// 附件 Category=Relay 表示人工发起，RelayCache 表示文件缓存回源；文件本身仍存于共享 UploadPath。
/// </remarks>
public class RelayService
{
    private readonly StarFactory _starFactory;
    private readonly StarServerSetting _setting;

    /// <summary>单个中转文件上限</summary>
    public const Int64 MaxFileSize = 1024L * 1024 * 1024;

    /// <summary>中转文本上限。内容要随命令回包经 WebSocket 上行，留出帧余量</summary>
    public const Int32 MaxTextSize = 512 * 1024;

    /// <summary>单个任务的总超时（秒）</summary>
    public const Int32 TaskTimeout = 300;

    /// <summary>缓存缺文件时同步等待的秒数，超时返回 404 由后台继续</summary>
    public const Int32 WaitTimeout = 30;

    /// <summary>失败后更换中转节点的最大次数</summary>
    public const Int32 MaxRetry = 2;

    /// <summary>源地址长度上限。命令参数整体受 NodeCommand.Argument 500 字符限制</summary>
    public const Int32 MaxUrlLength = 400;

    /// <summary>不支持中转的产品编码。移动端与原生代理未实现 relay/fetch</summary>
    public static String[] UnsupportedProducts { get; set; } = ["StarAgent-Mobile", "StarAgent-Go", "StarAgent-Rust", "StarAgent-Cpp", "StarDeploy"];

    /// <summary>日志</summary>
    public ILog Log { get; set; } = XTrace.Log;

    /// <summary>实例化</summary>
    /// <param name="starFactory">星尘客户端工厂，用于下发命令</param>
    /// <param name="setting">服务端配置</param>
    public RelayService(StarFactory starFactory, StarServerSetting setting)
    {
        _starFactory = starFactory;
        _setting = setting;
    }

    #region 任务创建
    /// <summary>创建人工中转任务</summary>
    /// <param name="url">源地址</param>
    /// <param name="fileName">文件名。空时从地址推导</param>
    /// <param name="mode">模式。文本或文件</param>
    /// <param name="hash">预期哈希。可带 sha512: 前缀，为空表示不校验</param>
    /// <param name="size">预期大小。0 表示不限制</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>附件任务</returns>
    public async Task<Attachment> CreateAsync(String url, String? fileName = null, RelayModes mode = RelayModes.File, String? hash = null, Int64 size = 0, CancellationToken cancellationToken = default)
    {
        if (_setting.RelayNodes.IsNullOrEmpty()) throw new InvalidOperationException(L.T("Resource relay is disabled."));

        url = (url + "").Trim();
        if (!IsUrlAllowed(url)) throw new InvalidOperationException(L.T("The URL is not allowed: {0}", url));
        if (url.Length > MaxUrlLength) throw new InvalidOperationException(L.T("The URL is too long ({0} > {1} characters).", url.Length, MaxUrlLength));
        if (!hash.IsNullOrEmpty() && hash.Length > 200) throw new InvalidOperationException(L.T("The hash is too long ({0} > {1} characters).", hash.Length, 200));

        fileName = SafeFileName(fileName.IsNullOrEmpty() ? url : fileName);
        if (mode == RelayModes.Text && !fileName.Contains('.')) fileName += ".txt";

        var category = mode switch
        {
            RelayModes.Text => "RelayText",
            RelayModes.Cache => "RelayCache",
            _ => "Relay",
        };
        var key = url.MD5();
        var list = Attachment.FindAllByCategoryAndKey(category, key);
        var att = list.FirstOrDefault(e => e.Enable && File.Exists(e.GetFilePath(_setting.UploadPath)));
        if (att != null) return att;

        att = list.FirstOrDefault();
        if (att == null)
        {
            att = new Attachment
            {
                Category = category,
                Key = key,
                Title = BuildTitle(fileName),
                FileName = fileName,
                Source = url,
                UploadTime = DateTime.Now,
                Enable = false,
                Storage = "Local",
            };

            SetState(att, new RelayTaskState { Hash = hash, Size = size });
            att.Insert();
        }
        else
        {
            // 复用同一地址的旧记录：文件丢失或上次失败时重置后重下
            att.Enable = false;
            att.FileName = fileName;
            var old = GetState(att) ?? new RelayTaskState();
            old.Retry = 0;
            old.Msg = null;
            old.Hash = hash;
            old.Size = size;
            SetState(att, old);
            att.Update();
        }

        await DispatchAsync(att, cancellationToken).ConfigureAwait(false);

        return att;
    }

    /// <summary>重试失败任务</summary>
    /// <param name="attId">附件编号</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>是否已重新下发</returns>
    public async Task<Boolean> RetryAsync(Int64 attId, CancellationToken cancellationToken = default)
    {
        var att = Attachment.Find(Attachment.__.Id, attId);
        if (att == null || att.Enable) return false;

        var state = GetState(att) ?? new RelayTaskState();
        if (state.Retry >= MaxRetry)
        {
            await MarkFailedAsync(att, state, L.T("The relay retry limit has been reached.")).ConfigureAwait(false);
            return false;
        }

        state.Retry++;
        state.Msg = null;
        SetState(att, state);
        att.Update();

        return await DispatchAsync(att, cancellationToken).ConfigureAwait(false);
    }
    #endregion

    #region 文件缓存
    /// <summary>确保文件缓存存在。本地缺失时经中转回源</summary>
    /// <param name="subpath">缓存相对路径，如 dotnet/net8.sh</param>
    /// <param name="sourceUrl">外网来源。空时按缓存路径推导</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>文件是否已就绪</returns>
    public async Task<Boolean> EnsureCacheFileAsync(String subpath, String? sourceUrl = null, CancellationToken cancellationToken = default)
    {
        subpath = NormalizeSubpath(subpath);
        if (subpath.IsNullOrEmpty()) return false;

        var cacheFile = GetCacheFile(subpath);
        if (File.Exists(cacheFile)) return true;

        String? hash = null;
        var size = 0L;
        if (sourceUrl.IsNullOrEmpty())
        {
            // dotnet 目录下的安装包文件名唯一，直接查包表拿到外网来源与校验信息；其它文件按 PluginServer 拼出
            if (subpath.StartsWith("dotnet/", StringComparison.OrdinalIgnoreCase))
            {
                var name = subpath["dotnet/".Length..];
                var pkg = DotNetPackage.FindByFileName(name);
                if (pkg != null && pkg.Source.StartsWithIgnoreCase("http://", "https://"))
                {
                    sourceUrl = pkg.Source;
                    size = pkg.Size;
                    if (!pkg.FileHash.IsNullOrEmpty()) hash = "sha512:" + pkg.FileHash;
                }
            }

            if (sourceUrl.IsNullOrEmpty())
            {
                var upstream = NewLife.Setting.Current.PluginServer;
                if (upstream.IsNullOrEmpty()) return false;

                sourceUrl = upstream.TrimEnd('/') + "/" + subpath;
            }
        }
        if (!IsUrlAllowed(sourceUrl)) return false;

        var key = sourceUrl.MD5();
        var att = Attachment.FindAllByCategoryAndKey("RelayCache", key).FirstOrDefault();
        if (att != null && att.Enable)
        {
            // 已经取回过：可能由其他实例下载后经文件存储同步到共享上传目录，直接复制到本地缓存。
            // 这一步不依赖本实例是否配置中转节点，StarWeb/WebApi 没配 RelayNodes 也能命中
            if (CopyToCache(att, subpath)) return true;
        }

        if (_setting.RelayNodes.IsNullOrEmpty()) return false;

        if (att == null)
        {
            att = new Attachment
            {
                Category = "RelayCache",
                Key = key,
                Title = BuildTitle(subpath),
                FileName = SafeFileName(subpath),
                Source = sourceUrl,
                UploadTime = DateTime.Now,
                Enable = false,
                Storage = "Local",
            };

            SetState(att, new RelayTaskState { Path = subpath, Hash = hash, Size = size });
            att.Insert();

            await DispatchAsync(att, cancellationToken).ConfigureAwait(false);
        }
        else if (att.Enable)
        {
            // 文件确实丢了，重置后重下
            var state0 = GetState(att) ?? new RelayTaskState();
            state0.Path = subpath;
            state0.Msg = null;
            state0.Retry = 0;
            SetState(att, state0);
            att.Enable = false;
            att.Update();

            await DispatchAsync(att, cancellationToken).ConfigureAwait(false);
        }
        else if (GetState(att)?.Msg.IsNullOrEmpty() ?? true)
        {
            // 仍在下载中就不重复下发，交给等待与巡逻；已失败则按重试规则再来一次
            var state = GetState(att);
            if (state?.Msg != null && state.Retry < MaxRetry)
                await RetryAsync(att.Id, cancellationToken).ConfigureAwait(false);
            else if (state?.Msg == null)
                await DispatchAsync(att, cancellationToken).ConfigureAwait(false);
        }

        att = await WaitAsync(att.Id, WaitTimeout, cancellationToken).ConfigureAwait(false);
        if (att == null || !att.Enable) return File.Exists(cacheFile);

        return CopyToCache(att, subpath);
    }

    /// <summary>把缓存相对路径转换为本地文件路径</summary>
    /// <param name="subpath">缓存相对路径</param>
    /// <returns>本地文件路径</returns>
    public String GetCacheFile(String subpath)
    {
        var root = (_setting.FileCache.IsNullOrEmpty() ? "../FileCache" : _setting.FileCache).GetBasePath();
        return root.CombinePath(subpath).GetBasePath();
    }

    /// <summary>把附件文件复制到文件缓存</summary>
    /// <param name="att">附件</param>
    /// <param name="subpath">缓存相对路径</param>
    /// <returns>是否成功</returns>
    public Boolean CopyToCache(Attachment att, String subpath)
    {
        subpath = NormalizeSubpath(subpath);
        if (subpath.IsNullOrEmpty()) return false;

        var cacheFile = GetCacheFile(subpath);
        if (File.Exists(cacheFile)) return true;

        var source = att.GetFilePath(_setting.UploadPath);
        if (source.IsNullOrEmpty() || !File.Exists(source)) return false;

        try
        {
            var dir = Path.GetDirectoryName(cacheFile);
            if (!dir.IsNullOrEmpty()) Directory.CreateDirectory(dir);

            var tmp = cacheFile + ".tmp";
            File.Copy(source, tmp, true);
            if (File.Exists(cacheFile)) File.Delete(cacheFile);
            File.Move(tmp, cacheFile);

            att.Url = "/files/" + subpath;
            att.Update();

            return true;
        }
        catch (Exception ex)
        {
            Log?.Warn("Failed to copy relay file to cache [{0}]: {1}", subpath, ex.Message);
            return false;
        }
    }
    #endregion

    #region 文本抓取
    /// <summary>经中转抓取文本内容</summary>
    /// <param name="url">源地址</param>
    /// <param name="fileName">保存文件名</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>文本内容；失败返回 null</returns>
    public async Task<String?> FetchTextAsync(String url, String? fileName = null, CancellationToken cancellationToken = default)
    {
        var att = await CreateAsync(url, fileName ?? "text.txt", RelayModes.Text, cancellationToken: cancellationToken).ConfigureAwait(false);
        if (att == null) return null;

        att = Attachment.Find(Attachment.__.Id, att.Id);
        if (att == null || !att.Enable) return null;

        var file = att.GetFilePath(_setting.UploadPath);
        if (file.IsNullOrEmpty() || !File.Exists(file)) return null;

        return File.ReadAllText(file);
    }
    #endregion

    #region 下发与等待
    /// <summary>选择在线中转节点</summary>
    /// <param name="excludeCode">排除的节点编码，重试时使用</param>
    /// <returns>节点；没有可用节点时返回 null</returns>
    public virtual Node? SelectNode(String? excludeCode = null)
    {
        var codes = (_setting.RelayNodes + "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (codes.Length == 0) return null;

        // 重试时优先选择失败节点之后的节点，形成轮转；没有其它节点时返回 null，等待下一轮
        var start = 0;
        if (!excludeCode.IsNullOrEmpty())
        {
            var p = Array.FindIndex(codes, e => e.EqualIgnoreCase(excludeCode));
            if (p >= 0) start = p + 1;
        }

        for (var i = 0; i < codes.Length; i++)
        {
            var code = codes[(start + i) % codes.Length];
            if (!excludeCode.IsNullOrEmpty() && code.EqualIgnoreCase(excludeCode)) continue;

            var node = Node.FindByCode(code) ?? Node.FindByName(code);
            if (node == null || !node.Enable) continue;
            if (UnsupportedProducts.Any(e => e.EqualIgnoreCase(node.ProductCode))) continue;

            // 在线会话存在即可下发
            if (NodeOnline.FindByNodeId(node.ID) == null) continue;

            return node;
        }

        return null;
    }

    /// <summary>下发中转命令</summary>
    /// <param name="att">附件任务</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>是否下发成功</returns>
    public async Task<Boolean> DispatchAsync(Attachment att, CancellationToken cancellationToken = default)
    {
        var state = GetState(att) ?? new RelayTaskState();
        var node = SelectNode(state.Node);
        if (node == null)
        {
            await MarkFailedAsync(att, state, L.T("No online relay node is available.")).ConfigureAwait(false);
            return false;
        }

        // 文本任务用独立分类，上传只接受 Relay/RelayCache，避免文本任务被当成文件任务写入
        var mode = att.Category.EqualIgnoreCase("RelayText") ? RelayModes.Text : RelayModes.File;
        var maxSize = state.Size > 0 ? state.Size : RelayService.MaxFileSize;
        var argument = new RelayCommandModel { AttId = att.Id, Url = att.Source, Mode = mode, Hash = state.Hash, MaxSize = maxSize }.ToJson();

        // 哈希是可选优化，命令超长时先丢掉它，避免因为校验把任务本身弄失败
        if (argument.Length > 500 && !state.Hash.IsNullOrEmpty())
        {
            Log?.Warn("Relay command for [{0}] is too long ({1} > 500); sending without the expected hash", att.Id, argument.Length);
            argument = new RelayCommandModel { AttId = att.Id, Url = att.Source, Mode = mode, MaxSize = maxSize }.ToJson();
        }
        if (argument.Length > 500)
        {
            await MarkFailedAsync(att, state, L.T("The relay command is too long ({0} > {1} characters).", argument.Length, 500)).ConfigureAwait(false);
            return false;
        }

        state.Node = node.Code;
        state.Msg = null;
        SetState(att, state);
        att.Update();

        var timeout = mode == RelayModes.Text ? TaskTimeout : 10;

        CommandReplyModel? reply;
        try
        {
            reply = await _starFactory.SendNodeCommandAsync(node.Code, "relay/fetch", argument, 0, 3600, timeout, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await MarkFailedAsync(att, state, ex.Message).ConfigureAwait(false);
            return false;
        }

        if (reply == null)
        {
            await MarkFailedAsync(att, state, L.T("The relay node did not respond.")).ConfigureAwait(false);
            return false;
        }

        var commandId = (Int32)reply.Id;
        if (reply.Status == CommandStatus.错误)
        {
            await MarkFailedAsync(att, state, reply.Data ?? L.T("The relay node reported an error."), commandId).ConfigureAwait(false);
            return false;
        }

        // 文本模式在命令回包里直接带回内容
        if (mode == RelayModes.Text)
        {
            var text = reply.Data?.ToJsonEntity<RelayTextReply>();
            if (text == null || !text.State.EqualIgnoreCase("ok") || text.Content == null)
            {
                await MarkFailedAsync(att, state, text?.Message ?? L.T("The relay node returned no content."), commandId).ConfigureAwait(false);
                return false;
            }

            await CompleteTextAsync(att, state, text).ConfigureAwait(false);
            return true;
        }

        SetState(att, state);
        att.Update();
        return true;
    }

    /// <summary>等待任务完成</summary>
    /// <param name="attId">附件编号</param>
    /// <param name="seconds">最长等待秒数</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>最新附件</returns>
    public async Task<Attachment?> WaitAsync(Int64 attId, Int32 seconds, CancellationToken cancellationToken = default)
    {
        var end = DateTime.Now.AddSeconds(seconds);
        while (DateTime.Now < end && !cancellationToken.IsCancellationRequested)
        {
            var att = Attachment.Find(Attachment.__.Id, attId);
            if (att == null) return null;
            if (att.Enable) return att;
            if (GetState(att)?.Msg != null) return att;

            try
            {
                await Task.Delay(500, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        return Attachment.Find(Attachment.__.Id, attId);
    }

    /// <summary>巡逻超时任务。超时置失败并尝试重试</summary>
    /// <param name="max">单次最多处理条数</param>
    /// <returns>处理条数</returns>
    public async Task<Int32> PatrolAsync(Int32 max = 20)
    {
        if (_setting.RelayNodes.IsNullOrEmpty()) return 0;

        var count = 0;
        var now = DateTime.Now;
        foreach (var category in new[] { "Relay", "RelayText", "RelayCache" })
        {
            foreach (var att in Attachment.FindAllByCategory(category))
            {
                if (count >= max) return count;
                if (att.Enable) continue;

                var state = GetState(att);
                if (state == null) continue;

                var age = now - att.UpdateTime;
                if (state.Msg == null && age.TotalSeconds < TaskTimeout) continue;
                if (state.Msg != null && age.TotalSeconds < 60) continue;

                count++;
                if (state.Msg == null)
                {
                    await MarkFailedAsync(att, state, L.T("The relay task timed out.")).ConfigureAwait(false);
                    state = GetState(att) ?? state;
                }

                if (state.Retry < MaxRetry)
                    await RetryAsync(att.Id).ConfigureAwait(false);
            }
        }

        return count;
    }
    #endregion

    #region 完成与失败
    /// <summary>完成文本任务</summary>
    private async Task CompleteTextAsync(Attachment att, RelayTaskState state, RelayTextReply text)
    {
        att.ContentType = text.ContentType.IsNullOrEmpty() ? "text/html" : text.ContentType;
        att.Enable = true;

        using var ms = new MemoryStream(Encoding.UTF8.GetBytes(text.Content + ""));
        await att.SaveFile(ms, _setting.UploadPath).ConfigureAwait(false);

        state.Msg = null;
        SetState(att, state);
        att.Update();
    }

    /// <summary>标记失败</summary>
    /// <param name="att">附件任务</param>
    /// <param name="state">任务状态</param>
    /// <param name="message">失败原因</param>
    /// <param name="commandId">命令编号。大于0时同步回写命令结果</param>
    /// <returns></returns>
    public Task MarkFailedAsync(Attachment att, RelayTaskState state, String message, Int32 commandId = 0)
    {
        // 状态 JSON 要压进 500 字符的 Remark，错误消息只保留摘要，完整内容写命令结果
        state.Msg = Cut(message, 100);
        SetState(att, state);
        att.Enable = false;
        att.Update();

        if (commandId > 0)
        {
            var cmd = NodeCommand.Find(NodeCommand.__.Id, commandId);
            if (cmd != null)
            {
                cmd.Status = CommandStatus.错误;
                cmd.Result = Cut(message, 500);
                cmd.Update();
            }
        }

        Log?.Warn("Relay task [{0}] failed on node [{1}]: {2}", att.Id, state.Node, message);

        return Task.CompletedTask;
    }
    #endregion

    #region 辅助
    /// <summary>读取附件中的任务状态</summary>
    /// <param name="att">附件</param>
    /// <returns>任务状态；未登记时返回 null</returns>
    public static RelayTaskState? GetState(Attachment att)
    {
        if (att == null || att.Remark.IsNullOrEmpty()) return null;

        try
        {
            return att.Remark.ToJsonEntity<RelayTaskState>();
        }
        catch
        {
            return null;
        }
    }

    /// <summary>写入附件中的任务状态</summary>
    /// <param name="att">附件</param>
    /// <param name="state">任务状态</param>
    public static void SetState(Attachment att, RelayTaskState state)
    {
        var json = state.ToJson(false, false, false);
        if (json.Length > 500)
        {
            // 压缩消息、丢弃可选哈希，保证仍是合法 JSON；Node/Path 是任务归属与缓存落盘依据，不能丢
            state.Msg = Cut(state.Msg, 50);
            state.Hash = null;
            json = state.ToJson(false, false, false);
        }

        att.Remark = Cut(json, 500);
    }

    /// <summary>判断地址是否允许中转</summary>
    /// <param name="url">源地址</param>
    /// <returns>是否允许</returns>
    public static Boolean IsUrlAllowed(String? url)
    {
        if (url.IsNullOrEmpty() || url.Length > 500) return false;
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) return false;
        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) return false;
        if (uri.Host.IsNullOrEmpty()) return false;

        // 不允许指向本机回环，避免中转节点被用来访问自己的管理端口
        if (uri.Host.EqualIgnoreCase("localhost", "127.0.0.1", "::1", "[::1]")) return false;

        return true;
    }

    /// <summary>规范化缓存相对路径，拒绝越界与绝对路径</summary>
    /// <param name="subpath">相对路径</param>
    /// <returns>规范化后的路径；非法时返回空</returns>
    public static String? NormalizeSubpath(String? subpath)
    {
        if (subpath.IsNullOrEmpty()) return null;

        subpath = subpath.Replace('\\', '/').Trim('/');
        if (subpath.IsNullOrEmpty() || subpath.Contains(':')) return null;

        var parts = subpath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Any(e => e == "." || e == "..")) return null;

        return String.Join("/", parts);
    }

    /// <summary>从地址或文件名推导安全的文件名</summary>
    /// <param name="name">文件名或地址</param>
    /// <returns>安全文件名</returns>
    public static String SafeFileName(String? name)
    {
        if (name.IsNullOrEmpty()) return "download.bin";

        // 只把 http/https 地址当作链接取文件名，避免 a:b.zip 被识别成 a 协议
        if (Uri.TryCreate(name, UriKind.Absolute, out var uri) &&
            (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            name = Path.GetFileName(uri.LocalPath);

        name = Path.GetFileName(name);

        foreach (var c in Path.GetInvalidFileNameChars())
        {
            name = name.Replace(c, '_');
        }

        return name.IsNullOrEmpty() ? "download.bin" : name;
    }

    private static String BuildTitle(String name) => name.Length > 200 ? name[..200] : name;

    private static String Cut(String? text, Int32 max)
    {
        if (text == null) return "";
        return text.Length <= max ? text : text[..max];
    }
    #endregion
}
