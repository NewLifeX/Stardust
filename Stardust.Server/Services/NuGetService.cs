#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NewLife;
using NewLife.Caching;
using NewLife.Serialization;
using Stardust.Data.Deployment;

namespace Stardust.Server.Services;

/// <summary>NuGet源服务。把 NuGetPackage 表组织为 NuGet V3 协议响应</summary>
/// <remarks>只读服务，数据源为后台维护的 NuGetPackage 表。包文件通过附件 /cube/file 下发</remarks>
public class NuGetService(ICacheProvider cacheProvider)
{
    /// <summary>从链接中截取服务基地址</summary>
    /// <param name="request">请求地址</param>
    /// <returns>不带尾部斜杠的基地址，如 http://host/nuget/v3</returns>
    public static String GetBaseUrl(Uri request)
    {
        var path = request.AbsolutePath.TrimEnd('/');
        var index = path.LastIndexOf('/');
        if (index > 0) path = path[..index];

        return $"{request.Scheme}://{request.Authority}{path}";
    }

    /// <summary>版本列表。NuGet 平铺容器协议要求小写版本数组</summary>
    /// <param name="packageId">包名</param>
    /// <returns>版本数组</returns>
    public String[] GetVersions(String? packageId)
    {
        var list = NuGetPackage.FindAllByPackageId(packageId);
        return list.Where(e => e.Enable).Select(e => e.Version).Where(e => !e.IsNullOrEmpty()).ToArray();
    }

    /// <summary>按包名与版本查找</summary>
    /// <param name="packageId">包名</param>
    /// <param name="version">版本</param>
    /// <returns>实体对象</returns>
    public NuGetPackage? Find(String? packageId, String? version)
    {
        var entity = NuGetPackage.FindByPackageIdAndVersion(packageId, version);
        return entity != null && entity.Enable ? entity : null;
    }

    /// <summary>搜索包。每个包返回最新版本摘要。上游通配符包若本地尚未缓存，则列出上游名称</summary>
    /// <param name="key">关键字</param>
    /// <param name="skip">跳过条数</param>
    /// <param name="take">返回条数</param>
    /// <param name="baseUrl">服务基地址</param>
    /// <param name="extraIds">上游补充的包名列表</param>
    /// <returns>搜索结果</returns>
    public SearchResult Search(String? key, Int32 skip, Int32 take, String baseUrl, IEnumerable<String>? extraIds = null)
    {
        var list = NuGetPackage.SearchLatest(key, skip, take);

        var data = list.Select(e => new SearchItem
        {
            Id = e.PackageId,
            Version = e.Version,
            Description = e.Description,
            Authors = (e.Authors ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
            Tags = (e.Tags ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
            Title = e.Title ?? e.PackageId,
            VersionCount = NuGetPackage.FindAllByPackageId(e.PackageId).Count,
            Downloads = e.Downloads,
            Registration = $"{baseUrl}/registration/{e.PackageId}/index.json",
        }).ToList();

        // 命中通配符但本地未缓存的包，先展示条目，首次安装时再回源
        if (extraIds != null)
        {
            foreach (var id in extraIds)
            {
                if (id.IsNullOrEmpty()) continue;
                if (data.Any(e => e.Id!.EqualIgnoreCase(id))) continue;

                data.Add(new SearchItem
                {
                    Id = id,
                    Title = id,
                    Registration = $"{baseUrl}/registration/{id.ToLowerInvariant()}/index.json",
                });
            }
        }

        return new SearchResult { TotalHits = data.Count, Data = data };
    }
    /// <summary>搜索包并合并上游结果。上游查询失败时只返回本地结果</summary>
    /// <param name="key">关键字</param>
    /// <param name="skip">跳过条数</param>
    /// <param name="take">返回条数</param>
    /// <param name="baseUrl">服务基地址</param>
    /// <param name="extraIds">上游补充的包名列表</param>
    /// <param name="upstream">上游缓存服务，用于拉取公共源搜索</param>
    /// <returns>搜索结果</returns>
    public async Task<Object> SearchAsync(String? key, Int32 skip, Int32 take, String baseUrl, IEnumerable<String>? extraIds, NuGetUpstreamService? upstream)
    {
        var result = Search(key, skip, take, baseUrl, extraIds);
        if (upstream == null || key.IsNullOrEmpty()) return result;

        // 合并上游搜索结果，只保留命中通配符且本地未缓存的包
        var items = await upstream.SearchAsync(key, skip, take);
        if (items == null || items.Count == 0) return result;

        var local = result as SearchResult;
        var data = local?.Data ?? [];
        var list = new List<SearchItem>();
        foreach (var item in items)
        {
            if (item.Id.IsNullOrEmpty() || !upstream.IsAllowed(item.Id)) continue;
            if (data.Any(e => e.Id.EqualIgnoreCase(item.Id!))) continue;

            list.Add(new SearchItem
            {
                Id = item.Id,
                Title = item.Id,
                Registration = $"{baseUrl}/registration/{item.Id!.ToLowerInvariant()}/index.json",
            });
        }

        if (list.Count == 0) return result;

        return new SearchResult
        {
            TotalHits = data.Count + list.Count,
            Data = [.. list, .. data],
        };
    }
    /// <summary>注册索引。VS 包管理器据此展示包详情与全部版本</summary>
    /// <param name="packageId">包名</param>
    /// <param name="baseUrl">服务基地址</param>
    /// <returns>注册索引对象；包不存在返回 null</returns>
    public Object? GetRegistration(String? packageId, String baseUrl)
    {
        var versions = NuGetPackage.FindAllByPackageId(packageId);
        if (versions.Count == 0) return null;

        var lowerId = packageId!.Trim().ToLowerInvariant();
        var items = versions.Select(e =>
        {
            var ver = e.Version.ToLowerInvariant();
            return new
            {
                catalogEntry = new
                {
                    id = e.PackageId,
                    version = e.Version,
                    description = e.Description,
                    authors = e.Authors,
                    title = e.Title ?? e.PackageId,
                    listed = e.Enable,
                    packageContent = $"{baseUrl}/package/{lowerId}/{ver}/{lowerId}.{ver}.nupkg",
                },
                packageContent = $"{baseUrl}/package/{lowerId}/{ver}/{lowerId}.{ver}.nupkg",
                registration = $"{baseUrl}/registration/{lowerId}/{ver}.json",
            };
        }).ToArray();

        return new
        {
            id = lowerId,
            count = items.Length,
            items,
        };
    }

    /// <summary>包内 nuspec 原文。首次从附件 nupkg 读取后缓存，减少重复解压</summary>
    /// <param name="packageId">包名</param>
    /// <param name="version">版本</param>
    /// <param name="nuspec">解析得到的 nuspec 文本</param>
    /// <returns>是否命中</returns>
    public Boolean TryGetNuspec(String? packageId, String? version, out String? nuspec)
    {
        nuspec = null;
        if (packageId.IsNullOrEmpty() || version.IsNullOrEmpty()) return false;

        nuspec = cacheProvider.Cache.Get<String>($"nuget:nuspec:{packageId.ToLowerInvariant()}:{version.ToLowerInvariant()}");
        return !nuspec.IsNullOrEmpty();
    }

    /// <summary>缓存 nuspec 原文</summary>
    /// <param name="packageId">包名</param>
    /// <param name="version">版本</param>
    /// <param name="nuspec">nuspec 文本</param>
    public void SetNuspec(String? packageId, String? version, String? nuspec)
    {
        if (packageId.IsNullOrEmpty() || version.IsNullOrEmpty() || nuspec.IsNullOrEmpty()) return;

        cacheProvider.Cache.Set($"nuget:nuspec:{packageId.ToLowerInvariant()}:{version.ToLowerInvariant()}", nuspec, TimeSpan.FromHours(1));
    }

    /// <summary>从 nupkg 文件读取根级 nuspec 原文</summary>
    /// <param name="filePath">nupkg 物理路径</param>
    /// <returns>nuspec 文本；读取失败返回 null</returns>
    public String? ReadNuspec(String filePath)
    {
        try
        {
            using var fs = System.IO.File.OpenRead(filePath);
            using var zip = new System.IO.Compression.ZipArchive(fs, System.IO.Compression.ZipArchiveMode.Read);
            var entry = zip.Entries.FirstOrDefault(e => e.FullName.IndexOf('/') < 0 && e.Name.EndsWith(".nuspec", StringComparison.OrdinalIgnoreCase));
            if (entry == null) return null;

            using var es = entry.Open();
            using var reader = new System.IO.StreamReader(es, Encoding.UTF8);
            return reader.ReadToEnd();
        }
        catch
        {
            return null;
        }
    }

    /// <summary>查找本地包文件。控制台上传的包走附件地址，上游缓存的包直接落在上传目录</summary>
    /// <param name="entity">包实体</param>
    /// <param name="uploadPath">上传目录</param>
    /// <returns>物理路径，不存在返回 null</returns>
    public String? ResolveFile(NuGetPackage entity, String uploadPath)
    {
        if (entity == null || uploadPath.IsNullOrEmpty()) return null;

        // 附件地址 /cube/file?id=123.nupkg
        var attId = DownloadTokenService.GetAttachmentId(entity.Source);
        if (attId > 0)
        {
            var att = Attachment.FindById(attId);
            if (att != null)
            {
                var path = att.GetFilePath(uploadPath);
                if (!path.IsNullOrEmpty() && System.IO.File.Exists(path)) return path;
            }
        }

        // 上游缓存目录
        var id = (entity.PackageId ?? "").ToLowerInvariant();
        var ver = (entity.Version ?? "").ToLowerInvariant();
        if (id.IsNullOrEmpty() || ver.IsNullOrEmpty()) return null;

        var file = uploadPath.CombinePath("nuget/upstream/" + id + "/" + ver + "/" + id + "." + ver + ".nupkg").GetBasePath();
        return System.IO.File.Exists(file) ? file : null;
    }
}

/// <summary>NuGet 搜索结果</summary>
public class SearchResult
{
    /// <summary>总条数</summary>
    public Int32 TotalHits { get; set; }

    /// <summary>结果条目</summary>
    public IList<SearchItem> Data { get; set; } = [];
}

/// <summary>NuGet 搜索条目</summary>
public class SearchItem
{
    /// <summary>包名</summary>
    public String? Id { get; set; }

    /// <summary>版本。上游未缓存的包为空</summary>
    public String? Version { get; set; }

    /// <summary>描述</summary>
    public String? Description { get; set; }

    /// <summary>作者</summary>
    public String[] Authors { get; set; } = [];

    /// <summary>标签</summary>
    public String[] Tags { get; set; } = [];

    /// <summary>标题</summary>
    public String? Title { get; set; }

    /// <summary>版本数量</summary>
    public Int32 VersionCount { get; set; }

    /// <summary>下载次数</summary>
    public Int32 Downloads { get; set; }

    /// <summary>注册索引地址</summary>
    public String? Registration { get; set; }
}
