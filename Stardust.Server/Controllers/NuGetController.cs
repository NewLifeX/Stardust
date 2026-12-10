#nullable enable
using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NewLife;
using NewLife.Remoting.Extensions;
using NewLife.Web;
using Stardust.Data.Deployment;
using Stardust.Server.Services;

namespace Stardust.Server.Controllers;

/// <summary>NuGet源接口。内网开发机通过 NuGet V3 协议还原与安装包，数据源为后台维护的 NuGetPackage 表</summary>
/// <remarks>
/// 全部端点匿名只读（内网源），与 PackageController 一致；包文件走 /cube/file 附件下载。
/// 客户端只需添加源 http://server:6600/nuget/v3/index.json
/// </remarks>
[AllowAnonymous]
[ApiFilter]
[Route("nuget/v3")]
public class NuGetController(NuGetService nuGetService, NuGetUpstreamService upstream, StarServerSetting setting) : ControllerBase
{
    /// <summary>服务索引。返回各资源端点地址</summary>
    /// <returns>service index</returns>
    [HttpGet("index.json")]
    public ActionResult Index()
    {
        var baseUrl = NuGetService.GetBaseUrl(Request.GetRawUrl());

        var resources = new Object[]
        {
            new { @id = $"{baseUrl}/package/", @type = "PackageBaseAddress/3.0.0" },
            new { @id = $"{baseUrl}/search", @type = "SearchQueryService" },
            new { @id = $"{baseUrl}/search", @type = "SearchQueryService/3.0.0" },
            new { @id = $"{baseUrl}/search", @type = "SearchQueryService/3.0.0-beta" },
            new { @id = $"{baseUrl}/registration/", @type = "RegistrationsBaseUrl" },
            new { @id = $"{baseUrl}/registration/", @type = "RegistrationsBaseUrl/3.0.0" },
            new { @id = $"{baseUrl}/registration/", @type = "RegistrationsBaseUrl/3.0.0-beta" },
        };

        return new JsonResult(new
        {
            version = "3.0.0",
            resources,
        });
    }

    /// <summary>包版本列表。NuGet 平铺容器协议</summary>
    /// <param name="id">包名。客户端按小写访问</param>
    /// <returns>版本数组</returns>
    [HttpGet("package/{id}/index.json")]
    public async Task<ActionResult> Versions(String id)
    {
        var versions = nuGetService.GetVersions(id);
        if (versions.Length == 0 && upstream != null && upstream.IsAllowed(id))
        {
            await upstream.EnsurePackageAsync(id, setting.UploadPath);
            versions = nuGetService.GetVersions(id);
        }
        if (versions.Length == 0) return NotFound();

        return new JsonResult(new { versions });
    }

    /// <summary>下载 nupkg。上游缓存直接落盘回发，控制台包重定向到附件地址并计数</summary>
    /// <param name="id">包名</param>
    /// <param name="version">版本</param>
    /// <param name="file">文件名，忽略</param>
    /// <returns>文件或重定向响应</returns>
    [HttpGet("package/{id}/{version}/{file}")]
    public async Task<ActionResult> Download(String id, String version, String file)
    {
        var entity = nuGetService.Find(id, version);
        if (entity == null && upstream != null && upstream.IsAllowed(id))
            entity = await upstream.DownloadVersionAsync(id, version, setting.UploadPath);
        if (entity == null) return NotFound();

        // 计数异步累加，不占用大包传输时间
        _ = Task.Run(() => NuGetPackage.IncreaseDownload(entity.Id));

        // 上游缓存文件直接落盘，本地直发；控制台包走附件地址重定向
        var path = nuGetService.ResolveFile(entity, setting.UploadPath);
        if (!path.IsNullOrEmpty()) return PhysicalFile(path, "application/octet-stream", file);

        return entity.Source.IsNullOrEmpty() ? NotFound() : Redirect(entity.Source);
    }

    /// <summary>读取包内 nuspec。首次从 nupkg 附件读取后缓存</summary>
    /// <param name="id">包名</param>
    /// <param name="file">文件名。形如 {id}.{version}.nuspec</param>
    /// <returns>nuspec XML</returns>
    [HttpGet("package/{id}/{file}.nuspec")]
    public ActionResult Nuspec(String id, String file)
    {
        var version = GetVersionFromFile(file, id);
        var entity = nuGetService.Find(id, version);
        if (entity == null) return NotFound();

        if (nuGetService.TryGetNuspec(id, version, out var nuspec) && !nuspec.IsNullOrEmpty())
            return Content(nuspec!, "text/xml");

        var filePath = nuGetService.ResolveFile(entity, setting.UploadPath);
        if (filePath.IsNullOrEmpty()) return NotFound();

        nuspec = nuGetService.ReadNuspec(filePath);
        if (nuspec.IsNullOrEmpty()) return NotFound();

        nuGetService.SetNuspec(id, version, nuspec);
        return Content(nuspec, "text/xml");
    }

    /// <summary>搜索包。VS 包管理器删除与浏览使用</summary>
    /// <param name="q">关键字</param>
    /// <param name="skip">跳过条数</param>
    /// <param name="take">返回条数</param>
    /// <returns>搜索结果</returns>
    [HttpGet("search")]
    public async Task<ActionResult> Search(String? q, Int32 skip = 0, Int32 take = 20)
    {
        var baseUrl = NuGetService.GetBaseUrl(Request.GetRawUrl());
        return new JsonResult(await nuGetService.SearchAsync(q, skip, take, baseUrl, BuildUpstreamIds(q), upstream));
    }

    /// <summary>按关键字补充上游候选包名。仅返回命中通配符的包，不需要访问网络</summary>
    /// <param name="key">关键字</param>
    /// <returns>候选包名</returns>
    private String[] BuildUpstreamIds(String? key)
    {
        if (key.IsNullOrEmpty() || upstream == null) return [];
        if (!upstream.IsAllowed(key)) return [];

        return [key.Trim().ToLowerInvariant()];
    }

    /// <summary>注册索引。VS 包管理器展示包详情与版本历史</summary>
    /// <param name="id">包名</param>
    /// <returns>注册索引</returns>
    [HttpGet("registration/{id}/index.json")]
    public ActionResult Registration(String id)
    {
        var baseUrl = NuGetService.GetBaseUrl(Request.GetRawUrl());
        var rs = nuGetService.GetRegistration(id, baseUrl);
        return rs == null ? NotFound() : new JsonResult(rs);
    }

    /// <summary>预热缓存。访问一次即触发同步该包全部版本，常用于发布新版本前把 NewLife 系列包预先拉到内网</summary>
    /// <param name="id">包名</param>
    /// <returns>成功下载的版本数量</returns>
    [HttpGet("warm/{id}")]
    public async Task<ActionResult> Warm(String id)
    {
        if (upstream == null || !upstream.IsAllowed(id)) return NotFound();

        var count = await upstream.FetchAllVersionsAsync(id, setting.UploadPath);
        return new JsonResult(new { id, versions = count });
    }
    /// <summary>从平铺文件名解析版本。{id}.{version}.nupkg → version</summary>
    /// <param name="file">文件名</param>
    /// <param name="id">包名</param>
    /// <returns>版本号，无法识别时返回空</returns>
    private static String GetVersionFromFile(String? file, String id)
    {
        if (file.IsNullOrEmpty()) return "";

        // 去掉扩展名，去掉前缀包名。兼容 nuspec 的 .nuspec 后缀
        var name = file.Trim();
        var ext = ".nupkg";
        if (name.EndsWith(ext, StringComparison.OrdinalIgnoreCase)) name = name[..^ext.Length];
        var ext2 = ".nuspec";
        if (name.EndsWith(ext2, StringComparison.OrdinalIgnoreCase)) name = name[..^ext2.Length];

        var prefix = id + ".";
        if (name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) name = name[prefix.Length..];

        return name;
    }
}
