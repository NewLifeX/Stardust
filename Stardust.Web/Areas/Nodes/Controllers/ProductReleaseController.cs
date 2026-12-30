using System.IO.Compression;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using NewLife;
using NewLife.Cube;
using NewLife.Cube.Extensions;
using NewLife.Log;
using NewLife.Web;
using Stardust.Data.Nodes;
using Stardust.Server;
using Stardust.Storages;
using XCode.Membership;
using Attachment = NewLife.Cube.Entity.Attachment;

using Stardust.Data.Platform;
namespace Stardust.Web.Areas.Nodes.Controllers;

/// <summary>产品版本管理。产品发布版本，一个版本包含多个面向不同.NET运行时的包</summary>
[Menu(42)]
[NodesArea]
public class ProductReleaseController : ProjectScopedEntityController<ProductRelease>
{
    static ProductReleaseController()
    {
        LogOnChange = true;

        ListFields.RemoveCreateField().RemoveRemarkField();

        var list = ListFields;
        list.Clear();
        var allows = new[] { "Id", "Version", "ProductCode", "Enable", "Force", "Channel", "Remark", "CreateTime", "UpdateTime" };
        foreach (var item in allows)
        {
            list.AddListField(item);
        }

        {
            // 产品发布包不单独占左侧菜单，统一从产品版本列表进入
            var df = ListFields.AddListField("Packages", "Version");
            df.DisplayName = "发布包";
            df.Header = "发布包";
            df.Url = "ProductPackage?releaseId={Id}";
            df.Target = "_frame";
        }

        {
            // 从版本页直达节点在线，预置目标版本后再批量升级，避免先跨页筛选节点
            var df = ListFields.AddListField("Upgrade", "Packages");
            df.DisplayName = "升级到版本";
            df.Header = "升级到版本";
            df.Url = "/Nodes/NodeOnline?releaseId={Id}";
            df.Target = "_blank";
        }

        {
            var df = ListFields.AddListField("Log", "UpdateTime");
            df.DisplayName = "审计日志";
            df.Header = "审计日志";
            df.Url = "/Admin/Log?category=产品版本&linkId={Id}";
            df.Target = "_frame";
        }
    }

    /// <summary>高级搜索。按条件分页查询</summary>
    /// <param name="p">分页参数</param>
    /// <returns>实体列表</returns>
    protected override IEnumerable<ProductRelease> Search(Pager p)
    {
        var version = p["version"];
        var productCode = p["productCode"];
        var enable = p["enable"]?.ToBoolean();
        var force = p["force"]?.ToBoolean();
        var channel = (NodeChannels)p["channel"].ToInt();
        var start = p["dtStart"].ToDateTime();
        var end = p["dtEnd"].ToDateTime();
        var key = p["q"];

        if (channel <= 0) channel = (NodeChannels)(-1);

        return ProductRelease.Search(productCode, force, channel, enable, start, end, key, p);
    }

    /// <summary>上传发布总包页面</summary>
    /// <returns>上传表单</returns>
    [EntityAuthorize(PermissionFlags.Insert)]
    public ActionResult UploadBundle()
    {
        ViewBag.Title = L.T("上传发布总包");

        return View();
    }

    /// <summary>上传发布总包。一次上传包含多个 StarAgent 包的 zip，版本号取自总包文件名，自动拆包并登记发布包</summary>
    /// <param name="enable">新版本是否启用</param>
    /// <param name="force">新版本是否强制升级</param>
    /// <param name="channel">新版本升级通道</param>
    /// <param name="remark">新版本备注</param>
    /// <param name="bundle">发布总包 zip。内部包含 staragent*.zip / staragent*.tar.gz</param>
    /// <returns>上传结果页面</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [EntityAuthorize(PermissionFlags.Insert)]
    public async Task<ActionResult> UploadBundle(Boolean enable, Boolean force, Int32 channel, String remark, IFormFile bundle)
    {
        ViewBag.Title = L.T("上传发布总包");

        if (bundle == null || bundle.Length <= 0)
        {
            ViewBag.Error = L.T("请选择发布总包文件");
            return View();
        }
        if (!bundle.FileName.EndsWithIgnoreCase(".zip"))
        {
            ViewBag.Error = L.T("发布总包仅支持 .zip 文件");
            return View();
        }

        // 版本号取自总包文件名；重复时由 NextVersion 自动追加 B、C、D…，不覆盖既有版本
        var baseVersion = ProductPackageBundle.ParseReleaseVersion(bundle.FileName);
        if (baseVersion.IsNullOrEmpty())
        {
            ViewBag.Error = L.T("无法从总包文件名识别版本号。请按 StarAgent_v2.0.2026.1230B.zip 这样的格式命名");
            return View();
        }

        try
        {
            using var stream = bundle.OpenReadStream();
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read);

            // 先按文件名识别全部内层包，校验通过后才开始写附件和数据库，避免半截登记
            var parsed = ProductPackageBundle.Parse(archive.Entries.Select(e => e.FullName));
            if (!parsed.Error.IsNullOrEmpty())
            {
                ViewBag.Error = GetBundleError(parsed);
                return View();
            }

            var entries = new Dictionary<String, ZipArchiveEntry>(StringComparer.Ordinal);
            foreach (var entry in archive.Entries) entries[entry.FullName] = entry;
            foreach (var item in parsed.Packages)
            {
                if (!entries.TryGetValue(item.EntryName, out var entry) || entry.Length <= 0)
                {
                    ViewBag.Error = L.T("发布包 {0} 内容为空，无法导入", item.FileName);
                    return View();
                }
            }

            // 一个总包只能属于一个产品族；原生 Agent 的版本同样取外层总包文件名
            var productCode = ProductPackageBundle.GetProductCode(parsed.Packages);
            if (productCode == null)
            {
                ViewBag.Error = L.T("同一总包只能放同一产品族的包，不能混放 .NET 与 Go/Rust/C++ 或不同原生语言");
                return View();
            }

            var version = ProductPackageBundle.NextVersion(baseVersion, ProductRelease.FindAll().Select(e => e.Version));
            var release = new ProductRelease
            {
                Version = version,
                ProductCode = productCode,
                Enable = enable,
                Force = force,
                Channel = channel > 0 ? (NodeChannels)channel : NodeChannels.Release,
                Remark = remark?.Trim(),
            };

            var uploadPath = StarServerSetting.Current.UploadPath;
            var fileStorage = HttpContext?.RequestServices?.GetService(typeof(IFileStorage)) as IFileStorage;
            var imported = new List<ProductPackage>();
            var attachments = new List<Attachment>();
            var releaseInserted = false;
            try
            {
                release.Insert();
                releaseInserted = true;

                foreach (var item in parsed.Packages)
                {
                    var entry = entries[item.EntryName];
                    var att = new Attachment
                    {
                        Category = "ProductPackage",
                        Key = release.Version,
                        Title = item.FileName,
                        FileName = item.FileName,
                        ContentType = item.FileName.EndsWithIgnoreCase(".zip") ? "application/zip" : "application/gzip",
                        Enable = true,
                        UploadTime = DateTime.Now,
                    };
                    using (var entryStream = entry.Open())
                    {
                        await att.SaveFile(entryStream, uploadPath);
                    }
                    attachments.Add(att);

                    // 分布式文件存储节点需要广播新附件，下载页才能从 StarServer 正常取到文件
                    if (fileStorage != null)
                    {
                        try
                        {
                            await fileStorage.PublishNewFileAsync(att.Id, att.FilePath, HttpContext?.RequestAborted ?? CancellationToken.None);
                        }
                        catch (Exception ex)
                        {
                            XTrace.WriteLine("Failed to publish bundle package [{0}]: {1}", att.Id, ex.Message);
                        }
                    }

                    var pkg = new ProductPackage
                    {
                        ReleaseId = release.Id,
                        FileName = item.FileName,
                        OSKind = item.OSKind,
                        Architecture = item.Architecture,
                        TargetRuntime = item.TargetRuntime,
                        Source = $"/cube/file?id={att.Id}{att.Extension}",
                        Size = att.Size,
                        FileHash = att.Hash,
                    };
                    pkg.Insert();
                    imported.Add(pkg);
                }
            }
            catch
            {
                RollbackBundleUpload(releaseInserted ? release : null, imported, attachments, uploadPath);

                throw;
            }

            ViewBag.Created = true;
            ViewBag.RequestedVersion = baseVersion;
            ViewBag.VersionAdjusted = !version.EqualIgnoreCase(baseVersion);
            ViewBag.Release = release;
            ViewBag.Imported = imported;

            return View();
        }
        catch (InvalidDataException ex)
        {
            ViewBag.Error = L.T("总包不是有效的 zip 文件：{0}", ex.Message);
            return View();
        }
        catch (Exception ex)
        {
            XTrace.WriteException(ex);
            ViewBag.Error = L.T("上传失败：{0}", ex.Message);
            return View();
        }
    }

    /// <summary>导入失败时清理本次已写入的版本、发布包与附件</summary>
    /// <param name="release">已写入的产品版本</param>
    /// <param name="packages">已写入的发布包</param>
    /// <param name="attachments">已写入的附件</param>
    /// <param name="uploadPath">上传目录</param>
    private static void RollbackBundleUpload(ProductRelease release, IList<ProductPackage> packages, IList<Attachment> attachments, String uploadPath)
    {
        try
        {
            foreach (var pkg in packages) pkg.Delete();
            release?.Delete();
            foreach (var att in attachments)
            {
                var file = att.GetFilePath(uploadPath);
                if (!file.IsNullOrEmpty() && System.IO.File.Exists(file)) System.IO.File.Delete(file);
                att.Delete();
            }
        }
        catch (Exception ex)
        {
            XTrace.WriteLine("Failed to roll back bundle upload: {0}", ex.Message);
        }
    }

    /// <summary>把总包解析错误转换成页面提示</summary>
    /// <param name="result">解析结果</param>
    /// <returns>提示文本</returns>
    private static String GetBundleError(ProductPackageBundleResult result) => result.Error switch
    {
        ProductPackageBundle.ErrorSinglePackage => L.T("这个压缩包是单个产品包，不是发布总包。请到「产品发布包」页上传"),
        ProductPackageBundle.ErrorEmpty => L.T("总包内没有找到 staragent*.zip 或 staragent*.tar.gz 发布包"),
        ProductPackageBundle.ErrorDuplicate => L.T("总包内存在重名发布包：{0}", result.Detail),
        ProductPackageBundle.ErrorUnsupported => L.T("无法识别发布包文件名：{0}。支持 staragent10.zip、staragent80.tar.gz 以及带操作系统与架构的包名", result.Detail),
        _ => L.T("发布总包解析失败"),
    };

    protected override Int32 OnDelete(ProductRelease entity)
    {
        // 删除关联的所有发布包
        var packages = ProjectScopeRules.FilterVisible(ProductPackage.FindAllByReleaseId(entity.Id));
        foreach (var pkg in packages)
        {
            pkg.Delete();
        }

        return base.OnDelete(entity);
    }
}
