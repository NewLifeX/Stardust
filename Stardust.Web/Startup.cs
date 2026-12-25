using System.Reflection;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.FileProviders;
using NewLife;
using NewLife.Caching;
using NewLife.Caching.Services;
using NewLife.Cube;
using NewLife.Cube.Extensions;
using NewLife.Log;
using NewLife.Threading;
using Stardust;
using Stardust.Data;
using Stardust.Data.Configs;
using Stardust.Data.Deployment;
using Stardust.Data.Monitors;
using Stardust.Data.Nodes;
using Stardust.Data.Platform;
using Stardust.Dns;
using Stardust.Extensions.Caches;
using Stardust.Models;
using Stardust.Server;
using Stardust.Services;
using Stardust.Server.Services;
using Stardust.Web.Services;
using Stardust.Web.Filters;
using Stardust.Web.Infrastructure;
using XCode;
using XCode.DataAccessLayer;
using Stardust.Mcp;
using XCode.Membership;

namespace Stardust.Web;

public class Startup
{
    public Startup(IConfiguration configuration) => Configuration = configuration;

    public IConfiguration Configuration { get; }

    public void ConfigureServices(IServiceCollection services)
    {
        // 初始化配置文件
        InitConfig();

        var star = services.AddStardust("StarWeb");
        using var span = star.Tracer?.NewSpan(nameof(ConfigureServices));

        // 启用配置中心，务必在数据库操作和生成雪花Id之前
        //_ = star.Config;
        var config = star.GetConfig();

        // 分布式服务，使用配置中心RedisCache配置
        services.AddSingleton<ICacheProvider, RedisCacheProvider>();

        var set = StarServerSetting.Current;
        services.AddSingleton(set);

        // 集群配置同步。Parameter 表为唯一配置源，配置页保存后广播变更，各实例立即拉取
        services.AddConfigSync(o =>
        {
            o.AppId = "StarWeb";
            o.AddCommon();
            o.Add<StarSetting>("Star", skip: [nameof(StarSetting.Secret)]);
        });

        // 统计。查看端不接收数据上报，关闭启动恢复补算，避免与数据进程重复重算
        services.AddSingleton<MonitorOptions>(new MonitorOptions { EnableRecovery = false });
        services.AddSingleton<IAppDayStatService, AppDayStatService>();
        services.AddSingleton<ITraceItemStatService, TraceItemStatService>();
        services.AddSingleton<ITraceStatService, TraceStatService>();

        services.AddSingleton<IRedisService, RedisService>();

        services.AddSingleton<AppTokenService>();
        services.AddSingleton<ConfigService>().Configure<ConfigService>(opt => opt.StartDelay = 35_000);
        services.AddSingleton<AppOnlineService>();
        services.AddSingleton<DeployService>();
        services.AddSingleton<CertService>();
        services.AddSingleton<PipelineService>();
        services.AddSingleton<HotAppService>();
        services.AddSingleton<TraceShareTokenService>();
        services.AddSingleton<DashboardService>();
        services.AddSingleton<NewLife.Cube.Services.TokenService>();
        services.AddStardustMcp(o =>
        {
            // 运行时读取开关：EnableMcp 总开关、McpActionSet 域白名单（* 表示全部域）
            o.Enabled = () => StarServerSetting.Current.EnableMcp;
            o.Domains = () => StarServerSetting.Current.McpActionSet;
            // 敏感配置 key 关键词（前端治理页平台设置可改）
            o.SensitiveKeyKeywords = () => (StarServerSetting.Current.SensitiveKeywords ?? "")
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        });
        services.AddSingleton<IMcpOperations, McpOperations>();

        // DDNS服务
        services.AddSingleton<IDnsProvider, AliyunDnsProvider>();
        services.AddSingleton<IDnsProvider, TencentCloudDnsProvider>();
        services.AddSingleton<IDnsProvider, UCloudDnsProvider>();
        services.AddSingleton<DnsProviderFactory>();
        services.AddSingleton<DnsService>().Configure<DnsService>(opt => opt.StartDelay = 260_000);

        // 节点唤醒
        services.AddSingleton<NodeWakeService>();
        // 资源中转
        services.AddSingleton<RelayService>();
        // 附件下载短时令牌。节点框架推送时给 /cube/file 下载地址加签
        services.AddSingleton<DownloadTokenService>();

        services.AddCubeFileStorage("Star");

        services.AddHttpClient();

        //services.AddResponseCompression();

        // 后台服务。数据保留，定时删除过期数据
        services.AddSingleton<IMySqlService, MySqlService>();
        services.AddHostedService(s => (MySqlService)s.GetRequiredService<IMySqlService>()).Configure<MySqlService>(opt => opt.StartDelay = 90_000);
        services.AddHostedService<ApolloService>().Configure<ApolloService>(opt => opt.StartDelay = 160_000);
        services.AddHostedService<NodeStatService>().Configure<NodeStatService>(opt => opt.StartDelay = 260_000);
        services.AddHostedService<FixDataHostedService>().Configure<FixDataHostedService>(opt => opt.StartDelay = 5_000);
        services.AddHostedService<PipelineRunner>();

        // 启用接口响应压缩
        services.AddResponseCompression();

        // 取消上传包大小限制
        services.Configure<KestrelServerOptions>(options =>
        {
            options.Limits.MaxRequestBodySize = Int32.MaxValue;
        });
        // 取消表单上传包大小限制
        services.Configure<FormOptions>(options =>
        {
            options.MultipartBodyLengthLimit = Int64.MaxValue;
        });
        // DDNS服务
        services.AddSingleton<IDnsProvider, AliyunDnsProvider>();
        services.AddSingleton<IDnsProvider, TencentCloudDnsProvider>();
        services.AddSingleton<IDnsProvider, UCloudDnsProvider>();
        services.AddSingleton<DnsProviderFactory>();
        services.AddSingleton<DnsService>().Configure<DnsService>(opt => opt.StartDelay = 260_000);

        services.AddControllersWithViews();
        services.AddCube();
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
        var tracer = app.ApplicationServices.GetRequiredService<ITracer>();
        using var span = tracer?.NewSpan(nameof(Configure));

        // 调整应用表名
        FixTable();

        // 初始化数据库连接
        var conns = DAL.ConnStrs;
        if (!conns.ContainsKey("StardustData"))
        {
            var target = "";
            if (conns.ContainsKey("MonitorLog"))
                target = "MonitorLog";
            else if (conns.ContainsKey("NodeLog"))
                target = "NodeLog";
            //else if (conns.ContainsKey("Stardust"))
            //    target = "Stardust";

            if (!target.IsNullOrEmpty())
            {
                XTrace.WriteLine("Legacy configuration compatibility: [StardustData] uses the connection settings from [{0}]; set the [StardustData] connection string directly instead.", target);
                var dal = DAL.Create(target);
                DAL.AddConnStr("StardustData", dal.ConnStr, null, dal.DbType + "");
            }
        }

        // 在Sqlite中拆分TraceData和SampleData到多个Sqlite数据库
        StarDataHelper.SplitSqliteTables();

        EntityFactory.InitConnection("Stardust");
        EntityFactory.InitConnection("StardustData");

        TrimOldAppConfig();
        //InitProject();
        ThreadPoolX.QueueUserWorkItem(InitProject);
        ThreadPoolX.QueueUserWorkItem(FixAppDeployNode);
        ThreadPoolX.QueueUserWorkItem(RemoveDeadMenus);

        // 多语言。配置了固定语言时全进程生效，否则按请求语言识别
        app.UseStardustLocalization();

        // 使用Cube前添加自己的管道
        if (env.IsDevelopment())
            app.UseDeveloperExceptionPage();
        else
            app.UseExceptionHandler("/CubeHome/Error");

        Usewwwroot(app, env);

        app.UseStardust();

        // 登录成功后默认进入看板中心。魔方登录由中间件处理并固定跳转 /Admin，这里在没有明确返回地址时改写到 /
        app.UseLoginLanding();

        // 缓存运行时安装文件
        var set = StarServerSetting.Current;
        if (!set.FileCache.IsNullOrEmpty())
        {
            // 缺文件时先走上游直连；上游不可达时由 RelayService 经在线节点回源
            var relay = app.ApplicationServices.GetService(typeof(RelayService)) as RelayService;
            Func<String, Task<Boolean>>? fetchMissing = relay != null ? subpath => relay.EnsureCacheFileAsync(subpath) : null;
            app.UseFileCache("/files", set.FileCache, () => StarServerSetting.Current.FileCacheWhiteIP, null, fetchMissing);
        }

        //app.UseStardust();
        if (Environment.GetEnvironmentVariable("__ASPNETCORE_BROWSER_TOOLS") is null)
            app.UseResponseCompression();

        // MCP 协议端点：在 Cube 之前短路 /mcp，避免 Web 中间件影响机器 API
        app.UseStardustMcp();

        // 在 UseCube 之前显式启用端点路由：UseCube 内 UseRouter 检测到端点路由已启用后，
        // 将 CubeAreas 约定路由（api/{area}/{controller}/{action}）直接注册进端点路由；
        // 否则走旧式 IRouter，而下方 MapControllers 激活端点路由后旧式约定路由会失效（/api 404）。
        app.UseRouting();

        // 项目数据范围：中间件为每个请求设置当前用户可见项目，控制器基类通过 Cube 数据权限管道应用过滤。
        // 必须位于 UseCube 之前：Cube 在未启用端点路由时会用旧式路由在 UseCube 内直接短路执行，后续中间件不会执行。
        // 中间件内部用令牌解析当前用户，不依赖 Cube 的认证中间件。
        app.UseMiddleware<ProjectScopeMiddleware>();

        app.UseCube(env);

        // Cube 菜单扫描完成后才能定位父菜单，避免启动竞态导致看板入口丢失
        ThreadPoolX.QueueUserWorkItem(EnsureDashboardMenu);

        // 注册退出事件
        if (app is IHost host)
            NewLife.Model.Host.RegisterExit(() => host.StopAsync().Wait());

        app.UseEndpoints(endpoints =>
        {
            // 与 CubeService.UseCube 内旧式 IRouter 同模式的 CubeAreas 约定路由：
            // MapControllers 激活端点路由后，旧式 IRouter 里的约定路由失效（/api 404），
            // 须在端点路由内注册等价模式（UseRouting 已前置于 UseCube，本源优先匹配）。
            endpoints.MapControllerRoute(
                name: "CubeAreas",
                pattern: "api/{area}/{controller=Index}/{action=Index}/{id?}");

            endpoints.MapControllerRoute(
                name: "default",
                pattern: "{controller=CubeHome}/{action=Index}/{id?}");

            // 映射特性路由（含 NuGet 包 CubeController 的 /Cube/AreaChilds、/Cube/AreaParents；约定路由不动）
            endpoints.MapControllers();

            // 未匹配的 /api 请求返回 404，避免被 SPA 回退（MapFallbackToFile）当成前端路由返回 index.html
            endpoints.MapFallback("/api/{**path}", context =>
            {
                context.Response.StatusCode = 404;
                return Task.CompletedTask;
            });
        });

        // 发布服务到星尘注册中心，需要指定服务名
        app.RegisterService("StarWeb", null, env.EnvironmentName, "/cube/info");

        //// 从星尘注册中心消费服务，指定需要消费的服务名
        //app.ConsumeService("StarWeb");
    }

    private static void InitConfig()
    {
        // 配置
        var set = NewLife.Setting.Current;
        if (set.IsNew)
        {
            set.LogPath = "../LogWeb";
            set.DataPath = "../Data";
            set.BackupPath = "../Backup";
            set.Save();
        }
        var set2 = CubeSetting.Current;
        if (set2.IsNew || set2.UploadPath == "Uploads")
        {
            XTrace.WriteLine("Correcting the upload directory");
            set2.UploadPath = "../Uploads";
            set2.AvatarPath = "../Avatars";
            set2.Skin = "layui";
            set2.Save();
        }
        // 管理后台首页保留魔方原生工作台；看板中心通过站点根路径 / 与「看板中心」菜单进入
        if (set2.StartPage.EqualIgnoreCase("/Admin/User/Info", "/Platform/GalaxyProject", "/Dashboard/System"))
        {
            set2.StartPage = "/Admin/Index/Dashboard";
            set2.Save();
        }
    }

    private static void FixTable()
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

        // 强行设置反向工程，修改字段长度
        var ts = new[] {
            AppDeployNode.Meta.Table.DataTable,
            AppOnline.Meta.Table.DataTable,
            AppMeter.Meta.Table.DataTable,
            Node.Meta.Table.DataTable,
        };
        dal.Db.CreateMetaData().SetTables(Migration.Full, ts);
    }

    private static void TrimOldAppConfig() => AppConfig.TrimAll();

    private static void InitProject()
    {
        // 初始一个默认项目
        var projects = GalaxyProject.FindAll();
        var def = projects.FirstOrDefault(e => e.Name == "默认");
        if (def == null)
        {
            def = new GalaxyProject { Name = "默认", Enable = true };
            def.Insert();

            projects.Add(def);
        }

        // 根据分类新建项目
        foreach (var item in App.FindAll(null, null, null, 0, 10000))
        {
            if (item.ProjectId != 0) continue;

            FixProject(item, projects, def);
        }

        foreach (var item in AppTracer.FindAll(null, null, null, 0, 10000))
        {
            if (item.ProjectId != 0) continue;

            FixProject(item, projects, def);
        }

        foreach (var item in AppConfig.FindAll(null, null, null, 0, 10000))
        {
            if (item.ProjectId != 0) continue;

            FixProject(item, projects, def);
        }

        foreach (var item in AppDeploy.FindAll(null, null, null, 0, 10000))
        {
            if (item.ProjectId != 0) continue;

            FixProject(item, projects, def);
        }

        var deployNodes = AppDeployNode.FindAll(null, null, null, 0, 10000);
        foreach (var item in Node.FindAll(null, null, null, 0, 10000))
        {
            if (item.ProjectId != 0) continue;

            // 根据发布节点找一下应用
            var deployNode = deployNodes.FirstOrDefault(e => e.NodeId == item.ID && e.Enable);
            deployNode ??= deployNodes.FirstOrDefault(e => e.NodeId == item.ID);
            if (deployNode != null)
            {
                var app = deployNode.Deploy;
                if (app != null)
                {
                    item.ProjectId = app.ProjectId;
                    item.Update();
                }
            }

            FixProject(item, projects, def);
        }

        foreach (var item in RedisNode.FindAll(null, null, null, 0, 10000))
        {
            if (item.ProjectId != 0) continue;

            FixProject(item, projects, def);
        }
    }

    static void FixProject(IEntity entity, IList<GalaxyProject> projects, GalaxyProject def)
    {
        var category = entity["Category"] as String;
        if (category.IsNullOrEmpty())
        {
            if (entity["Name"] is String name && name.EqualIgnoreCase("StarServer", "StarWeb", "StarAgent", "AntServer", "AntWeb", "AntAgent"))
                category = "基础平台";
        }

        if (!category.IsNullOrEmpty())
        {
            var prj = projects.FirstOrDefault(e => e.Name.EqualIgnoreCase(category));
            if (prj == null)
            {
                prj = new GalaxyProject { Name = category, Enable = true };
                prj.Insert();

                projects.Add(prj);
            }

            //entity.ProjectId = prj.Id;
            entity.SetItem("ProjectId", prj.Id);
        }
        else if (def != null)
        {
            //entity.ProjectId = def.Id;
            entity.SetItem("ProjectId", def.Id);
        }

        entity.Update();
    }

    /// <summary>清理历史遗留的死菜单。接口控制器（如流水线 Webhook）没有管理页面，早期被区域扫描成了菜单，点开即 404</summary>
    private static void RemoveDeadMenus()
    {
        var menu = Menu.FindByUrl("/Deployment/PipelineWebhook");
        if (menu != null)
        {
            XTrace.WriteLine("Remove dead menu [{0}]", menu.Url);
            menu.Delete();
        }
    }

    /// <summary>确保「看板中心」菜单存在。看板控制器位于主程序集而非区域，魔方菜单扫描不会自动生成</summary>
    /// <remarks>魔方后台左侧一级菜单只能作为分组展开，因此看板入口挂到「系统管理」下作为子菜单；页面会自动跳出内容框架。</remarks>
    private static void EnsureDashboardMenu()
    {
        // 优先挂到「平台管理」，保证进入后台第一屏就能看到看板入口。
        // Cube 菜单扫描可能仍在后台执行，这里最多等待 10 秒。
        Menu parent = null;
        for (var i = 0; i < 20 && parent == null; i++)
        {
            parent = Menu.FindByUrl("/Platform") ?? Menu.FindByUrl("/Admin");
            if (parent == null) Thread.Sleep(500);
        }
        if (parent == null) return;

        var menu = Menu.FindByUrlAndParentId("/Dashboard", parent.Id);
        // 清理早期放在一级的看板菜单，一级节点无法直接打开页面
        foreach (var item in Menu.FindAllByUrl("/Dashboard").Where(e => e.ParentId != parent.Id))
        {
            XTrace.WriteLine("Remove dead dashboard menu [{0}]", item.Id);
            item.Delete();
        }

        if (menu != null) return;

        menu = new Menu
        {
            // 系统管理下已有「Dashboard」工作台菜单，这里用独立名称避免唯一键冲突
            Name = "DashboardPortal",
            DisplayName = "看板中心",
            FullName = "Stardust.Web.Controllers.DashboardController",
            Url = "/Dashboard",
            ParentId = parent.Id,
            Sort = -1,
            Icon = "fa-th-large",
            Visible = true,
        };
        menu.Insert();
        XTrace.WriteLine("Add dashboard menu [{0}]", menu.Url);
    }

    private static void FixAppDeployNode()
    {
        // 从应用发布节点表中找到删除所有无效的test/test2
        var app = AppDeploy.FindByName("Test");
        if (app != null)
        {
            var list = AppDeployNode.FindAllByAppId(app.Id);
            list.Where(e => !e.Enable).Delete();
        }

        app = AppDeploy.FindByName("Test2");
        if (app != null)
        {
            var list = AppDeployNode.FindAllByAppId(app.Id);
            list.Where(e => !e.Enable).Delete();
        }

        // 把旧版本的 ServiceModes 一次性转换为 DeployMode
        var dps = AppDeploy.FindAllByModeBelow(10);
        if (dps.Count > 0)
        {
            XTrace.WriteLine("Converting legacy ServiceModes to DeployMode in one pass");

            foreach (var dp in dps)
            {
                if (dp.Mode.IsNewVersion()) continue;

                var mode = (ServiceModes)dp.Mode;
                if (mode == ServiceModes.Multiple) dp.AllowMultiple = true;
                dp.Mode = DeployModesExtensions.Convert(mode);
                dp.Update();
            }

            var dns = AppDeployNode.FindAllByModeBelow(10);
            foreach (var dn in dns)
            {
                if (dn.Mode.IsNewVersion()) continue;

                var mode = (ServiceModes)dn.Mode;
                if (mode > ServiceModes.Default)
                {
                    dn.Mode = DeployModesExtensions.Convert(mode);
                    dn.Update();
                }
            }
        }
    }

    private static IApplicationBuilder Usewwwroot(IApplicationBuilder app, IWebHostEnvironment env)
    {
        // 独立静态文件设置，魔方自己的静态资源内嵌在程序集里面
        var options = new StaticFileOptions();
        {
            var embeddedProvider = new CubeEmbeddedFileProvider(Assembly.GetExecutingAssembly(), "Stardust.Web.wwwroot");
            if (!env.WebRootPath.IsNullOrEmpty() && Directory.Exists(env.WebRootPath))
                options.FileProvider = new CompositeFileProvider(new PhysicalFileProvider(env.WebRootPath), embeddedProvider);
            else
                options.FileProvider = embeddedProvider;
        }
        app.UseStaticFiles(options);

        return app;
    }
}