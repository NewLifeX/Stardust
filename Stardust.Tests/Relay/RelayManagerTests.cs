using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NewLife;
using NewLife.Remoting;
using NewLife.Remoting.Clients;
using NewLife.Remoting.Models;
using NewLife.Serialization;
using Stardust.Managers;
using Stardust.Models;
using Xunit;

namespace Stardust.Tests;

/// <summary>资源中转管理器测试。用本地服务端桩验证文件下载上传、文本直返与失败上报</summary>
public class RelayManagerTests
{
    /// <summary>极简星尘服务端 + 外网源桩</summary>
    private sealed class RelayStub : IDisposable
    {
        private readonly HttpListener _listener = new();

        public String Server { get; }
        public Int64 AttId { get; set; } = 1;
        public RelayModes Mode { get; set; }
        public String FileName { get; set; } = "sample.bin";
        public Byte[] Content { get; set; } = [1, 2, 3, 4, 5];
        public Boolean FailSource { get; set; }
        public String? Hash { get; set; }
        public Int64 MaxSize { get; set; }
        public TaskCompletionSource<Byte[]> Uploaded { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource<String> Reported { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public System.Collections.Concurrent.ConcurrentBag<String> Requests { get; } = new();
        public String? UploadQuery { get; private set; }
        public String? Authorization { get; private set; }

        public RelayStub()
        {
            // 端口探测与监听之间存在竞争，重试几次避免并行测试抢占同一端口
            for (var i = 0; ; i++)
            {
                var listener = new TcpListener(IPAddress.Loopback, 0);
                listener.Start();
                var port = ((IPEndPoint)listener.LocalEndpoint).Port;
                listener.Stop();

                Server = $"http://127.0.0.1:{port}";
                _listener.Prefixes.Clear();
                _listener.Prefixes.Add(Server + "/");
                try
                {
                    _listener.Start();
                    break;
                }
                catch (HttpListenerException) when (i < 5)
                {
                    Thread.Sleep(50);
                }
            }

            _ = Task.Run(LoopAsync);
        }

        private async Task LoopAsync()
        {
            while (_listener.IsListening)
            {
                HttpListenerContext ctx;
                try
                {
                    ctx = await _listener.GetContextAsync();
                }
                catch
                {
                    return;
                }

                _ = Task.Run(() => RespondAsync(ctx));
            }
        }

        private async Task RespondAsync(HttpListenerContext ctx)
        {
            try
            {
                var path = ctx.Request.Url?.AbsolutePath + "";
                Requests.Add(path);
                if (path.EqualIgnoreCase("/source.bin"))
                {
                    ctx.Response.KeepAlive = false;
                    if (FailSource)
                    {
                        ctx.Response.StatusCode = 500;
                        ctx.Response.Close();
                        return;
                    }

                    ctx.Response.ContentType = Mode == RelayModes.Text ? "text/plain; charset=utf-8" : "application/octet-stream";
                    ctx.Response.ContentLength64 = Content.Length;
                    await ctx.Response.OutputStream.WriteAsync(Content, 0, Content.Length);
                    ctx.Response.Close();
                }
                else if (path.EqualIgnoreCase("/Upload/File"))
                {
                    UploadQuery = ctx.Request.Url?.Query;
                    Authorization = ctx.Request.Headers["Authorization"];

                    using var ms = new MemoryStream();
                    await ctx.Request.InputStream.CopyToAsync(ms);
                    Uploaded.TrySetResult(ms.ToArray());

                    await WriteJsonAsync(ctx, new { code = 0, data = new { id = AttId } });
                }
                else if (path.EqualIgnoreCase("/Upload/Fail"))
                {
                    using var reader = new StreamReader(ctx.Request.InputStream, Encoding.UTF8);
                    Reported.TrySetResult(await reader.ReadToEndAsync());

                    await WriteJsonAsync(ctx, new { code = 0, data = 1 });
                }
                else
                {
                    ctx.Response.StatusCode = 404;
                    ctx.Response.Close();
                }
            }
            catch
            {
                // 客户端提前断开时忽略
            }
        }

        private static async Task WriteJsonAsync(HttpListenerContext ctx, Object data)
        {
            var buf = Encoding.UTF8.GetBytes(data.ToJson());
            ctx.Response.KeepAlive = false;
            ctx.Response.ContentType = "application/json";
            ctx.Response.ContentLength64 = buf.Length;
            await ctx.Response.OutputStream.WriteAsync(buf, 0, buf.Length);
            ctx.Response.Close();
        }

        public void Dispose()
        {
            try { _listener.Stop(); } catch { }
        }
    }

    private static (StarClient client, RelayManager manager) CreateClient(String server)
    {
        var client = new StarClient
        {
            Client = new ApiHttpClient(server) { Timeout = 30_000 },
            Setting = new StarSetting(),
            Log = NewLife.Log.XTrace.Log,
        };
        client.Status = NewLife.Remoting.Clients.LoginStatus.LoggedIn;

        var manager = new RelayManager();
        manager.Attach(client);

        return (client, manager);
    }

    [Fact(DisplayName = "文件模式回包已开始，后台下载后上传附件")]
    public async Task FileMode_DownloadsAndUploads()
    {
        using var stub = new RelayStub { Mode = RelayModes.File, Content = [9, 8, 7, 6, 5, 4] };
        var (client, _) = CreateClient(stub.Server);

        var reply = await client.ExecuteCommand(new CommandModel
        {
            Id = 7,
            Command = "relay/fetch",
            Argument = new RelayCommandModel { AttId = stub.AttId, Url = stub.Server + "/source.bin", Mode = stub.Mode, Hash = stub.Hash, MaxSize = stub.MaxSize }.ToJson(),
        });

        Assert.Equal(CommandStatus.已完成, reply.Status);
        Assert.Equal("started", reply.Data);

        var done = await Task.WhenAny(stub.Uploaded.Task, stub.Reported.Task).WaitAsync(TimeSpan.FromSeconds(30));
        if (done == stub.Reported.Task)
            Assert.Fail("Upload failed: " + await stub.Reported.Task);

        var body = await stub.Uploaded.Task;
        Assert.Equal(6, stub.Content.Length);
        Assert.Contains("attId=" + stub.AttId, stub.UploadQuery);
        Assert.Contains("commandId=7", stub.UploadQuery);
        Assert.Contains("hash=", stub.UploadQuery);

        // multipart 里应包含原始字节
        Assert.True(body.Length > stub.Content.Length);
    }

    [Fact(DisplayName = "文本模式直接把内容放进命令回包")]
    public async Task TextMode_ReturnsContent()
    {
        var text = "{\"releases\":[]}";
        using var stub = new RelayStub { Mode = RelayModes.Text, FileName = "releases.json", Content = Encoding.UTF8.GetBytes(text) };
        var (client, _) = CreateClient(stub.Server);

        var reply = await client.ExecuteCommand(new CommandModel
        {
            Id = 7,
            Command = "relay/fetch",
            Argument = new RelayCommandModel { AttId = stub.AttId, Url = stub.Server + "/source.bin", Mode = stub.Mode, Hash = stub.Hash, MaxSize = stub.MaxSize }.ToJson(),
        });

        Assert.Equal(CommandStatus.已完成, reply.Status);

        var rs = reply.Data?.ToJsonEntity<RelayTextReply>();
        Assert.NotNull(rs);
        Assert.Equal("ok", rs!.State);
        Assert.Equal(text, rs.Content);
    }

    [Fact(DisplayName = "下载失败时上报任务失败")]
    public async Task FileMode_FailureReports()
    {
        using var stub = new RelayStub { Mode = RelayModes.File, FailSource = true };
        var (client, _) = CreateClient(stub.Server);

        var reply = await client.ExecuteCommand(new CommandModel
        {
            Id = 7,
            Command = "relay/fetch",
            Argument = new RelayCommandModel { AttId = stub.AttId, Url = stub.Server + "/source.bin", Mode = stub.Mode, Hash = stub.Hash, MaxSize = stub.MaxSize }.ToJson(),
        });
        Assert.Equal("started", reply.Data);

        var body = await stub.Reported.Task.WaitAsync(TimeSpan.FromSeconds(30));
        Assert.Contains("attId", body, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("500", body);
    }

    [Fact(DisplayName = "缺少任务编号时不上传，直接报错")]
    public async Task NoTaskId_ReturnsError()
    {
        using var stub = new RelayStub { Mode = RelayModes.File };
        var (client, _) = CreateClient(stub.Server);

        var reply = await client.ExecuteCommand(new CommandModel
        {
            Id = 7,
            Command = "relay/fetch",
        });

        Assert.Equal(CommandStatus.错误, reply.Status);
        Assert.False(reply.Data.IsNullOrEmpty());
        Assert.DoesNotContain("/Upload/File", stub.Requests);
    }

    [Fact(DisplayName = "预期哈希匹配时正常下载上传")]
    public async Task HashMatched_Uploads()
    {
        var content = Encoding.UTF8.GetBytes("verified-content");
        var md5 = System.Security.Cryptography.MD5.HashData(content).ToHex();
        using var stub = new RelayStub { Mode = RelayModes.File, Content = content, Hash = md5, MaxSize = 1024 };
        var (client, _) = CreateClient(stub.Server);

        var reply = await client.ExecuteCommand(new CommandModel
        {
            Id = 7,
            Command = "relay/fetch",
            Argument = new RelayCommandModel { AttId = stub.AttId, Url = stub.Server + "/source.bin", Mode = RelayModes.File, Hash = md5, MaxSize = 1024 }.ToJson(),
        });
        Assert.Equal("started", reply.Data);

        var done = await Task.WhenAny(stub.Uploaded.Task, stub.Reported.Task).WaitAsync(TimeSpan.FromSeconds(30));
        Assert.Same(stub.Uploaded.Task, done);
    }

    [Fact(DisplayName = "预期哈希不匹配时丢弃文件并上报失败")]
    public async Task HashMismatch_ReportsWithoutUpload()
    {
        using var stub = new RelayStub { Mode = RelayModes.File, Hash = "00000000000000000000000000000000", MaxSize = 1024 };
        var (client, _) = CreateClient(stub.Server);

        var reply = await client.ExecuteCommand(new CommandModel
        {
            Id = 7,
            Command = "relay/fetch",
            Argument = new RelayCommandModel { AttId = stub.AttId, Url = stub.Server + "/source.bin", Mode = RelayModes.File, Hash = stub.Hash, MaxSize = 1024 }.ToJson(),
        });
        Assert.Equal("started", reply.Data);

        var body = await stub.Reported.Task.WaitAsync(TimeSpan.FromSeconds(30));
        Assert.Contains("Hash mismatch", body);
        Assert.DoesNotContain("/Upload/File", stub.Requests);
    }

    [Fact(DisplayName = "超过预期大小时丢弃文件并上报失败")]
    public async Task TooLarge_Reports()
    {
        using var stub = new RelayStub { Mode = RelayModes.File, MaxSize = 2 };
        var (client, _) = CreateClient(stub.Server);

        var reply = await client.ExecuteCommand(new CommandModel
        {
            Id = 7,
            Command = "relay/fetch",
            Argument = new RelayCommandModel { AttId = stub.AttId, Url = stub.Server + "/source.bin", Mode = RelayModes.File, MaxSize = 2 }.ToJson(),
        });
        Assert.Equal("started", reply.Data);

        var body = await stub.Reported.Task.WaitAsync(TimeSpan.FromSeconds(30));
        Assert.Contains("attId", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("/Upload/File", stub.Requests);
    }
}
