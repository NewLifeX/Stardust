#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Web.Script.Serialization;
using System.Xml.Serialization;
using NewLife;
using NewLife.Data;
using Stardust.Data.Configs;
using Stardust.Data.Nodes;
using Stardust.Models;
using XCode;
using XCode.Cache;
using XCode.Membership;

namespace Stardust.Data.Deployment;

/// <summary>应用部署。应用部署的实例，每个应用在不同环境下有不同的部署集，关联不同的节点服务器组</summary>
public partial class AppDeploy : Entity<AppDeploy>
{
    #region 对象操作
    static AppDeploy()
    {
        // 累加字段，生成 Update xx Set Count=Count+1234 Where xxx
        //var df = Meta.Factory.AdditionalFields;
        //df.Add(nameof(AppId));

        // 过滤器 UserFilter、TimeFilter、IPFilter
        Meta.Filters.Add<UserFilter>();
        Meta.Filters.Add<TimeFilter>();
        Meta.Filters.Add<IPFilter>();
    }

    /// <summary>验证并修补数据，通过抛出异常的方式提示验证失败。</summary>
    /// <param name="isNew">是否插入</param>
    public override void Valid(Boolean isNew)
    {
        // 如果没有脏数据，则不需要进行任何处理
        if (!HasDirty) return;

        var app = App.FindByName(Name);
        if (app != null)
        {
            if (AppId == 0 && !Dirtys[nameof(AppId)]) AppId = app.Id;
            if (!app.Category.IsNullOrEmpty()) Category = app.Category;
        }

        //if (!isNew) Nodes = AppDeployNode.FindAllByAppId(Id).Count;
        //if (isNew && !Dirtys[nameof(AutoStart)]) AutoStart = true;

        base.Valid(isNew);
    }
    #endregion

    #region 扩展属性
    /// <summary>应用</summary>
    [XmlIgnore, ScriptIgnore, IgnoreDataMember]
    public App? App => Extends.Get(nameof(App), k => App.FindById(AppId));

    /// <summary>应用</summary>
    [Map(__.AppId, typeof(App), "Id")]
    public String? AppName => App?.Name;

    /// <summary>完整包名。项目名/部署集名，项目为空时只用部署集名</summary>
    public String FullName => ProjectName.IsNullOrEmpty() ? Name : $"{ProjectName}/{Name}";

    /// <summary>节点集合</summary>
    [XmlIgnore, ScriptIgnore, IgnoreDataMember]
    public IList<AppDeployNode>? DeployNodes => Extends.Get(nameof(DeployNodes), k => AppDeployNode.FindAllByAppId(Id));
    #endregion

    #region 扩展查询
    /// <summary>根据编号查找</summary>
    /// <param name="id">编号</param>
    /// <returns>实体对象</returns>
    public static AppDeploy? FindById(Int32 id)
    {
        if (id <= 0) return null;

        // 实体缓存
        if (Meta.Session.Count < 1000) return Meta.Cache.Find(e => e.Id == id);

        // 单对象缓存
        return Meta.SingleCache[id];

        //return Find(_.Id == id);
    }

    ///// <summary>根据编号查找</summary>
    ///// <param name="appId">编号</param>
    ///// <returns>实体对象</returns>
    //public static AppDeploy FindByAppId(Int32 appId)
    //{
    //    if (appId < 0) return null;

    //    // 实体缓存
    //    if (Meta.Session.Count < 1000) return Meta.Cache.Find(e => e.AppId == appId);

    //    return Find(_.AppId == appId);
    //}

    /// <summary>根据名称查找</summary>
    /// <param name="name"></param>
    /// <returns></returns>
    public static AppDeploy? FindByName(String name)
    {
        if (name.IsNullOrEmpty()) return null;

        if (Meta.Session.Count < 1000) return Meta.Cache.Find(e => e.Name.EqualIgnoreCase(name));

        return Find(_.Name == name);
    }

    /// <summary>根据应用查找</summary>
    /// <param name="appId"></param>
    /// <returns></returns>
    public static IList<AppDeploy> FindAllByAppId(Int32 appId)
    {
        if (appId <= 0) return new List<AppDeploy>();

        if (Meta.Session.Count < 1000) return Meta.Cache.FindAll(e => e.AppId == appId);

        return FindAll(_.AppId == appId);
    }

    /// <summary>根据项目查找</summary>
    /// <param name="projectId">项目</param>
    /// <returns>实体列表</returns>
    public static IList<AppDeploy> FindAllByProjectId(Int32 projectId)
    {
        if (projectId <= 0) return new List<AppDeploy>();

        // 实体缓存
        if (Meta.Session.Count < 1000) return Meta.Cache.FindAll(e => e.ProjectId == projectId);

        return FindAll(_.ProjectId == projectId);
    }
    #endregion

    #region 高级查询
    /// <summary>高级查询</summary>
    /// <param name="category">分类</param>
    /// <param name="enable">启用</param>
    /// <param name="start">更新时间开始</param>
    /// <param name="end">更新时间结束</param>
    /// <param name="key">关键字</param>
    /// <param name="page">分页参数信息。可携带统计和数据权限扩展查询等信息</param>
    /// <returns>实体列表</returns>
    public static IList<AppDeploy> Search(Int32 projectId, Int32 appId, String category, Boolean? enable, DateTime start, DateTime end, String key, PageParameter page)
    {
        var exp = new WhereExpression();

        if (projectId >= 0) exp &= _.ProjectId == projectId;
        if (appId >= 0) exp &= _.AppId == appId;
        if (!category.IsNullOrEmpty()) exp &= _.Category == category;
        if (enable != null) exp &= _.Enable == enable;
        exp &= _.UpdateTime.Between(start, end);
        if (!key.IsNullOrEmpty()) exp &= _.Name.Contains(key) | _.FileName.Contains(key) | _.Arguments.Contains(key) | _.WorkingDirectory.Contains(key) | _.CreateIP.Contains(key) | _.UpdateIP.Contains(key) | _.Remark.Contains(key);

        return FindAll(exp, page);
    }

    /// <summary>搜索可被 star 拉取的应用包。只返回已设置当前版本并且启用的部署集</summary>
    /// <param name="key">关键字</param>
    /// <param name="page">分页参数</param>
    /// <returns>实体列表</returns>
    public static IList<AppDeploy> SearchPackages(String? key, PageParameter page)
    {
        var exp = new WhereExpression();
        exp &= _.Enable == true;
        // 新上传版本可能尚未应用，只有管理员显式设置为当前版本后，star 才可拉取
        exp &= _.Version != "";
        if (!key.IsNullOrEmpty()) exp &= _.Name.Contains(key) | _.Category.Contains(key) | _.PackageName.Contains(key) | _.Remark.Contains(key);

        return FindAll(exp, page);
    }

    // Select Count(Id) as Id,Category From AppDeploy Where CreateTime>'2020-01-24 00:00:00' Group By Category Order By Id Desc limit 20
    static readonly FieldCache<AppDeploy> _CategoryCache = new(nameof(Category));

    /// <summary>获取类别列表，字段缓存10分钟，分组统计数据最多的前20种，用于魔方前台下拉选择</summary>
    /// <returns></returns>
    public static IDictionary<String, String> GetCategoryList() => _CategoryCache.FindAllName();
    #endregion

    #region 业务操作
    /// <summary>修正数据</summary>
    /// <returns></returns>
    public Int32 Fix()
    {
        var rs = 0;

        Refresh();

        rs += Update();

        return rs;
    }

    /// <summary>修正所有部署集的节点计数。服务启动或修复任务时调用，重建 Nodes 与真实启用节点数的偏差</summary>
    /// <returns>发生变化的部署集个数</returns>
    public static Int32 FixAll()
    {
        var count = 0;
        foreach (var set in FindAll())
        {
            var old = set.Nodes;
            set.Fix();
            if (set.Nodes != old) count++;
        }

        return count;
    }

    /// <summary>刷新节点计数。当前版本只由管理员通过“使用版本”显式设置，上传新版本不会自动生效</summary>
    public void Refresh()
    {
        var nodes = AppDeployNode.FindAllByAppId(Id);
        Nodes = nodes.Count(e => e.Enable);
    }

    /// <summary>获取本部署集在目标节点上应使用的部署版本。单版本与多版本都按操作系统、架构和运行时框架筛选。
    /// 共享实现（自 Stardust.Server.Services.DeployService 下沉，2026-11-12）：服务端选包（Agent 拉取）与控制台 install 下发回填节点版本，必须同一口径。</summary>
    /// <param name="node">目标节点</param>
    /// <returns>匹配的部署版本，未找到时返回 null</returns>
    public AppDeployVersion? GetDeployVersion(Node node)
    {
        if (MultiVersion)
        {
            // 查找最新的一批版本，挑选符合目标节点的最新版本
            var vers = AppDeployVersion.FindAllByDeployId(Id, 100).Where(e => e.Enable).OrderByDescending(e => e.Id).ToList();

            // 可能有多个版本，挑选最新的适合目标节点操作系统、指令集和框架运行时的版本
            foreach (var ver in vers)
            {
                if (ver.MatchNode(node)) return ver;
            }

            return null;
        }

        // 同一个版本可能有多个 RID/TFM 行，按节点平台挑选
        var list = AppDeployVersion.FindAllByDeployIdAndVersion(Id, Version);
        if (list.Count == 0) return null;
        // 只有一行时保持历史兼容（不要求启用状态），但仍要匹配节点平台与运行时
        if (list.Count == 1) return list[0].MatchNode(node) ? list[0] : null;

        foreach (var ver in list.Where(e => e.Enable).OrderByDescending(e => e.Id))
        {
            if (ver.MatchNode(node)) return ver;
        }

        return null;
    }

    /// <summary>获取部署集在目标节点上无法部署的原因；可以部署时返回 null。</summary>
    /// <param name="node">目标节点</param>
    /// <returns>不兼容原因</returns>
    public String? GetDeployBlockReason(Node node)
    {
        if (node == null) return null;
        if (GetDeployVersion(node) != null) return null;

        if (!MultiVersion)
        {
            var rows = AppDeployVersion.FindAllByDeployIdAndVersion(Id, Version);
            return GetVersionBlockReason(node, rows, Version);
        }

        var (nodeOS, nodeArch) = PlatformHelper.GetNodePlatform(node);
        return L.T("Deployment blocked: deployment set [{0}] has no version compatible with node [{1}] (installed frameworks: [{2}], platform: [{3}/{4}]).", Name, node.Name, node.Frameworks ?? "", nodeOS, nodeArch);
    }

    private String GetVersionBlockReason(Node node, IList<AppDeployVersion> rows, String version)
    {
        if (rows.Count == 0) return L.T("Deployment blocked: deployment set [{0}] has no version [{1}].", Name, version);

        var enabledRows = rows.Where(e => e.Enable).ToList();
        if (enabledRows.Count == 0) return L.T("Deployment blocked: deployment set [{0}] has no enabled version [{1}].", Name, version);

        var (nodeOS, nodeArch) = PlatformHelper.GetNodePlatform(node);
        var platformMatched = enabledRows.FirstOrDefault(e => PlatformHelper.MatchPlatform(e.OS, e.Arch, nodeOS, nodeArch));
        if (platformMatched != null)
            return L.T("Deployment blocked: version [{0}] of deployment set [{1}] requires runtime [{2}], but node [{3}] only has [{4}].", version, Name, platformMatched.TargetFramework, node.Name, node.Frameworks ?? "");

        var first = enabledRows.OrderByDescending(e => e.Id).First();
        return L.T("Deployment blocked: version [{0}] of deployment set [{1}] requires platform [{2}/{3}], which node [{4}] does not match.", version, Name, first.OS, first.Arch, node.Name);
    }

    /// <summary>复制应用数据</summary>
    /// <param name="app"></param>
    public void Copy(App app)
    {
        AppId = app.Id;
        Name = app.Name;
        Category = app.Category;
        if (ProjectId == 0 && app.ProjectId > 0) ProjectId = app.ProjectId;

        if (!app.Enable) Enable = false;
    }

    /// <summary>
    /// 从应用表同步数据到发布表
    /// </summary>
    /// <returns></returns>
    public static Int32 Sync()
    {
        var count = 0;
        var apps = App.FindAll();
        var list = FindAll();
        foreach (var app in apps)
        {
            var ad = list.FirstOrDefault(e => e.AppId == app.Id);
            ad ??= list.FirstOrDefault(e => e.Name.EqualIgnoreCase(app.Name));
            if (ad != null)
                list.Remove(ad);
            else
                ad = new AppDeploy { Name = app.Name, Enable = true };

            ad.Copy(app);

            count += ad.Save();
        }

        return count;
    }

    public static AppDeploy GetOrAdd(String name) => GetOrAdd(name, k => Find(_.Name == k), k => new AppDeploy { Name = k });


    #endregion

    #region 扩展查询
    /// <summary>查找模式低于指定值的部署</summary>
    /// <param name="mode">模式上限，不含</param>
    /// <returns>实体列表</returns>
    public static IList<AppDeploy> FindAllByModeBelow(Int32 mode) => FindAll(_.Mode < mode);

    /// <summary>根据应用、项目查找</summary>
    /// <param name="appId">应用</param>
    /// <param name="projectId">项目</param>
    /// <returns>实体列表</returns>
    public static IList<AppDeploy> FindAllByAppIdAndProjectId(Int32 appId, Int32 projectId) => FindAll(_.AppId == appId & _.ProjectId == projectId);
    #endregion
}
