using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Web.Script.Serialization;
using System.Xml.Serialization;
using NewLife;
using NewLife.Caching;
using NewLife.Data;
using NewLife.Serialization;
using Stardust.Models;
using XCode;
using XCode.Membership;

namespace Stardust.Data;

/// <summary>应用性能。保存应用上报的性能数据，如CPU、内存、线程、句柄等</summary>
public partial class AppMeter : Entity<AppMeter>
{
    #region 对象操作
    static AppMeter()
    {
        Meta.Factory.Table.DataTable.InsertOnly = true;

        // 累加字段，生成 Update xx Set Count=Count+1234 Where xxx
        //var df = Meta.Factory.AdditionalFields;
        //df.Add(nameof(AppId));

        // 过滤器 UserFilter、TimeFilter、IPFilter
        Meta.Filters.Add<TimeFilter>();
        Meta.Filters.Add<IPFilter>();

        // 针对Mysql启用压缩表
        var table = Meta.Table.DataTable;
        table.Properties["ROW_FORMAT"] = "COMPRESSED";
        table.Properties["KEY_BLOCK_SIZE"] = "4";
    }

    /// <summary>验证并修补数据，通过抛出异常的方式提示验证失败。</summary>
    /// <param name="isNew">是否插入</param>
    public override void Valid(Boolean isNew)
    {
        // 如果没有脏数据，则不需要进行任何处理
        if (!HasDirty) return;

        // 建议先调用基类方法，基类方法会做一些统一处理
        base.Valid(isNew);

        // 在新插入数据或者修改了指定字段时进行修正
        //if (isNew && !Dirtys[nameof(CreateTime)]) CreateTime = DateTime.Now;
        //if (isNew && !Dirtys[nameof(CreateIP)]) CreateIP = ManageProvider.UserHost;
    }
    #endregion

    #region 扩展属性
    ///// <summary>应用</summary>
    //[XmlIgnore, ScriptIgnore, IgnoreDataMember]
    //public App App => Extends.Get(nameof(App), k => App.FindById(AppId));

    ///// <summary>应用</summary>
    //[Map(__.AppId, typeof(App), "Id")]
    //public String AppName => App?.Name;
    #endregion

    #region 扩展查询
    /// <summary>根据编号查找</summary>
    /// <param name="id">编号</param>
    /// <returns>实体对象</returns>
    public static AppMeter FindById(Int64 id)
    {
        if (id <= 0) return null;

        // 实体缓存
        if (Meta.Session.Count < 1000) return Meta.Cache.Find(e => e.Id == id);

        // 单对象缓存
        return Meta.SingleCache[id];

        //return Find(_.Id == id);
    }

    /// <summary>根据应用、编号查找</summary>
    /// <param name="appId">应用</param>
    /// <param name="id">编号</param>
    /// <returns>实体列表</returns>
    public static IList<AppMeter> FindAllByAppIdAndId(Int32 appId, Int64 id)
    {
        // 实体缓存
        if (Meta.Session.Count < 1000) return Meta.Cache.FindAll(e => e.AppId == appId && e.Id == id);

        return FindAll(_.AppId == appId & _.Id == id);
    }

    /// <summary>根据应用、实例查找</summary>
    /// <param name="appId">应用</param>
    /// <param name="clientId">实例</param>
    /// <returns>实体列表</returns>
    public static IList<AppMeter> FindAllByAppIdAndClientId(Int32 appId, String clientId)
    {
        // 实体缓存
        if (Meta.Session.Count < 1000) return Meta.Cache.FindAll(e => e.AppId == appId && e.ClientId.EqualIgnoreCase(clientId));

        return FindAll(_.AppId == appId & _.ClientId == clientId);
    }

    /// <summary>查找应用最近的性能记录</summary>
    /// <param name="appId">应用</param>
    /// <param name="count">条数</param>
    /// <returns>实体列表</returns>
    public static IList<AppMeter> FindTopByAppId(Int32 appId, Int32 count) => FindAll(_.AppId == appId, _.Id.Desc(), null, 0, count);
    #endregion

    #region 高级查询
    /// <summary>高级查询</summary>
    /// <param name="appId">应用</param>
    /// <param name="clientId">客户端标识</param>
    /// <param name="source">数据来源。区分Ping/Deploy</param>
    /// <param name="start">开始时间</param>
    /// <param name="end">结束时间</param>
    /// <param name="key">关键字</param>
    /// <param name="page">分页参数信息。可携带统计和数据权限扩展查询等信息</param>
    /// <returns>实体列表</returns>
    public static IList<AppMeter> Search(Int32 appId, String clientId, String source, DateTime start, DateTime end, String key, PageParameter page)
    {
        var exp = new WhereExpression();

        if (appId >= 0) exp &= _.AppId == appId;
        if (!clientId.IsNullOrEmpty() && clientId != "null") exp &= _.ClientId == clientId;
        if (!source.IsNullOrEmpty()) exp &= _.Source == source;
        exp &= _.Id.Between(start, end, Meta.Factory.Snow);
        if (!key.IsNullOrEmpty()) exp &= _.ClientId.Contains(key) | _.Creator.Contains(key) | _.CreateIP.Contains(key);

        return FindAll(exp, page);
    }

    private static readonly ICache _cache = new MemoryCache { Expire = 600 };
    private static readonly ICache _sampleCache = new MemoryCache();

    /// <summary>每周期目标落库实例数。在线实例超过该值时按 ClientId 稳定哈希采样</summary>
    public static Int32 SampleTarget { get; set; } = 1000;

    /// <summary>判断本次心跳是否达到性能采样落库周期。应用每次心跳都带性能信息，按采样周期落库可避免每秒一行</summary>
    /// <param name="appId">应用编号</param>
    /// <param name="clientId">实例标识</param>
    /// <param name="period">采样周期，单位秒。非正数按 60 秒处理</param>
    /// <param name="now">当前单调时间，单位毫秒。传入 0 时取 <see cref="Runtime.TickCount64"/></param>
    /// <returns>达到周期返回 true，应写入性能数据；否则返回 false</returns>
    public static Boolean TryAcquireSample(Int32 appId, String clientId, Int32 period, Int64 now = 0)
    {
        if (appId <= 0 || clientId.IsNullOrEmpty()) return true;
        if (period <= 0) period = 60;
        if (now <= 0) now = Runtime.TickCount64;

        var key = $"meter:{appId}:{clientId}";
        if (_sampleCache.TryGetValue<Int64>(key, out var last) && last > 0 && now - last < period * 1000L) return false;

        _sampleCache.Set(key, now, period);

        return true;
    }

    /// <summary>按在线实例数对性能历史做确定性采样。在线数不超过目标时全部保留</summary>
    /// <param name="appId">应用编号</param>
    /// <param name="clientId">实例标识</param>
    /// <param name="onlineCount">在线实例数</param>
    /// <param name="target">目标保留实例数</param>
    /// <returns>是否保留本次历史数据</returns>
    public static Boolean ShouldSample(Int32 appId, String clientId, Int32 onlineCount, Int32 target)
    {
        if (appId <= 0 || clientId.IsNullOrEmpty()) return true;
        if (target <= 0 || onlineCount <= target) return true;

        var hash = StableHash($"{appId}:{clientId}");
        return hash % (UInt32)onlineCount < (UInt32)target;
    }

    /// <summary>获取应用在线实例数。短时缓存，避免每次心跳都查库</summary>
    /// <param name="appId">应用编号</param>
    /// <returns>在线实例数</returns>
    public static Int32 GetOnlineCount(Int32 appId)
    {
        if (appId <= 0) return 0;

        var key = $"online:{appId}";
        if (_cache.TryGetValue<Int32>(key, out var count)) return count;

        count = (Int32)AppOnline.FindCount(AppOnline._.AppId == appId);
        _cache.Set(key, count, 60);

        return count;
    }

    private static UInt32 StableHash(String value)
    {
        // FNV-1a，跨进程稳定，避免 String.GetHashCode 的随机化导致采样漂移
        var hash = 2166136261u;
        foreach (var ch in value)
        {
            hash ^= ch;
            hash *= 16777619u;
        }

        return hash;
    }

    /// <summary>获取某个应用下的客户端数</summary>
    /// <param name="appId"></param>
    /// <returns></returns>
    public static IDictionary<String, String> GetClientIds(Int32 appId)
    {
        var dic = new Dictionary<String, String>();
        if (appId <= 0) return dic;

        // TryGet能够扛缓存穿透，即使没有数据，也写入空数据
        var key = $"field:{appId}";
        if (_cache.TryGetValue<IDictionary<String, String>>(key, out var value)) return value;

        // 计算应用的ClientIds时，采取Id降序，较新活跃的客户端在前面
        var exp = new WhereExpression();
        exp &= _.AppId == appId & _.Id >= Meta.Factory.Snow.GetId(DateTime.Today.AddMonths(-1));
        var list = FindAll(exp.GroupBy(_.ClientId), null, _.Id.Count() & _.ClientId);
        value = list.OrderByDescending(e => e.Id).ToDictionary(e => e.ClientId ?? "null", e => $"{e.ClientId}({e.Id})");

        _cache.Set(key, value);

        return value;
    }

    // Select Count(Id) as Id,Category From AppMeter Where CreateTime>'2020-01-24 00:00:00' Group By Category Order By Id Desc limit 20
    //static readonly FieldCache<AppMeter> _CategoryCache = new FieldCache<AppMeter>(nameof(Category))
    //{
    //Where = _.CreateTime > DateTime.Today.AddDays(-30) & Expression.Empty
    //};

    ///// <summary>获取类别列表，字段缓存10分钟，分组统计数据最多的前20种，用于魔方前台下拉选择</summary>
    ///// <returns></returns>
    //public static IDictionary<String, String> GetCategoryList() => _CategoryCache.FindAllName();
    #endregion

    #region 业务操作
    /// <summary>更新信息</summary>
    /// <param name="app"></param>
    /// <param name="info"></param>
    /// <param name="clientId"></param>
    /// <param name="ip"></param>
    public static void WriteData(App app, AppInfo info, String source, String clientId, String ip, Int32 nodeId)
    {
        // 心跳每秒一次，而性能数据只需按有效心跳周期落库，避免 AppMeter 每秒每实例一行
        if (source.EqualIgnoreCase("Ping"))
        {
            if (!TryAcquireSample(app.Id, clientId, app.EffectivePeriod)) return;

            var online = GetOnlineCount(app.Id);
            if (!ShouldSample(app.Id, clientId, online, SampleTarget)) return;
        }

        // 兼容旧版时间
        var dt = DateTime.Now;
        if (info.Time > 0) dt = info.Time.ToDateTime().ToLocalTime();

        // 插入节点数据
        var data = new AppMeter
        {
            AppId = app.Id,
            ClientId = clientId,
            NodeId = nodeId,
            Source = source,

            Memory = (Int32)(info.WorkingSet / 1024 / 1024),
            ProcessorTime = (Int32)(info.ProcessorTime / 1000),
            CpuUsage = Math.Round(info.CpuUsage, 4),
            Threads = info.Threads,
            WorkerThreads = info.WorkerThreads,
            IOThreads = info.IOThreads,
            AvailableThreads = info.AvailableThreads,
            PendingItems = info.PendingItems,
            CompletedItems = info.CompletedItems,
            Handles = info.Handles,
            Connections = info.Connections,
            HeapSize = (Int32)(info.HeapSize / 1024 / 1024),
            GCCount = info.GCCount,
            Time = dt,

            //Data = info.ToJson(),
            CreateTime = DateTime.Now,
            Creator = Environment.MachineName,
            CreateIP = ip,
        };

        if (info.Time > 0 && dt.Year > 2000)
        {
            data.Id = BuildId(dt, app.Id, clientId, source);

            // 同一采集时刻的重复上报（客户端重试）会落到同一主键。先查一次直接丢弃，
            // 否则延迟队列批量插入时一条重复就会让整批数据失败
            var exists = Find(_.Id == data.Id) != null;
            if (exists) return;
        }

        data.SaveAsync();
    }

    /// <summary>按采集时间与应用实例生成性能数据主键</summary>
    /// <param name="dt">采集时间</param>
    /// <param name="appId">应用编号</param>
    /// <param name="clientId">实例标识</param>
    /// <param name="source">数据来源。Ping/Trace/Deploy</param>
    /// <returns>雪花Id</returns>
    /// <remarks>
    /// 主键高位是采集时间，供按时间区间查询；低位分组混入应用、实例与来源，
    /// 避免同一应用的多实例、多来源在同一采集时刻落到同一分组，序列号回绕后撞号导致整批插入失败。
    /// 完全相同的重复上报映射到同一主键，批量写入时天然幂等。
    /// </remarks>
    public static Int64 BuildId(DateTime dt, Int32 appId, String clientId, String source)
    {
        var group = (Int32)(StableHash($"{appId}:{clientId}:{source}") & ((1 << 22) - 1));

        return Meta.Factory.Snow.NewId22(dt, group);
    }

    /// <summary>删除指定日期之前的数据</summary>
    /// <param name="date"></param>
    /// <returns></returns>
    public static Int32 DeleteBefore(DateTime date) => Delete(_.Id < Meta.Factory.Snow.GetId(date));
    #endregion
    #region 高级查询
    /// <summary>高级查询</summary>
    /// <param name="appId">应用</param>
    /// <param name="clientId">实例</param>
    /// <param name="page">分页参数</param>
    /// <returns>实体列表</returns>
    public static IList<AppMeter> Search(Int32 appId, String clientId, PageParameter page)
    {
        var exp = new WhereExpression();

        if (appId >= 0) exp &= _.AppId == appId;
        if (!clientId.IsNullOrEmpty()) exp &= _.ClientId == clientId;

        return FindAll(exp, page);
    }
    #endregion
}
