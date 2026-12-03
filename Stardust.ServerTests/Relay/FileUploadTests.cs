using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using NewLife;
using NewLife.Remoting;
using NewLife.Remoting.Models;
using NewLife.Serialization;
using Stardust.Data.Deployment;
using Stardust.Data.Nodes;
using Stardust.Models;
using Stardust.Server;
using Stardust.Server.Services;
using Xunit;

namespace ServerTest.Relay;

/// <summary>中转任务上传的鉴权、归属与落库测试</summary>
[Collection(StarTestServerCollection.Name)]
public class FileUploadTests : StarTestBase
{
    public FileUploadTests(StarTestServer fixture) : base(fixture) { }

    private async Task<(String token, Node node)> LoginNodeAsync(String name)
    {
        var client = _server.CreateClient();
        var rs = await client.PostAsync<LoginResponse>("node/login", new
        {
            code = "",
            node = new
            {
                MachineName = name,
                macs = "relay" + Guid.NewGuid().ToString("N")[..10],
            },
        });
        Assert.NotNull(rs?.Token);
        var node = Node.FindByCode(rs?.Code);
        Assert.NotNull(node);
        return (rs!.Token, node);
    }

    private static Attachment NewTask(Node node, String category = "Relay")
    {
        var att = new Attachment
        {
            Category = category,
            Key = Guid.NewGuid().ToString("N"),
            Title = "relay test",
            FileName = "relay.bin",
            Source = "https://x.newlifex.com/dotnet/net8.sh",
            UploadTime = DateTime.Now,
            Enable = false,
            Storage = "Local",
        };
        RelayService.SetState(att, new RelayTaskState { Node = node.Code });
        att.Insert();

        return att;
    }

    private static NodeCommand NewCommand(Node node, Int64 attId)
    {
        var cmd = new NodeCommand
        {
            NodeID = node.ID,
            Command = "relay/fetch",
            Argument = new { attId }.ToJson(),
            Status = CommandStatus.就绪,
        };
        cmd.Insert();

        return cmd;
    }

    private static MultipartFormDataContent BuildContent(Byte[] bytes, String fileName)
    {
        var content = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        content.Add(file, "file", fileName);

        return content;
    }

    [Fact(DisplayName = "中转节点上传成功并回写附件与命令状态")]
    public async Task Upload_AssignedNode_Success()
    {
        var (token, node) = await LoginNodeAsync("relay_ok");
        var att = NewTask(node);
        var cmd = NewCommand(node, att.Id);

        var oldPath = StarServerSetting.Current.UploadPath;
        var dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "star-upload-" + Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(dir);
        StarServerSetting.Current.UploadPath = dir;
        try
        {
            var bytes = Encoding.UTF8.GetBytes("relay file content");
            var hash = MD5.HashData(bytes).ToHex();

            var client = _server.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            var resp = await client.PostAsync($"/Upload/File?attId={att.Id}&commandId={cmd.Id}&hash={hash}", BuildContent(bytes, "relay.bin"));
            var body = await resp.Content.ReadAsStringAsync();
            Assert.True(resp.IsSuccessStatusCode, $"HTTP {(Int32)resp.StatusCode}: {body}");
            Assert.Contains("\"code\":0", body);

            var att2 = Attachment.Find(Attachment.__.Id, att.Id);
            Assert.NotNull(att2);
            Assert.True(att2!.Enable);
            Assert.Equal(bytes.Length, att2.Size);
            Assert.Equal(hash, att2.Hash, ignoreCase: true);

            var cmd2 = NodeCommand.Find(NodeCommand.__.Id, cmd.Id);
            Assert.NotNull(cmd2);
            Assert.Equal(CommandStatus.已完成, cmd2!.Status);
        }
        finally
        {
            StarServerSetting.Current.UploadPath = oldPath;
            if (System.IO.Directory.Exists(dir)) System.IO.Directory.Delete(dir, true);
            cmd.Delete();
            att.Delete();
        }
    }

    [Fact(DisplayName = "非任务归属节点上传被拒绝")]
    public async Task Upload_OtherNode_Forbidden()
    {
        var (_, owner) = await LoginNodeAsync("relay_owner");
        var (token, _) = await LoginNodeAsync("relay_other");
        var att = NewTask(owner);
        var cmd = NewCommand(owner, att.Id);
        try
        {
            var bytes = Encoding.UTF8.GetBytes("hijack");
            var client = _server.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            var resp = await client.PostAsync($"/Upload/File?attId={att.Id}&commandId={cmd.Id}", BuildContent(bytes, "x.bin"));
            var body = await resp.Content.ReadAsStringAsync();

            Assert.True(resp.IsSuccessStatusCode, $"HTTP {(Int32)resp.StatusCode}: {body}");
            Assert.Contains("403", body);
        }
        finally
        {
            cmd.Delete();
            att.Delete();
        }
    }

    [Fact(DisplayName = "非中转分类的停用附件不允许上传")]
    public async Task Upload_OtherCategory_Rejected()
    {
        var (token, node) = await LoginNodeAsync("relay_category");
        var att = NewTask(node, "Avatar");
        try
        {
            var bytes = Encoding.UTF8.GetBytes("avatar");
            var client = _server.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            var resp = await client.PostAsync($"/Upload/File?attId={att.Id}", BuildContent(bytes, "a.png"));
            var body = await resp.Content.ReadAsStringAsync();

            Assert.Contains("\"code\":400", body);
            Assert.False(Attachment.Find(Attachment.__.Id, att.Id)!.Enable);
        }
        finally
        {
            att.Delete();
        }
    }

    [Fact(DisplayName = "未派发的停用附件不允许上传")]
    public async Task Upload_NotDispatched_Rejected()
    {
        var (token, node) = await LoginNodeAsync("relay_pending");
        var att = new Attachment
        {
            Category = "Relay",
            Key = Guid.NewGuid().ToString("N"),
            Title = "pending",
            FileName = "p.bin",
            Source = "https://x.newlifex.com/p.bin",
            UploadTime = DateTime.Now,
            Enable = false,
            Storage = "Local",
        };
        att.Insert();
        try
        {
            var bytes = Encoding.UTF8.GetBytes("pending");
            var client = _server.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            var resp = await client.PostAsync($"/Upload/File?attId={att.Id}", BuildContent(bytes, "p.bin"));
            var body = await resp.Content.ReadAsStringAsync();

            Assert.Contains("\"code\":400", body);
            Assert.False(Attachment.Find(Attachment.__.Id, att.Id)!.Enable);
        }
        finally
        {
            att.Delete();
        }
    }

    [Fact(DisplayName = "文本任务不接受文件上传")]
    public async Task Upload_TextTask_Rejected()
    {
        var (token, node) = await LoginNodeAsync("relay_text");
        var att = NewTask(node, "RelayText");
        try
        {
            var bytes = Encoding.UTF8.GetBytes("<html></html>");
            var client = _server.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            var resp = await client.PostAsync($"/Upload/File?attId={att.Id}", BuildContent(bytes, "page.html"));
            var body = await resp.Content.ReadAsStringAsync();

            Assert.Contains("\"code\":400", body);
            Assert.False(Attachment.Find(Attachment.__.Id, att.Id)!.Enable);
        }
        finally
        {
            att.Delete();
        }
    }
}
