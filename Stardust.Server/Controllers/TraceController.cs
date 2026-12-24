using System.IO.Compression;
using System.Net;
using Microsoft.AspNetCore.Mvc;
using NewLife;
using NewLife.Caching;
using NewLife.Collections;
using NewLife.Log;
using NewLife.Remoting;
using NewLife.Remoting.Extensions;
using NewLife.Remoting.Services;
using NewLife.Serialization;
using Stardust.Data;
using Stardust.Data.Monitors;
using Stardust.Monitors;
using Stardust.Server.Services;
using XCode;
using XCode.Membership;

namespace Stardust.Server.Controllers;

//[ApiController]
[Route("[controller]")]
public class TraceController(ITraceStatService stat, IAppDayStatService appStat, ITraceItemStatService itemStat, ITokenService tokenService, AppOnlineService appOnline, UplinkService uplink, MonitorService monitorService, StarServerSetting setting, ICacheProvider cacheProvider, ITracer tracer, BrowserTokenService browserToken) : ControllerBase
{
    /// <summary>接收埋点数据上报。支持 Vip 客户端高频采样与排除项</summary>
    /// <param name="model">埋点数据模型</param>
    /// <param name="token">访问令牌</param>
    /// <returns>追踪响应</returns>
    [ApiFilter]
    [HttpPost(nameof(Report))]
    public TraceResponse Report([FromBody] TraceModel model, String token)
    {
        // 报文解析失败时明确报错，避免整份埋点数据被静默丢弃（时间字段必须为 Unix 毫秒数值）
        if (model == null) throw new ApiException(ApiCode.BadRequest, L.T("Failed to parse the tracing payload. Check field types: StartTime/EndTime must be Unix millisecond values."));

        return ReportCore(model, token, GetRequestIP());
    }

    /// <summary>接收应用后端中转的浏览器埋点数据</summary>
    /// <remarks>
    /// 浏览器不能持有应用密钥，但应用后端可以。应用后端用 AppId+Secret 登录取得应用令牌后，
    /// 把浏览器上报的原始报文转发到本接口，服务端强制将 AppId 归属为令牌主体，
    /// 因此报文中的 AppId 会被忽略，杜绝中转方冒名写入其它应用。
    /// 仅接受应用令牌，浏览器短期令牌与匿名请求一律拒绝。
    /// </remarks>
    /// <param name="token">应用访问令牌（JWT）</param>
    /// <param name="clientIp">浏览器真实客户端IP。仅应用令牌可用，非法时回退请求来源IP</param>
    /// <returns>追踪响应</returns>
    [ApiFilter]
    [HttpPost(nameof(ReportRelay))]
    public async Task<TraceResponse> ReportRelay(String token, String clientIp)
    {
        // 中转必须使用应用令牌；浏览器短期令牌是不透明串，不具备 JWT 的三段结构
        if (token.IsNullOrEmpty() || token.Split('.').Length != 3)
            throw new ApiException(ApiCode.Unauthorized, L.T("Invalid application token"));

        var (jwt, ex) = tokenService.DecodeToken(token);
        if (ex != null) throw ex;

        var appName = jwt?.Subject;
        if (appName.IsNullOrEmpty()) throw new ApiException(ApiCode.Unauthorized, L.T("Invalid application token"));

        var model = await ReadRelayModelAsync();
        if (model == null) throw new ApiException(ApiCode.BadRequest, L.T("Failed to parse the tracing payload. Check field types: StartTime/EndTime must be Unix millisecond values."));

        // 强制归属令牌主体，忽略报文中的 AppId，防止中转方冒名写入其它应用
        model.AppId = appName;

        var ip = GetRequestIP();
        if (!clientIp.IsNullOrEmpty() && IPAddress.TryParse(clientIp.Trim(), out _)) ip = clientIp.Trim();

        return ReportCore(model, token, ip, true);
    }

    /// <summary>埋点上报核心处理。直报、压缩上报与中转上报共用同一落库与统计管线</summary>
    /// <param name="model">埋点数据模型</param>
    /// <param name="token">访问令牌</param>
    /// <param name="ip">客户端IP。中转场景为浏览器真实IP</param>
    /// <param name="isRelay">是否来自应用后端中转。中转时共用应用令牌，不能按令牌复用在线会话</param>
    /// <returns>追踪响应</returns>
    private TraceResponse ReportCore(TraceModel model, String token, String ip, Boolean isRelay = false)
    {
        var builders = model.Builders;
        if (model.AppId.IsNullOrEmpty()) return null;

        using var span = tracer?.NewSpan($"traceReport-{model.AppId}", new { ip, model.ClientId, count = model.Builders?.Length, names = model.Builders?.Join(",", e => e.Name) }, builders?.Length ?? 0);

        // 验证
        var (app, online, isBrowser) = Valid(model.AppId, model, model.ClientId, ip, token, isRelay);

        // 浏览器埋点是公开写通道，限制单次条数与上报频率，避免被脚本刷爆
        if (isBrowser)
        {
            if (builders != null && builders.Length > browserToken.MaxBuilders)
                throw new ApiException(ApiCode.BadRequest, L.T("The telemetry payload is too large."));

            if (!browserToken.CheckReportLimit(app.Name, ip))
                throw new ApiException(ApiCode.TooManyRequests, L.T("Too many requests; please try again later."));
        }

        // 插入数据
        //if (builders != null && builders.Length > 0) Task.Run(() => ProcessData(app, model, online?.NodeId ?? 0, ip, builders));
        if (builders != null && builders.Length > 0) ProcessData(app, model, online?.NodeId ?? 0, ip, builders);

        // 构造响应
        var rs = new TraceResponse
        {
            Period = app.Period,
            MaxSamples = app.MaxSamples,
            MaxErrors = app.MaxErrors,
            Timeout = app.Timeout,
            //Excludes = app.Excludes?.Split(",", ";"),
            MaxTagLength = app.MaxTagLength,
            RequestTagLength = app.RequestTagLength,
            EnableMeter = app.EnableMeter,
            MaxBodySize = setting.RelayMaxBodySize > 0 ? setting.RelayMaxBodySize : 1024 * 1024,
        };

        // Vip客户端。高频次大样本采样，10秒100次，逗号分割，支持*模糊匹配
        if (app.IsVip(model.ClientId))
        {
            rs.Period = 10;
            rs.MaxSamples = 100;
        }

        // 新版本才返回Excludes，老版本客户端在处理Excludes时有BUG，错误处理/
        if (!model.Version.IsNullOrEmpty()) rs.Excludes = app.Excludes?.Split(",", ";");

        return rs;
    }

    /// <summary>接收压缩埋点数据上报。支持 GZip 解压后复用 Report 处理</summary>
    /// <param name="token">访问令牌</param>
    /// <returns>追踪响应</returns>
    [ApiFilter]
    [HttpPost(nameof(ReportRaw))]
    public async Task<TraceResponse> ReportRaw(String token)
    {
        var req = Request;
        if (req.ContentLength <= 0) return null;

        var ms = Pool.MemoryStream.Get();
        if (req.ContentType == "application/x-gzip")
        {
            using var gs = new GZipStream(req.Body, CompressionMode.Decompress);
            await gs.CopyToAsync(ms);
        }
        else
        {
            await req.Body.CopyToAsync(ms);
        }

        ms.Position = 0;
        var body = ms.Return(true).ToStr();
        var model = body.ToJsonEntity<TraceModel>();

        return Report(model, token);
    }

    private (AppTracer, AppOnline, Boolean) Valid(String appId, TraceModel model, String clientId, String ip, String token, Boolean isRelay = false)
    {
        // 新版验证方式，访问令牌
        App ap = null;
        var isBrowser = false;
        var validToken = !token.IsNullOrEmpty() && token.Split(".").Length == 3;
        if (validToken)
        {
            var (jwt, ex) = tokenService.DecodeToken(token);
            if (ex != null) throw ex;

            var ap1 = App.FindByName(jwt?.Subject);
            if (ap1 == null || !ap1.Enable) throw new ApiException(ApiCode.Unauthorized, L.T("Invalid application token"));

            // 安全V-9：令牌主体必须与上报应用一致，防止冒名向其它应用灌数据
            if (!appId.IsNullOrEmpty() && !appId.EqualIgnoreCase(ap1.Name))
                throw new ApiException(ApiCode.Forbidden, L.T("Token subject [{0}] does not match the reporting application [{1}].", ap1.Name, appId));

            if (appId.IsNullOrEmpty()) appId = ap1.Name;
            if (clientId.IsNullOrEmpty()) clientId = jwt.Id;

            ap = ap1;
        }
        // 浏览器短期令牌。不透明令牌，仅能用于埋点上报，不能当作应用令牌访问其它接口
        else if (!token.IsNullOrEmpty() && browserToken != null)
        {
            var ap2 = browserToken.Validate(token, GetRequestOrigin());
            if (ap2 != null)
            {
                // 令牌主体必须与上报应用一致，防止冒名向其它应用灌数据
                if (!appId.IsNullOrEmpty() && !appId.EqualIgnoreCase(ap2.Name))
                    throw new ApiException(ApiCode.Forbidden, L.T("Token subject [{0}] does not match the reporting application [{1}].", ap2.Name, appId));

                if (appId.IsNullOrEmpty()) appId = ap2.Name;

                ap = ap2;
                isBrowser = true;
            }
            else if (!setting.AnonymousReport)
                throw new ApiException(ApiCode.Unauthorized, L.T("No valid token provided; anonymous reporting is forbidden. Enable AnonymousReport in StarServer to allow multi-level cascading."));
        }
        // 匿名上报仅用于多级级联（下级StarServer转发）或未配置密钥的极简SDK，默认关闭（安全V-9）
        else if (!setting.AnonymousReport)
            throw new ApiException(ApiCode.Unauthorized, L.T("No valid token provided; anonymous reporting is forbidden. Enable AnonymousReport in StarServer to allow multi-level cascading."));

        //ap = _tokenService.Authorize(appId, null, set.AutoRegister);
        ap ??= App.FindByName(model.AppId);

        // 新建应用配置
        var app = AppTracer.FindByName(appId);
        app ??= AppTracer.FindByName(appId);
        if (app == null)
        {
            var obj = AppTracer.Meta.Table;
            lock (obj)
            {
                app = AppTracer.FindByName(appId);
                if (app == null)
                {
                    app = new AppTracer
                    {
                        Name = model.AppId,
                        DisplayName = model.AppName,
                        //AppId = ap.Id,
                        //Enable = ap.Enable,
                    };
                    if (ap != null)
                    {
                        app.AppId = ap.Id;
                        app.Enable = ap.Enable;
                        app.Category = ap.Category;
                    }
                    else
                    {
                        app.Enable = setting.AppAutoRegister;
                    }

                    app.Insert();
                }
            }
        }

        if (ap != null)
        {
            if (ap.DisplayName.IsNullOrEmpty() || ap.DisplayName == ap.Name) ap.DisplayName = model.AppName;

            // 双向同步应用分类
            if (!ap.Category.IsNullOrEmpty())
                app.Category = ap.Category;
            else if (!app.Category.IsNullOrEmpty())
            {
                ap.Category = app.Category;
                ap.Update();
            }

            if (app.AppId == 0) app.AppId = ap.Id;
            // 显示名跟随注册应用：应用改名/升级后监控身份同步，避免历史名残留造成监控身份碎片化
            if (!ap.DisplayName.IsNullOrEmpty() && app.DisplayName != ap.DisplayName)
                app.DisplayName = ap.DisplayName;

            // XCode自带脏数据机制：无字段变化时Update自动短路且不改写UpdateTime，不产生SQL，无需手工节流
            app.Update();
        }

        //var ip = HttpContext.GetUserHost();
        if (clientId.IsNullOrEmpty()) clientId = ip;

        // 更新心跳信息。中转时所有浏览器共用应用令牌，不能按令牌匹配在线会话，否则会把应用自身的在线记录覆盖成浏览器
        var online = appOnline.UpdateOnline(ap, clientId, ip, isRelay ? null : token, model.Info);

        // 收集应用性能信息
        if (app.EnableMeter) App.WriteMeter(model, ip, online?.NodeId ?? 0);

        // 检查应用有效性
        if (!app.Enable) throw new ArgumentOutOfRangeException(nameof(appId), L.T("Application [{0}] is disabled.", appId));

        return (app, online, isBrowser);
    }

    /// <summary>获取请求来源IP。优先代理头，其次来源地址</summary>
    /// <returns>来源IP</returns>
    private String GetRequestIP()
    {
        var ip = HttpContext.GetUserHost();
        if (ip.IsNullOrEmpty()) ip = ManageProvider.UserHost;

        return ip;
    }

    /// <summary>获取请求页面来源。用于浏览器令牌的来源绑定校验</summary>
    /// <returns>规范化来源，缺失或非法时返回 null</returns>
    private String GetRequestOrigin()
    {
        var origin = BrowserTokenService.NormalizeOrigin(Request.Headers["Origin"].ToString());

        return origin ?? BrowserTokenService.NormalizeOrigin(Request.Headers["Referer"].ToString());
    }

    /// <summary>读取中转报文。支持 GZip 与明文，限制解压前后大小，避免压缩炸弹</summary>
    /// <returns>埋点数据模型</returns>
    private async Task<TraceModel> ReadRelayModelAsync()
    {
        var req = Request;
        var max = setting.RelayMaxBodySize;
        if (req.ContentLength > max) throw new ApiException(ApiCode.BadRequest, L.T("The telemetry payload is too large."));

        var ms = Pool.MemoryStream.Get();
        if (req.ContentType == "application/x-gzip")
        {
            using var gs = new GZipStream(req.Body, CompressionMode.Decompress);
            await gs.CopyToAsync(ms);
        }
        else
        {
            await req.Body.CopyToAsync(ms);
        }

        if (ms.Length > max)
        {
            Pool.MemoryStream.Return(ms);
            throw new ApiException(ApiCode.BadRequest, L.T("The telemetry payload is too large."));
        }

        ms.Position = 0;
        var body = ms.Return(true).ToStr();

        return body.ToJsonEntity<TraceModel>();
    }

    private void ProcessData(AppTracer app, TraceModel model, Int32 nodeId, String ip, ISpanBuilder[] builders)
    {
        try
        {
            // 排除项
            var excludes = app.Excludes.Split(",", ";") ?? [];
            //var timeoutExcludes = app.TimeoutExcludes.Split(",", ";") ?? new String[0];

            var now = DateTime.Now;
            var startTime = now.AddDays(-setting.DataRetention);
            var endTime = now.AddDays(1);
            var traces = new List<TraceData>();
            var samples = new List<SampleData>();
            foreach (var item in builders)
            {
                // 剔除指定项
                if (item.Name.IsNullOrEmpty()) continue;

                // 跟踪规则
                var rule = TraceRule.Match(item.Name);
                if (rule != null && !rule.IsWhite)
                {
                    using var span = tracer?.NewSpan("trace:BlackList", new { item.Name, rule.Rule, ip });
                    continue;
                }

                if (excludes != null && excludes.Any(e => e.IsMatch(item.Name, StringComparison.OrdinalIgnoreCase)))
                {
                    using var span = tracer?.NewSpan("trace:Exclude", new { item.Name, ip });
                    continue;
                }
                //if (item.Name.EndsWithIgnoreCase("/Trace/Report")) continue;

                // 拒收超期数据，拒收未来数据
                var timestamp = item.StartTime.ToDateTime().ToLocalTime();
                if (timestamp < startTime || timestamp > endTime)
                {
                    using var span = tracer?.NewSpan("trace:ErrorTime", new { item.Name, timestamp, ip, item });
                    continue;
                }

                // 拒收超长项
                if (item.Name.Length > TraceData.GetFieldLength("Name"))
                {
                    using var span = tracer?.NewSpan("trace:LongName", new { item.Name, ip });
                    continue;
                }

                // 检查跟踪项
                var key = $"trace:Item:{app.ID}-{item.Name}";
                var ti = cacheProvider.InnerCache.Get<TraceItem>(key);
                try
                {
                    // 捕获异常，避免因为跟踪项错误导致整体跟踪失败
                    ti ??= app.GetOrAddItem(item.Name, rule?.IsWhite);
                }
                catch { }
                if (ti == null)
                {
                    using var span = tracer?.NewSpan("trace:ErrorItem", item.Name);
                    continue;
                }
                cacheProvider.InnerCache.Set(key, ti, 600);
                if (!ti.Enable) continue;

                var td = TraceData.Create(item);
                td.AppId = app.ID;
                td.ItemId = ti.Id;
                td.NodeId = nodeId;
                td.ClientId = model.ClientId ?? ip;
                td.CreateIP = ip;
                td.CreateTime = now;

                traces.Add(td);

                // 已知无害的传输层中断只保留首行和业务帧，避免长堆栈淹没监控样本；真实异常保留完整堆栈
                var errorMessages = item.ErrorSamples?.Select(e => e?.Error ?? "").ToList();
                if (item.ErrorSamples != null)
                {
                    foreach (var sample in item.ErrorSamples)
                    {
                        if (sample != null) sample.Error = ErrorSampleFilter.Summarize(sample.Error);
                    }
                }

                //samples.AddRange(SampleData.Create(td, item.Samples, true));
                samples.AddRange(SampleData.Create(td, item.ErrorSamples, false));

                // 超时时间。超过该时间时标记为异常，默认0表示使用应用设置，-1表示不判断超时
                var timeout = ti.Timeout;
                //if (timeout == 0) timeout = app.Timeout;

                var isTimeout = timeout > 0;
                if (item.Samples != null && item.Samples.Count > 0)
                {
                    // 超时处理为异常，累加到错误数之中
                    if (isTimeout) td.Errors += item.Samples.Count(e => e.EndTime - e.StartTime > timeout);

                    samples.AddRange(SampleData.Create(td, item.Samples, true));
                }

                // 如果最小耗时都超过了超时设置，则全部标记为错误
                if (isTimeout && td.MinCost >= timeout && td.Errors < td.Total) td.Errors = td.Total;

                // 连通性探测等非业务埋点不计入错误数，避免旧客户端探测失败污染应用错误率与告警
                if (td.Errors > 0 && ErrorItemFilter.IsMatch(item.Name)) td.Errors = 0;

                // 客户端提前断开等传输层中断不计入错误数，异常采样照常保留便于排障
                if (td.Errors > 0 && errorMessages != null)
                    td.Errors = ErrorSampleFilter.FixErrors(td.Errors, errorMessages);

                // 处理克隆。拷贝一份入库，归属新的跟踪项，但名称不变
                foreach (var elm in app.GetClones(item.Name, model.ClientId))
                {
                    var td2 = td.CloneEntity(true);
                    td2.Id = 0;
                    td2.ItemId = elm.Id;
                    td2.LinkId = td.Id;

                    traces.Add(td2);
                }
            }

            // 更新XCode后，支持批量插入的自动分表，内部按照实体类所属分表进行分组插入
            traces.Insert(true);
            samples.Insert(true);

            // 更新统计
            stat.Add(traces);
            appStat.Add(now.Date);
            if (now.Hour == 0 && now.Minute <= 10) appStat.Add(now.Date.AddDays(-1));
            itemStat.Add(app.ID);

            // 发送给上联服务器
            uplink.Report(app, model);

            // WebHook
            if (!app.WebHook.IsNullOrEmpty()) monitorService.WebHook(app, model);
        }
        catch (Exception ex)
        {
            XTrace.WriteException(ex);
        }
    }
}
