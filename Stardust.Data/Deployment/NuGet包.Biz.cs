#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using NewLife;
using NewLife.Data;
using XCode;

namespace Stardust.Data.Deployment;

/// <summary>NuGet包</summary>
public partial class NuGetPackage : Entity<NuGetPackage>
{
    #region 对象操作
    // 控制最大缓存数量，Find/FindAll查询方法在表行数小于该值时走实体缓存
    private static Int32 MaxCacheCount = 1000;

    static NuGetPackage()
    {
        // 过滤器 UserFilter、TimeFilter、IPFilter。接口与后台均存在匿名读写场景，放开空用户
        Meta.Filters.Add(new UserFilter { AllowEmpty = true });
        Meta.Filters.Add<TimeFilter>();
        Meta.Filters.Add(new IPFilter { AllowEmpty = true });
        Meta.Filters.Add<TraceFilter>();

        // 下载次数累加，生成 Update NuGetPackage Set Downloads=Downloads+1
        var df = Meta.Factory.AdditionalFields;
        df.Add(nameof(Downloads));
    }

    /// <summary>验证并修补数据，通过抛出异常的方式提示验证失败。</summary>
    /// <param name="isNew">是否插入</param>
    public override void Valid(Boolean isNew)
    {
        // 如果没有脏数据，则不需要进行任何处理
        if (!HasDirty) return;

        if (PackageId.IsNullOrEmpty()) throw new ArgumentNullException(nameof(PackageId), L.T("PackageId cannot be empty."));
        if (Version.IsNullOrEmpty()) throw new ArgumentNullException(nameof(Version), L.T("Version cannot be empty."));

        // 包名统一小写存储，NuGet 客户端按小写 ID 访问
        PackageId = PackageId.Trim().ToLowerInvariant();
        Version = Version.Trim();

        base.Valid(isNew);

        if (isNew && !Dirtys[nameof(Enable)]) Enable = true;

        // 唯一索引保护：包名与版本唯一
        CheckExist(isNew, nameof(PackageId), nameof(Version));
    }
    #endregion

    #region 搜索
    /// <summary>搜索包。按包名分组取最新启用版本，供 VS 包管理器与 NuGet 搜索接口使用</summary>
    /// <param name="version">版本</param>
    /// <param name="projectId">项目</param>
    /// <param name="enable">启用</param>
    /// <param name="start">更新时间开始</param>
    /// <param name="end">更新时间结束</param>
    /// <param name="key">关键字</param>
    /// <param name="page">分页参数信息。可携带统计和数据权限扩展查询等信息</param>
    /// <returns>实体列表</returns>
    public static IList<NuGetPackage> Search(String version, Int32 projectId, Boolean? enable, DateTime start, DateTime end, String key, PageParameter page)
    {
        var exp = new WhereExpression();

        if (!version.IsNullOrEmpty()) exp &= _.Version == version;
        if (projectId >= 0) exp &= _.ProjectId == projectId;
        if (enable != null) exp &= _.Enable == enable;
        exp &= _.UpdateTime.Between(start, end);
        if (!key.IsNullOrEmpty()) exp &= _.PackageId.Contains(key) | _.Title.Contains(key) | _.Description.Contains(key) | _.Tags.Contains(key) | _.Remark.Contains(key);

        return FindAll(exp, page);
    }

    /// <summary>搜索包。按包名分组取最新启用版本，供 VS 包管理器与 NuGet 搜索接口使用</summary>
    /// <param name="key">关键字。为空时按更新时间倒序返回全部</param>
    /// <param name="skip">跳过条数</param>
    /// <param name="take">返回条数</param>
    /// <returns>实体列表，每个包只保留最新版本</returns>
    public static IList<NuGetPackage> SearchLatest(String? key, Int32 skip, Int32 take)
    {
        if (take <= 0) take = 20;
        if (take > 100) take = 100;
        if (skip < 0) skip = 0;

        var exp = new WhereExpression();
        exp &= _.Enable == true;
        if (!key.IsNullOrEmpty())
        {
            var k = key.Trim();
            exp &= _.PackageId.Contains(k) | _.Title.Contains(k) | _.Description.Contains(k) | _.Tags.Contains(k);
        }

        // 包量不大，全量取出后分组取最新，避免依赖各数据库的分组语法差异
        var list = FindAll(exp, _.UpdateTime.Desc(), null, 0, 0);

        return list
            .GroupBy(e => e.PackageId)
            .Select(g => g.OrderByDescending(e => e.Version, StringComparer.OrdinalIgnoreCase).ThenByDescending(e => e.Id).First())
            .OrderByDescending(e => e.UpdateTime)
            .Skip(skip)
            .Take(take)
            .ToList();
    }
    #endregion

    #region 业务操作
    /// <summary>累加下载次数并记录最后下载时间</summary>
    /// <param name="id">编号</param>
    /// <returns>是否更新成功</returns>
    public static Boolean IncreaseDownload(Int32 id)
    {
        if (id <= 0) return false;

        var entity = FindById(id);
        if (entity == null) return false;

        entity.Downloads++;
        entity.LastDownload = DateTime.Now;
        entity.SaveAsync(5_000);

        return true;
    }

    /// <summary>删除包。附件由控制台删除时一并清理</summary>
    /// <param name="entity">包实体</param>
    /// <returns>删除行数</returns>
    public static Int32 DeleteWithAttachment(NuGetPackage? entity)
    {
        if (entity == null) return 0;

        return entity.Delete();
    }

    /// <summary>从下载地址提取附件编号。/cube/file?id=123.nupkg → 123</summary>
    /// <param name="url">下载地址</param>
    /// <returns>附件编号，非附件链接返回0</returns>
    public static Int64 GetAttachmentId(String? url)
    {
        if (url.IsNullOrEmpty()) return 0;

        var p = url.IndexOf("id=", StringComparison.OrdinalIgnoreCase);
        if (p < 0) return 0;

        p += 3;
        var start = p;
        while (p < url.Length && url[p] >= '0' && url[p] <= '9') p++;

        return p > start ? url[start..p].ToLong() : 0;
    }
    #endregion
}
