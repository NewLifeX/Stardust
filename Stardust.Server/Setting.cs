using System.ComponentModel;
using NewLife;
using NewLife.Configuration;
using NewLife.Remoting.Models;
using NewLife.Security;
using Stardust.Models;
using Stardust.Server.Services;
using XCode.Configuration;

namespace Stardust.Server;

/// <summary>数据清理模式</summary>
public enum ClearModes
{
    /// <summary>清空表。高效，不产生binlog日志，需要DDL权限</summary>
    [Description("清空表")]
    Truncate = 1,

    /// <summary>删除数据。效率较低，产生binlog日志，无需DDL权限</summary>
    [Description("删除数据")]
    Delete = 2,
}

/// <summary>首页概览展示模式</summary>
public enum HomeSummaryModes
{
    /// <summary>不展示。隐藏规模数据，只保留安装引导</summary>
    [Description("不展示")]
    Hidden = 1,

    /// <summary>量级。保留数量级（如 1,000+）足以体现规模，不泄露精确运营数据</summary>
    [Description("量级")]
    Magnitude = 2,

    /// <summary>精确。内网或自有部署可直接展示真实数量</summary>
    [Description("精确")]
    Exact = 3,
}

/// <summary>配置</summary>
[Config("StarServer")]
public class StarServerSetting : Config<StarServerSetting>, ITokenSetting
{
    /// <summary>默认忽略错误的埋点。旧版 SDK 在未安装或未启动星尘代理的机器上探测 rpc:Info 必然失败</summary>
    public const String DefaultIgnoreErrorItems = "rpc:Info";

    /// <summary>默认忽略的异常关键字。客户端提前断开、WebSocket 对端未完成关闭握手等传输层中断不是应用故障</summary>
    public const String DefaultIgnoreErrorKeywords = "BadHttpRequestException,Unexpected end of request content," +
        "The client disconnected,The request was aborted,Connection reset by peer," +
        "An existing connection was forcibly closed,Broken pipe," +
        "The remote party closed the WebSocket connection,The WebSocket connection was closed unexpectedly";

    #region 静态
    static StarServerSetting() => Provider = new DbConfigProvider { UserId = 0, Category = "StarServer" };
    #endregion

    #region 属性
    ///// <summary>调试开关。默认true</summary>
    //[Description("调试开关。默认true")]
    //public Boolean Debug { get; set; } = true;

    /// <summary>服务端口。默认6600</summary>
    [Description("Service port. Default 6600.")]
    public Int32 Port { get; set; } = 6600;

    /// <summary>默认语言。平台下发给客户端的默认语言，并作为无语言声明请求的界面兜底</summary>
    /// <remarks>
    /// 请求未携带语言时作为服务端界面与消息的兜底，并随登录/心跳下发给客户端；不改变服务端日志语言。
    /// 应用通道按 <c>AppKind</c> 决定是否下发，Desktop/Mobile/Frontend 前端不下发，Web 服务端按服务端处理；节点通道仍下发，由客户端开关忽略。
    /// 支持 zh-Hans、zh-Hant、en 等词表语言，无法识别的值回退核心配置。
    /// 平台与核心都未配置默认语言时下发 auto，新版客户端据此清除本机保存的平台语言并恢复系统语言。
    /// </remarks>
    [Description("Default language. Pushed to clients on login and heartbeat, e.g. zh-Hans or en; application channel skips Desktop/Mobile/Frontend kinds; empty uses the core configuration DefaultLanguage.")]
    public String DefaultLanguage { get; set; } = "";

    /// <summary>令牌密钥。用于生成JWT令牌的算法和密钥，如HS256:ABCD1234</summary>
    [Description("Token secret. Algorithm and secret used to generate JWT tokens, e.g. HS256:ABCD1234")]
    public String TokenSecret { get; set; }

    /// <summary>令牌有效期。默认2*3600秒</summary>
    [Description("Token validity period. Default 2*3600 seconds.")]
    public Int32 TokenExpire { get; set; } = 2 * 3600;

    /// <summary>允许令牌校验失败的节点继续访问心跳和升级接口。用于临时救援无法自动重新登录的旧版 StarAgent，默认false，救回后关闭</summary>
    [Description("Allow nodes whose token validation failed to access heartbeat and upgrade endpoints. Enable temporarily to rescue legacy agents that cannot re-login, then turn it off; default false.")]
    public Boolean AllowAnonymousNodeAccess { get; set; } = false;

    /// <summary>会话超时。默认600秒</summary>
    [Description("Session timeout. Default 600 seconds")]
    public Int32 SessionTimeout { get; set; } = 600;

    /// <summary>盐值偏差时间。客户端登录时使用当前时间加盐，如果跟服务端时间差距过大，将会导致密钥验证失败，默认600秒</summary>
    [Description("Salt deviation time. Clients use the current time as salt when logging in; too large a clock difference from the server causes key verification to fail; default 600 seconds")]
    public Int32 SaltTime { get; set; } = 600;

    /// <summary>自动注册。允许节点客户端自动注册，默认true</summary>
    [Description("Auto-register. Allow node clients to register automatically, default true")]
    public Boolean AutoRegister { get; set; } = true;

    /// <summary>应用自动注册。允许应用客户端自动注册，默认true</summary>
    [Description("Application auto-registration. Allow app clients to register automatically; default true")]
    public Boolean AppAutoRegister { get; set; } = true;

    /// <summary>默认重注册模式。应用“重注册模式=默认”时统一采用该策略，默认开放；可在应用里显式覆盖，全局设为关闭即可整体收紧</summary>
    [Description("Default re-registration mode for applications that follow the global setting: open, trusted access, temporary, or off. Default open.")]
    public ReRegisterModes ReRegister { get; set; } = ReRegisterModes.Open;

    /// <summary>准入白名单。若指定，仅允许符合IP条件的节点进行注册，多个逗号隔开，支持*模糊匹配</summary>
    [Description("Admission whitelist. If specified, only nodes matching the IP conditions may register; separate multiple entries with commas; supports * wildcard matching")]
    public String WhiteIP { get; set; } = "";

    /// <summary>节点编码公式。选择NodeInfo哪些硬件信息来计算节点编码，支持Crc/Crc16/MD5/MD5_16，默认Crc({ProductCode}@{UUID}@{DiskID}@{Macs})</summary>
    [Description("Node code formula. Selects which hardware information in NodeInfo is used to compute the node code. Supports Crc/Crc16/MD5/MD5_16, default Crc({ProductCode}@{UUID}@{DiskID}@{Macs})")]
    public String NodeCodeFormula { get; set; } = "Crc({ProductCode}@{UUID}@{DiskID}@{Macs})";

    /// <summary>节点编码辨识度。UUID+Guid+SerialNumber+DiskId+MAC，只要其中几个相同，就认为是同一个节点，默认2</summary>
    [Description("Node code identification threshold. UUID+Guid+SerialNumber+DiskId+MAC; if several of them match, the node is considered the same, default 2")]
    public Int32 NodeCodeLevel { get; set; } = 2;

    /// <summary>监控流统计周期。默认5秒。处理内存队列计算分钟级统计，调小提高实时性但增加CPU占用，调大降低CPU但增加告警延迟</summary>
    [Description("Monitoring stream statistics period. Default 5 seconds. Processes the in-memory queue to compute minute-level statistics; smaller values improve real-time responsiveness but increase CPU usage, while larger values reduce CPU usage but increase alert latency")]
    public Int32 MonitorFlowPeriod { get; set; } = 5;

    /// <summary>监控批统计周期。默认30秒。从数据库聚合修正数据，调小提高修正速度但增加IO压力，调大降低压力但延迟修正</summary>
    [Description("Monitoring batch statistics period. Default 30 seconds. Corrects data by aggregating from the database; smaller values speed up correction but increase IO pressure, larger values reduce pressure but delay correction")]
    public Int32 MonitorBatchPeriod { get; set; } = 30;

    /// <summary>监控落盘周期。默认300秒。统计延迟队列批量提交周期，告警读取内存实时值不受影响，调大显著降低数据库UPDATE压力</summary>
    [Description("Monitoring flush period. Default 300 seconds. Batch commit period for the statistics delay queue; alerts read real-time in-memory values and are unaffected. Larger values significantly reduce database UPDATE pressure")]
    public Int32 MonitorSavePeriod { get; set; } = 300;

    /// <summary>监控巡检周期。默认600秒。非热门应用按周期重算小时/日统计，替代每个批周期的全量重算，降低写放大</summary>
    [Description("Monitoring inspection period. Default 600 seconds. Recalculates hourly/daily statistics for non-hot applications on a periodic basis instead of full recalculation in each batch cycle, reducing write amplification")]
    public Int32 MonitorPatrolPeriod { get; set; } = 600;

    /// <summary>监控告警周期。默认30秒</summary>
    [Description("Monitoring alert period. Default 30 seconds")]
    public Int32 AlarmPeriod { get; set; } = 30;

    ///// <summary>服务端地址。用于下载更新包</summary>
    //[Description("服务端地址。用于下载更新包")]
    //public String ServerUrl { get; set; } = "";

    /// <summary>控制台地址。用于监控告警地址</summary>
    [Description("Console address. Used for monitoring alert addresses")]
    public String WebUrl { get; set; } = "";

    /// <summary>数据保留时间。采样明细及分钟级统计数据，默认3天</summary>
    [Description("Data retention period. Sampled details and minute-level statistics; default 3 days.")]
    public Int32 DataRetention { get; set; } = 3;

    /// <summary>中等颗粒数据保留时间。性能数据及小时级统计数据，默认30天</summary>
    [Description("Medium-granularity data retention. Performance data and hourly statistics, default 30 days")]
    public Int32 DataRetention2 { get; set; } = 30;

    /// <summary>大颗粒数据保留时间。历史数据及每日统计数据，默认300天</summary>
    [Description("Retention period for coarse-grained data. Historical data and daily statistics, default 300 days.")]
    public Int32 DataRetention3 { get; set; } = 300;

    /// <summary>数据清理模式。支持高效Truncate，或者无需DDL的Delete，默认Truncate</summary>
    [Description("Data cleanup mode. Supports efficient Truncate or Delete without DDL. Default Truncate.")]
    public ClearModes ClearMode { get; set; } = ClearModes.Truncate;

    /// <summary>性能采样目标实例数。在线实例超过该值时按 ClientId 稳定哈希采样，默认1000</summary>
    [Description("Performance sampling target. When online instances exceed this value, samples are selected by stable ClientId hash; default 1000.")]
    public Int32 MeterSampleTarget { get; set; } = 1000;

    /// <summary>上传目录。存放升级包，需要跟StarWeb配置为同一个目录，默认../Uploads</summary>
    [Description("Upload directory. Stores upgrade packages and must be the same directory configured for StarWeb. Default ../Uploads.")]
    public String UploadPath { get; set; } = "../Uploads";

    /// <summary>上传包最大大小。仅作用于 Deploy/UploadBuildFile 接口允许的最大请求体字节数，默认100000000（100MB），0表示使用Kestrel默认限制，最大不超过1GB</summary>
    [Description("Maximum upload package size. Applies only to the maximum allowed request body bytes for the Deploy/UploadBuildFile endpoint; default 100000000 (100MB), 0 means use the Kestrel default limit, max 1GB.")]
    public Int64 MaxUploadSize { get; set; } = 100000000;

    /// <summary>流水线队列开关。开启后由后台服务按流水线串行派发排队运行；关闭后仅创建排队记录不自动派发，默认true</summary>
    [Description("Enable the pipeline queue. When enabled, a background service dispatches queued runs one at a time per pipeline; when disabled, runs stay pending. Default true.")]
    public Boolean PipelineQueueEnabled { get; set; } = true;

    /// <summary>流水线队列长度。同一流水线允许排队的最大运行数，0表示不限制，默认20</summary>
    [Description("Maximum queued runs per pipeline; 0 means unlimited. Default 20.")]
    public Int32 PipelineQueueLength { get; set; } = 20;

    /// <summary>流水线排队超时。运行停留排队状态的超时时间，单位秒，默认3600；小于等于0表示不检查</summary>
    [Description("Pipeline queue timeout in seconds; default 3600. 0 or less disables the check.")]
    public Int32 PipelineQueueTimeout { get; set; } = 3600;

    /// <summary>流水线构建超时。运行停留编译阶段的超时时间，单位秒，默认4200（编译命令超时3600秒加600秒余量）；小于等于0表示不检查</summary>
    [Description("Pipeline build timeout in seconds; default 4200 (3600s command timeout plus 600s grace). 0 or less disables the check.")]
    public Int32 PipelineBuildTimeout { get; set; } = 4200;

    /// <summary>流水线部署超时。运行停留部署阶段的超时时间，单位秒，默认1800；小于等于0表示不检查</summary>
    [Description("Pipeline deploy timeout in seconds; default 1800. 0 or less disables the check.")]
    public Int32 PipelineDeployTimeout { get; set; } = 1800;

    /// <summary>文件缓存目录。存放数据库驱动等缓存文件，为空时不启用，默认../FileCache</summary>
    [Description("File cache directory. Stores cache files such as database drivers; disabled when empty; default ../FileCache")]
    public String FileCache { get; set; } = "../FileCache";

    /// <summary>文件缓存白名单。若指定，仅允许符合条件的IP来源访问文件缓存，多个逗号隔开，支持*模糊匹配</summary>
    [Description("File cache whitelist. If specified, only matching IP sources can access the file cache; separate multiple entries with commas; supports * wildcards")]
    public String FileCacheWhiteIP { get; set; } = "";

    /// <summary>文件存储提供服务。是否响应其他节点的文件下载请求，默认true</summary>
    [Description("File storage serving. Whether to respond to file download requests from other nodes. Default true.")]
    public Boolean FileStorageProvide { get; set; } = true;

    /// <summary>文件存储拉取文件。是否主动拉取其他节点发布的新文件，默认false</summary>
    [Description("File storage pull. Whether to actively pull new files published by other nodes. Default false.")]
    public Boolean FileStorageFetch { get; set; } = false;

    /// <summary>上级服务器。同步向上级汇报数据</summary>
    [Description("Upstream server. Reports data synchronously to the upstream server.")]
    public String UplinkServer { get; set; }

    /// <summary>固定城市。默认自动根据IP计算所在城市，开启后不再自动计算，改为人工设置</summary>
    [Description("Fixed city. By default, the city is calculated automatically from the IP. When enabled, automatic calculation stops and the city is set manually")]
    public Boolean FixedCity { get; set; }

    /// <summary>调用链允许匿名。允许未登录用户访问/trace调用链页面，仅限内网或公开演示部署；监控数据含请求参数、异常堆栈与客户端IP，默认false</summary>
    [Description("Allow anonymous trace access. Allow unauthenticated users to access the /trace page; intended only for intranet or public demo deployments. Monitoring data includes request parameters, exception stacks and client IPs. Default false.")]
    public Boolean TraceAnonymous { get; set; } = false;

    /// <summary>调用链分享有效期。登录用户生成分享链接的有效期，单位分钟，默认1440（24小时）；小于等于0表示长期有效</summary>
    [Description("Trace share link validity in minutes for signed-in users; default 1440 (24 hours); 0 or less means permanent.")]
    public Int32 TraceShareExpire { get; set; } = 1440;

    /// <summary>调用链分享密钥。签名分享链接的HMAC密钥，为空时自动生成并持久化；轮换该密钥将使全部分享链接失效</summary>
    [Description("Trace share secret. HMAC secret used to sign share links; auto-generated and persisted when empty. Rotating it invalidates all share links.")]
    public String TraceShareSecret { get; set; }

    /// <summary>dotNet同步周期。从官网抓取.NET运行时安装包信息，0表示禁用，单位秒，默认43200（12小时）</summary>
    [Description("dotNet sync interval. Fetch .NET runtime installer info from the official site, 0 disables, unit: seconds, default 43200 (12 hours)")]
    public Int32 DotNetSyncPeriod { get; set; } = 43200;

    /// <summary>dotNet同步地址。抓取.NET运行时版本的官方API地址，支持{major}占位符</summary>
    [Description("dotNet sync URL. Official API URL for fetching .NET runtime versions, supports the {major} placeholder")]
    public String DotNetSyncUrl { get; set; } = "https://dotnetcli.blob.core.windows.net/dotnet/release-metadata/{major}.0/releases.json";

    /// <summary>星尘资源下载基础地址。StarAgent安装包/一键脚本等资源的基础URL，.NET运行时脚本位于其同级dotnet/目录，默认官方地址</summary>
    [Description("Stardust resource download base address. Base URL for StarAgent installers/scripts; defaults to the official address")]
    public String AgentDownloadBaseUrl { get; set; } = "https://x.newlifex.com/star/";

    /// <summary>安装引导服务端地址。安装页面与安装脚本告诉 StarAgent 连接的服务端地址，如 https://star.example.com:6600；为空时取请求地址</summary>
    /// <remarks>反向代理或端口映射导致外部地址与请求地址不一致时必须显式配置</remarks>
    [Description("Agent server address used by the install page and install scripts, e.g. https://star.example.com:6600. Empty means the request address.")]
    public String AgentServerUrl { get; set; } = "";

    /// <summary>启用安装引导页。启用后根路径返回安装引导页面，默认true</summary>
    [Description("Enable the install guide page at the root path. Default true.")]
    public Boolean EnableInstallPage { get; set; } = true;

    /// <summary>首页概览展示模式。默认量级，公网部署只显示数量级而不泄露精确运营数据</summary>
    [Description("Home summary display mode. Magnitude hides exact figures, Exact shows real numbers, Hidden hides the summary.")]
    public HomeSummaryModes HomeSummaryMode { get; set; } = HomeSummaryModes.Magnitude;

    /// <summary>首页显示一键安装命令。关闭后隐藏命令，/install.sh 与 /install.ps1 返回 404；不影响节点内部引导安装</summary>
    [Description("Show the one-click install command on the homepage. When disabled, /install.sh and /install.ps1 return 404. Internal node bootstrap is not affected.")]
    public Boolean HomeShowInstallCommand { get; set; } = true;

    /// <summary>首页显示 StarAgent 安装包列表。关闭后隐藏列表；一键安装也关闭时，直接下载入口一并禁用</summary>
    [Description("Show StarAgent installer packages on the homepage. When disabled, the list is hidden and direct downloads are disabled when the one-click install command is also off.")]
    public Boolean HomeShowAgentPackages { get; set; } = true;

    /// <summary>首页显示原生 Agent 安装包列表。关闭后隐藏列表并禁用原生包下载入口</summary>
    [Description("Show native Agent packages on the homepage. When disabled, the list is hidden and native package downloads are disabled.")]
    public Boolean HomeShowNativePackages { get; set; } = true;

    /// <summary>首页显示 .NET 运行时列表。关闭后隐藏列表；一键安装也关闭时，运行时下载入口一并禁用</summary>
    [Description("Show .NET runtime packages on the homepage. When disabled, the list is hidden and runtime downloads are disabled when the one-click install command is also off.")]
    public Boolean HomeShowRuntimes { get; set; } = true;

    /// <summary>首页显示公共镜像兜底。关闭后隐藏镜像列表；不影响一键安装脚本使用镜像</summary>
    [Description("Show the public mirror fallback on the homepage. When disabled, the mirror list is hidden; install scripts may still use the mirror.")]
    public Boolean HomeShowMirror { get; set; } = true;

    /// <summary>首页显示管理控制台入口</summary>
    [Description("Show the management console link on the homepage.")]
    public Boolean HomeShowConsoleLink { get; set; } = true;

    /// <summary>首页显示服务端地址、版本与运行时间</summary>
    [Description("Show the server address, version and uptime on the homepage.")]
    public Boolean HomeShowServerInfo { get; set; } = true;

    /// <summary>首页安装包下载限流。每IP每分钟允许的下载签发次数和实际文件下载次数，0表示关闭，默认10</summary>
    [Description("Homepage install package download limit per IP per minute for redirect issuance and actual file downloads; 0 disables, default 10.")]
    public Int32 HomeDownloadLimit { get; set; } = 10;

    ///// <summary>新服务器。节点自动迁移到新的服务器地址</summary>
    //[Description("新服务器。节点自动迁移到新的服务器地址")]
    //public String NewServer { get; set; }

    /// <summary>可控节点为空时放行。AllowControlNodes为空时是否允许操作，默认false（安全模式，需显式配置可控节点）。内部环境可设为true以兼容旧数据</summary>
    [Description("Allow when controllable nodes are empty. Whether operations are allowed when AllowControlNodes is empty, default false (secure mode, controllable nodes must be configured explicitly). Internal environments can set it to true for compatibility with legacy data")]
    public Boolean AllowControlNodesWhenEmpty { get; set; }

    /// <summary>启用MCP服务。默认关闭，启用后暴露 POST /mcp 端点供 LLM/智能体调用</summary>
    [Description("Enable the MCP service. Disabled by default; when enabled, exposes the POST /mcp endpoint for LLM/agent calls.")]
    public Boolean EnableMcp { get; set; } = false;

    /// <summary>MCP动作集。逗号分隔的模块名（node/app/config/deploy/gateway/monitor/system），*表示全部启用</summary>
    [Description("MCP action set. Comma-separated module names (node/app/config/deploy/gateway/monitor/system), * means all enabled")]
    public String McpActionSet { get; set; } = "*";

    /// <summary>启用AI对话。开启后，已登录应用可调用 /v1/chat/completions 获取大模型回复，默认关闭</summary>
    [Category("AI对话")]
    [Description("Enable the AI chat endpoint. When enabled, signed-in applications may call /v1/chat/completions with their sign-in token as the api_key. Default false.")]
    public Boolean EnableAI { get; set; }

    /// <summary>AI对话地址。OpenAI兼容端点，可填基础地址、以/v1结尾的地址或完整的chat/completions地址，如 https://ai.newlifex.com</summary>
    [Category("AI对话")]
    [Description("AI chat endpoint. OpenAI-compatible base URL, a URL ending with /v1, or the full chat/completions URL, e.g. https://ai.newlifex.com")]
    public String AIUrl { get; set; } = "";

    /// <summary>AI访问密钥。作为Bearer令牌发给上游，星语网关使用 sk- 开头的密钥；留空表示上游不需要鉴权</summary>
    [Category("AI对话")]
    [Description("AI access key. Sent to the upstream as a Bearer token; StarChat gateway uses a sk- key. Empty means no authentication.")]
    public String AIKey { get; set; } = "";

    /// <summary>AI允许模型清单。逗号分隔，首个为默认模型；请求未指定模型时使用默认模型，指定时必须在清单内</summary>
    [Category("AI对话")]
    [Description("Allowed AI models, comma separated. The first entry is the default model used when the request omits one; any explicitly requested model must be in the list.")]
    public String AIModels { get; set; } = "";

    /// <summary>AI默认系统提示词。请求未带系统提示词时追加到平台上下文之后，用于约束下游应用共用的大模型行为</summary>
    [Category("AI对话")]
    [Description("Default AI system prompt appended to the platform context when the request carries no system message, to constrain the shared model behavior.")]
    public String AISystemPrompt { get; set; } = "";

    /// <summary>敏感配置 key 关键词列表。配置项 key 名包含任一关键词（大小写不敏感）→ 视为敏感项，值一律返回 ***。逗号分隔。通用敏感配置，配置中心、MCP、审计等所有敏感值出口共用。</summary>
    [Description("Sensitive config key keywords. Comma-separated; a key containing any keyword (case-insensitive) is treated as sensitive and its value is masked as ***. Shared by all sensitive-value outputs, not specific to MCP.")]
    public String SensitiveKeywords { get; set; } = "db,database,redis,mysql,mssql,connectionstring,password,passwd,secret,token,apikey,access_key";

    /// <summary>限流路径前缀。逗号分隔，命中则按IP限流，默认登录/令牌等认证接口</summary>
    [Description("Rate limit path prefixes. Comma-separated; matching paths are rate-limited by IP; defaults to authentication endpoints such as login/token")]
    public String RateLimitPaths { get; set; } = "/App/Login,/Node/Login,/OAuth/Token,/App/Register";

    /// <summary>忽略错误的埋点。逗号分隔，支持*通配；命中埋点的错误数不计入应用错误率和告警。默认忽略旧版客户端的本地代理探测 rpc:Info，该探测在未启动本地代理时必然失败</summary>
    [Description("Error-ignored trace items. Comma-separated, supports * wildcard; errors of matching items are excluded from application error rate and alarms. Defaults to rpc:Info, the local agent probe of legacy clients which always fails when no local agent is running")]
    public String IgnoreErrorItems { get; set; } = DefaultIgnoreErrorItems;

    /// <summary>忽略的异常关键字。逗号分隔，命中即视为传输层中断（客户端提前断开等），不计入应用错误率。为空时使用默认规则</summary>
    [Description("Ignored error keywords. Comma-separated; matching errors are treated as transport-level aborts (e.g. client disconnected) and excluded from the application error rate. Empty uses defaults")]
    public String IgnoreErrorKeywords { get; set; } = DefaultIgnoreErrorKeywords;

    /// <summary>限流次数。每IP每分钟允许访问次数，默认60</summary>
    [Description("Rate limit count. Number of requests allowed per IP per minute; default 60")]
    public Int32 RateLimitTimes { get; set; } = 60;

    /// <summary>允许匿名埋点上报。多级级联（下级StarServer转发）或未配置密钥的极简SDK需要，默认false（安全）</summary>
    [Description("Allow anonymous telemetry reporting. Required for multi-level cascading or minimal SDK; default false (secure)")]
    public Boolean AnonymousReport { get; set; }

    /// <summary>CORS允许的来源。逗号分隔，为空时允许任意来源（默认兼容），指定后仅允许白名单来源跨域访问（安全V-15）</summary>
    [Description("CORS allowed origins. Comma-separated; empty allows any origin; when specified, only whitelisted origins may cross-origin")]
    public String CorsOrigins { get; set; }

    /// <summary>浏览器埋点令牌密钥。签名短期令牌的HMAC密钥，为空时自动生成并持久化；多实例部署需配置同一密钥，轮换后存量令牌立即失效（最长10分钟自动恢复）</summary>
    [Description("Browser telemetry token secret. HMAC secret for signing short-lived browser tokens; auto-generated and persisted when empty. Multiple instances must share the same value.")]
    public String BrowserTokenSecret { get; set; }

    /// <summary>埋点中转报文上限。应用后端通过 Trace/ReportRelay 转发的请求体最大字节数，默认1048576（1MB）</summary>
    [Description("Maximum relayed telemetry payload size in bytes for Trace/ReportRelay; default 1048576 (1 MB)")]
    public Int32 RelayMaxBodySize { get; set; } = 1024 * 1024;

    /// <summary>附件下载鉴权。是否校验 /cube/file 附件下载身份/令牌（安全V-11），默认false兼容存量，开启后需配合下载令牌签发链路</summary>
    [Description("Attachment download authentication. Whether to verify the attachment download token for /cube/file. Default false.")]
    public Boolean ValidateAttachment { get; set; }

    /// <summary>免登录公开附件分类。逗号分隔，ValidateAttachment=true时生效，命中分类的附件可匿名下载</summary>
    [Description("Public attachment categories that require no login. Comma separated; matching items can be downloaded anonymously.")]
    public String PublicAttachmentCategories { get; set; }

    /// <summary>附件下载令牌有效期。秒，默认600</summary>
    [Description("Attachment download token validity. Seconds, default 600.")]
    public Int32 AttachmentTokenExpire { get; set; } = 600;

    /// <summary>中转节点。可访问外网的节点编码列表，逗号分隔，按顺序选择在线节点；留空即关闭资源中转</summary>
    [Description("Relay nodes. Comma-separated node codes that can access the Internet. Nodes are selected in order and take turns when online; empty disables relay")]
    public String RelayNodes { get; set; } = "";

    /// <summary>上游NuGet源。本平台与缓存都未收录的包按关键字回源上游并缓存，默认 nuget.org</summary>
    [Description("Upstream NuGet feed. Packages missing locally and in the cache are proxied from this feed; default nuget.org")]
    public String NuGetUpstream { get; set; } = "https://api.nuget.org/v3/index.json";

    /// <summary>上游缓存通配符。逗号或分号分隔多个，支持*与?，大小写不敏感，默认 NewLife.* 对应 NewLife 系列包；留空表示不缓存任何包</summary>
    [Description("Upstream package patterns to cache. Separated by comma or semicolon, supports * and ?, case-insensitive. Default NewLife.* covers NewLife packages; empty caches nothing.")]
    public String NuGetUpstreamPackages { get; set; } = "NewLife.*";
    #endregion

    #region 方法
    /// <summary>获取下发给客户端的默认语言。平台设置优先于核心配置</summary>
    /// <param name="defaultLanguage">核心配置默认语言</param>
    /// <returns>语言名称；平台与核心都未配置时返回 auto，通知客户端清除本机保存的平台语言</returns>
    public String? GetDefaultLanguage(String? defaultLanguage)
    {
        if (!DefaultLanguage.IsNullOrWhiteSpace())
            return StarLocalization.NormalizeCulture(DefaultLanguage) ?? defaultLanguage;

        // 平台未配置且核心也未配置时下发 auto，让新版客户端恢复系统语言；旧客户端忽略该值
        return defaultLanguage.IsNullOrEmpty() ? StarLocalization.AutoLanguage : defaultLanguage;
    }

    /// <summary>加载时触发</summary>
    protected override void OnLoaded()
    {
        if (TokenSecret.IsNullOrEmpty() || TokenSecret.Split(':').Length != 2) TokenSecret = $"HS256:{Rand.NextString(16)}";

        if (NodeCodeFormula.IsNullOrEmpty() || NodeCodeFormula == "Crc({UUID}@{MachineGuid}@{Macs})")
            NodeCodeFormula = "Crc({ProductCode}@{UUID}@{DiskID}@{Macs})";

        base.OnLoaded();
    }
    #endregion
}
