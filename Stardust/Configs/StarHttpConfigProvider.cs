using System.Collections.Concurrent;
using NewLife;
using NewLife.Configuration;
using NewLife.Data;
using NewLife.Log;
using NewLife.Reflection;
using NewLife.Remoting;
using NewLife.Remoting.Clients;
using NewLife.Serialization;
using Stardust.Models;
using Stardust.Registry;

namespace Stardust.Configs;

/// <summary>HTTP 配置提供者。从 StarServer 配置中心拉取应用配置，支持 WorkerId 分配和插件服务器动态更新</summary>
internal class StarHttpConfigProvider : HttpConfigProvider
{
    /// <summary>配置信息。包含配置字典和版本号</summary>
    public ConfigInfo? ConfigInfo { get; set; }

    /// <summary>延迟加载。为 true 时，客户端尚未登录则不拉取远程配置，先用本地配置兜底</summary>
    /// <remarks>
    /// 自举服务端（StarServer）在开始监听之前登录自己必然失败，
    /// 此时拉取只会产生一串连接失败与超时日志；登录成功后再由宿主触发加载。
    /// </remarks>
    public Boolean DelayLoad { get; set; }

    const String REGISTRY = "$Registry:";
    private Boolean _useWorkerId;
    private Dictionary<String, String>? _configSnapshot;

    /// <summary>从服务端获取全部配置。解析 WorkerId、PluginServer 等特殊配置项</summary>
    /// <returns>配置字典</returns>
    protected override IDictionary<String, Object?>? GetAll()
    {
        // 客户端尚未登录时不拉取，避免无谓的连接失败日志
        if (DelayLoad && Client is ClientBase { Logined: false }) return null;

        try
        {
            var rs = base.GetAll();
            var inf = Info;

            if (rs != null && rs.Count > 0 && inf != null)
            {
                var ci = ConfigInfo = JsonHelper.Convert<ConfigInfo>(inf);

                if (ci != null && ci.Configs != null && ci.Configs.Count > 0)
                {
                    // 仅在配置内容变化时输出变化的键，避免每次轮询刷屏。
                    // 配置值可能包含数据库连接串、密钥等敏感信息，不写入日志。
                    var configs = ci.Configs;
                    var changed = new List<String>();
                    if (_configSnapshot == null)
                        changed.AddRange(configs.Keys);
                    else
                    {
                        foreach (var item in configs)
                        {
                            if (!_configSnapshot.TryGetValue(item.Key, out var old) || old != item.Value) changed.Add(item.Key);
                        }
                        foreach (var key in _configSnapshot.Keys)
                        {
                            if (!configs.ContainsKey(key)) changed.Add(key);
                        }
                    }

                    if (changed.Count > 0)
                    {
                        _configSnapshot = new Dictionary<String, String>(configs);
                        XTrace.WriteLine("Loaded from the configuration center: {0}", changed.Join());
                    }
                }
            }

            // 接收配置中心颁发的WorkerId
            if (rs != null)
            {
                if (rs.TryGetValue("NewLife.WorkerId", out var wid))
                {
                    if (Snowflake.GlobalWorkerId <= 0) _useWorkerId = true;

                    var id = wid.ToInt();
                    if (id > 0 && _useWorkerId)
                    {
                        XTrace.WriteLine("The configuration center assigned the global WorkerId={0} to this application instance to ensure snowflake ID uniqueness", id);
                        Snowflake.GlobalWorkerId = id;
                    }
                }
                if (rs.TryGetValue("PluginServer", out var obj) && obj is String svr)
                {
                    var asm = AssemblyX.Entry;
                    var set = Setting.Current;
                    if (!svr.IsNullOrEmpty() &&
                        !svr.EqualIgnoreCase(set.PluginServer) &&
                        (asm == null || !asm.Name.EqualIgnoreCase("StarWeb", "StarServer")))
                    {
                        XTrace.WriteLine("According to the configuration center, the PluginServer has changed to {0}", svr);
                        set.PluginServer = svr;
                        set.Save();
                    }
                }
            }

            return rs;
        }
        catch (ApiException ex)
        {
            if (Client is ApiHttpClient http)
                http.Log?.Error(ex + "");
        }
        catch (Exception ex)
        {
            if (Client is ApiHttpClient http)
                http.Log?.Debug("Configuration center [{0}] error: {1}", http.Source, ex);
        }

        return null;
    }

    private readonly ConcurrentDictionary<String, Byte> _keys = [];
    /// <summary>获取指定配置。拦截对注册中心的请求</summary>
    /// <param name="key"></param>
    /// <param name="createOnMiss"></param>
    /// <returns></returns>
    protected override IConfigSection? Find(String key, Boolean createOnMiss)
    {
        if (key.StartsWithIgnoreCase(REGISTRY))
        {
            key = key.Substring(REGISTRY.Length);

            // 从注册中心获取服务
            if (Client is IRegistry registry)
            {
                var addrs = registry.ResolveAddressAsync(key).ConfigureAwait(false).GetAwaiter().GetResult();

                // 注册服务有改变时，通知配置系统改变。TryAdd 原子判断，避免并发重复绑定
                if (_keys.TryAdd(key, 0))
                {
                    registry.Bind(key, (k, ms) => NotifyChange());
                }

                return new ConfigSection { Key = key, Value = addrs.Join() };
            }
        }

        return base.Find(key, createOnMiss);
    }

    public void Attach(ICommandClient client) => client.RegisterCommand("config/publish", DoPublish);

    private String? DoPublish(String? argument)
    {
        // 临时采用反射办法。后面直接调用DoRefresh
        //var timer = this.GetValue("_timer") as TimerX;
        //if (timer != null) timer.SetNext(-1);
        //this.Invoke("DoRefresh", new Object[] { null });

        DoRefresh(null);

        return L.T("Configuration refresh succeeded.");
    }
}