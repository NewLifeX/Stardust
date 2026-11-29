using NewLife.Log;
using Stardust;
using Stardust.Data;
using Stardust.Server;

// 先按宿主语言初始化日志语言，保证首次写出的配置文件注释即为本地语言，避免稍后改写
StarLocalization.InitLogCulture();

// 首次启动时先按星尘约定落盘日志目录，避免首轮日志落到 Core 默认的 ../ServerLog
StarHost.InitLogPath("../LogServer");

XTrace.UseConsole();

// 在读取任何数据库配置之前先创建驱动工厂，规避 XCode 12.3.2026.1128 的工厂缓存缺陷
StarDataHelper.WarmUpFactories();

// 加大最小线程数，避免启动时线程饥饿
ThreadPool.SetMinThreads(1024, 1000);

var builder = Host.CreateDefaultBuilder(args);
builder.ConfigureWebHostDefaults(webBuilder =>
{
    var set = StarServerSetting.Current;
    if (set.Port > 0) webBuilder.UseUrls($"http://*:{set.Port}");

    // 弱网客户端（家庭宽带/代理/休眠唤醒）可能延迟发送请求体。Kestrel 默认最低速率 240B/s、宽限 5 秒，
    // 会把请求体迟到误判为异常请求而断开，导致登录/心跳偶发失败。这里取消请求体最低速率限制，
    // 防慢速攻击由登录接口 IP 限流（RateLimitMiddleware）与请求大小限制等机制兜底
    webBuilder.ConfigureKestrel(options => options.Limits.MinRequestBodyDataRate = null);

    webBuilder.UseStartup<Startup>();
});

builder.Build().Run();