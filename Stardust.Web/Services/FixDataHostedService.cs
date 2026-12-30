using Microsoft.Extensions.Options;
using NewLife;
using NewLife.Caching;
using NewLife.Threading;
using Stardust.Data;
using Stardust.Data.Configs;
using Stardust.Data.Deployment;
using Stardust.Data.Monitors;
using Stardust.Data.Nodes;
using Stardust.Data.Platform;
using Stardust.Server.Services;

namespace Stardust.Web.Services;

public class FixDataHostedService : IHostedService
{
    private TimerX _timer;
    private readonly ICacheProvider _cacheProvider;
    private readonly IOptions<StartDelayOptions<FixDataHostedService>> _options;

    public FixDataHostedService(ICacheProvider cacheProvider, IOptions<StartDelayOptions<FixDataHostedService>> options)
    {
        _cacheProvider = cacheProvider;
        _options = options;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _timer = new TimerX(DoWork, null, _options.Value.StartDelay, 300_000) { Async = true };

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _timer.TryDispose();

        return Task.CompletedTask;
    }

    private void DoWork(Object state)
    {
        using var dlock = _cacheProvider.Cache.AcquireLock("lock:FixDataHostedService", 0, 300_000, false);
        if (dlock == null) return;

        FixNode();
        FixApp();
        FixTracer();
        FixConfig();
        FixDeploy();

        FixProject();
        FixProductPackage();
    }

    void FixNode()
    {
        var p = 0;
        while (true)
        {
            var list = Node.FindAll(null, null, null, p, 1000);
            if (list.Count == 0) break;

            // 修正所属项目
            foreach (var entity in list.Where(e => e.ProjectId == 0 && !e.Category.IsNullOrEmpty()))
            {
                var prj = ProjectScopeRules.FilterVisible(GalaxyProject.FindByName(entity.Category));
                if (prj != null)
                {
                    entity.ProjectId = prj.Id;
                    entity.Update();
                }
            }

            if (list.Count < 1000) break;
            p += list.Count;
        }
    }

    void FixApp()
    {
        var p = 0;
        while (true)
        {
            var list = App.FindAll(null, null, null, p, 1000);
            if (list.Count == 0) break;

            // 修正所属项目
            foreach (var entity in list.Where(e => e.ProjectId == 0 && !e.Category.IsNullOrEmpty()))
            {
                var prj = ProjectScopeRules.FilterVisible(GalaxyProject.FindByName(entity.Category));
                if (prj != null)
                {
                    entity.ProjectId = prj.Id;
                    entity.Update();
                }
            }

            if (list.Count < 1000) break;
            p += list.Count;
        }
    }

    void FixTracer()
    {
        var p = 0;
        while (true)
        {
            var list = AppTracer.FindAll(null, null, null, p, 1000);
            if (list.Count == 0) break;

            // 修正所属项目
            foreach (var entity in list.Where(e => e.ProjectId == 0 && !e.Category.IsNullOrEmpty()))
            {
                var prj = ProjectScopeRules.FilterVisible(GalaxyProject.FindByName(entity.Category));
                if (prj != null)
                {
                    entity.ProjectId = prj.Id;
                    entity.Update();
                }
            }

            if (list.Count < 1000) break;
            p += list.Count;
        }
    }

    void FixConfig()
    {
        var p = 0;
        while (true)
        {
            var list = AppConfig.FindAll(null, null, null, p, 1000);
            if (list.Count == 0) break;

            // 修正所属项目
            foreach (var entity in list.Where(e => e.ProjectId == 0 && !e.Category.IsNullOrEmpty()))
            {
                var prj = ProjectScopeRules.FilterVisible(GalaxyProject.FindByName(entity.Category));
                if (prj != null)
                {
                    entity.ProjectId = prj.Id;
                    entity.Update();
                }
            }

            if (list.Count < 1000) break;
            p += list.Count;
        }
    }

    void FixDeploy()
    {
        var p = 0;
        while (true)
        {
            var list = AppDeploy.FindAll(null, null, null, p, 1000);
            if (list.Count == 0) break;

            // 修正所属项目
            foreach (var entity in list.Where(e => e.ProjectId == 0 && !e.Category.IsNullOrEmpty()))
            {
                var prj = ProjectScopeRules.FilterVisible(GalaxyProject.FindByName(entity.Category));
                if (prj != null)
                {
                    entity.ProjectId = prj.Id;
                    entity.Update();
                }
            }

            if (list.Count < 1000) break;
            p += list.Count;
        }
    }

    void FixProject()
    {
        var nodes = Node.SearchGroupByProject();
        var apps = App.SearchGroupByProject();
        var list = GalaxyProject.FindAll();
        foreach (var prj in list)
        {
            var nt = nodes.FirstOrDefault(e => e.ProjectId == prj.Id);
            if (nt != null) prj.Nodes = nt["total"].ToInt();

            var at = apps.FirstOrDefault(e => e.ProjectId == prj.Id);
            if (at != null) prj.Apps = at["total"].ToInt();

            prj.Update();
        }
    }

    void FixProductPackage()
    {
        var p = 0;
        while (true)
        {
            var list = ProductPackage.FindAll(null, null, null, p, 1000);
            if (list.Count == 0) break;

            // 修正历史总包数据：按旧规则登记的 StarAgent tar.gz 曾被标记为通用系统，现统一归入 Linux
            foreach (var entity in list)
            {
                if (entity.OSKind != Stardust.Models.OSKind.Any || entity.Architecture != Stardust.Models.CpuArch.Any) continue;

                var parsed = ProductPackageBundle.ParseFileName(entity.FileName);
                if (parsed?.OSKind == Stardust.Models.OSKind.Linux && parsed.Architecture == Stardust.Models.CpuArch.Any)
                {
                    entity.OSKind = Stardust.Models.OSKind.Linux;
                    entity.Update();
                }
            }

            if (list.Count < 1000) break;
            p += list.Count;
        }
    }
}
