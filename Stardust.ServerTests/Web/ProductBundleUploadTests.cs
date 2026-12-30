extern alias web;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NewLife;
using Stardust.Data.Nodes;
using Stardust.Models;
using Stardust.Server;
using Xunit;
using Attachment = NewLife.Cube.Entity.Attachment;

namespace ServerTest.Web;

/// <summary>StarAgent 发布总包上传测试。
/// 语义：版本号取自总包文件名，重复时自动追加 B/C/D；自动识别 .NET 与 Go/Rust/C++ 产品族；单包误传与混族不落库。</summary>
public class ProductBundleUploadTests
{
    private sealed class BundleScope : IDisposable
    {
        private readonly String _oldUploadPath;
        private readonly String _oldWebUploadPath;

        public String Version { get; } = "v9.9.9999." + Guid.NewGuid().ToString("n")[..8];

        public String UploadPath { get; } = Path.Combine(Path.GetTempPath(), "stardust-bundle-" + Guid.NewGuid().ToString("N"));

        public BundleScope()
        {
            _oldUploadPath = StarServerSetting.Current.UploadPath;
            // StarWeb 通过 Compile Include 自带一份 StarServerSetting，控制器读取的是 Web 程序集里的配置副本
            _oldWebUploadPath = web::Stardust.Server.StarServerSetting.Current.UploadPath;
            StarServerSetting.Current.UploadPath = UploadPath;
            web::Stardust.Server.StarServerSetting.Current.UploadPath = UploadPath;
            Directory.CreateDirectory(UploadPath);
        }

        public ProductRelease FindRelease(String version = null) => ProductRelease.FindByVersion(version ?? Version);

        public IList<ProductRelease> FindReleases() => ProductRelease.FindAll()
            .Where(e => e.Version != null && e.Version.StartsWith(Version, StringComparison.OrdinalIgnoreCase))
            .ToList();

        public void Dispose()
        {
            try
            {
                foreach (var release in FindReleases())
                {
                    foreach (var pkg in ProductPackage.FindAllByReleaseId(release.Id).ToList()) pkg.Delete();
                    release.Delete();
                }

                var attachments = Attachment.FindAllByCategory("ProductPackage")
                    .Where(e => e.Key != null && e.Key.StartsWith(Version, StringComparison.OrdinalIgnoreCase))
                    .ToList();
                foreach (var att in attachments)
                {
                    var file = att.GetFilePath(UploadPath);
                    if (!file.IsNullOrEmpty() && File.Exists(file)) File.Delete(file);
                    att.Delete();
                }
            }
            finally
            {
                StarServerSetting.Current.UploadPath = _oldUploadPath;
                web::Stardust.Server.StarServerSetting.Current.UploadPath = _oldWebUploadPath;
                try { Directory.Delete(UploadPath, true); } catch { }
            }
        }
    }

    private static (MemoryStream Stream, FormFile File) CreateBundle(String fileName, params (String Name, String Content)[] files)
    {
        var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, true))
        {
            foreach (var item in files)
            {
                var entry = zip.CreateEntry(item.Name);
                using var entryStream = entry.Open();
                using var writer = new StreamWriter(entryStream, Encoding.UTF8);
                writer.Write(item.Content);
            }
        }

        var file = new FormFile(stream, 0, stream.Length, "bundle", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = "application/zip",
        };
        return (stream, file);
    }

    private static async Task<ViewResult> UploadAsync(BundleScope scope, params (String Name, String Content)[] files) =>
        await UploadAsync(scope, $"StarAgent_{scope.Version}.zip", files);

    private static async Task<ViewResult> UploadAsync(BundleScope scope, String fileName, params (String Name, String Content)[] files)
    {
        var (stream, form) = CreateBundle(fileName, files);
        using (stream)
        {
            var controller = new web::Stardust.Web.Areas.Nodes.Controllers.ProductReleaseController();
            var http = new DefaultHttpContext();
            controller.ControllerContext = new ControllerContext { HttpContext = http };

            return Assert.IsType<ViewResult>(await controller.UploadBundle(true, false, (Int32)NodeChannels.Release, "bundle test", form));
        }
    }

    [Fact]
    [Trait("Category", "Nodes")]
    public async Task UploadBundle_CreatesReleaseFromFileNameAndPackages()
    {
        using var scope = new BundleScope();

        var result = await UploadAsync(scope,
            ("staragent10.zip", "net10-any"),
            ("staragent80.tar.gz", "net8-any"),
            ("staragent10-win-x64-aot.zip", "net10-win-x64-aot"),
            ("BUILD-INFO.json", "{}"));

        Assert.Null(result.ViewData["Error"]);
        Assert.Equal(true, result.ViewData["Created"]);
        Assert.Equal(false, result.ViewData["VersionAdjusted"]);
        var imported = Assert.IsAssignableFrom<IList<ProductPackage>>(result.ViewData["Imported"]);
        Assert.Equal(3, imported.Count);

        var release = scope.FindRelease();
        Assert.NotNull(release);
        Assert.Equal(scope.Version, release!.Version);
        Assert.Equal("StarAgent", release.ProductCode);
        Assert.True(release.Enable);
        Assert.Equal(NodeChannels.Release, release.Channel);

        var packages = ProductPackage.FindAllByReleaseId(release.Id);
        Assert.Equal(3, packages.Count);

        var any = packages.Single(e => e.FileName == "staragent10.zip");
        Assert.Equal(OSKind.Any, any.OSKind);
        Assert.Equal(CpuArch.Any, any.Architecture);
        Assert.Equal("10", any.TargetRuntime);
        Assert.StartsWith("/cube/file?id=", any.Source);
        Assert.True(any.Size > 0);
        Assert.False(any.FileHash.IsNullOrEmpty());

        var win = packages.Single(e => e.FileName == "staragent10-win-x64-aot.zip");
        Assert.Equal(OSKind.Windows, win.OSKind);
        Assert.Equal(CpuArch.X64, win.Architecture);
        Assert.Equal("10", win.TargetRuntime);

        var net8 = packages.Single(e => e.FileName == "staragent80.tar.gz");
        Assert.Equal(OSKind.Linux, net8.OSKind);
        Assert.Equal(CpuArch.Any, net8.Architecture);
        Assert.Equal("8", net8.TargetRuntime);

        var attachments = Attachment.FindAllByCategoryAndKey("ProductPackage", scope.Version);
        Assert.Equal(3, attachments.Count);
        foreach (var pkg in packages)
        {
            var att = attachments.Single(e => pkg.Source.Contains($"id={e.Id}"));
            Assert.Equal(pkg.FileHash, att.Hash);
            Assert.Equal(pkg.Size, att.Size);
            Assert.True(File.Exists(att.GetFilePath(scope.UploadPath)));
        }

        // 兼容旧规则登记的历史数据：StarAgent 的无平台后缀 tar.gz 原为通用，后台修复服务应补成 Linux
        net8.OSKind = OSKind.Any;
        net8.Update();
        Assert.Equal(OSKind.Any, ProductPackage.FindById(net8.Id).OSKind);

        var service = new web::Stardust.Web.Services.FixDataHostedService(null, null);
        var fix = service.GetType().GetMethod("FixProductPackage", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(fix);
        fix!.Invoke(service, null);

        Assert.Equal(OSKind.Linux, ProductPackage.FindById(net8.Id).OSKind);
        Assert.Equal(CpuArch.Any, ProductPackage.FindById(net8.Id).Architecture);
    }

    [Fact]
    [Trait("Category", "Nodes")]
    public async Task UploadBundle_DuplicateVersion_AutoAppendsLettersWithoutOverwriting()
    {
        using var scope = new BundleScope();

        await UploadAsync(scope, ("staragent10.zip", "old"));
        var first = scope.FindRelease();
        Assert.NotNull(first);
        var original = ProductPackage.FindAllByReleaseId(first!.Id).Single(e => e.FileName == "staragent10.zip");
        var originalHash = original.FileHash;
        var originalSize = original.Size;

        var second = await UploadAsync(scope, ("staragent10.zip", "new-content-that-is-longer"), ("staragent90.zip", "net9"));
        Assert.Null(second.ViewData["Error"]);
        Assert.Equal(true, second.ViewData["VersionAdjusted"]);
        var secondRelease = Assert.IsType<ProductRelease>(second.ViewData["Release"]);
        Assert.Equal(scope.Version + "B", secondRelease.Version);
        Assert.Equal(scope.Version, secondRelease.Version[..scope.Version.Length]);

        var third = await UploadAsync(scope, ("staragent10.zip", "third"));
        Assert.Null(third.ViewData["Error"]);
        var thirdRelease = Assert.IsType<ProductRelease>(third.ViewData["Release"]);
        Assert.Equal(scope.Version + "C", thirdRelease.Version);

        Assert.Equal(3, scope.FindReleases().Count);
        var unchanged = ProductPackage.FindAllByReleaseId(first.Id).Single();
        Assert.Equal(original.Id, unchanged.Id);
        Assert.Equal(originalHash, unchanged.FileHash);
        Assert.Equal(originalSize, unchanged.Size);
        var bPackages = ProductPackage.FindAllByReleaseId(secondRelease.Id);
        Assert.Equal(2, bPackages.Count);
        Assert.Contains(bPackages, e => e.FileName == "staragent90.zip");
    }

    [Fact]
    [Trait("Category", "Nodes")]
    public async Task UploadBundle_NativeGoBundle_AutoDetectsProductCode()
    {
        using var scope = new BundleScope();

        var result = await UploadAsync(scope,
            ("staragent-go-linux-amd64.zip", "go-linux"),
            ("staragent-go-windows-amd64.zip", "go-win"));

        Assert.Null(result.ViewData["Error"]);
        var release = scope.FindRelease();
        Assert.NotNull(release);
        Assert.Equal("StarAgent-Go", release!.ProductCode);
        var packages = ProductPackage.FindAllByReleaseId(release.Id);
        Assert.Equal(2, packages.Count);
        Assert.All(packages, e => Assert.Equal("go", e.TargetRuntime));
    }

    [Fact]
    [Trait("Category", "Nodes")]
    public async Task UploadBundle_MixedProductFamily_IsRejected()
    {
        using var scope = new BundleScope();

        var result = await UploadAsync(scope, ("staragent10.zip", "net10"), ("staragent-go-linux-amd64.zip", "go"));

        Assert.NotNull(result.ViewData["Error"]);
        Assert.Empty(scope.FindReleases());
    }

    [Fact]
    [Trait("Category", "Nodes")]
    public async Task UploadBundle_InvalidVersionMixedOrSinglePackage_DoesNotCreateRelease()
    {
        using var scope = new BundleScope();

        var invalidName = await UploadAsync(scope, "StarAgent_latest.zip", ("staragent10.zip", "net10"));
        Assert.NotNull(invalidName.ViewData["Error"]);
        Assert.Empty(scope.FindReleases());

        var singlePackage = await UploadAsync(scope, ("StarAgent.dll", "binary"));
        Assert.NotNull(singlePackage.ViewData["Error"]);
        Assert.Empty(scope.FindReleases());

        var empty = await UploadAsync(scope, ("README.txt", "nothing here"));
        Assert.NotNull(empty.ViewData["Error"]);
        Assert.Empty(scope.FindReleases());

        var unsupported = await UploadAsync(scope, ("staragent10-aot.zip", "no rid"));
        Assert.NotNull(unsupported.ViewData["Error"]);
        Assert.Contains("staragent10-aot.zip", unsupported.ViewData["Error"] + "");
        Assert.Empty(scope.FindReleases());
        Assert.DoesNotContain(ProductPackage.FindAll(), e => e.FileName == "staragent10-aot.zip");
    }
}
