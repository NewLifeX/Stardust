# APM-18 浏览器埋点方案

> 所属子系统：**MONITOR 监控中心**（原 APM）
> 版本：v1.3 | 日期：2026-12-24
> 对应需求：浏览器 RUM 一行接入、跨服务链路关联、支持"直报星尘"与"应用后端中转"两条链路（[Issue #17](https://github.com/NewLifeX/Stardust/issues/17)）
> 相关文档：[APM-17 监控接入 API](MONITOR-17-监控接入API.md) | [MONITOR-26 前端埋点发布与魔方全皮肤接入](MONITOR-26-前端埋点发布与魔方全皮肤接入.md) | [SDK/JavaScript](../SDK/JavaScript/README.md)

---

## 0. 一分钟看懂

两条链路都支持，默认走直报；需要时切换为中转，只改一个 `mode`。

**直报（默认，推荐）**：

```
浏览器页面
  │ ① GET  /stardust/browser-config?appId=MyWeb    拿"怎么报"的配置（模式、地址、采样…）
  │ ② POST /stardust/browser-token  {appId}         拿"门禁卡"（bw_ 签名令牌，10 分钟有效）
  │ ③ POST /Trace/Report                           投递埋点（令牌走 Authorization 头）
  ▼
星尘服务端（监控中心）
```

**中转（应用后端转发）**：

```
浏览器页面
  │ ① GET  /stardust/browser-config?appId=MyWeb    读取平台采集策略（不含密钥）
  │ ② POST /stardust/collect                       投递到你自己的后端（可用 Cookie 会话鉴权）
  ▼
应用后端（持有 AppId + Secret）
  │ ③ POST /Trace/ReportRelay?Token=<应用令牌>     原样转发，可带 clientIp，并回传采集策略
  ▼
星尘服务端（强制归属到应用令牌对应的应用）
```

- **直报的数据发给谁**：星尘。埋点不经应用后端转发——后端故障时恰恰是最需要异常数据的时候。
- **中转的数据发给谁**：先到应用后端，再由它转发。适合 CSP 限制、星尘域名被广告拦截、或企业要求出站流量统一走自家后端的场景。
- **前端有什么凭据**：直报只有 10 分钟有效的 `bw_` 令牌，只能投递，不能读数据、不能调用其它接口；App Secret 永不出现在浏览器。中转模式前端不带星尘令牌，可用应用自身会话。
- **应用后端要不要改代码**：直报不要；中转需要加一个转发端点（.NET 用 `BrowserRelayClient` 约 5 行，并建议把星尘响应原样回给浏览器以刷新策略）。

安全边界一句话：前端埋点是**公开可写通道**，数据能当"信号"，不能当"审计证据"（详见 §3.3）。

---

## 1. 结论

浏览器埋点不需要照搬 Sentry/Datadog 的完整 RUM 能力。星尘已经具备页面加载、SPA 路由、JS/资源错误、fetch/XHR 自动埋点、`sendBeacon` 离页冲刷和 W3C `traceparent` 注入，缺的是：

1. **一行接入**：一个 `<script>` 标签自动初始化，不写 `createTracer().start()`。
2. **服务端可控配置**：固定配置端点与令牌响应携带平台应用跟踪器里的采集策略；正常/异常按固定条数在采集端裁剪，不传 0~1 采样率。
3. **公开写入凭据**：短期签名 Token，前端永远不出现 App Secret。
4. **页面级链路**：后端渲染 HTML 时注入 `traceparent`，让 `page:load` 与后端请求处于同一条链路。
5. **两条接入链路**：默认浏览器直报星尘；受 CSP、广告拦截或企业出网策略限制时，可切换为应用后端中转，二者共用同一套埋点与安全模型。

推荐的最小方案：**一个 loader 脚本 + 应用标识与星尘地址 + 固定配置/令牌端点 + 短期签名 Token + 中转模式 + W3C `traceparent`**，其余能力（Web Vitals、Session Replay、OTLP）后置。

### 1.1 直报与中转如何取舍

两种链路都支持，默认直报。"浏览器 → 自己的后端 → 星尘"能复用登录态、统一出站，也能绕开浏览器对上报域的拦截，代价是把监控绑到了业务后端的可用性上。简化后的中转仍从星尘固定端点加载脚本与读取公开采集策略，不再由宿主提供脚本或路径配置；若必须隐藏星尘域名，应由网关或反向代理统一遮蔽。

| 维度 | 直报星尘（默认） | 经应用后端转发（中转） |
|------|-----------------|------------------------|
| 可用性 | 后端故障不影响采集 | 后端故障时，最需要的后端异常恰好全部丢失 |
| 密钥 | 前端无 secret，由星尘签发短期令牌 | 前端不带星尘令牌；后端持有应用 secret |
| 排障 | 少一跳，链路断点清晰 | 多一跳，需同时看后端转发日志 |
| 成本 | 无额外代码 | 每个业务后端加一个转发端点 |
| 适用 | 绝大多数公网/内网站点 | 上报域被广告拦截、企业要求 WEB 埋点经应用后端统一转发 |
| 同行 | Sentry/Datadog/New Relic/Elastic/Faro 默认直报 | Sentry `tunnel` 等作为可选透传，用于绕开拦截 |

**同域反代不等于"经应用后端"**：nginx 把 `/stardust/*` 转发给星尘的独立 upstream，不含业务代码；应用后端进程挂了，反代照常工作。它解决的是 CSP `connect-src` 与广告拦截，不会把监控绑到业务可用性上。反代必须指向星尘独立 upstream，不能落在应用后端的路由上。

> 架构决策：前端埋点默认浏览器直报星尘；支持应用后端中转作为可控降级，中转时由服务端强制归属 `AppId` 并保留真实客户端 IP。见《架构设计》关键决策表。

---

## 2. 同行怎么做

| 产品 | 接入方式 | 配置来源 | 前端凭据 | 默认自动埋点 | 浏览器 → 后端透传 | 加载策略 |
|------|----------|----------|----------|--------------|-------------------|----------|
| **Sentry** | Loader `<script>`、CDN bundle、npm `Sentry.init` | DSN + init；Loader 配置在 Sentry UI | DSN 公钥 | 错误、面包屑、会话；页面/路由/资源/Web Vitals 需 tracing 集成 | `sentry-trace` + `baggage`，可选 W3C `traceparent` | Loader 小、首错或空闲时懒加载完整 SDK；npm 可 tree-shaking |
| **Datadog RUM** | CDN `datadog-rum.js` + `DD_RUM.init`；npm | 内联 clientToken/applicationId/site | Client Token + Application ID | 会话、视图、资源、长任务、错误、用户操作、Core Web Vitals | Datadog 头 + W3C `traceparent`/`tracestate` | 单个 CDN bundle；推荐 async；npm bundle |
| **New Relic Browser** | 复制 `NREUM` snippet；npm `BrowserAgent`；APM 自动注入 | 内联 `NREUM.info`/`loader_config` | Browser License Key + App ID | 页面、AJAX、JS 错误、会话追踪、SPA、资源、Web Vitals | `newrelic` + `traceparent`/`tracestate`（同源默认） | CDN loader / npm loader / APM 注入 |
| **Grafana Faro** | `initializeFaro`；CDN IIFE；npm | 内联 collector URL、apiKey、app | `apiKey`（公开写入键） | 错误、Web Vitals、会话、视图、用户操作、性能、CSP、Console；fetch/XHR 需 tracing 包 | OTel W3C `traceparent`（TracingInstrumentation） | 核心包 + 独立 tracing 包；npm 可 tree-shaking |
| **OpenTelemetry JS** | 手动组装 `TracerProvider`、Propagator、Exporter、Instrumentations | 内联 endpoint/headers | OTLP endpoint + 自定义头 | 默认无；`getWebAutoInstrumentations()` 提供 document-load/fetch/XHR/user-interaction | W3C `traceparent` + baggage | 多包、需自行打包，接入成本最高 |
| **Elastic RUM** | UMD `<script>` + `elasticApm.init`；npm | 内联 serviceName/serverUrl；可选 centralConfig | 无前端 Token，靠 RUM intake + CORS | 页面、资源、XHR/fetch、SPA、点击、JS 错误、Core Web Vitals | W3C `traceparent`（同源默认） | 单 UMD（约 16 KiB gzip）或 npm |
| **Cloudflare / GA4** | snippet | 内联 site token / measurement ID | 公开站点标识 | 页面浏览、性能、Web Vitals | 无（分析工具，非链路追踪） | 单 snippet |

**共性规律**：

- **一行接入**是绝对主流：一个 script 标签或一个 `init` 调用。
- **公开凭据**：DSN、Client Token、Browser License Key、apiKey 都允许出现在前端，但只具备写入权限，并配合域名白名单/限流。
- **默认自动埋点**：页面、路由、错误、fetch/XHR 默认开启；Replay、Web Vitals、日志等可选项后置。
- **W3C `traceparent`** 正在成为跨端链路的标准，Sentry/Datadog/New Relic/Elastic 均支持或默认使用。
- **加载策略**：Sentry 用小 loader 懒加载完整 SDK；Datadog/Elastic 用单 bundle；OTel 由用户自行打包。

参考：
- Sentry Loader：https://docs.sentry.io/platforms/javascript/install/loader/
- Sentry distributed tracing：https://docs.sentry.io/platforms/javascript/tracing/distributed-tracing/
- Datadog RUM setup：https://docs.datadoghq.com/real_user_monitoring/application_monitoring/browser/setup/client/
- Datadog RUM & Traces：https://docs.datadoghq.com/tracing/other_telemetry/rum/
- New Relic browser install：https://docs.newrelic.com/docs/browser/browser-monitoring/installation/install-browser-monitoring-agent/
- Grafana Faro quick start：https://github.com/grafana/faro-web-sdk/blob/main/docs/sources/tutorials/quick-start-browser.md
- OpenTelemetry JS browser：https://opentelemetry.io/docs/languages/js/getting-started/browser/
- Elastic RUM install：https://www.elastic.co/docs/reference/apm/agents/rum-js/install-agent

---

## 3. 推荐方案

### 3.1 一行接入

静态站点或后端模板直接输出：

```html
<script src="https://star.example.com:6600/loader.js"
        data-stardust-app="MyWebApp"
        data-stardust-server="https://star.example.com:6600"
        defer></script>
```

只需要应用与星尘地址：loader 同目录加载 `browser.js`，配置与令牌端点固定推导为 `{server}/stardust/browser-config?appId={appId}`、`{server}/stardust/browser-token`。静态页面也可直接提供短期令牌：

```html
<script src="https://star.example.com:6600/loader.js"
        data-stardust-app="MyWebApp"
        data-stardust-server="https://star.example.com:6600"
        data-stardust-token-value="bw_xxxxxxxxxxxxxxxxxxxxxxxx"
        data-stardust-release="1.2.3"
        defer></script>
```

直接配置 Token 时可用 `data-stardust-expire="300"` 指定秒数，且优先于配置端点返回的令牌地址。SDK 仍保留 `configUrl`/`tokenUrl` 供非标准部署覆盖；标准接入与魔方宿主都不需要配置路径。`loader.js` 自动加载同目录 `browser.js`，读取配置并启动追踪器。npm 用户使用：

```js
import { bootstrap } from '@newlifex/stardust/browser';

await bootstrap({
  appId: 'MyWebApp',
  server: 'https://star.example.com:6600',
});
```

`bootstrap` 会拉取配置端点、合并本地配置、按配置端点解析相对 `tokenUrl` 并注入短期令牌提供者，然后启动追踪器；只传 `appId` 与 `server` 时自动使用固定地址。`init` 仍是同步入口，不消费 `configUrl`/`tokenUrl`。直接传 `tokenProvider` 时可用 `init`。`loader.js` 在 `defer`/`async` 下 `document.currentScript` 为空时，会按 `data-stardust-app`/`data-stardust-config`（兼容旧 `data-app-id`/`data-config-url`）定位自身脚本标签，不再假定最后一个 `<script>`。

### 3.2 配置端点（可选）

`GET /stardust/browser-config?appId={appId}` 返回同源、可缓存、无 secret 的连接配置与采集策略：

```json
{
  "appId": "MyWebApp",
  "server": "https://star.example.com:6600",
  "release": "1.2.3",
  "environment": "production",
  "tokenUrl": "/stardust/browser-token",
  "period": 60,
  "maxSamples": 1,
  "maxErrors": 10,
  "timeout": 5000,
  "maxTagLength": 1024,
  "requestTagLength": 1024,
  "maxBodySize": 1048576,
  "enableMeter": false,
  "excludes": ["/health", "vital:*"],
  "tracePropagationTargets": ["https://api.example.com"],
  "ignoreUrls": [],
  "disabled": []
}
```

- 配置端点失败时回退到 `data-stardust-*` 与默认值，不阻塞页面加载。
- `disabled` 是关闭开关列表（`page`/`route`/`error`/`resource`/`fetch`/`xhr`），不是必填的集成列表。
- 服务端响应带 `Cache-Control: public, max-age=300`；SDK 自身不把配置写入 `sessionStorage`/`localStorage`，依赖浏览器 HTTP 缓存最多复用约 5 分钟，页面刷新后按缓存策略重新请求。
- 星尘服务端已实现该端点（`GET /stardust/browser-config`，`BrowserController`）：有 `appId` 时校验应用存在且启用，未知应用返回错误码；响应带 `Cache-Control: public, max-age=300`，不含任何密钥，`server` 取当前请求的协议与主机，便于同源代理场景直接回连。
- `tokenUrl` 允许相对地址；SDK 按**配置端点地址**解析，因此直连跨域时指向星尘、同域反代时指向页面同源，两种拓扑无需改配置。
- 采集策略来自星尘平台的 `AppTracer`：`MaxSamples`（正常数，默认 1）、`MaxErrors`（异常数，默认 10）、`MaxTagLength`、`RequestTagLength`、`Excludes`（排除项）、`EnableMeter`、`Timeout`、`Period`；`maxBodySize` 来自服务端 `RelayMaxBodySize`（默认 1 MB）。所有值都在浏览器采集端生效，不是服务端收完再丢。
- SDK 消费 `appId`/`server`/`mode`/`reportUrl`/`tokenUrl`/`version`/`release`/`debug`/`ignoreUrls`/`disabled`/`enableWebVitals` 以及上述策略字段；配置端点返回的空值不会覆盖页面上的显式配置。`Excludes` 命中的埋点不进入样本，也不占用固定条数。

### 3.3 短期签名令牌（证书令牌）

**签发方是星尘服务端**（`BrowserController` + `BrowserTokenService`，均在 `Stardust.Server` 内），不是客户后端。浏览器直接按下面的契约取令牌：

```http
POST /stardust/browser-token
Origin: https://www.example.com
Content-Type: application/json

{ "appId": "MyWeb" }
```

```json
{
  "appId": "MyWeb",
  "token": "bw_xxxxxxxxxxxxxxxxxxxxxxxx",
  "expire": 600,
  "server": "https://star.example.com:6600",
  "maxSamples": 1,
  "maxErrors": 10,
  "maxTagLength": 1024,
  "requestTagLength": 1024,
  "maxBodySize": 1048576,
  "excludes": ["/health"]
}
```

令牌是**服务端签名的自包含凭据**（“证书令牌”），格式：

```
bw_{Base64Url(appId)}.{Base64Url(origin)}.{过期Unix秒}.{HMAC-SHA256 签名}
```

- 只被 `Trace/Report` 接受，不能当作应用令牌调用配置、部署等接口。
- 令牌响应同时携带该应用的采集策略，SDK 在首批采集前应用；令牌续期与上报响应都会刷新策略，平台调小条数时立即裁掉已暂存的超限样本。
- 默认 10 分钟过期；前端缓存于 `sessionStorage`，关标签页即失效。
- 绑定签发时的页面来源；上报来源不一致时令牌视为无效。
- 校验不依赖共享缓存，多实例无需 Redis；`BrowserTokenSecret` 需各实例一致。
- 兼容旧版随机令牌：不是签名结构的 `bw_` 令牌继续按缓存校验，自然过期后退出。

上报时优先使用 `Authorization: Bearer bw_xxx`，避免令牌进入 URL 访问日志；`sendBeacon` 无法加头，离页冲刷仍用 `?Token=`。

安全防线：

| 层 | 机制 | 挡住什么 |
|----|------|---------|
| 1 | 签名令牌不可伪造、不可延展，只被 `Trace/Report` 接受 | 被当作应用令牌调用其它受保护接口 |
| 2 | 默认 10 分钟过期，签名内含过期时间 | 长期窃用 |
| 3 | 申请必须带 `Origin`（缺失回退 `Referer`）并命中 `CorsOrigins`；应用须存在且启用 | 其它网站盗用应用名申请令牌 |
| 4 | 令牌绑定申请来源，上报来源不一致即失效 | 令牌被抄到其它站点使用 |
| 5 | 签发限流（应用 + IP，默认 300 次/有效期）与上报限流（应用 + IP，默认 600 次/分钟） | 令牌接口与公开写通道被刷 |
| 6 | 单次上报最多 100 个埋点项；应用还需通过 `WhiteIP` 校验 | 单请求塞入超大批量数据 |
| 7 | 令牌主体必须与上报 `AppId` 一致；应用禁用后申请与上报立即失效 | 拿 A 应用令牌向 B 应用灌数据 |

**残余风险（必须承认，与同行一致）**：

- 令牌是公开可写凭据。访客可从自己浏览器里抄走令牌，在 10 分钟内伪造该应用的埋点。Sentry 的 DSN、Datadog 的 clientToken 同样如此，因为写入通道必须匿名。
- `Origin` 与来源绑定挡不住 curl 等非浏览器客户端（可任意伪造），它只防"别的正常站点误用你的应用名"。
- 因此按限流、采样、数据保留期来控制影响面，而不是指望"防伪"；**前端埋点数据不能作为审计证据**。

服务端实现要点（`BrowserTokenService` + `BrowserController`）：

- 签名密钥 `StarServerSetting.BrowserTokenSecret`，为空时自动生成并持久化；多实例部署需配置同一密钥，轮换后存量令牌最多 10 分钟内自然失效。
- 来源校验取 `Origin`，缺失时回退 `Referer`；未配置 `CorsOrigins` 时放行任意来源（与 CORS 策略一致），配置后仅白名单来源可申请。**未配置是兼容期默认值，生产环境必须配置。**
- 签发限流与上报限流使用 `ICacheProvider`；多实例未共享 Redis 时按节点计数，精度下降但不会失效。
- `Trace/Report` 在令牌不是 JWT 时尝试按浏览器令牌校验，令牌主体必须与上报应用一致，防止冒名灌数据。
- CORS 策略显式允许 `GET`/`POST` 与任意请求头：跨域 JSON POST 与 `Authorization` 头都会触发预检。
- 令牌与埋点报文必须走 HTTPS。直连或反代都应启用 TLS，否则令牌与页面数据会在链路上明文暴露。

### 3.4 链路关联

后端渲染 HTML 时注入：

```html
<meta name="traceparent" content="00-<32hex-trace-id>-<16hex-span-id>-01">
```

浏览器解析后，用该 TraceId/ParentId 创建 `page:load` Span；fetch/XHR 继续注入当前 Span 的 `traceparent`，后端 `TracerMiddleware` 用 `NewServerSpan` 接续链路。这样可得到 **浏览器 → 后端 → 数据库/Redis** 的完整链路。

规则：

- 不覆盖业务已显式设置的 `traceparent`。
- 默认只对同源和显式配置的第一方 API 注入，避免把链路头泄露给第三方。
- 未采样时发送 `00` 标志，交给后端按父级采样决定。

### 3.5 默认自动埋点与开关

保持现有默认，全部由 `autoInstrument: true` 开启：

| 能力 | 行为 |
|------|------|
| fetch/XHR | 以去掉查询串与 fragment 的完整 URL 为名称（如 `https://api.example.com/api/users`），方法与完整 URL 进样本标签 `method=GET;url=...`；记录出站耗时、状态码/异常并注入 `traceparent` |
| 页面加载 | `page:load`，Navigation Timing 作为 Tag |
| SPA 路由 | `page:view <path>` |
| JS 错误 | `error:js`，含未处理 Promise 与 `captureException` |
| 资源错误 | `error:resource` |
| Web Vitals | 离页时汇总 LCP/CLS/INP/FCP/TTFB 为 `vital:*`，标签含 `value` 与 `rating` |
| 离页冲刷 | `sendBeacon`，回退 `fetch keepalive` |

**命名与分类契约：** 名称的 URL 协议或第一个冒号前的前缀决定埋点种类，名称不再以 `GET`/`POST` 开头。HTTP(S) 名称直接使用完整 URL，服务端 `TraceItem.GetKind` 将 `http://`、`https://` 归类为 `http`；页面、错误与性能事件使用 `page:`、`error:`、`vital:` 前缀，`GetKind` 取首段作为种类。请求方法只放在样本标签里；同一 URL 的不同方法聚合到同一埋点项，样本标签保留方法差异供定位。旧版 SDK 的 `GET /api/users`、`page.load`、`page.view <path>`、`js.error`、`resource.error`、`web.vital.*` 仅存在于存量数据，服务端不改写历史名称；SDK 的 `excludes` 同时匹配新名称与对应旧名称，平台中写死旧名称的跟踪项规则仍需单独迁移。应用日统计把未归入 `api`/`http`/`db`/`mq`/`redis` 的语义类型统一计入 `Others`；调用链关系图将 `page`、`error`、`vital` 及自定义语义类型显示为独立节点分类，`ws`/`block` 与旧版带空白的脏分类仍回退到应用节点。

`traceparent` 默认只注入同源请求；跨域目标需通过 `tracePropagationTargets` 显式配置，避免自定义头触发 CORS 预检并阻断业务请求。

只提供 `disabled`/`ignoreUrls`/`excludes` 等关闭开关，不要求用户逐个配置集成。

- `disabled` 按类别关闭自动埋点：`page`/`route`/`error`/`resource`/`fetch`/`xhr`/`vitals`。
- `ignoreUrls` 按 URL 子串或正则跳过 fetch/XHR 与资源错误，适合健康检查、指标等噪声地址。
- 正常与异常样本都按平台下发的固定条数裁剪：每个上报周期内，每个埋点名称最多保留 `MaxSamples` 条正常样本与 `MaxErrors` 条异常样本（默认 1 / 10）。超出条数的调用只累计次数、错误数和耗时；这不是 0~1 比率，也不是全站只留固定条数。
- `Excludes` 在采集端过滤整类埋点；`maxBodySize` 超限时优先裁样本明细、保留统计；两者都随配置与令牌响应下发。

Web Vitals 的 INP 取 `event` 条目最大处理耗时近似，LCP/CLS 依赖浏览器支持；不支持的环境只上报 TTFB/FCP。评级阈值：LCP 2500/4000ms、CLS 0.1/0.25、INP 200/500ms、FCP 1800/3000ms、TTFB 800/1800ms。

### 3.6 最小公开 API

```js
Stardust.init(options?)          // 创建并启动；loader 自动调用
Stardust.bootstrap(options)       // 异步拉取配置/令牌后启动，npm ESM 推荐
Stardust.captureException(err)    // 手动上报异常
Stardust.flush()                  // 立即上报
Stardust.version
Stardust.tracer                   // 初始化后的追踪器实例
tracer.newSpan(name[, parentId])  // 手动 Span，返回 Span
tracer.withSpan(name, fn)         // 自动结束并维护当前 Span 上下文（同步/Promise）
```

保留现有 `Stardust.createTracer(options)` + `tracer.start()` 兼容旧接入。

### 3.7 隐私与采样默认值

- 默认不采集 Cookie、Authorization、请求/响应体、表单值和 DOM 文本。
- Web Vitals 只采集性能数值，不含 DOM 文本、用户输入或资源内容。
- 埋点名称默认去掉查询串与 fragment；HTTP 样本标签中的 `url` 保留完整地址用于定位，受 `maxTagLength` 截断。含敏感参数的地址应通过 `ignoreUrls`/`excludes` 避免采集；同时提供 `disabled` 做降噪。
- 不在采集端使用 0~1 采样率；正常/异常按每个上报周期、每个埋点名称的固定条数裁剪，调用次数、错误数、总耗时与最大/最小耗时完整保留，避免吞吐与错误率失真。
- 默认不采集用户身份。
- 当前版本**尚未实现** `beforeSend`、`setUser`、`optIn`/`optOut` 与 Do Not Track；需要这些能力时按项目合规要求扩展，不要在接入文档中提前承诺。

### 3.8 三种部署拓扑

| 拓扑 | 页面配置 | 需要什么 | 适用 |
|------|---------|---------|------|
| **同域反代**（直报，生产推荐） | `data-stardust-app` + `data-stardust-server`（填页面同源地址或显式配置 `configUrl`/`tokenUrl`） | 网关把 `/stardust/*` 与 `/Trace/Report` 指向星尘独立 upstream | 规避 CORS、CSP `connect-src` 与广告拦截 |
| **直连跨域**（直报） | `data-stardust-server="https://star.example.com:6600"` | 星尘配置 `CorsOrigins` 白名单；页面 CSP `connect-src` 放行星尘域名 | 静态站点、无自有网关 |
| **应用后端中转** | `data-stardust-app` + `data-stardust-server` + `data-stardust-mode="relay"` | 应用后端加一个固定的 `/stardust/collect` 转发端点（见 §3.9）；浏览器仍需能加载星尘脚本与读取公开配置 | 上报域被拦截、企业要求浏览器埋点经应用后端统一转发 |

前两种拓扑由星尘签发令牌并接收数据，应用后端不参与。反代只做透传，不解析、不缓存、不缓冲埋点报文。

同域反代的 nginx 片段：

```nginx
location /stardust/ {
    proxy_pass https://star.example.com:6600;   # 星尘独立 upstream，与应用后端无关
    proxy_set_header Host $host;                # 保持同源：配置下发的 server 与页面一致
}
location = /Trace/Report {
    proxy_pass https://star.example.com:6600;
    proxy_set_header Host $host;
}
```

> 广告拦截器可能拦截监控域名。若直连被拦截，优先补同域反代，再考虑应用后端中转（中转会多一跳后端依赖）。

### 3.9 应用后端中转

页面只改两个属性：

```html
<script src="https://star.example.com:6600/loader.js"
        data-stardust-app="MyWebApp"
        data-stardust-server="https://star.example.com:6600"
        data-stardust-mode="relay"
        defer></script>
```

浏览器行为：

- 从星尘固定配置端点读取采集策略；上报地址固定为同源 `/stardust/collect`，不再由宿主注入上报路径。
- 不调用 `/App/Login`、不申请 `bw_` 令牌、不发送心跳。
- 上报请求默认 `credentials: 'same-origin'`，可直接复用应用自身 Cookie 会话鉴权。
- 报文结构与直报一致（`TraceModel`），`AppId` 会被服务端忽略并强制归属到应用令牌主体。
- 上报地址本身会被自动埋点忽略，避免自采集递归。

应用后端最小实现（.NET，`Stardust.Monitors.BrowserRelayClient`）：

```csharp
var relay = new BrowserRelayClient(); // 读取 StarSetting.Current 的 Server/AppKey/Secret

app.MapPost("/stardust/collect", async (HttpContext ctx) =>
{
    var ip = ctx.Request.Headers["X-Forwarded-For"].ToString().Split(',')[0].Trim();
    var response = await relay.ForwardAsync(ctx.Request.Body, ip, ctx.RequestAborted);
    return Results.Ok(new { code = 0, data = response });
});
```

服务端契约：

```http
POST /Trace/ReportRelay?Token=<应用JWT>&clientIp=203.0.113.7
Content-Type: application/json        # 或 application/x-gzip

<浏览器原始埋点报文>
```

- 只接受应用 JWT（`App/Login` 或 `OAuth/Token` 换取）；浏览器 `bw_` 令牌与匿名请求一律 401。
- 服务端解码 JWT，取 `Subject` 作为应用名，**强制覆盖** `model.AppId`；中转方无法向其它应用写数据。
- `clientIp` 参与 `TraceData.CreateIP`、`AppOnline` 与 `AppMeter`；非法 IP 回退请求来源 IP。应用只能为自己的应用指定 IP。
- 报文上限默认 1 MB（`StarServerSetting.RelayMaxBodySize`），支持 GZip。
- 中转请求共用应用令牌，不按令牌复用在线会话，避免把应用自身的在线记录覆盖成浏览器。

中转的代价：应用后端故障时前端异常全部丢失；因此默认仍推荐直报，中转作为可控降级。

---

## 4. 当前落地状态

已完成：

- npm 包名统一为 `@newlifex/stardust`（浏览器子路径 `@newlifex/stardust/browser`），2026-12-23 已发布 `1.1.0`（latest）与 `1.1.0-beta.20261223014027`（beta）；提供 ESM/CJS/类型入口及异步 `bootstrap`，`init` 保持同步。
- 新增 `src/loader.js`：支持 `data-stardust-app/server/token/token-value/expire/trace-targets/release/env/max-samples/max-errors/max-tag-length/request-tag-length/max-body-size/excludes/debug`，兼容旧的 `data-app-id` 等属性；只给 `appId` 与 `server` 时自动推导固定配置、令牌和中转地址，不再提供采样比率。
- 修复 `loader.js` 在 `defer`/`async` 下 `document.currentScript` 为空时取错 script 标签的问题；配置端点返回的空值不再覆盖页面显式配置。
- 新增 `Stardust.init()`、`Stardust.captureException()`、`Stardust.flush()`。
- 支持 `initialTraceparent`：`page:load` 可复用后端注入的 TraceId/ParentId。
- 页面级链路连续性：`page:load`、`page:view`、fetch/XHR、手动 Span 共用同一页面 TraceId；有初始 `traceparent` 时整体挂到后端链路。
- 保留页面/路由/JS 错误/资源错误/fetch/XHR/离页冲刷。
- 服务端 `GET /stardust/browser-config` 与 `POST /stardust/browser-token` 已实现（`BrowserController`），两者都返回该应用 `AppTracer` 的采集策略；`loader.js` 的令牌申请已与端点契约对齐（`POST` + JSON `{appId}`）。
- 直报令牌升级为无状态 HMAC 签名令牌（应用 + 来源 + 过期）；上报优先走 `Authorization` 头；新增来源校验、上报限流与单次条数上限；旧随机令牌继续兼容。
- 新增 `POST /Trace/ReportRelay` 与 `Stardust.Monitors.BrowserRelayClient`；浏览器 SDK 支持 `mode=relay` + `reportUrl`，loader 支持 `data-stardust-mode` / `data-stardust-report`。
- 浏览器 SDK 移除 0~1 页面采样率：正常/异常样本按服务端下发的 `maxSamples`/`maxErrors` 固定条数裁剪（默认每周期每项 1 / 10 条），超出只累计统计；`maxBodySize` 超限时优先裁样本、保留统计，`excludes` 支持子串与通配符。直报在首批采集前等待令牌返回策略，中转从固定配置端点先取策略，上报响应再刷新。
- 新增 Web Vitals 采集：LCP/CLS/INP/FCP/TTFB 在离页时汇总为 `vital:*`，默认开启，可用 `enableWebVitals:false` 或 `disabled:['vitals']` 关闭。
- 浏览器埋点命名治理：fetch/XHR 改为无查询串的完整 URL 名称，方法移入 `method=...;url=...` 标签；页面/错误/性能事件统一为 `page:`、`error:`、`vital:` 前缀；忽略 SDK 自身的浏览器配置与令牌端点；`excludes` 继续兼容旧名称别名。
- 星尘服务端新增匿名 `GET/HEAD /loader.js` 与 `/browser.js`，从程序集内嵌资源自托管，不依赖外部 CDN；两者统一缓存 4 小时，11 个端点用例通过。
- 魔方宿主统一接入：NewLife.Cube 核心为官方 Vue 与 10 套独立皮肤注入 loader（直报/中转）、`traceparent` meta 并提供 `/stardust/collect` 中转端点；NewLife.Cube `6.17.2026.1223-beta0142` 已发布，10 套独立皮肤均已升级依赖并通过 NuGet 还原构建。详见 [MONITOR-26](MONITOR-26-前端埋点发布与魔方全皮肤接入.md)。
- 测试：`BrowserEndpointsTests`（配置下发、来源校验、令牌签发与上报、Authorization/查询串两种上报、来源不一致拒绝、冒名拒绝、令牌不得用于其它接口）+ `BrowserTokenServiceTests`（无状态签名、过期、篡改、来源绑定、旧令牌兼容、签发与上报限流）+ `TraceRelayTests` 5 例（强制归属、客户端IP、浏览器令牌与匿名拒绝、GZip、条数上限）+ 跨域预检 `CorsTests`；`BrowserRelayClientTests` 3 例；`npm test`（浏览器 relay 模式与 loader 用例）。
- 本轮新增测试：`BrowserSdkEndpointsTests` 11 例、`StardustBrowserTests` 17 例；SDK `npm test` 92 通过，`npm-pack-check` 27 个文件通过；按包名真实 ESM/CJS 导入与 npm 安装验证通过。

已知边界：

- 跨域直连要求星尘配置 `CorsOrigins` 白名单、CORS 显式允许 `POST` 与 `Authorization` 头（已实现），且页面 CSP `connect-src` 放行星尘域名。
- `bw_` 令牌可被访客复制，在有效期内伪造该应用埋点。这是公开可写凭据的固有边界，见 §3.3 残余风险。
- 中转模式前端不带星尘令牌，安全性取决于应用自身的会话鉴权与防刷；应用后端应自行限流并校验报文大小。魔方宿主的内置中转端点已做来源、大小与单进程内存限流，但多实例不共享计数、信任可信代理头，详细边界见 NewLife.Cube 接入文档。
- 星尘平台用现有 `AppTracer` 的周期、正常数、异常数、排除项、标签长度等字段统一管理浏览器策略；`RelayMaxBodySize` 下发为 `maxBodySize`。魔方直接引用星尘平台的 `{server}/loader.js`，Loader 与 browser.js 均由星尘平台同版本托管，避免宿主内置副本与平台协议错配；若部署必须隐藏星尘域名，需要在网关或反向代理层遮蔽。

待后续：

- Session Replay、OTLP 导出、框架专用包（React/Vue）。
- 压缩混淆产物（`stardust.min.js` / `stardust-loader.min.js`）与独立 CDN 域名；当前 npm 与星尘服务端直接提供源码版本，可按部署需要自行压缩/托管。

---

## 5. 分阶段

| 阶段 | 内容 |
|------|------|
| P1（MVP） | loader + `data-stardust-*`、`Stardust.init`、配置端点回退、页面/路由/错误/fetch/XHR、`traceparent`、开关与固定条数裁剪、令牌契约对齐与跨域预检 |
| P2 | Web Vitals（已完成）、懒加载 loader（已完成）、Source Map（待办） |
| P3 | Session Replay、OTLP/OpenTelemetry 桥接、跨域链路、React/Vue 封装 |

> 原则：一行接入、默认自动、前端无 secret、W3C `traceparent` 唯一跨端契约。
