using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.Extensions.Options;
using NewLife;
using NewLife.Log;
using NewLife.Remoting;
using NewLife.Remoting.Extensions;
using NewLife.Remoting.Models;
using NewLife.Remoting.Services;
using NewLife.Security;
using NewLife.Web;
using Stardust.Data;
using Stardust.Data.Nodes;
using Stardust.Models;
using Stardust.Server.Services;
using XCode.Membership;
using WebSocket = System.Net.WebSockets.WebSocket;

namespace Stardust.Server.Controllers;

[ApiController]
[Route("[controller]")]
public class NodeController(NodeService nodeService, ITokenService tokenService, NodeSessionManager sessionManager, IServiceProvider serviceProvider, ITracer tracer, DownloadTokenService downloadTokenService, StarServerSetting setting) : BaseController(nodeService, tokenService, serviceProvider)
{
    private const String ExpiredTokenKey = "__NodeExpiredToken";

    /// <summary>写日志。抑制短时间内的重复连接记录，避免客户端重连风暴冲垮历史表</summary>
    /// <param name="action">动作名称</param>
    /// <param name="success">是否成功</param>
    /// <param name="message">消息内容</param>
    public override void WriteLog(String action, Boolean success, String message)
    {
        if (!WebSocketHistoryFilter.TryAccept(Context?.ClientId, action, ref message)) return;

        base.WriteLog(action, success, message);
    }

    #region 令牌验证
    protected override Boolean OnAuthorize(String token, DeviceContext context)
    {
        ManageProvider.UserHost = UserHost;

        Exception error = null;
        try
        {
            if (!base.OnAuthorize(token, context)) return false;
        }
        catch (Exception ex)
        {
            error = ex;
        }

        var node = Node.FindByCode(Jwt?.Subject);
        if (node == null || !node.Enable) error ??= new ApiException(ApiCode.Unauthorized, L.T("Invalid node."));

        Context.Device = node;

        // 临时放行令牌校验失败的节点心跳、升级和长连接接口，用于救援无法自动重新登录的旧代理；全局开关默认关闭，救回后关闭
        var actionContext = context["__ActionContext"] as ActionContext;
        var action = (actionContext.ActionDescriptor as ControllerActionDescriptor)?.ActionName;
        if (error is ApiException aex && aex.Code == ApiCode.Unauthorized &&
            node != null && node.Enable && setting.AllowAnonymousNodeAccess &&
            action.EqualIgnoreCase(nameof(Ping), nameof(Upgrade), nameof(Notify)))
        {
            // 只有签名有效且确已过期的访问令牌，才允许在放行心跳时补发新令牌；其余鉴权失败仅放行既定接口
            if (IsExpiredAccessToken(node, token, Jwt)) context[ExpiredTokenKey] = true;
            error = null;
        }

        if (error != null) throw error;

        return node != null;
    }
    #endregion

    #region 登录注销
    /// <summary>节点注册与登录。兼容旧版本请求体，动态注册后颁发令牌与证书</summary>
    /// <param name="data">登录信息（JSON）</param>
    /// <returns>登录响应</returns>
    [AllowAnonymous]
    [HttpPost(nameof(Login))]
    public ILoginResponse Login(JsonElement data)
    {
        var span = DefaultSpan.Current;

        // 由于客户端的多样性，这里需要手工控制序列化。某些客户端的节点信息跟密钥信息在同一层级。
        var jsonOptions = HttpContext.RequestServices.GetService<IOptions<JsonOptions>>();
        var options = jsonOptions.Value.JsonSerializerOptions;
        var inf = data.Deserialize<LoginInfo>(options);
        if (inf.Node == null || inf.Node.UUID.IsNullOrEmpty() && inf.Node.MachineGuid.IsNullOrEmpty() && inf.Node.Macs.IsNullOrEmpty())
        {
            span?.AppendTag("Compatible with legacy request body");
            inf.Node = data.Deserialize<NodeInfo>(options);
        }

        var ip = UserHost;
        var code = inf.Code;
        var node = Node.FindByCode(code, true);
        var oldSecret = node?.Secret;
        Context.Device = node;

        if (node != null && !node.Enable) throw new ApiException(ApiCode.Unauthorized, L.T("Login is forbidden."));

        // 支持自动识别2020年的XCoder版本，兼容性处理
        if (inf.ProductCode.IsNullOrEmpty())
        {
            var installPath = inf.Node?.InstallPath;
            span?.AppendTag(L.TLog("Compatible with the legacy XCoder (2020), installPath: {0}", installPath));
            if (!installPath.IsNullOrEmpty())
            {
                if (installPath.Contains("XCoder"))
                    inf.ProductCode = "XCoder";
                else if (installPath.Contains("CrazyCoder"))
                    inf.ProductCode = "CrazyCoder";
            }
        }

        //// 设备不存在或者验证失败，执行注册流程
        //if (node != null && !nodeService.Authorize(node, inf.Secret, inf, ip))
        //{
        //    node = null;
        //}

        //node ??= nodeService.Register(inf, ip);
        //Context.Device = node;

        //if (node == null) throw new ApiException(ApiCode.Unauthorized, L.T("Node authentication failed."));

        //var tokenModel = nodeService.Login(node, inf, ip);

        //var rs = new LoginResponse
        //{
        //    Name = node.Name,
        //    Token = tokenModel.AccessToken,
        //};

        var request = inf;
        var rs = nodeService.Login(Context, request, "Http");
        node = Context.Device as Node ?? throw new ApiException(ApiCode.Unauthorized, L.T("Node authentication failed."));

        //rs.Time = inf.Node.Time;
        rs.ServerTime = DateTime.UtcNow.ToLong();

        // 动态注册的设备不可用时，不要发令牌，只发证书
        if (node.Enable)
        {
            if (request.ClientId.IsNullOrEmpty()) Context.ClientId = request.ClientId = Rand.NextString(8);
            var tm = tokenService.IssueToken(node.Code, request.ClientId);

            rs.Token = tm.AccessToken;
            rs.Expire = tm.ExpireIn;
        }

        // 动态注册，下发节点证书
        if (node.Code != code || node.Secret != oldSecret)
        {
            rs.Code = node.Code;
            rs.Secret = node.Secret;
        }

        return rs;
    }

    /// <summary>注销</summary>
    /// <param name="reason">注销原因</param>
    /// <returns></returns>
    [HttpGet(nameof(Logout))]
    [HttpPost(nameof(Logout))]
    public LoginResponse Logout(String reason)
    {
        nodeService.Logout(Context, reason, "Http");

        return new LoginResponse
        {
            Name = Context.Device?.Name,
            Token = null,
        };
    }
    #endregion

    #region 心跳保活
    /// <summary>节点心跳保活。更新在线状态与令牌续期</summary>
    /// <param name="inf">心跳信息</param>
    /// <returns>心跳响应</returns>
    [HttpGet(nameof(Ping))]
    [HttpPost(nameof(Ping))]
    public IPingResponse Ping(PingInfo inf)
    {
        var rs = nodeService.Ping(Context, inf, new MyPingResponse());

        if (Context.Device is Node node)
        {
            rs.Period = node.Period;

            // 客户端标识缺少主机段：网络未就绪的旧版客户端会退化为 @进程号，重连频繁且污染在线实例统计
            if (AlarmService.IsAbnormalClientId(Context.ClientId))
                XTrace.Log.Debug("Node [{0}] reported a client id without host segment: {1}", node.Name, Context.ClientId);

            if (rs is IPingResponse2 rs2)
                rs2.NewServer = !node.NewServer.IsNullOrEmpty() ? node.NewServer : node.Project?.NewServer;

            if (rs is MyPingResponse mrs)
            {
                // 服务端设置节点的同步时间周期时，客户端会覆盖掉；服务端未设置时，不要覆盖客户端的同步参数。
                // 节点级优先，未设置时沿用所属项目的统一配置，避免逐台节点配置
                var syncTime = node.SyncTime > 0 ? node.SyncTime : node.Project?.SyncTime ?? 0;
                if (syncTime > 0) mrs.SyncTime = syncTime;
            }

            // 令牌有效期检查，10分钟内到期的令牌，颁发新令牌，以获取业务的连续性。
            var (jwt, ex) = tokenService.DecodeToken(Token);
            var expiredToken = Context[ExpiredTokenKey] is true;
            if (jwt != null && (ex == null && jwt.Expire < DateTime.Now.AddMinutes(10) || expiredToken))
            {
                using var span = tracer?.NewSpan("RefreshNodeToken", new { node.Code, node.Name });

                var tm = tokenService.IssueToken(node.Code, Context.ClientId);
                rs.Token = tm.AccessToken;

                // 临时放行下用过期令牌换发新令牌是救援关键动作，写一条节点历史留痕；常规到期前续期不写，避免周期噪音
                if (expiredToken)
                    node.WriteHistory(HistoryAction.RefreshToken, true, L.TLog("Token has expired.") + $" oldExpire={jwt.Expire:yyyy-MM-dd HH:mm:ss}; temporaryAccess=true", UserHost);
            }

            //if (!node.Version.IsNullOrEmpty() && Version.TryParse(node.Version, out var ver))
            //{
            //    // 拉取命令
            //    if (ver.Build >= 2023 && ver.Revision >= 107)
            //        rs.Commands = nodeService.AcquireCommands(node.ID);
            //}
        }

        return rs;
    }

    /// <summary>判断令牌是否为签名有效但已过期的访问令牌。仅在临时放行续期时使用，防止凭伪造或刷新令牌换发访问令牌</summary>
    /// <param name="node">令牌主体对应的节点</param>
    /// <param name="token">请求携带的令牌</param>
    /// <param name="jwt">已解析的令牌对象</param>
    /// <returns>令牌确已过期、签名有效且可换发访问令牌时返回 true</returns>
    private Boolean IsExpiredAccessToken(Node node, String token, JwtBuilder jwt)
    {
        if (node == null || token.IsNullOrEmpty() || jwt == null) return false;
        if (!node.Code.EqualIgnoreCase(jwt.Subject)) return false;
        if (jwt.Expire >= DateTime.Now) return false;
        if (jwt.NotBefore.Year > 2000 && jwt.NotBefore > DateTime.Now) return false;
        if ("refresh".EqualIgnoreCase(jwt["kind"] + "")) return false;

        // 令牌配置形如 HS256:secret。算法必须与配置一致，防止算法降级
        var ss = (setting.TokenSecret + "").Split(':', 2);
        if (ss.Length < 2 || ss[0].IsNullOrEmpty() || ss[1].IsNullOrEmpty()) return false;
        var alg = ss[0].Trim();
        if (alg.IsNullOrEmpty() || !alg.EqualIgnoreCase(jwt.TokenAlgorithm ?? "")) return false;

        var ts = token.Split('.');
        if (ts.Length != 3) return false;

        Byte[] sig;
        try
        {
            sig = ts[2].ToBase64();
        }
        catch (FormatException)
        {
            return false;
        }

        var data = $"{ts[0]}.{ts[1]}".GetBytes();
        var secret = ss[1];
        try
        {
            return alg.ToUpperInvariant() switch
            {
                "HS256" => CryptographicOperations.FixedTimeEquals(data.SHA256(secret.GetBytes()), sig),
                "HS384" => CryptographicOperations.FixedTimeEquals(data.SHA384(secret.GetBytes()), sig),
                "HS512" => CryptographicOperations.FixedTimeEquals(data.SHA512(secret.GetBytes()), sig),
                "RS256" => RSAHelper.VerifySha256(data, secret, sig),
                "RS384" => RSAHelper.VerifySha384(data, secret, sig),
                "RS512" => RSAHelper.VerifySha512(data, secret, sig),
                _ => false,
            };
        }
        catch (Exception)
        {
            return false;
        }
    }

    //[AllowAnonymous]
    //[HttpGet(nameof(Ping))]
    //public PingResponse Ping() => new() { Time = 0, ServerTime = DateTime.UtcNow.ToLong(), };
    #endregion

    #region 升级更新
    /// <summary>升级检查</summary>
    /// <param name="channel">更新通道。兼容旧版本客户端，允许为空，默认Release</param>
    /// <param name="version">指定版本。控制台手工升级时传递，为空时按策略自动匹配</param>
    /// <returns></returns>
    [HttpGet(nameof(Upgrade))]
    [HttpPost(nameof(Upgrade))]
    public IUpgradeInfo? Upgrade(String? channel, String? version)
    {
        var node = Context.Device as Node;

        // 基础路径
        var uri = Request.GetRawUrl().ToString();
        var p = uri.IndexOf('/', "https://".Length);
        if (p > 0) uri = uri[..p];

        var info = nodeService.Upgrade(Context, channel, version);
        if (info == null)
        {
            nodeService.CheckDotNet(node, new Uri(uri), UserHost);

            return null;
        }

        // 为了兼容旧版本客户端，这里必须把路径处理为绝对路径，并附加短时下载令牌（安全V-11）
        if (info != null && !info.Source.IsNullOrEmpty())
            info.Source = DownloadSourceHelper.Absolutize(info.Source, uri, SignDownload);

        return info!;
    }

    /// <summary>给下载地址附加短时令牌</summary>
    /// <param name="source">已补全的绝对地址</param>
    /// <returns>带令牌的地址</returns>
    private String SignDownload(String source) =>
        downloadTokenService.AppendToken(source, StarServerSetting.Current.AttachmentTokenExpire);

    /// <summary>引导安装。原生 Agent 获取 .NET 运行时与完整版 StarAgent 的安装包</summary>
    /// <remarks>原生 Agent 只做采集与指令响应；需要完整能力时调用本接口取包，自行下载安装后切换到 .NET 版。</remarks>
    /// <returns>引导安装信息；非原生 Agent 或服务端未维护安装包时返回null</returns>
    [HttpGet(nameof(Bootstrap))]
    [HttpPost(nameof(Bootstrap))]
    public BootstrapModel? Bootstrap()
    {
        var node = Context.Device as Node;
        var info = nodeService.GetBootstrap(node);
        if (info == null) return null;

        // 基础路径
        var uri = Request.GetRawUrl().ToString();
        var p = uri.IndexOf('/', "https://".Length);
        if (p > 0) uri = uri[..p];

        info.Server = uri;
        info.Runtime = Absolutize(info.Runtime, uri);
        info.Agent = Absolutize(info.Agent, uri);

        return info;
    }

    /// <summary>把安装包相对路径补全为绝对地址，并附加短时下载令牌</summary>
    /// <param name="pkg">安装包</param>
    /// <param name="baseUri">服务端基础地址</param>
    /// <returns>补全后的安装包</returns>
    private BootstrapPackage? Absolutize(BootstrapPackage? pkg, String baseUri)
    {
        if (pkg == null) return pkg;

        // 安全V-11：安装包下载URL附带短时令牌
        pkg.Source = DownloadSourceHelper.Absolutize(pkg.Source, baseUri, SignDownload);

        return pkg;
    }
    #endregion

    #region 事件上报
    /// <summary>批量上报事件</summary>
    /// <param name="events">事件集合</param>
    /// <returns></returns>
    [ApiFilter]
    [HttpPost(nameof(PostEvents))]
    public Int32 PostEvents(EventModel[] events) => nodeService.PostEvents(Context, events);
    #endregion

    #region 下行通知
    /// <summary>下行通知。通知节点更新、安装和启停应用等</summary>
    /// <returns></returns>
    [HttpGet("/node/notify")]
    public async Task Notify()
    {
        if (HttpContext.WebSockets.IsWebSocketRequest)
        {
            using var socket = await HttpContext.WebSockets.AcceptWebSocketAsync();

            await HandleNotify(Context, socket, HttpContext.RequestAborted);
        }
        else
        {
            HttpContext.Response.StatusCode = 400;
        }
    }

    private async Task HandleNotify(DeviceContext context, WebSocket socket, CancellationToken cancellationToken)
    {
        var node = context.Device as Node;

        // BaseController.OnAuthorize 中已通过 deviceService.GetOnline 设置 Context.Online，
        // WebSocket 升级请求也走 OnAuthorize，后续心跳消息可直接复用。

        using var span = tracer?.NewSpan("cmd:WsNode:Create", node.Code);
        span?.Detach(HttpContext.Request.Headers);
        try
        {
            using var session = new NodeCommandSession(socket)
            {
                Code = node.Code,
                Log = this,
                SetOnline = online => nodeService.SetOnline(Context, online),
                ServiceProvider = serviceProvider,
                Tracer = tracer,
            };
            sessionManager.Add(session);

            context["HttpContext"] = HttpContext;
            context["Span"] = span;

            await session.WaitAsync(context, cancellationToken);
        }
        catch (Exception ex)
        {
            // 这里不一定命中，因 WaitAsync 内部会提前结束span
            span?.SetError(ex, null);
            throw;
        }
    }

    /// <summary>向节点发送命令。通知节点更新、安装和启停应用等</summary>
    /// <param name="model"></param>
    /// <param name="token">应用令牌</param>
    /// <returns></returns>
    [AllowAnonymous]
    [HttpPost(nameof(SendCommand))]
    public Task<CommandReplyModel> SendCommand(CommandInModel model)
    {
        if (model.Code.IsNullOrEmpty()) throw new ArgumentNullException(nameof(model.Code), L.T("Node must be specified."));
        if (model.Command.IsNullOrEmpty()) throw new ArgumentNullException(nameof(model.Command));

        return nodeService.SendCommand(Context, model);
    }

    /// <summary>设备端响应服务调用</summary>
    /// <param name="model">服务</param>
    /// <returns></returns>
    [HttpPost(nameof(CommandReply))]
    public Int32 CommandReply(CommandReplyModel model) => nodeService.CommandReply(Context, model);
    #endregion
}