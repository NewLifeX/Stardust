using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using NewLife;
using Stardust.Managers;
using Xunit;

namespace Stardust.Tests;

/// <summary>安装包下载地址形态测试。直链文件不再拼接文件名，目录地址仍然拼接</summary>
public class NetRuntimeDirectTests
{
    private sealed class FileServerStub : IDisposable
    {
        private readonly HttpListener _listener = new();

        public String Server { get; }

        public FileServerStub()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();

            Server = $"http://127.0.0.1:{port}";
            _listener.Prefixes.Add(Server + "/");
            _listener.Start();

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

                var path = ctx.Request.Url?.AbsolutePath + "";
                Byte[] buf;
                if (path.EqualIgnoreCase("/pkg.zip"))
                {
                    buf = Encoding.UTF8.GetBytes("direct-package");
                    ctx.Response.ContentType = "application/octet-stream";
                }
                else if (path.EqualIgnoreCase("/dir/a.zip"))
                {
                    buf = Encoding.UTF8.GetBytes("directory-package");
                    ctx.Response.ContentType = "application/octet-stream";
                }
                else if (path.EqualIgnoreCase("/dir"))
                {
                    buf = Encoding.UTF8.GetBytes("<html><body></body></html>");
                    ctx.Response.ContentType = "text/html";
                }
                else
                {
                    ctx.Response.StatusCode = 404;
                    ctx.Response.Close();
                    continue;
                }

                ctx.Response.ContentLength64 = buf.Length;
                await ctx.Response.OutputStream.WriteAsync(buf, 0, buf.Length);
                ctx.Response.Close();
            }
        }

        public void Dispose()
        {
            try { _listener.Stop(); } catch { }
        }
    }

    [Fact(DisplayName = "直链安装包按原地址下载，不再拼接文件名")]
    public void Download_DirectUrl()
    {
        using var stub = new FileServerStub();
        var dir = Path.Combine(Path.GetTempPath(), "star-net-" + Guid.NewGuid().ToString("N"));
        try
        {
            var nr = new NetRuntime { BaseUrl = stub.Server + "/pkg.zip", CachePath = dir };
            var file = nr.Download("pkg.zip");

            Assert.True(File.Exists(file));
            Assert.Equal("direct-package", File.ReadAllText(file));
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }

    [Fact(DisplayName = "目录地址仍然拼接文件名")]
    public void Download_DirectoryUrl()
    {
        using var stub = new FileServerStub();
        var dir = Path.Combine(Path.GetTempPath(), "star-net-" + Guid.NewGuid().ToString("N"));
        try
        {
            var nr = new NetRuntime { BaseUrl = stub.Server + "/dir", CachePath = dir };
            var file = nr.Download("a.zip");

            Assert.True(File.Exists(file));
            Assert.Equal("directory-package", File.ReadAllText(file));
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }
}
