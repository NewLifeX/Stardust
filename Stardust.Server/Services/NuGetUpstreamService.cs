#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using NewLife;
using NewLife.Caching;
using NewLife.Log;
using Stardust.Data.Deployment;

namespace Stardust.Server.Services;

/// <summary>上游 NuGet 缓存代理。按通配符（如 newlife.*）把公共源上的包回源下载并注册到本地 NuGetPackage 表</summary>
/// <remarks>
/// 采用 V3 Registration API 获取版本信息，无需先下载 nupkg；命中缓存后由本地平铺端点直接下发。
/// 包文件写入共享上传目录，多实例部署时若共享 UploadPath 则天然共享缓存。
/// </remarks>
public class NuGetUpstreamService
{
    private const String CachePrefix = "nuget:up:";

    private readonly StarServerSetting _setting;
    private readonly ICacheProvider _cacheProvider;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly NuGetService _nuGetService;

    /// <summary>上游资源地址，按 index.json 解析一次后缓存；失败时下次重试</summary>
    private String? _registrationBase;
    private String? _packageBase;
    private DateTime _resolvedTime;

    /// <summary>实例化上游缓存服务</summary>
    /// <param name="setting">平台配置</param>
    /// <param name="cacheProvider">缓存提供者，用于跨实例去重与短暂负缓存</param>
    /// <param name="httpClientFactory">HTTP 客户端工厂</param>
    /// <param name="nuGetService">本地 NuGet 服务</param>
    public NuGetUpstreamService(StarServerSetting setting, ICacheProvider cacheProvider, IHttpClientFactory httpClientFactory, NuGetService nuGetService)
    {
        _setting = setting;
        _cacheProvider = cacheProvider;
        _httpClientFactory = httpClientFactory;
        _nuGetService = nuGetService;
    }

    /// <summary>包名是否配置了上游缓存。配置了上游源且命中通配符时，未缓存的包按需回源</summary>
    /// <param name="packageId">包名</param>
    /// <returns>是否允许回源上游</returns>
    public Boolean IsAllowed(String? packageId)
    {
        if (packageId.IsNullOrEmpty()) return false;
        if (_setting.NuGetUpstream.IsNullOrEmpty()) return false;

        return Match(_setting.NuGetUpstreamPackages, packageId!);
    }

    /// <summary>通配符匹配。逗号或分号分隔多个模式，支持 * 与 ?，大小写不敏感</summary>
    /// <param name="patterns">通配符列表</param>
    /// <param name="text">待匹配文本</param>
    /// <returns>是否匹配。未配置通配符时不缓存任何包</returns>
    public static Boolean Match(String? patterns, String text)
    {
        if (text.IsNullOrEmpty() || patterns.IsNullOrEmpty()) return false;

        foreach (var item in patterns.Split([',', ';', '，', '；'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (IsMatch(item, text)) return true;
        }

        return false;
    }

    /// <summary>单个通配符匹配。支持 * 与 ?，大小写不敏感</summary>
    /// <param name="pattern">通配符</param>
    /// <param name="text">待匹配文本</param>
    /// <returns>是否匹配</returns>
    /// <remarks>递归回溯：* 依次吞并字符后继续匹配剩余部分，? 匹配任意单字符，双方先转小写再比较</remarks>
    public static Boolean IsMatch(String pattern, String text) => IsMatch(pattern.ToLowerInvariant(), 0, text.ToLowerInvariant(), 0);

    private static Boolean IsMatch(String pattern, Int32 pi, String text, Int32 ti)
    {
        if (pi >= pattern.Length) return ti >= text.Length;

        if (pattern[pi] == '*')
        {
            for (var i = ti; i <= text.Length; i++)
            {
                if (IsMatch(pattern, pi + 1, text, i)) return true;
            }

            return false;
        }

        if (ti >= text.Length) return false;
        if (pattern[pi] != '?' && pattern[pi] != text[ti]) return false;

        return IsMatch(pattern, pi + 1, text, ti + 1);
    }

    /// <summary>确保指定包的版本列表在本地可用，缺失时回源上游</summary>
    /// <param name="packageId">包名</param>
    /// <param name="uploadPath">上传目录，包文件落盘位置</param>
    /// <returns>是否成功（或本地已有）</returns>
    public async Task<Boolean> EnsurePackageAsync(String packageId, String uploadPath)
    {
        var id = packageId.Trim().ToLowerInvariant();
        if (!IsAllowed(id)) return false;

        // 本地已有该包任意版本则直接可用
        if (NuGetPackage.FindAllByPackageId(id).Count > 0) return true;

        // 短暂负缓存，避免上游无此包时被反复请求
        var cache = _cacheProvider.Cache;
        if (cache.ContainsKey($"{CachePrefix}miss:{id}")) return false;

        var count = await FetchVersionsAsync(id, uploadPath);
        if (count == 0)
        {
            cache.Set($"{CachePrefix}miss:{id}", 1, 600);
            return NuGetPackage.FindAllByPackageId(id).Count > 0;
        }

        return true;
    }
    /// <summary>确保指定版本已下载到本地</summary>
    /// <param name="packageId">包名</param>
    /// <param name="version">版本</param>
    /// <param name="uploadPath">上传目录，包文件落盘位置</param>
    /// <returns>本地实体，失败返回 null</returns>
    public async Task<NuGetPackage?> EnsurePackageVersionAsync(String packageId, String version, String uploadPath)
    {
        var id = packageId.Trim().ToLowerInvariant();
        var entity = NuGetPackage.FindByPackageIdAndVersion(id, version);
        if (entity is { Enable: true }) return entity;

        if (!IsAllowed(id)) return null;
        if (await EnsurePackageAsync(id, uploadPath) != true) return null;

        entity = NuGetPackage.FindByPackageIdAndVersion(id, version);
        return entity is { Enable: true } ? entity : null;
    }

    /// <summary>从上游下载 nupkg 并注册。已存在时直接返回</summary>
    /// <param name="packageId">包名</param>
    /// <param name="version">版本</param>
    /// <param name="uploadPath">上传目录，包文件落盘位置</param>
    /// <returns>本地实体，失败返回 null</returns>
    public async Task<NuGetPackage?> DownloadVersionAsync(String packageId, String version, String uploadPath)
    {
        var id = packageId.Trim().ToLowerInvariant();
        var exist = NuGetPackage.FindByPackageIdAndVersion(id, version);
        if (exist != null) return exist;

        if (!IsAllowed(id)) return null;

        // 多实例并发下载同一版本时，只有一个实例真正写盘
        var cache = _cacheProvider.Cache;
        var lockKey = $"{CachePrefix}dl:{id}:{version.ToLowerInvariant()}";
        if (!cache.Add(lockKey, 1, 600))
        {
            // 其它实例正在下载，短暂等待后读取结果
            for (var i = 0; i < 10; i++)
            {
                await Task.Delay(1000);
                exist = NuGetPackage.FindByPackageIdAndVersion(id, version);
                if (exist != null) return exist;
            }

            return null;
        }

        try
        {
            exist = NuGetPackage.FindByPackageIdAndVersion(id, version);
            if (exist != null) return exist;

            var baseUrl = await ResolvePackageBaseAsync();
            if (baseUrl.IsNullOrEmpty()) return null;

            var ver = version.ToLowerInvariant();
            var url = $"{baseUrl}{id}/{ver}/{id}.{ver}.nupkg";

            var client = _httpClientFactory.CreateClient(nameof(NuGetUpstreamService));
            using var response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead);
            if (!response.IsSuccessStatusCode)
            {
                XTrace.WriteLine("NuGet upstream download failed: {0} {1}", url, response.StatusCode);
                return null;
            }

            var dir = uploadPath.CombinePath("nuget", "upstream", id, ver).GetBasePath();
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

            var fileName = $"{id}.{ver}.nupkg";
            var filePath = dir.CombinePath(fileName);

            // 先写临时文件再改名，避免并发读到半成品
            var tempPath = filePath + ".tmp";
            await using (var fs = File.Create(tempPath))
            {
                await response.Content.CopyToAsync(fs);
            }
            if (File.Exists(filePath)) File.Delete(filePath);
            File.Move(tempPath, filePath);

            var info = NuGetPackageHelper.Parse(filePath);
            var fileInfo = new FileInfo(filePath);

            // 包文件直接落在共享上传目录，Source 指向固定的 V3 平铺地址，本平台自行下发
            var hash = FileHash(filePath);

            var entity = new NuGetPackage
            {
                PackageId = id,
                Version = info.Version.IsNullOrEmpty() ? version : info.Version,
                Title = info.Title,
                Description = info.Description,
                Authors = info.Authors,
                Tags = info.Tags,
                TargetFrameworks = info.TargetFrameworks,
                Dependencies = NuGetPackageHelper.SerializeDependencies(info.Dependencies),
                Size = fileInfo.Length,
                Hash = hash,
                Source = $"/nuget/v3/package/{id}/{info.Version ?? version}/{id}.{info.Version ?? version}.nupkg",
                Enable = true,
            };
            entity.Insert();

            return entity;
        }
        catch (Exception ex)
        {
            XTrace.WriteException(ex);
            return null;
        }
        finally
        {
            cache.Remove(lockKey);
        }
    }

    /// <summary>从上游注册索引解析版本并批量下载</summary>
    /// <param name="packageId">包名</param>
    /// <param name="uploadPath">上传目录</param>
    /// <returns>成功下载数量</returns>
    public async Task<Int32> FetchAllVersionsAsync(String packageId, String uploadPath) => await FetchVersionsAsync(packageId, uploadPath);

    /// <summary>从上游注册索引解析版本并批量下载</summary>
    /// <param name="packageId">包名</param>
    /// <param name="uploadPath">上传目录</param>
    /// <returns>成功下载数量</returns>
    private async Task<Int32> FetchVersionsAsync(String packageId, String uploadPath)
    {
        var doc = await GetRegistrationIndexAsync(packageId);
        if (doc == null) return 0;

        var count = 0;
        foreach (var leaf in EnumerateLeaves(doc))
        {
            var item = leaf.Element("catalogEntry");
            if (item == null) continue;

            var ver = item.Element("version")?.Value;
            if (ver.IsNullOrEmpty()) continue;

            var entity = await DownloadVersionAsync(packageId, ver!, uploadPath);
            if (entity != null) count++;
        }

        return count;
    }

    /// <summary>获取上游注册索引</summary>
    /// <param name="packageId">包名</param>
    /// <returns>XML 文档，失败返回 null</returns>
    public async Task<XDocument?> GetRegistrationIndexAsync(String packageId)
    {
        var baseUrl = await ResolveRegistrationBaseAsync();
        if (baseUrl.IsNullOrEmpty()) return null;

        var url = $"{baseUrl}{packageId.ToLowerInvariant()}/index.json";
        try
        {
            var client = _httpClientFactory.CreateClient(nameof(NuGetUpstreamService));
            var text = await client.GetStringAsync(url);

            return XDocument.Parse(text);
        }
        catch (Exception ex)
        {
            XTrace.WriteLine("NuGet upstream registration failed: {0} {1}", url, ex.Message);
            return null;
        }
    }

    /// <summary>注册索引中的叶子项。兼容 inlined items 与分页 items</summary>
    /// <param name="doc">注册索引文档</param>
    /// <returns>版本叶子项</returns>
    public static IEnumerable<XElement> EnumerateLeaves(XDocument doc)
    {
        var root = doc.Root;
        if (root == null) yield break;

        foreach (var page in root.Elements().Where(e => e.Name.LocalName == "items"))
        {
            foreach (var item in page.Elements().Where(e => e.Name.LocalName == "items"))
            {
                yield return item;
            }
        }
    }

    /// <summary>解析上游注册基地址（RegistrationsBaseUrl/3.0.0）</summary>
    private async Task<String?> ResolveRegistrationBaseAsync()
    {
        await ResolveAsync();
        return _registrationBase;
    }

    /// <summary>解析上游平铺基地址（PackageBaseAddress/3.0.0）</summary>
    private async Task<String?> ResolvePackageBaseAsync()
    {
        await ResolveAsync();
        return _packageBase;
    }

    private async Task ResolveAsync()
    {
        var upstream = _setting.NuGetUpstream;
        if (upstream.IsNullOrEmpty()) return;
        if (_registrationBase != null && _packageBase != null) return;
        if (_resolvedTime.AddMinutes(10) > DateTime.Now) return;

        _resolvedTime = DateTime.Now;

        try
        {
            var client = _httpClientFactory.CreateClient(nameof(NuGetUpstreamService));
            var text = await client.GetStringAsync(upstream);
            var doc = XDocument.Parse(text);

            foreach (var item in doc.Root?.Elements().Where(e => e.Name.LocalName == "resources") ?? [])
            {
                var type = item.Attribute("type")?.Value;
                var id = item.Attribute("id")?.Value;
                if (type.IsNullOrEmpty() || id.IsNullOrEmpty()) continue;

                if (type!.StartsWith("RegistrationsBaseUrl") && _registrationBase == null) _registrationBase = id!.TrimEnd('/') + "/";
                if (type!.StartsWith("PackageBaseAddress") && _packageBase == null) _packageBase = id!.TrimEnd('/') + "/";
            }
        }
        catch (Exception ex)
        {
            XTrace.WriteLine("NuGet upstream index failed: {0} {1}", upstream, ex.Message);
        }
    }

    /// <summary>查询上游搜索索引</summary>
    /// <param name="key">关键字</param>
    /// <param name="skip">跳过条数</param>
    /// <param name="take">返回条数</param>
    /// <returns>搜索结果条目，失败返回空列表</returns>
    public async Task<IList<SearchItem>> SearchAsync(String? key, Int32 skip, Int32 take)
    {
        if (_setting.NuGetUpstream.IsNullOrEmpty()) return [];

        try
        {
            var client = _httpClientFactory.CreateClient(nameof(NuGetUpstreamService));
            var index = await client.GetStringAsync(_setting.NuGetUpstream);
            var doc = XDocument.Parse(index);

            var searchUrl = doc.Root?.Elements()
                .FirstOrDefault(e => e.Name.LocalName == "resources" && (e.Attribute("type")?.Value + "").StartsWith("SearchQueryService"))
                ?.Attribute("id")?.Value;
            if (searchUrl.IsNullOrEmpty()) return [];

            var url = $"{searchUrl}?q={Uri.EscapeDataString(key ?? "")}&skip={skip}&take={take}";
            var json = await client.GetStringAsync(url);

            var root = NewLife.Serialization.JsonParser.Decode(json) as IDictionary<String, Object>;
            if (root == null || !root.TryGetValue("data", out var raw) || raw is not IList<Object> data) return [];

            var list = new List<SearchItem>();
            foreach (var item in data)
            {
                if (item is not IDictionary<String, Object> map) continue;

                list.Add(new SearchItem
                {
                    Id = map.TryGetValue("id", out var v1) ? v1 as String : null,
                    Version = map.TryGetValue("version", out var v2) ? v2 as String : null,
                    Description = map.TryGetValue("description", out var v3) ? v3 as String : null,
                    Title = map.TryGetValue("title", out var v4) ? v4 as String : null,
                });
            }
            return list;
        }
        catch (Exception ex)
        {
            XTrace.WriteLine("NuGet upstream search failed: {0} {1}", key, ex.Message);
            return [];
        }
    }

    /// <summary>计算文件 MD5，与附件表哈希口径一致</summary>
    /// <param name="filePath">文件路径</param>
    /// <returns>小写十六进制 MD5</returns>
    private static String FileHash(String filePath)
    {
        using var fs = File.OpenRead(filePath);
        return BitConverter.ToString(System.Security.Cryptography.MD5.HashData(fs)).Replace("-", "").ToLowerInvariant();
    }
}
