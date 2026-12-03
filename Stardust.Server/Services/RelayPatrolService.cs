using NewLife;
using NewLife.Log;
using NewLife.Threading;

namespace Stardust.Server.Services;

/// <summary>资源中转巡逻服务。定期把超时任务置失败并换节点重试</summary>
public class RelayPatrolService(RelayService relayService, StarServerSetting setting) : IHostedService
{
    private TimerX? _timer;

    /// <summary>日志</summary>
    public ILog Log { get; set; } = XTrace.Log;

    /// <summary>启动服务</summary>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>任务</returns>
    public Task StartAsync(CancellationToken cancellationToken)
    {
        _timer = new TimerX(DoPatrol, null, 10_000, 30_000) { Async = true };

        return Task.CompletedTask;
    }

    /// <summary>停止服务</summary>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>任务</returns>
    public Task StopAsync(CancellationToken cancellationToken)
    {
        _timer.TryDispose();

        return Task.CompletedTask;
    }

    private async void DoPatrol(Object? state)
    {
        if (setting.RelayNodes.IsNullOrEmpty()) return;

        try
        {
            await relayService.PatrolAsync().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            Log?.Warn("Relay patrol failed: {0}", ex.Message);
        }
    }
}
