using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Web.Script.Serialization;
using System.Xml.Serialization;
using NewLife;
using NewLife.Data;
using NewLife.Log;
using NewLife.Reflection;
using NewLife.Remoting.Models;
using NewLife.Security;
using Stardust.Data.Deployment;
using Stardust.Data.Monitors;
using Stardust.Models;
using Stardust.Monitors;
using XCode;
using XCode.Cache;

namespace Stardust.Data;

/// <summary>应用系统。服务提供者和消费者</summary>
//[ModelCheckMode(ModelCheckModes.CheckTableWhenFirstUse)]
public partial class App : Entity<App>, IDeviceModel2, ILogProvider
{
    #region 对象操作
    static App()
    {
        // 累加字段
        //var df = Meta.Factory.AdditionalFields;
        //df.Add(__.Services);

        // 过滤器 UserFilter、TimeFilter、IPFilter
        Meta.Filters.Add<UserFilter>();
        Meta.Filters.Add<TimeFilter>();
        Meta.Filters.Add<IPFilter>();

        // 单对象缓存
        var sc = Meta.SingleCache;
        sc.FindSlaveKeyMethod = k => Find(__.Name, k);
        sc.GetSlaveKeyMethod = e => e.Name;
    }

    private AppKinds? _oldKind;

    /// <summary>判断字段本次是否被修改</summary>
    /// <param name="fieldName">字段名</param>
    /// <returns>是否修改</returns>
    internal Boolean IsFieldDirty(String fieldName) => Dirtys[fieldName];

    /// <summary>属性改变。记录应用类型变更前的值，供策略字段切换默认值</summary>
    /// <param name="fieldName">字段名</param>
    /// <param name="newValue">新属性值</param>
    /// <returns>是否允许改变</returns>
    protected override Boolean OnPropertyChanging(String fieldName, Object newValue)
    {
        if (fieldName == nameof(Kind) && newValue is AppKinds kind && kind != _Kind) _oldKind = _Kind;

        return base.OnPropertyChanging(fieldName, newValue);
    }

    /// <summary>验证数据，通过抛出异常的方式提示验证失败。</summary>
    /// <param name="isNew">是否插入</param>
    public override void Valid(Boolean isNew)
    {
        // 如果没有脏数据，则不需要进行任何处理
        if (!HasDirty) return;

        // 这里验证参数范围，建议抛出参数异常，指定参数名，前端用户界面可以捕获参数异常并聚焦到对应的参数输入框
        if (Name.IsNullOrEmpty()) throw new ArgumentNullException(nameof(Name), L.T("Name cannot be empty."));

        // 安全治理：强制应用密钥非空，空密钥=匿名接入=认证绕过。新建或补录自动生成
        if (Secret.IsNullOrEmpty()) Secret = Rand.NextString(16);

        if (isNew)
        {
            AppKindPolicy.ApplyDefaults(this);
        }
        else if (_oldKind is AppKinds oldKind)
        {
            // 类型变化时，仍等于旧类型默认值的项切换到新类型默认值，管理员调整过的值保留
            AppKindPolicy.ChangeDefaults(this, oldKind);
        }
        _oldKind = null;

        if (Compile.Year < 2000 && !Version.IsNullOrEmpty())
        {
            var dt = AssemblyX.GetCompileTime(Version);
            if (dt.Year > 2000) Compile = dt;
        }

        base.Valid(isNew);
    }

    /// <summary>
    /// 初始化数据
    /// </summary>
    protected override void InitData()
    {
        if (Meta.Count > 0) return;

        // 种子应用开启"临时放行"重注册模式：全新库首次登录时本地实例（StarServer/StarWeb/StarWebApi）密钥未知，
        // 需借窗口自动收敛拿到密钥；客户端携带正确密钥登录后由 OnLogin 自动关窗，未收敛的窗口由 AppSecurityService 兜底清理。
        // StarWebApi 是控制台节点/应用命令的 RPC 调用方（AppDeployNode/Operate 等），可控节点必须默认放行，否则部署操作报无权
        var entity = new App
        {
            Name = "StarServer",
            Kind = AppKinds.Server,
            Enable = true,
            ReRegister = ReRegisterModes.Temporary,
        };
        entity.Insert();

        entity = new App
        {
            Name = "StarWeb",
            Kind = AppKinds.Server,
            Enable = true,
            ReRegister = ReRegisterModes.Temporary,
            AllowControlNodes = "*",
        };
        entity.Insert();

        entity = new App
        {
            Name = "StarWebApi",
            DisplayName = "Stardust management API",
            Kind = AppKinds.Server,
            Enable = true,
            ReRegister = ReRegisterModes.Temporary,
            AllowControlNodes = "*",
        };
        entity.Insert();
    }

    /// <summary>
    /// 已重载。显示友好名称
    /// </summary>
    /// <returns></returns>
    public override String ToString() => !DisplayName.IsNullOrEmpty() ? DisplayName : Name;

    /// <summary>更新应用时同步到关联的部署配置</summary>
    /// <returns>受影响的记录数</returns>
    protected override Int32 OnUpdate()
    {
        var count = base.OnUpdate();

        // 仅在字段真正变化时才同步
        if (HasDirty && Meta.Session.Count > 0)
        {
            var deploys = AppDeploy.FindAllByAppId(Id);
            if (deploys != null && deploys.Count > 0)
            {
                foreach (var deploy in deploys)
                {
                    var dirty = false;

                    // 同步 Name
                    if (deploy.Name != Name)
                    {
                        deploy.Name = Name;
                        dirty = true;
                    }

                    // 同步 Category
                    if (deploy.Category != Category)
                    {
                        deploy.Category = Category;
                        dirty = true;
                    }

                    // 同步 ProjectId
                    if (deploy.ProjectId != ProjectId)
                    {
                        deploy.ProjectId = ProjectId;
                        dirty = true;
                    }

                    // 仅在有变化时才保存，避免不必要的数据库操作
                    if (dirty)
                    {
                        XTrace.WriteLine(L.TLog("[AppDeploy sync] Application {0} updated; syncing deployment configuration {1} (Id={2})", Name, deploy.Name, deploy.Id));
                        deploy.Save();
                    }
                }
            }
        }

        return count;
    }
    #endregion

    #region 扩展属性
    /// <summary>服务提供者</summary>
    [XmlIgnore, ScriptIgnore, IgnoreDataMember]
    public IList<AppService> Providers => Extends.Get(nameof(Providers), k => AppService.FindAllByAppId(Id));

    /// <summary>服务消费者</summary>
    [XmlIgnore, ScriptIgnore, IgnoreDataMember]
    public IList<AppConsume> Consumers => Extends.Get(nameof(Consumers), k => AppConsume.FindAllByAppId(Id));

    /// <summary>有效策略。按应用类型与当前字段值计算</summary>
    [XmlIgnore, ScriptIgnore, IgnoreDataMember]
    public AppPolicy Policy => AppKindPolicy.Resolve(this, AppTracer.FindByAppId(Id));

    /// <summary>有效心跳周期。0 和 60 按应用类型生成</summary>
    [XmlIgnore, ScriptIgnore, IgnoreDataMember]
    public Int32 EffectivePeriod => AppKindPolicy.Resolve(this, null).Period;

    String IDeviceModel.Code { get => Name; set => Name = value; }

    Int32 IDeviceModel2.Period => EffectivePeriod;

    String IDeviceModel2.NewServer => null;
    #endregion

    #region 扩展查询
    /// <summary>根据编号查找</summary>
    /// <param name="id">编号</param>
    /// <returns>实体对象</returns>
    public static App FindById(Int32 id)
    {
        if (id <= 0) return null;

        // 实体缓存
        if (Meta.Session.Count < 1000) return Meta.Cache.Find(e => e.Id == id);

        // 单对象缓存
        return Meta.SingleCache[id];

        //return Find(_.ID == id);
    }

    /// <summary>根据名称查找</summary>
    /// <param name="name">名称</param>
    /// <returns>实体对象</returns>
    public static App FindByName(String name)
    {
        if (name.IsNullOrEmpty()) return null;

        // 实体缓存
        if (Meta.Session.Count < 1000) return Meta.Cache.Find(e => e.Name.EqualIgnoreCase(name));

        // 单对象缓存
        //return Meta.SingleCache.GetItemWithSlaveKey(name) as App;

        return Find(_.Name == name);
    }

    /// <summary>根据密钥查找</summary>
    /// <param name="secret">密钥</param>
    /// <returns>实体对象</returns>
    public static App FindBySecret(String secret)
    {
        if (secret.IsNullOrEmpty()) return null;

        // 实体缓存
        if (Meta.Session.Count < 1000) return Meta.Cache.Find(e => e.Secret.EqualIgnoreCase(secret));

        // 单对象缓存
        //return Meta.SingleCache.GetItemWithSlaveKey(secret) as App;

        return Find(_.Secret == secret);
    }

    /// <summary>根据项目查找</summary>
    /// <param name="projectId">项目</param>
    /// <returns>实体列表</returns>
    public static IList<App> FindAllByProjectId(Int32 projectId)
    {
        if (projectId <= 0) return new List<App>();

        // 实体缓存
        if (Meta.Session.Count < 1000) return Meta.Cache.FindAll(e => e.ProjectId == projectId);

        return FindAll(_.ProjectId == projectId);
    }

    /// <summary>查找未配置密钥的应用。空密钥=匿名接入弱状态，由应用密钥安全服务自动补密钥（自愈）</summary>
    /// <returns>实体列表</returns>
    public static IList<App> FindAllEmptySecret() => FindAll(_.Secret.IsNullOrEmpty());

    /// <summary>查找处于临时放行模式（Temporary）的应用。用于兜底关闭超时未收敛的窗口，防止身份冒用</summary>
    /// <returns>实体列表</returns>
    public static IList<App> FindAllReRegisterWindow() => FindAll(_.ReRegister == ReRegisterModes.Temporary);
    #endregion

    #region 高级查询
    /// <summary>高级搜索</summary>
    /// <param name="category"></param>
    /// <param name="start"></param>
    /// <param name="enable"></param>
    /// <param name="end"></param>
    /// <param name="key"></param>
    /// <param name="page"></param>
    /// <returns></returns>
    public static IList<App> Search(Int32 projectId, String category, Boolean? enable, DateTime start, DateTime end, String key, PageParameter page)
    {
        var exp = new WhereExpression();

        if (projectId >= 0) exp &= _.ProjectId == projectId;
        if (!category.IsNullOrEmpty()) exp &= _.Category == category;
        if (enable != null) exp &= _.Enable == enable;
        exp &= _.UpdateTime.Between(start, end);
        if (!key.IsNullOrEmpty()) exp &= _.Name.Contains(key) | _.DisplayName.Contains(key);

        return FindAll(exp, page);
    }

    /// <summary>类别名实体缓存，异步，缓存10分钟</summary>
    private static readonly Lazy<FieldCache<App>> CategoryCache = new(() => new FieldCache<App>(__.Category)
    {
        Where = _.UpdateTime > DateTime.Today.AddDays(-30) & Expression.Empty,
        MaxRows = 50
    });

    /// <summary>获取所有类别名称</summary>
    /// <returns></returns>
    public static IDictionary<String, String> FindAllCategory() => CategoryCache.Value.FindAllName().OrderByDescending(e => e.Key).ToDictionary(e => e.Key, e => e.Value);

    public static IList<App> SearchGroupByProject()
    {
        var selects = _.Id.Count("total") & _.ProjectId;
        var exp = new WhereExpression();

        return FindAll(exp.GroupBy(_.ProjectId), null, selects);
    }
    #endregion

    #region 业务操作
    /// <summary>更新信息</summary>
    /// <param name="model"></param>
    /// <param name="ip"></param>
    public static void WriteMeter(TraceModel model, String ip, Int32 nodeId)
    {
        // 修复数据
        var app = FindByName(model.AppId);
        app ??= new App { Name = model.AppId, DisplayName = model.AppName, Enable = true };
        if (app.DisplayName.IsNullOrEmpty() || app.DisplayName == app.Name) app.DisplayName = model.AppName;
        app.Save();

        // 更新应用信息
        if (app != null && model.Info != null)
        {
            //// 严格来说，应该采用公网IP+内外IP+进程ID才能够保证比较高的唯一性，这里为了简单，直接使用公网IP
            //// 同时，还可能存在多层NAT网络的情况，很难保证绝对唯一
            //var clientId = ip;
            //var ss = model.ClientId.Split('@');
            //if (ss.Length >= 2) clientId = $"{ip}@{ss[1]}";

            //var online = Data.AppOnline.GetOrAddClient(clientId);
            //online.Category = app.Category;
            //online.PingCount++;
            //online.Version = model.Version;
            //if (online.CreateIP.IsNullOrEmpty()) online.CreateIP = ip;
            //online.UpdateInfo(app, model.Info);

            //// 优先使用clientId内部的内网本机IP作为跟踪数据客户端实例
            //var clientId = model.ClientId;
            //if (!clientId.IsNullOrEmpty())
            //{
            //    var p = clientId.IndexOf('@');
            //    if (p > 0) clientId = clientId[..p];
            //}
            // 直接使用ClientId来唯一标识应用实例，用于应用性能数据存储
            var clientId = model.ClientId;
            AppMeter.WriteData(app, model.Info, "Trace", clientId, ip, nodeId);
        }
    }

    /// <summary>写应用历史</summary>
    /// <param name="action"></param>
    /// <param name="success"></param>
    /// <param name="remark"></param>
    /// <param name="version"></param>
    /// <param name="ip"></param>
    /// <param name="clientId"></param>
    public void WriteHistory(String action, Boolean success, String remark, String version = null, String ip = null, String clientId = null)
    {
        var history = AppHistory.Create(this, action, success, remark, version ?? Version, Environment.MachineName, ip);
        history.Client = clientId;
        //history.SaveAsync();
        history.Insert();
    }

    /// <summary>获取 或 创建</summary>
    /// <param name="name"></param>
    /// <returns></returns>
    public static App GetOrAdd(String name) => GetOrAdd(name, FindByName, k => new App { Name = name });

    /// <summary>检查IP白名单黑名单</summary>
    /// <param name="ip"></param>
    /// <returns></returns>
    public Boolean MatchIp(String ip)
    {
        if (WhiteIPs.IsNullOrEmpty() && BlackIPs.IsNullOrEmpty()) return true;
        if (ip.IsNullOrEmpty()) return false;

        // 黑名单优先，黑名单里面有的，直接拒绝
        var bs = (BlackIPs + "").Split(",", ";");
        if (bs.Length > 0 && bs.Any(e => e.IsMatch(ip))) return false;

        // 白名单里面有的，直接通过
        var ws = (WhiteIPs + "").Split(",", ";");
        if (ws.Length > 0)
        {
            return ws.Any(e => e.IsMatch(ip));
        }

        // 未设置白名单，黑名单里面没有的，直接通过
        return true;
    }

    /// <summary>创建设备历史</summary>
    /// <param name="action"></param>
    /// <param name="success"></param>
    /// <param name="content"></param>
    /// <returns></returns>
    public IExtend CreateHistory(String action, Boolean success, String content) => AppHistory.Create(this, action, success, content, null, null, null);

    /// <summary>写历史日志</summary>
    /// <param name="action"></param>
    /// <param name="success"></param>
    /// <param name="content"></param>
    public void WriteLog(String action, Boolean success, String content)
    {
        var history = AppHistory.Create(this, action, success, content, null, null, null);
        history.SaveAsync();
    }

    /// <summary>创建在线对象</summary>
    /// <param name="sessionId"></param>
    /// <returns></returns>
    public IOnlineModel CreateOnline(String sessionId)
    {
        var online = AppOnline.GetOrAddClient(sessionId);
        online.Name = Name;
        online.Category = Category;
        online.Version = Version;

        return online;
    }

    /// <summary>汇总单个应用的健康快照。控制台没有对应聚合接口，在线、分钟统计、部署与日志各自走已有查询。</summary>
    /// <param name="projectId">项目。部署版本只取该项目下编号最大的部署集</param>
    /// <returns>健康快照</returns>
    public AppHealthSnapshot QueryHealth(Int32 projectId)
    {
        var online = AppOnline.FindAllByAppId(Id).Count;

        // F-MON-MCP-02（2026-11-30）：AppMinuteStat.AppId 是跟踪器 AppTracer.ID 空间（写入方 TraceStatService 按
        // TraceData.AppId 汇总，与 TraceData 一致；AlarmService 也是 AppTracer.ID 配对），拿注册 App.Id 查恒空
        // （212 实证 appId=30→0 行、19→177 行），错误率静默为空。解析该应用全部跟踪器，取 StatTime 最新的一条。
        var statPage = new PageParameter
        {
            PageIndex = 1,
            PageSize = 1,
            Sort = AppMinuteStat.__.StatTime,
            Desc = true,
        };
        AppMinuteStat stat = null;
        foreach (var tracerId in AppTracer.FindAllByAppId(Id).Select(e => e.ID))
        {
            var s = AppMinuteStat.Search(tracerId, 0, DateTime.MinValue, DateTime.MinValue, null, statPage).FirstOrDefault();
            if (s != null && (stat == null || s.StatTime > stat.StatTime)) stat = s;
        }

        var deploy = AppDeploy.FindAllByAppId(Id).Where(e => e.ProjectId == projectId).OrderByDescending(e => e.Id).FirstOrDefault();
        var pipeline = deploy == null ? null : AppPipeline.FindAllByDeployId(deploy.Id).OrderByDescending(e => e.Id).FirstOrDefault();
        var run = pipeline == null ? null : AppPipelineRun.FindAllByPipelineId(pipeline.Id).OrderByDescending(e => e.Id).FirstOrDefault();

        // kind 与日志查询一致：Info/Warn/Error/Fatal，空=不过滤；这里只要错误级别
        var logs = AppClientLog.SearchSafe(Id, DateTime.Now.AddHours(-24), DateTime.Now, null, "Error",
            new PageParameter { PageIndex = 1, PageSize = 5, Sort = AppClientLog._.Id, Desc = true }, out var logNote);

        return new AppHealthSnapshot
        {
            Online = online,
            ErrorRate = stat?.ErrorRate,
            DeployVersion = deploy?.Version,
            PipelineStatus = run?.Status.ToString(),
            RecentErrors = logs.Select(e => e.Message).ToArray(),
            LogNote = logNote,
        };
    }
    #endregion
    #region 扩展查询
    /// <summary>根据项目、应用名查找</summary>
    /// <param name="projectId">项目</param>
    /// <param name="name">应用名</param>
    /// <returns>实体对象</returns>
    public static App FindByProjectIdAndName(Int32 projectId, String name) => Find(_.ProjectId == projectId & _.Name == name);

    /// <summary>根据项目、显示名查找</summary>
    /// <param name="projectId">项目</param>
    /// <param name="displayName">显示名</param>
    /// <returns>实体对象</returns>
    public static App FindByProjectIdAndDisplayName(Int32 projectId, String displayName) => Find(_.ProjectId == projectId & _.DisplayName == displayName);
    #endregion
}
/// <summary>应用健康快照。在线实例数、最近错误率、当前项目编号最大的部署版本、最近一次流水线状态，以及近 24 小时错误日志。</summary>
public class AppHealthSnapshot
{
    /// <summary>在线实例数</summary>
    public Int32 Online { get; set; }

    /// <summary>最近一条分钟统计的错误率。没有统计时为空</summary>
    public Double? ErrorRate { get; set; }

    /// <summary>当前项目下编号最大的部署集版本</summary>
    public String DeployVersion { get; set; }

    /// <summary>编号最大的流水线上，最近一次运行状态</summary>
    public String PipelineStatus { get; set; }

    /// <summary>近 24 小时错误级别客户端日志消息。分表不存在时为空数组</summary>
    public String[] RecentErrors { get; set; } = [];

    /// <summary>日志为空时的说明。正常查到日志时为空</summary>
    public String LogNote { get; set; }

}
