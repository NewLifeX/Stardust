#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;
using NewLife;
using NewLife.Serialization;

namespace Stardust.Data.Deployment;

/// <summary>NuGet 包依赖项。对应 nuspec 的一个 dependency 节点</summary>
public class NuGetDependency
{
    /// <summary>目标框架。为空表示不分组</summary>
    public String? TargetFramework { get; set; }

    /// <summary>依赖包名</summary>
    public String? Id { get; set; }

    /// <summary>版本范围。如 [1.0.0,2.0.0)</summary>
    public String? VersionRange { get; set; }
}

/// <summary>NuGet 包元数据。从 nupkg 内根目录 nuspec 解析得到</summary>
public class NuGetPackageInfo
{
    /// <summary>包名。nuspec 的 id</summary>
    public String? Id { get; set; }

    /// <summary>版本。nuspec 的 version</summary>
    public String? Version { get; set; }

    /// <summary>标题</summary>
    public String? Title { get; set; }

    /// <summary>描述</summary>
    public String? Description { get; set; }

    /// <summary>作者</summary>
    public String? Authors { get; set; }

    /// <summary>标签。逗号分隔</summary>
    public String? Tags { get; set; }

    /// <summary>依赖列表</summary>
    public IList<NuGetDependency> Dependencies { get; } = [];

    /// <summary>目标框架。逗号分隔，取自依赖分组与 lib 目录</summary>
    public String? TargetFrameworks { get; set; }
}

/// <summary>NuGet 包解析工具。从 nupkg 读取 nuspec、依赖与目标框架</summary>
/// <remarks>nupkg 实质是 zip，根目录存放 {id}.nuspec。这里只做只读解析，包校验失败时抛出异常由调用方回滚</remarks>
public static class NuGetPackageHelper
{
    /// <summary>从 nupkg 文件解析包元数据</summary>
    /// <param name="filePath">nupkg 物理路径</param>
    /// <returns>包元数据</returns>
    public static NuGetPackageInfo Parse(String filePath)
    {
        if (filePath.IsNullOrEmpty()) throw new ArgumentNullException(nameof(filePath));
        if (!File.Exists(filePath)) throw new FileNotFoundException(L.T("Package file not found."), filePath);

        using var fs = File.OpenRead(filePath);
        return Parse(fs);
    }

    /// <summary>从 nupkg 流解析包元数据</summary>
    /// <param name="stream">nupkg 数据流，可定位</param>
    /// <returns>包元数据</returns>
    public static NuGetPackageInfo Parse(Stream stream)
    {
        if (stream == null) throw new ArgumentNullException(nameof(stream));

        using var zip = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);

        // 根目录下的 *.nuspec
        var entry = zip.Entries.FirstOrDefault(e => e.FullName.IndexOf('/') < 0 && e.Name.EndsWith(".nuspec", StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException(L.T("The nupkg does not contain a nuspec file."));

        XDocument doc;
        using (var es = entry.Open()) doc = XDocument.Load(es);

        var metadata = doc.Root?.Element("metadata")
            ?? doc.Root?.Elements().FirstOrDefault(e => e.Name.LocalName == "metadata")
            ?? throw new InvalidOperationException(L.T("Invalid nuspec metadata."));
        var info = new NuGetPackageInfo
        {
            Id = metadata.Elements().FirstOrDefault(e => e.Name.LocalName == "id")?.Value.Trim(),
            Version = NormalizeVersion(metadata.Elements().FirstOrDefault(e => e.Name.LocalName == "version")?.Value),
            Title = metadata.Elements().FirstOrDefault(e => e.Name.LocalName == "title")?.Value?.Trim(),
            Description = metadata.Elements().FirstOrDefault(e => e.Name.LocalName == "description")?.Value?.Trim(),
            Authors = metadata.Elements().FirstOrDefault(e => e.Name.LocalName == "authors")?.Value?.Trim(),
            Tags = metadata.Elements().FirstOrDefault(e => e.Name.LocalName == "tags")?.Value?.Trim(),
        };

        if (info.Id.IsNullOrEmpty()) throw new InvalidOperationException(L.T("The nuspec id cannot be empty."));
        if (info.Version.IsNullOrEmpty()) throw new InvalidOperationException(L.T("The nuspec version cannot be empty."));

        // 依赖。兼容顶层 dependencies 包裹的 groups 与直接 groups
        var dependencies = metadata.Elements().FirstOrDefault(e => e.Name.LocalName == "dependencies");
        var groups = dependencies?.Elements().Where(e => e.Name.LocalName == "group").ToArray() ?? [];
        if (groups.Length > 0)
        {
            foreach (var group in groups)
            {
                var tfm = group.Attribute("targetFramework")?.Value?.Trim();
                foreach (var dep in group.Elements().Where(e => e.Name.LocalName == "dependency"))
                {
                    info.Dependencies.Add(new NuGetDependency
                    {
                        TargetFramework = tfm,
                        Id = dep.Attribute("id")?.Value?.Trim(),
                        VersionRange = dep.Attribute("version")?.Value?.Trim(),
                    });
                }
            }
        }
        else if (dependencies != null)
        {
            foreach (var dep in dependencies.Elements().Where(e => e.Name.LocalName == "dependency"))
            {
                info.Dependencies.Add(new NuGetDependency
                {
                    Id = dep.Attribute("id")?.Value?.Trim(),
                    VersionRange = dep.Attribute("version")?.Value?.Trim(),
                });
            }
        }

        // 目标框架：依赖分组 + lib/{tfm} 目录，去重后逗号分隔
        var frameworks = new List<String>();
        foreach (var tfm in info.Dependencies.Where(e => !e.TargetFramework.IsNullOrEmpty()).Select(e => e.TargetFramework!)) AddFramework(frameworks, tfm);
        foreach (var entry2 in zip.Entries)
        {
            var name = entry2.FullName;
            if (!name.StartsWith("lib/", StringComparison.OrdinalIgnoreCase)) continue;

            var parts = name.Split('/');
            if (parts.Length > 2) AddFramework(frameworks, parts[1]);
        }
        if (frameworks.Count > 0) info.TargetFrameworks = frameworks.Join(",");

        return info;
    }

    /// <summary>归一化版本号。修复常见的四段版本与非法字符，返回可直接作为路径与 URL 的文本</summary>
    /// <param name="version">原始版本</param>
    /// <returns>归一化后的版本；无法解析时返回原始去空格文本</returns>
    public static String? NormalizeVersion(String? version)
    {
        if (version.IsNullOrWhiteSpace()) return null;

        var text = version.Trim();
        // 去掉构建元数据 +xxx 之外的空格与非法路径字符
        foreach (var ch in new[] { ' ', '/', '\\', ':' }) text = text.Replace(ch, '-');

        return text;
    }

    private static void AddFramework(List<String> list, String? tfm)
    {
        if (tfm.IsNullOrEmpty()) return;
        if (!list.Any(e => e.EqualIgnoreCase(tfm))) list.Add(tfm!);
    }

    /// <summary>把依赖列表序列化为 JSON，存入表字段</summary>
    /// <param name="dependencies">依赖列表</param>
    /// <returns>JSON 文本</returns>
    public static String? SerializeDependencies(IEnumerable<NuGetDependency>? dependencies)
    {
        if (dependencies == null) return null;

        var list = dependencies.Where(e => !e.Id.IsNullOrEmpty()).ToList();
        return list.Count == 0 ? null : list.ToJson();
    }

    /// <summary>把表字段中的 JSON 还原为依赖列表</summary>
    /// <param name="json">JSON 文本</param>
    /// <returns>依赖列表</returns>
    public static IList<NuGetDependency> DeserializeDependencies(String? json)
    {
        if (json.IsNullOrEmpty()) return [];

        try
        {
            return json.ToJsonEntity<List<NuGetDependency>>() ?? [];
        }
        catch
        {
            return [];
        }
    }
}
