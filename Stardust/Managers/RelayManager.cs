using System.Collections.Concurrent;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using NewLife;
using NewLife.Log;
using NewLife.Remoting.Clients;
using NewLife.Remoting.Models;
using NewLife.Serialization;
using Stardust.Models;

namespace Stardust.Managers;

/// <summary>资源中转管理器。平台下发 relay/fetch 后，代取外网文件或网页并回传平台</summary>
/// <remarks>
/// 文件模式先回包“已开始”，后台下载完成后调用平台中性上传接口写回附件；
/// 文本模式直接把内容放进命令回包。失败通过 File/ReportFailure 回写任务状态，并写入节点事件台账。
/// </remarks>
public class RelayManager
{
    private StarClient? _client;
    private SemaphoreSlim? _semaphore;
    private readonly ConcurrentDictionary<Int64, Byte> _running = new();
    private static HttpClient? _http;
    private static readonly Object _httpLock = new();

    /// <summary>同时下载的任务上限</summary>
    private const Int32 MaxConcurrency = 2;

    /// <summary>单个任务的下载超时（秒）。需大于平台侧任务超时</summary>
    private const Int32 DownloadTimeout = 600;

    /// <summary>文本上限。内容随命令回包上行，需留出帧余量</summary>
    private const Int32 MaxTextSize = 512 * 1024;

    /// <summary>下载暂存目录</summary>
    private static String DownloadPath => Path.Combine(Path.GetTempPath(), "StarRelay");

    /// <summary>附加到客户端。注册 relay/fetch 指令</summary>
    /// <param name="client">星尘客户端</param>
    public void Attach(StarClient client)
    {
        _client = client;
        client.RegisterCommand("relay/fetch", OnFetch);
    }

    /// <summary>处理资源中转指令</summary>
    /// <param name="cmd">平台指令</param>
    /// <param name="cancellationToken">取消令牌。文件模式不依赖该令牌，避免命令回包后下载被取消</param>
    /// <returns>命令回包</returns>
    private Task<CommandReplyModel> OnFetch(CommandModel cmd, CancellationToken cancellationToken)
    {
        var client = _client;
        if (client == null) return Task.FromResult(Error(L.T("No client is attached.")));

        var arg = cmd.Argument?.ToJsonEntity<RelayCommandModel>();
        if (arg == null || arg.AttId <= 0) return Task.FromResult(Error(L.T("Invalid relay task.")));
        if (arg.Url.IsNullOrEmpty() || !arg.Url.StartsWithIgnoreCase("http://", "https://")) return Task.FromResult(Error(L.T("Invalid relay task.")));

        if (arg.Mode == RelayModes.Text) return FetchTextAsync(arg, cancellationToken);

        // 文件模式：先回包，再后台下载上传
        if (!_running.TryAdd(arg.AttId, 0)) return Task.FromResult(new CommandReplyModel { Status = CommandStatus.已完成, Data = "started" });

        var commandId = cmd.Id > 0 ? (Int32)cmd.Id : 0;
        _ = Task.Run(() => DownloadAndUploadAsync(client, arg, commandId));

        return Task.FromResult(new CommandReplyModel { Status = CommandStatus.已完成, Data = "started" });
    }

    /// <summary>抓取文本。内容直接放进命令回包</summary>
    private async Task<CommandReplyModel> FetchTextAsync(RelayCommandModel info, CancellationToken cancellationToken)
    {
        var maxSize = MaxTextSize;
        try
        {
            using var source = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            source.CancelAfter(TimeSpan.FromSeconds(DownloadTimeout));

            var reply = await GetTextAsync(info.Url!, maxSize, source.Token).ConfigureAwait(false);
            reply.Length = reply.Content?.Length ?? 0;

            return new CommandReplyModel { Status = CommandStatus.已完成, Data = reply.ToJson() };
        }
        catch (Exception ex)
        {
            var reply = new RelayTextReply { State = "error", Message = ex.Message };
            return new CommandReplyModel { Status = CommandStatus.错误, Data = reply.ToJson() };
        }
    }

    /// <summary>后台下载并上传</summary>
    private async Task DownloadAndUploadAsync(StarClient client, RelayCommandModel info, Int32 commandId)
    {
        var semaphore = _semaphore ??= new SemaphoreSlim(MaxConcurrency, MaxConcurrency);
        var file = "";
        var acquired = false;
        try
        {
            await semaphore.WaitAsync().ConfigureAwait(false);
            acquired = true;

            using var source = new CancellationTokenSource(TimeSpan.FromSeconds(DownloadTimeout));
            var dir = DownloadPath;
            Directory.CreateDirectory(dir);

            // 顺手清理一天前的残留
            Cleanup(dir);

            var fileName = SafeFileName(info.Url);
            file = Path.Combine(dir, $"{info.AttId}_{fileName}");

            // MaxSize 为 0 表示平台不限制
            var hash = await DownloadAsync(info.Url!, file, info.MaxSize, info.Hash, source.Token).ConfigureAwait(false);

            await UploadAsync(client, info, commandId, file, hash, fileName, source.Token).ConfigureAwait(false);

            client.WriteEvent("info", "Relay fetch", L.TLog("Fetched {0} ({1:n0} bytes)", info.Url, new FileInfo(file).Length));
        }
        catch (Exception ex)
        {
            DefaultSpan.Current?.SetError(ex, null);
            client.WriteErrorEvent("Relay fetch", L.TLog("Failed to fetch {0}: {1}", info.Url, ex.Message));

            try
            {
                await client.InvokeAsync<Int32>("Upload/Fail", new RelayFailureModel { AttId = info.AttId, CommandId = commandId, Message = ex.Message }).ConfigureAwait(false);
            }
            catch (Exception ex2)
            {
                client.WriteLog("Failed to report relay failure: {0}", ex2.Message);
            }
        }
        finally
        {
            if (!file.IsNullOrEmpty())
            {
                try { if (File.Exists(file)) File.Delete(file); } catch { }
            }

            _running.TryRemove(info.AttId, out _);
            if (acquired) semaphore.Release();
        }
    }

    /// <summary>下载到本地文件，边下边算 MD5；有预期哈希时一并校验。返回 MD5 十六进制</summary>
    /// <param name="url">源地址</param>
    /// <param name="file">本地文件</param>
    /// <param name="maxSize">最大字节数。0 表示不限制</param>
    /// <param name="expectedHash">预期哈希。可带 sha512: 前缀，为空表示不校验</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>MD5 十六进制</returns>
    private static async Task<String> DownloadAsync(String url, String file, Int64 maxSize, String? expectedHash, CancellationToken cancellationToken)
    {
        var http = GetHttpClient();
        using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        var length = response.Content.Headers.ContentLength;
        if (length != null && maxSize > 0 && length > maxSize)
            throw new Exception(L.T("The file is too large ({0:n0} > {1:n0}).", length, maxSize));

        // 平台给了预期哈希才额外计算校验算法，避免无谓的双份 CPU
        using var verify = CreateVerifier(expectedHash);
        using var md5 = MD5.Create();
        using var stream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
        using var fs = new FileStream(file, FileMode.Create, FileAccess.Write, FileShare.None, 64 * 1024, true);

        var buf = new Byte[64 * 1024];
        Int64 total = 0;
        while (true)
        {
            var n = await stream.ReadAsync(buf, 0, buf.Length, cancellationToken).ConfigureAwait(false);
            if (n <= 0) break;

            total += n;
            if (maxSize > 0 && total > maxSize) throw new Exception(L.T("The file is too large ({0:n0} > {1:n0}).", total, maxSize));

            md5.TransformBlock(buf, 0, n, null, 0);
            verify?.TransformBlock(buf, 0, n, null, 0);
            await fs.WriteAsync(buf, 0, n, cancellationToken).ConfigureAwait(false);
        }
        md5.TransformFinalBlock([], 0, 0);
        verify?.TransformFinalBlock([], 0, 0);

        // 校验不通过直接抛错，调用方删除临时文件并上报失败，不会上传坏文件
        if (verify != null)
        {
            var actual = verify.Hash!.ToHex();
            var expected = StripAlgorithm(expectedHash!);
            if (!actual.EqualIgnoreCase(expected))
                throw new Exception(L.T("Hash mismatch: expected {0}, actual {1}", expected, actual));
        }

        return md5.Hash!.ToHex();
    }

    /// <summary>按前缀创建校验算法。无前缀按 MD5</summary>
    private static HashAlgorithm? CreateVerifier(String? expectedHash)
    {
        if (expectedHash.IsNullOrEmpty()) return null;

        return expectedHash.StartsWithIgnoreCase("sha512:") ? SHA512.Create() : MD5.Create();
    }

    /// <summary>去掉哈希前缀</summary>
    private static String StripAlgorithm(String hash)
    {
        var p = hash.IndexOf(':');
        return p > 0 ? hash[(p + 1)..] : hash;
    }

    /// <summary>上传到平台附件</summary>
    private async Task UploadAsync(StarClient client, RelayCommandModel info, Int32 commandId, String file, String hash, String fileName, CancellationToken cancellationToken)
    {
        // 简单参数放查询串，文件放 multipart，避免服务端 JSON 绑定差异
        var url = client.BuildUrl("Upload/File");
        if (!url.StartsWithIgnoreCase("http://", "https://"))
        {
            var server = (client.Server + "").Split(',')[0].Trim().TrimEnd('/');
            url = server + "/" + url.TrimStart('/');
        }
        url += $"?attId={info.AttId}&commandId={commandId}&hash={Uri.EscapeDataString(hash)}";
        var token = client.Client?.Token;

        // 复用共享客户端连接池，超时由取消令牌控制
        var http = GetHttpClient();
        using var fs = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read, 64 * 1024, true);
        using var form = new MultipartFormDataContent();

        var content = new StreamContent(fs);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(content, "file", fileName);

        using var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = form };
        if (!token.IsNullOrEmpty()) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await http.SendAsync(request, cancellationToken).ConfigureAwait(false);
        var body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
        if (!response.IsSuccessStatusCode) throw new Exception(L.T("Upload failed: HTTP {0} {1}", (Int32)response.StatusCode, body));

        var rs = body.ToJsonEntity<ApiResult>();
        if (rs != null && rs.Code != 0) throw new Exception(L.T("Upload failed: {0} {1}", rs.Code, rs.Message));
    }

    /// <summary>抓取文本内容，按字符集解码并限制大小</summary>
    private static async Task<RelayTextReply> GetTextAsync(String url, Int32 maxSize, CancellationToken cancellationToken)
    {
        var http = GetHttpClient();
        using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        var length = response.Content.Headers.ContentLength;
        if (length != null && maxSize > 0 && length > maxSize)
            throw new Exception(L.T("The response is too large ({0:n0} > {1:n0}).", length, maxSize));

        var charset = response.Content.Headers.ContentType?.CharSet;
        var encoding = GetEncoding(charset);

        using var stream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
        var buf = new Byte[Math.Max(maxSize, 1024)];
        var total = 0;
        while (total < buf.Length)
        {
            var n = await stream.ReadAsync(buf, total, buf.Length - total, cancellationToken).ConfigureAwait(false);
            if (n <= 0) break;

            total += n;
        }
        if (total >= buf.Length)
        {
            // 多读一个字节判断是否超限
            var one = new Byte[1];
            var n = await stream.ReadAsync(one, 0, 1, cancellationToken).ConfigureAwait(false);
            if (n > 0) throw new Exception(L.T("The response exceeds the {0:n0} byte limit.", maxSize));
        }

        return new RelayTextReply
        {
            State = "ok",
            ContentType = response.Content.Headers.ContentType + "",
            Content = encoding.GetString(buf, 0, total),
        };
    }

    private static Encoding GetEncoding(String? charset)
    {
        if (!charset.IsNullOrEmpty())
        {
            try { return Encoding.GetEncoding(charset.Trim('"')); } catch { }
        }

        return Encoding.UTF8;
    }

    private static HttpClient GetHttpClient()
    {
        if (_http != null) return _http;

        lock (_httpLock)
        {
            if (_http != null) return _http;

            var handler = new HttpClientHandler
            {
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
            };
            return _http = new HttpClient(handler) { Timeout = System.Threading.Timeout.InfiniteTimeSpan };
        }
    }

    private static String SafeFileName(String? name)
    {
        if (name.IsNullOrEmpty()) return "download.bin";

        name = Path.GetFileName(name);
        foreach (var c in Path.GetInvalidFileNameChars())
        {
            name = name.Replace(c, '_');
        }

        return name.IsNullOrEmpty() ? "download.bin" : name;
    }

    private static void Cleanup(String dir)
    {
        var now = DateTime.Now;
        foreach (var fi in new DirectoryInfo(dir).GetFiles())
        {
            // 单个文件被占用不影响其它残留清理
            try
            {
                if (now - fi.LastWriteTime > TimeSpan.FromDays(1)) fi.Delete();
            }
            catch { }
        }
    }

    private static CommandReplyModel Error(String message) => new() { Status = CommandStatus.错误, Data = message };

    private class ApiResult
    {
        public Int32 Code { get; set; }

        public String? Message { get; set; }
    }
}
