using System.Text;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.AspNetCore.Http.Features;
using NewLife;
using NewLife.Caching;
using NewLife.Caching.Services;
using NewLife.IP;
using NewLife.Log;
using NewLife.Remoting.Extensions;
using NewLife.Serialization;
using Stardust;
using Stardust.Data;
using Stardust.Data.Deployment;
using Stardust.Data.Nodes;
using Stardust.Extensions.Caches;
using Stardust.Monitors;
using Stardust.Dns;
using Stardust.Registry;
using Stardust.Services;
using Stardust.Server.Services;
using Stardust.Server.Services.ConfigSync;
using XCode;
using XCode.DataAccessLayer;

namespace Stardust.Server;

public class Startup
{
    public Startup(IConfiguration configuration) => Configuration = configuration;

    public IConfiguration Configuration { get; }

    public void ConfigureServices(IServiceCollection services)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        // 初始化配置文件
        InitConfig();

        var set = StarServerSetting.Current;
        //var star = new StarFactory(null, "StarServer", null);
        // 自举场景：服务端在开始监听之前登录自己必然失败，延迟到主机启动完成后再连接
        var star = services.AddStardust(null, null, null, delayStart: true);
        if (star.Server.IsNullOrEmpty()) star.Server = $"http://127.0.0.1:{set.Port}";

        // 埋点跟踪
        var tracer = star.Tracer;
        //services.AddSingleton(tracer);
        using var span = tracer?.NewSpan(nameof(ConfigureServices));
        if (tracer is StarTracer st) st.TrimSelf = false;

        // 分布式服务，使用配置中心RedisCache配置
        services.AddSingleton<ICacheProvider, RedisCacheProvider>();

        services.AddSingleton(set);
        AppMeter.SampleTarget = set.MeterSampleTarget;

        // 集群配置同步。Parameter 表为唯一配置源，各实例定时拉取，并通过事件总线互相通知变更
        services.AddConfigSync(o =>
        {
            o.AppId = "StarServer";
            o.AddCommon();
            o.Add<StarSetting>("Star", skip: [nameof(StarSetting.Secret)]);
        });

        // 统计服务
        var traceService = new TraceStatService(tracer)
        {
            FlowPeriod = set.MonitorFlowPeriod,
            BatchPeriod = set.MonitorBatchPeriod,
            SavePeriod = set.MonitorSavePeriod,
            PatrolPeriod = set.MonitorPatrolPeriod,
        };
        services.AddSingleton<ITraceStatService>(traceService);
        var appStatService = new AppDayStatService(tracer) { BatchPeriod = set.MonitorBatchPeriod };
        services.AddSingleton<IAppDayStatService>(appStatService);
        services.AddSingleton<ITraceItemStatService, TraceItemStatService>();
        //services.AddSingleton<IAlarmService, AlarmService>();
        // 配置变更时，更新统计服务参数
        StarServerSetting.Provider.Changed += (s, e) =>
        {
            traceService.FlowPeriod = set.MonitorFlowPeriod;
            traceService.BatchPeriod = set.MonitorBatchPeriod;
            traceService.SavePeriod = set.MonitorSavePeriod;
            traceService.PatrolPeriod = set.MonitorPatrolPeriod;
            appStatService.BatchPeriod = set.MonitorBatchPeriod;
            AppMeter.SampleTarget = set.MeterSampleTarget;
        };

        IpResolver.Register();

        // 文件存储：IFileStorage 必须始终注册，因为 CubeController 的构造函数始终依赖它。
        // 若仅在“提供/拉取”开启时才注册，一旦两个开关都关闭（如运行配置将 FileStorageProvide 设为 false），
        // CubeController 将无法激活并抛出 InvalidOperationException。
        // 后台文件存储服务（事件总线订阅/扫描）仍仅在任一功能开启时启动，避免无谓开销。
        services.AddCubeFileStorage("Star");

        // DDNS服务 - 必须在 NodeService 之前注册，因为 NodeService 依赖 DnsService
        services.AddSingleton<IDnsProvider, AliyunDnsProvider>();
        services.AddSingleton<IDnsProvider, TencentCloudDnsProvider>();
        services.AddSingleton<IDnsProvider, UCloudDnsProvider>();
        services.AddSingleton<DnsProviderFactory>();
        services.AddSingleton<DnsService>();

        // 业务服务
        services.AddSingleton<NodeService>();
        services.AddSingleton<AppTokenService>();
        services.AddSingleton<ConfigService>();
        services.AddSingleton<RegistryService>();
        services.AddSingleton<AppOnlineService>();
        services.AddSingleton<UplinkService>();
        services.AddSingleton<DeployService>();
        services.AddSingleton<PackageService>();
        services.AddSingleton<NuGetService>();
        services.AddSingleton<NuGetUpstreamService>();
        services.AddSingleton<MonitorService>();
        services.AddSingleton<AgentDeployService>();
        services.AddSingleton<GatewayService>();
        services.AddSingleton<AIService>();
        services.AddSingleton<DownloadTokenService>();
        services.AddSingleton<InstallService>();
        services.AddSingleton<HomeService>();
        services.AddSingleton<BrowserTokenService>();
        services.AddSingleton<RelayService>();
        services.AddSingleton<FileUploadService>();

        services.AddSingleton<NodeSessionManager>();
        services.AddSingleton<AppSessionManager>();

        services.AddHttpClient();
        //services.AddResponseCompression();

        // 配置Json
        services.Configure<Microsoft.AspNetCore.Mvc.JsonOptions>(options =>
        {
            SystemJson.Apply(options.JsonSerializerOptions, true);

            //#if NET7_0_OR_GREATER
            //            // 支持模型类中的DataMember特性
            //            options.JsonSerializerOptions.TypeInfoResolver = DataMemberResolver.Default;
            //#endif
            //            options.JsonSerializerOptions.Converters.Add(new TypeConverter());
            //            options.JsonSerializerOptions.Converters.Add(new LocalTimeConverter());
            options.JsonSerializerOptions.Converters.Add(new JsonConverter<ISpanBuilder, DefaultSpanBuilder>());
            options.JsonSerializerOptions.Converters.Add(new JsonConverter<ISpan, DefaultSpan>());
            //// 支持中文编码
            //options.JsonSerializerOptions.Encoder = JavaScriptEncoder.Create(UnicodeRanges.All);
        });

        // CORS。默认允许任意来源（兼容浏览器端直接接入）；配置 CorsOrigins 后仅允许白名单来源（安全V-15）
        // 必须显式声明方法：跨域 JSON POST 会先发 OPTIONS 预检，缺少 Allow-Methods 时浏览器直接拦截（浏览器埋点直报依赖此项）
        services.AddCors(options => options.AddPolicy("star_cors", builder =>
        {
            var corsOrigins = set.CorsOrigins;
            if (corsOrigins.IsNullOrEmpty())
                builder.AllowAnyOrigin().AllowAnyHeader().WithMethods("GET", "POST");
            else
                builder.WithOrigins(corsOrigins.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)).AllowAnyHeader().WithMethods("GET", "POST");
        }));

        // 后台服务。数据保留，定时删除过期数据
        services.AddHostedService<DataRetentionService>();
        services.AddHostedService<RedisService>();
        services.AddHostedService<MySqlService>();
        services.AddHostedService<OnlineService>();
        services.AddHostedService<NodeOnlineService>();
        services.AddHostedService<ApolloService>();
        services.AddHostedService<ShardTableService>();
        services.AddHostedService<AlarmService>();
        services.AddHostedService<DotNetSyncService>();
        services.AddHostedService<NodeStatService>();
        services.AddHostedService<AppSecurityService>();
        services.AddHostedService<HotAppEventService>();
        services.AddHostedService<RelayPatrolService>();

        // 注入Remoting服务
        services.AddRemoting(set);

        //// 注册密码提供者，用于通信过程中保护密钥，避免明文传输
        //services.TryAddSingleton<IPasswordProvider>(new SaltPasswordProvider { Algorithm = "md5", SaltTime = 60 });

        // 启用接口响应压缩
        services.AddResponseCompression();

        // 兼容既有接入约定：令牌可通过 URL 参数 ?Token=、Authorization: Bearer 或 X-Token 头传递（见 Doc/APM-17）
        ApiFilterAttribute.AllowTokenInQuery = true;
        ApiFilterAttribute.AllowTokenInHeader = true;

        services.AddControllers();

        //services.Configure<KestrelServerOptions>(options =>
        //{
        //    options.AllowSynchronousIO = true;
        //});
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
        var tracer = app.ApplicationServices.GetRequiredService<ITracer>();
        using var span = tracer?.NewSpan(nameof(Configure));

        // 调整应用表名。兼容2021年之前的版本
        FixAppTableName();

        // 初始化数据库连接。兼容2021年之前的版本
        var conns = DAL.ConnStrs;
        if (!conns.ContainsKey("StardustData"))
        {
            var target = "";
            if (conns.ContainsKey("MonitorLog"))
                target = "MonitorLog";
            else if (conns.ContainsKey("NodeLog"))
                target = "NodeLog";

            // SQLite默认分为两个库
            if (target.IsNullOrEmpty() && conns.ContainsKey("Stardust") && DAL.Create("Stardust").DbType != DatabaseType.SQLite)
            {
                target = "Stardust";
            }

            if (!target.IsNullOrEmpty())
            {
                XTrace.WriteLine("Legacy configuration compatibility: [StardustData] uses the connection settings from [{0}]; set the [StardustData] connection string directly instead.", target);
                var dal = DAL.Create(target);
                DAL.AddConnStr("StardustData", dal.ConnStr, null, dal.DbType + "");
            }
        }

        // 在Sqlite中拆分TraceData和SampleData到多个Sqlite数据库
        StarDataHelper.SplitSqliteTables();

        //EntityFactory.InitConnection("Stardust");
        //EntityFactory.InitConnection("StardustData");

        if (!DAL.ConnStrs.ContainsKey("Cube"))
            DAL.AddConnStr("Cube", "MapTo=Membership", null, "sqlite");

        // 检查数据库表结构，阻塞主线程。在数据库检查完成之前，不提供对外服务，也不执行IHostedService
        EntityFactory.InitAll();

        // 服务启动时全量回修部署集节点计数与真实启用节点数的偏差
        var fixedDeploys = AppDeploy.FixAll();
        if (fixedDeploys > 0) XTrace.WriteLine("AppDeploy.FixAll corrected node counts for {0} deployments", fixedDeploys);

        // 多语言。配置了固定语言时全进程生效，否则按请求语言识别
        app.UseStardustLocalization();

        if (env.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
        }

        // 动态调整请求体大小限制。仅对上传接口生效，从配置读取
        // Kestrel 默认 MaxRequestBodySize=30MB，会在此接口拒绝大包；此处按配置项放宽（默认100MB/1GB，最大1GB），0 表示保持 Kestrel 默认
        // 注意：上传接口的 MultipartBodyLengthLimit 设为 1GB，因此配置值不应超过 1GB
        app.Use(async (context, next) =>
        {
            var path = context.Request.Path.Value;
            if (!String.IsNullOrEmpty(path))
            {
                var maxSize = 0L;
                if (path.Equals("/Deploy/UploadBuildFile", StringComparison.OrdinalIgnoreCase))
                    maxSize = StarServerSetting.Current.MaxUploadSize;
                else if (path.Equals("/Upload/File", StringComparison.OrdinalIgnoreCase))
                    maxSize = RelayService.MaxFileSize;

                var feature = context.Features.Get<IHttpMaxRequestBodySizeFeature>();
                if (maxSize > 0 && feature != null && !feature.IsReadOnly)
                    feature.MaxRequestBodySize = Math.Min(maxSize, 1L * 1024 * 1024 * 1024);
            }

            await next();
        });

        // 调整自动分表表名。20250103起使用新的分表格式，固定31张表
        ShardTableService.FixShardTable();

        // 缓存运行时安装文件
        var set = StarServerSetting.Current;
        if (!set.FileCache.IsNullOrEmpty())
        {
            // 缺文件时先走上游直连；上游不可达时由 RelayService 经在线节点回源
            var relay = app.ApplicationServices.GetService(typeof(RelayService)) as RelayService;
            Func<String, Task<Boolean>>? fetchMissing = relay != null ? subpath => relay.EnsureCacheFileAsync(subpath) : null;
            app.UseFileCache("/files", set.FileCache, () => StarServerSetting.Current.FileCacheWhiteIP, null, fetchMissing);
        }

        app.UseCors("star_cors");

        // 安全V-8：登录/令牌等认证接口按IP限流，防暴力破解与滥用
        app.UseMiddleware<RateLimitMiddleware>(set.RateLimitPaths, set.RateLimitTimes);

        app.UseWebSockets(new WebSocketOptions()
        {
            KeepAliveInterval = TimeSpan.FromSeconds(60),
        });

        app.UseStardust();

        if (Environment.GetEnvironmentVariable("__ASPNETCORE_BROWSER_TOOLS") is null)
            app.UseResponseCompression();
        app.UseRouting();

        app.UseAuthorization();

        // 注册退出事件
        if (app is IHost host)
            NewLife.Model.Host.RegisterExit(() => host.StopAsync().Wait());

        // 优雅停机：把统计服务的延迟队列缓冲落盘，缩小重启数据缺口
        var lifetime = app.ApplicationServices.GetService<IHostApplicationLifetime>();
        lifetime?.ApplicationStopping.Register(() =>
        {
            try
            {
                app.ApplicationServices.GetService<ITraceStatService>()?.Flush();
            }
            catch (Exception ex)
            {
                XTrace.WriteException(ex);
            }
        });

        // 本机监听就绪后再登录自己，避免启动阶段的连接失败与超时日志
        lifetime?.ApplicationStarted.Register(() => app.ApplicationServices.GetRequiredService<StarFactory>().Open());

        app.UseEndpoints(endpoints =>
        {
            endpoints.MapControllers();
        });

        XTrace.WriteLine("StarServer initialization completed");

        // 取得StarWeb地址
        Task.Run(() => ResolveWebUrl(app.ApplicationServices));
    }

    private static void InitConfig()
    {
        // 配置
        var set = NewLife.Setting.Current;
        if (set.IsNew)
        {
            set.LogPath = "../LogServer";
            set.DataPath = "../Data";
            set.BackupPath = "../Backup";
            set.Save();
        }
#if !DEBUG
        var set2 = XCodeSetting.Current;
        if (set2.IsNew)
        {
            set2.ShowSQL = false;
            //set2.Migration = Migration.ReadOnly;
            set2.Save();
        }
#endif
        var set3 = StarServerSetting.Current;
        if (set3.IsNew)
        {
            set3.UploadPath = "../Uploads";
            set3.Save();
        }

        // 初始化数据库
        //var n = App.Meta.Count;
        //AppStat.Meta.Session.Dal.Db.ShowSQL = false;

        //var dal = App.Meta.Session.Dal;
        //dal.CheckTables();
    }

    private static void FixAppTableName()
    {
        var dal = DAL.Create("Stardust");
        var tables = dal.Tables;
        if (tables != null && !tables.Any(e => e.TableName.EqualIgnoreCase("StarApp")))
        {
            XTrace.WriteLine("The new StarApp table was not found");

            // 验证表名和部分字段名，避免误改其它表
            var dt = tables.FirstOrDefault(e => e.TableName.EqualIgnoreCase("App"));
            if (dt != null && dt.Columns.Any(e => e.ColumnName.EqualIgnoreCase("AutoActive")))
            {
                XTrace.WriteLine("Found legacy Star application table App; preparing to rename");

                var rs = dal.Execute($"Alter Table App Rename To StarApp");
                XTrace.WriteLine("Rename result: {0}", rs);
            }
        }

        // 修正 Node.LastActive 数据，默认取 LastLogin
        if (Node.Meta.Count > 0)
            Node.Update("LastActive=LastLogin", "LastActive is null");
    }

    private static async Task ResolveWebUrl(IServiceProvider serviceProvider)
    {
        await Task.Delay(3_000);

        try
        {
            // 已经配置了控制台地址就以配置为准，不再被注册中心的临时地址覆盖
            var set = StarServerSetting.Current;
            if (!set.WebUrl.IsNullOrEmpty()) return;

            var registry = serviceProvider.GetRequiredService<IRegistry>();
            if (registry == null) return;

            var addrs = await registry.ResolveAddressAsync("StarWeb");
            var str = PickWebUrl(set.WebUrl, addrs);
            if (str != null)
            {
                set.WebUrl = str;
                set.Save();
            }
        }
        catch (Exception ex)
        {
            XTrace.WriteException(ex);
        }
    }

    /// <summary>计算需要写入的控制台地址。仅在尚未配置时采用注册中心解析结果</summary>
    /// <param name="current">当前已配置的控制台地址，多个地址以英文分号分隔</param>
    /// <param name="addrs">注册中心解析出来的星尘管理平台地址</param>
    /// <returns>需要保存的新地址；无需改动时返回 null</returns>
    /// <remarks>
    /// 已配置时一律不改写：注册中心解析结果会混入历史实例与临时地址，每次启动都不尽相同，
    /// 覆盖配置既让人工配置失效，也会反复触发配置变更日志与配置文件重写。
    /// </remarks>
    public static String? PickWebUrl(String? current, String[]? addrs)
    {
        if (!current.IsNullOrEmpty()) return null;

        var str = addrs?.Join(";");
        if (str.IsNullOrEmpty()) return null;

        return str;
    }
}