# Stardust JavaScript SDK

星尘监控（Stardust APM）JavaScript/Node.js SDK，零运行时依赖，支持 Node.js 14+ 与现代浏览器。

- **Node.js**：应用性能心跳、埋点聚合、GZip 上报、令牌自动续期、进程退出自动刷新；默认自动埋点 HTTP 出入站、`pg`/`mysql2`、`redis`/`ioredis`。
- **浏览器**：单文件 UMD 或 `loader.js` + `data-stardust-*` 一行接入、稳定 ClientId、页面加载/路由/AJAX/JS 错误自动埋点、`fetch keepalive` 离页上报；fetch/XHR 自动注入 `traceparent`，支持后端注入 `initialTraceparent` 关联 `page:load`。

Node.js 上报通过 `?Token=...` 查询参数携带令牌；浏览器直报的普通上报和离页冲刷都通过 `Authorization: Bearer <token>` 请求头携带令牌，不把令牌放入 URL。响应兼容 `{ code: 0, data: {...} }` 与直接返回数据对象两种形态，业务失败返回 `{ code, message }`。

---

## 安装

```bash
# 发布到 npm 后
npm install @newlifex/stardust

# 或直接复制整个 SDK 目录（需保留 package.json 与 src）
cp -r SDK/JavaScript /your-project/node_modules/@newlifex/stardust
```

浏览器无需构建步骤，直接引入 `src/browser.js`：

```html
<script src="node_modules/@newlifex/stardust/src/browser.js"></script>
<!-- 或 CDN：https://cdn.jsdelivr.net/npm/@newlifex/stardust/src/browser.js -->
```

ESM 包入口（`src/*.mjs`）包装 CommonJS 实现，Node ESM 与 Vite/webpack 等打包器可直接 `import`；原生 `<script type="module">` 直接引用 CDN 文件时仍请使用 `src/browser.js`（UMD）或 `loader.js`。

---

## 浏览器一键接入

最简方式：只引一个 `loader.js`，填写应用与星尘地址即可。脚本、配置和令牌端点都按固定规则推导：

```html
<script src="https://star.example.com:6600/loader.js"
        data-stardust-app="MyWebApp"
        data-stardust-server="https://star.example.com:6600"
        defer></script>
```

`loader.js` 动态加载同目录的 `browser.js`，从 `{server}/stardust/browser-config?appId={appId}` 读取平台下发的采集策略，再向 `{server}/stardust/browser-token` POST `{ appId }` 申请 10 分钟短期令牌，然后启动页面/路由/fetch/XHR/JS 错误埋点。配置端点与令牌端点仍允许在非魔方场景显式覆盖，但标准接入无需填写路径。埋点直接上报星尘，**不经过应用后端**。后端可在 HTML 中注入 `<meta name="traceparent" content="...">`（或 `stardust-traceparent`），把 `page:load` 关联到服务端链路。

静态站点也可以不用配置端点：

```html
<script src="https://cdn.example.com/stardust/loader.js"
        data-stardust-app="MyWebApp"
        data-stardust-server="https://star.example.com:6600"
        data-stardust-token-value="bw_xxxxxxxxxxxxxxxxxxxxxxxx"
        data-stardust-release="1.2.3"
        defer></script>
```

`data-stardust-token-value` 适合静态页面，配合 `data-stardust-expire="300"` 指定有效期；页面显式提供短期令牌时优先使用它，不会再去申请新令牌。Token 应短有效期且仅具备上报权限。跨域链路传播需显式配置 `data-stardust-trace-targets="https://api.example.com,..."`，默认仅同源注入 `traceparent`。

浏览器埋点不使用 0~1 采样率。正常与异常都按**固定条数**在采集端裁剪：默认每个上报周期内，每个埋点名称最多保留 1 条正常样本、10 条异常样本；超出的调用只累计次数、错误数、总耗时与最大/最小耗时，不再携带样本明细。星尘平台的应用跟踪器可调整 `MaxSamples`、`MaxErrors`、`MaxTagLength`、`RequestTagLength`、`Excludes`，并随配置与令牌响应下发，浏览器从首批埋点开始遵守：

```html
<!-- 平台策略由服务端下发；以下属性仅用于静态站点或本地调试时覆盖 -->
<script src="https://cdn.example.com/stardust/loader.js"
        data-stardust-app="MyWebApp"
        data-stardust-server="https://star.example.com:6600"
        data-stardust-max-samples="2"
        data-stardust-max-errors="5"
        data-stardust-excludes="/health*,vital:*"
        data-stardust-disabled="resource"
        defer></script>
```

- 每条上报正文还受平台下发的 `maxBodySize`（UTF-8 字节）约束；超过时优先裁掉样本明细，保留次数、错误数与耗时统计。
- `excludes` 支持子串匹配与 `*`/`?` 通配，命中的埋点不进入样本，也不占用条数。
- `ignoreUrls` 与 `disabled` 仅保留为 SDK 本地降噪能力；魔方宿主不再暴露这些配置，统一使用平台策略。

Web Vitals 默认开启，离页时汇总 LCP/CLS/INP/FCP/TTFB 为 `vital:*`（标签含 `value` 与 `rating`）。需要关闭时用 `data-stardust-vitals="false"`，或在 JS 配置传 `disabled: ['vitals']` / `enableWebVitals: false`。

### 中转模式（经应用后端）

当页面受 CSP 限制、星尘域名被广告拦截，或企业要求所有出站流量经过自家后端时，可以改为上报到应用后端，由其转发给星尘：

```html
<script src="https://star.example.com:6600/loader.js"
        data-stardust-app="MyWebApp"
        data-stardust-server="https://star.example.com:6600"
        data-stardust-mode="relay"
        defer></script>
```

- 中转上报地址固定为同源 `/stardust/collect`；浏览器仍从星尘配置端点读取采集策略，便于在采集端先按固定条数和忽略项裁剪。
- 中转模式**不申请星尘令牌、不发送心跳**，由应用后端用自己的 AppId+Secret 登录并转发；后端可把星尘返回的策略继续回传给浏览器。
- 浏览器请求默认带 `credentials: 'same-origin'`，应用后端可直接复用自身 Cookie 会话做鉴权。
- 应用后端把浏览器原始报文转发到星尘 `POST /Trace/ReportRelay`；服务端强制把数据归属到令牌对应的应用，报文里的 `AppId` 会被忽略。
- 直报仍是推荐方式：应用后端故障时，前端异常恰恰最需要被回收。

npm 用户（ESM）使用异步 `bootstrap` 拉取配置并申请令牌：

```js
import { bootstrap, captureException, flush } from '@newlifex/stardust/browser';

const tracer = await bootstrap({
  appId: 'MyWebApp',
  configUrl: '/stardust/browser-config', // 可选，相对地址按页面地址解析
  // tokenUrl 通常由配置端点返回；也可直接指定：
  // tokenUrl: '/stardust/browser-token',
  autoInstrument: true,
});

// 可选快捷 API
captureException(new Error('checkout failed'), { tag: 'order=123' });
await flush();
```

`bootstrap(options)` 是异步的：先拉取配置端点，再把相对 `tokenUrl` 按配置端点地址解析（无配置端点时按 `server` 解析），注入 POST `{ appId }` 的令牌提供者，并把 `period`/`maxSamples`/`maxErrors`/`maxTagLength`/`requestTagLength`/`maxBodySize`/`excludes` 等服务端策略透传给追踪器。只传 `appId` 与 `server` 时会自动使用固定配置和令牌地址。`init(options)` 保持同步语义，不拉取配置端点、不解析 `tokenUrl`；需要配置端点或令牌端点时请用 `bootstrap`。CommonJS 用 `const { bootstrap } = require('@newlifex/stardust/browser')`。

公开 API（`@newlifex/stardust/browser` 具名导出；`<script>` 引入 UMD 后同时挂在 `window.Stardust` 上）：

| API | 说明 |
|-----|------|
| `bootstrap(options)` | 异步：拉取配置端点、合并配置、解析并注入 `tokenUrl` 令牌提供者，创建并启动追踪器，返回 `Promise<tracer>` |
| `init(options)` | 同步创建并启动追踪器（不拉取配置端点）；需要手动控制时使用 |
| `captureException(err, { tag })` | 手动上报异常，生成 `error:js` Span |
| `flush()` | 立即上报当前聚合数据 |
| `createTracer(options)` / `tracer.start()` | 只创建 / 手动启动，适合自定义 `tokenProvider` 等高级接入 |
| `version` | SDK 版本号 |

`bootstrap` 的引导专用选项：`configUrl`、`tokenUrl`、`token`/`expire`（直接配置短期令牌）、`release`（`version` 别名）；其余选项同下方配置表（如 `ignoreUrls`、`disabled`、`enableWebVitals`、`mode`、`reportUrl`）。

需要手动控制时，仍可直接引入 `browser.js`：

```html
<script src="../src/browser.js"></script>
<script>
    const tracer = Stardust.createTracer({
        server: 'http://star.example.com:6600',
        appId: 'MyWebApp',
        appName: '我的网站',
        version: '1.1.0',
        // 公网应用必须使用 tokenProvider，不要在前端写 secret
        tokenProvider: async () => {
            // 由星尘签发的 10 分钟短期令牌，不经过应用后端
            const resp = await fetch('/stardust/browser-token', {
                method: 'POST',
                credentials: 'same-origin',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ appId: 'MyWebApp' }),
            });
            if (!resp.ok) throw new Error('token HTTP ' + resp.status);
            const body = await resp.json();
            const data = body && body.data ? body.data : body; // 兼容 { code, data } 包装
            return { token: data.token, expire: data.expire };
        },
        period: 60,
        autoInstrument: true,
        debug: false,
    });

    tracer.start();

    // 手动埋点
    const span = tracer.newSpan('submit-order');
    span.setTag('orderId=123');
    try {
        await submitOrder();
    } catch (err) {
        span.setError(err);
        throw err;
    } finally {
        span.finish();
    }
</script>
```

页面卸载或进入后台时，直报模式会调用 `fetch(..., { keepalive: true })` 冲刷数据（中转模式改用 `reportUrl`，且不携带星尘令牌）。普通上报与离页上报都把令牌放在 `Authorization: Bearer <token>` 请求头，URL 不携带令牌；`keepalive` 让请求在页面关闭后仍尽量完成：

```js
await fetch(`${server}/Trace/Report`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${token}` },
    body: json,
    credentials: 'same-origin',
    keepalive: true,
});
```

### ClientId 与令牌缓存

| 数据 | 存储位置 | 说明 |
|------|----------|------|
| ClientId | `localStorage["stardust.clientId.<appId>"]` | `browser@<32 位十六进制>`，同一应用稳定复用 |
| Token | `sessionStorage["stardust.token.<appId>"]` | JSON `{ token, expire }`，`expire` 为毫秒时间戳 |

存储不可用（隐私模式、SecurityError）时回退到内存，不影响页面运行。

### tokenProvider 推荐模式（公网必备）

`secret` 会出现在前端源码中，**任何公网可访问的页面都不得使用 secret 模式**。推荐由星尘签发短期令牌，前端直接申请：

```js
const tracer = Stardust.createTracer({
    server: 'http://star.example.com:6600',
    appId: 'MyWebApp',
        tokenProvider: async () => {
            // 服务端契约：POST /stardust/browser-token，JSON 携带 appId
            const resp = await fetch('/stardust/browser-token', {
                method: 'POST',
                credentials: 'same-origin',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ appId: 'MyWebApp' }),
            });
            if (!resp.ok) throw new Error('token HTTP ' + resp.status);
            const body = await resp.json();
            const data = body && body.data ? body.data : body; // 兼容 { code, data } 包装
            return { token: data.token, expire: data.expire }; // expire 支持相对秒/绝对秒/绝对毫秒
        },
});
```

- 返回字符串或 `{ token, expire }` 均可，支持 `async`。
- 令牌将在 5 分钟内过期时主动刷新；响应 `code: 401` 或 HTTP 401 时刷新并重试一次。
- 默认直报星尘，不建议把中转作为默认方案：后端故障时前端异常恰好收不回来。需要同域时优先由网关反代 `/stardust/*` 到星尘独立 upstream；受 CSP、广告拦截或企业出网限制时再用上文的中转模式。
- `secret` 模式仅建议用于内网、Electron 或受控环境。

---

## Node.js 快速开始

一行接入（自动连接 + 自动埋点）：

```js
const { init } = require('@newlifex/stardust');

const tracer = init({
    server: 'http://star.example.com:6600',
    appId: 'MyApp',
    secret: 'MySecret',
    version: '1.2.3',
});
```

需要手动控制启动/停止时：

```js
const { StardustTracer } = require('@newlifex/stardust');

const tracer = new StardustTracer({
    server: 'http://star.example.com:6600',
    appId: 'MyApp',
    appName: '订单服务',
    secret: 'MySecret',
    version: '1.1.0',
    period: 60,
    heartbeatPeriod: 30,
    enableMeter: true,
    autoFlushOnExit: true,
    debug: false,
});

async function main() {
    await tracer.start();

    const span = tracer.newSpan('业务操作');
    span.setTag('userId=123');
    try {
        await doSomething();
    } catch (err) {
        span.setError(err);
        throw err;
    } finally {
        span.finish();
    }

    await tracer.stop(); // 停止定时器并上报剩余数据
}

main();
```

旧版位置参数仍然可用：

```js
const tracer = new StardustTracer('http://star.example.com:6600', 'MyApp', 'MySecret');
```

Node.js 心跳会自动采集：

| 字段 | 说明 |
|------|------|
| `Id` | 进程号 `process.pid` |
| `Name` / `Version` | 应用名与版本 |
| `CommandLine` | `process.argv.join(' ')` |
| `UserName` / `MachineName` | 系统用户与主机名 |
| `IP` | 本机非回环 IPv4 |
| `StartTime` | 进程启动时间（ISO） |
| `ProcessorTime` | 累计 CPU 时间（毫秒） |
| `CpuUsage` | 采样周期 CPU 时间 / 实际时间 |
| `WorkingSet` / `HeapSize` | RSS / heapTotal（字节） |
| `Threads` | Node 固定为 0 |
| `Handles` | 活跃句柄数（受保护采集） |
| `Connections` | 固定为 0 |
| `GCCount` | `perf_hooks` GC 事件增量 |
| `Listens` | 空字符串 |
| `Time` | 当前 Unix 毫秒 |

浏览器心跳 `Info`：

| 字段 | 取值 |
|------|------|
| `Id` | 固定 0 |
| `CommandLine` | `navigator.userAgent` |
| `MachineName` | `navigator.userAgentData.platform` / `navigator.platform` |
| `StartTime` | `new Date(performance.timeOrigin).toISOString()` |
| `ProcessorTime` / `CpuUsage` | 固定 0 |
| `WorkingSet` | `performance.memory.usedJSHeapSize` |
| `HeapSize` | `performance.memory.totalJSHeapSize` |
| `Threads` | `navigator.hardwareConcurrency` |
| `Handles` / `Connections` / `GCCount` | 固定 0 |
| `Listens` | `location.origin` |
| `Time` | 当前 Unix 毫秒 |

---

## Express / Koa 中间件

```js
const express = require('express');
const { StardustTracer } = require('@newlifex/stardust');
const createExpressMiddleware = require('@newlifex/stardust/middleware/express');

const tracer = new StardustTracer({ server, appId, secret, version: '1.1.0' });
tracer.start();

const app = express();
app.use(createExpressMiddleware(tracer));
```

```js
const Koa = require('koa');
const createKoaMiddleware = require('@newlifex/stardust/middleware/koa');

app.use(createKoaMiddleware(tracer));
```

- 优先使用路由模板路径（`req.route.path` / `ctx.routePath` / `_matchedRoute`），回退到实际 path。
- 优先复用底层 `http.createServer` 自动入口创建的 Span，不会重复埋点；响应结束时把名称升级为路由模板。
- 状态码 `>= 400` 自动标记为错误。
- 自动忽略 `/App/`、`/Trace/` 监控接口。
- 响应结束事件只结算一次，不会重复上报。

---

## Node.js 自动埋点

`autoInstrument: true`（默认）时，追踪器**在构造阶段**安装自动埋点；`start()` 仍然只负责登录、心跳与上报。无需修改业务代码。

```js
const { StardustTracer } = require('@newlifex/stardust');

const tracer = new StardustTracer({ server, appId, secret, autoInstrument: true });

// 之后创建的 http 服务器与业务请求自动产生埋点
const server = http.createServer((req, res) => res.end('ok'));
```

### 支持范围

| 类型 | 名称 | Tag | 错误判定 |
|------|------|-----|----------|
| Web 入口 | `GET /users/:id`（路由模板，缺省为实际 path） | `GET /users/123?x=1` | 5xx 或未处理异常 |
| 出站 HTTP | `GET api.example.com/users` | 完整 URL | 4xx/5xx 或网络异常 |
| 数据库 | `db:postgresql:select:users`、`db:mysql:insert:orders` | SQL 文本（截断） | 驱动异常 |
| Redis | `redis:GET` | `GET user:1`（命令 + 参数摘要，截断） | 客户端异常 |

- **Web 入口**：包装 `http.createServer` / `https.createServer`，解析入站 `traceparent` 复用 TraceId，并把上游 SpanId 作为 ParentId；在 Span 上下文中执行监听器，异步业务天然串联。
- **出站 HTTP**：包装 `http.request/get`、`https.request/get` 与全局 `fetch`（Node 18+），以当前活动 Span 注入 `traceparent`；调用方已显式设置该头时不覆盖。
- **数据库**：自动检测并包装 `pg.Client.prototype.query`、`mysql2` 的 `Connection.prototype.query/execute`，同时支持回调与 Promise，`execute` 内部转调 `query` 不会重复计数。
- **Redis**：自动检测 `redis`（`RedisClient.prototype.sendCommand`，未导出时包装 `createClient`）与 `ioredis`（`Redis.prototype.sendCommand`）。
- 所有包装均为**幂等**，同一进程多次创建追踪器不会产生双份 Span；模块未安装时静默跳过。

### 上下文 API

```js
const { getCurrentSpan, parseTraceparent, formatTraceparent } = require('@newlifex/stardust');

// 手动建立上下文：内部创建的 Span/出站请求自动成为子 Span
await tracer.withSpan('order.submit', async (span) => {
    span.setTag('orderId=123');
    await fetch('https://api.example.com/pay'); // 自动继承 traceId/parentId
});

// 显式指定上下文
const child = tracer.newSpan('child', { parentId: '...', traceId: '...' });
child.finish();

getCurrentSpan();                                  // 当前活动 Span（AsyncLocalStorage）
parseTraceparent('00-<trace-id>-<span-id>-01');    // → { traceId, spanId, sampled, ... }
formatTraceparent(traceId, spanId);                // → '00-<trace-id>-<span-id>-01'
```

### 关闭自动埋点

```js
// 方式一：构造时关闭（不安装任何补丁）
const tracer = new StardustTracer({ server, appId, autoInstrument: false });

// 方式二：关闭后按需手动安装
const { installAutoInstrumentation } = require('@newlifex/stardust');
installAutoInstrumentation(tracer);
```

`/App/`、`/Trace/` 监控接口与 SDK 自身登录/心跳/上报请求始终被排除，不产生 Span、不注入 `traceparent`。

### 限制

- 仅覆盖 Node 内置 `http`/`https`/`fetch`；其他 HTTP 客户端若最终走内置模块可被间接覆盖，自定义传输层需手动埋点。
- 入站自动埋点依赖 `http.createServer` / `https.createServer` 创建时传入的监听器（Express/Koa 应用函数即属此类）；创建后再用 `server.on('request', fn)` 挂载的监听器不会被自动包装。
- `pg` 仅包装 `Client.prototype.query`（`Pool.query` 内部转发同样生效）；`mysql2` 仅包装 `Connection`，未覆盖 `mysql`（v1）。
- 全局 Monkey Patch 对进程内所有请求生效；多个追踪器实例共用最近创建的一个统计。
- `fetch` 自动埋点依赖 Node 18+ 的全局 `fetch`，低版本自动跳过。
- 不采集 SQL 参数值，仅上报 SQL 文本与 Redis 参数摘要（按 `maxTagLength` 截断），避免泄露敏感数据。

---

## 配置选项

| 选项 | 默认值 | Node | 浏览器 | 说明 |
|------|--------|:----:|:------:|------|
| `server` | — | ✓ | ✓ | 星尘服务器地址 |
| `appId` | — | ✓ | ✓ | 应用 ID |
| `appName` | 同 `appId` | ✓ | ✓ | 应用显示名 |
| `secret` | `''` | ✓ | ✓ | 应用密钥；浏览器公网禁用 |
| `version` | `1.1.0` | ✓ | ✓ | 应用版本，登录/上报必须携带 |
| `clientId` | `localIP@pid` / `browser@...` | ✓ | ✓ | 客户端标识 |
| `tokenProvider` | — | ✓ | ✓ | 自定义令牌提供者 |
| `period` | `60` | ✓ | ✓ | 上报周期（秒），服务端可动态调整 |
| `heartbeatPeriod` | `30` | ✓ | ✓ | 心跳周期（秒），浏览器隐藏时暂停 |
| `maxSamples` | `1` | ✓ | ✓ | 每个上报周期、每个埋点名称最大正常样本条数 |
| `maxErrors` | `10` | ✓ | ✓ | 每个上报周期、每个埋点名称最大异常样本条数 |
| `maxTagLength` | `1024` | ✓ | ✓ | 标签最大长度 |
| `requestTagLength` | `1024` | ✓ | ✓ | 请求标签最大长度 |
| `maxBodySize` | `0`（不限制） | — | ✓ | 单次上报正文的 UTF-8 字节上限；平台下发，超限只裁样本明细、保留统计 |
| `timeout` | `5000` | ✓ | ✓ | 服务端判定的超时阈值（毫秒） |
| `httpTimeout` | `10000` | ✓ | — | Node HTTP 请求超时（毫秒） |
| `enableMeter` | `true` | ✓ | ✓ | 上报时附带 `Info` 性能信息 |
| `autoInstrument` | `true` | ✓ | ✓ | 自动埋点：Node 为 HTTP/数据库/Redis，浏览器为 fetch/XHR/页面/路由/错误 |
| `mode` | `'direct'` | — | ✓ | 接入模式：`direct` 浏览器直报星尘；`relay` 上报到 `reportUrl`，不申请星尘令牌、不发送心跳 |
| `reportUrl` | 直报 `${server}/Trace/Report`；中转 `/stardust/collect` | — | ✓ | 上报地址；标准接入无需配置 |
| `credentials` | `'same-origin'` | — | ✓ | 上报请求的 fetch `credentials` 策略 |
| `ignoreUrls` | `[]` | — | ✓ | 忽略的 URL 规则（子串或正则），命中不采集 fetch/XHR/资源错误 |
| `disabled` | `[]` | — | ✓ | 关闭的自动埋点类别：`page`/`route`/`error`/`resource`/`fetch`/`xhr`/`vitals` |
| `enableWebVitals` | `true` | — | ✓ | 是否采集 Web Vitals（LCP/CLS/INP/FCP/TTFB） |
| `tracePropagationTargets` | `null` | — | ✓ | traceparent 传播目标，默认仅同源；支持 `'*'`、origin/主机名或正则 |
| `initialTraceparent` | — | — | ✓ | 后端注入的 traceparent，把页面 Span 关联到服务端链路 |
| `autoFlushOnExit` | `true` | ✓ | — | 进程退出时自动刷新 |
| `debug` | `false` | ✓ | ✓ | 输出调试日志（默认静默） |
| `excludes` | `[]` | ✓ | ✓ | 排除的埋点名称（子串匹配，支持 `*` 与 `?` 通配） |

---

## 浏览器自动埋点

`autoInstrument: true`（默认）或手动 `installBrowserInterceptors(tracer)`：

**命名规则：类型的依据只能来自名称的 URL 协议或第一个冒号前的前缀，不能再把请求方法塞进名称。**

- HTTP(S) 自动埋点直接使用去掉查询串与 fragment 的完整 URL 作名称，例如 `https://api.example.com/api/users`。服务端按 `https://`/`http://` 归类为 `http`，同源和跨域不再使用两套格式。
- 请求方法只写入数据标签，不进入名称：`method=GET;url=https://api.example.com/api/users?x=1`。`url` 保留完整地址（含查询串与 fragment）便于定位，受 `maxTagLength` 截断。
- 非 HTTP 事件统一使用 `前缀:事件`：冒号前是类型，冒号后才是事件或操作。手动埋点推荐 `order:submit` 这类稳定名称，动态信息写到 `setTag`。

| 类型 | 埋点名称 | 数据标签 / 说明 |
|------|----------|-----------------|
| fetch | `https://api.example.com/api/users` | `method=GET;url=<完整 URL>`；去掉名称中的查询串与 fragment，状态码 `>= 400` 或网络失败记错误 |
| XMLHttpRequest | `https://api.example.com/api/order` | `method=POST;url=<完整 URL>`；同 URL 的 GET/POST 聚合到同一名称，方法差异看样本标签 |
| 页面加载 | `page:load` | Tag：`dns=..;tcp=..;ttfb=..;dom=..;load=..` |
| SPA 路由 | `page:view /users` | 包装 `pushState` / `replaceState`，监听 `popstate` / `hashchange`，连续重复路径去重 |
| JS 错误 | `error:js` | `window.error` 与 `unhandledrejection`；`captureException` 也使用此名称 |
| 资源错误 | `error:resource` | 捕获阶段监听图片/脚本/样式加载失败；错误内容与 Tag 记录资源地址 |
| Web Vitals | `vital:lcp` 等 | 离页上报 `vital:ttfb/fcp/lcp/cls/inp`，标签含 `value` 与 `rating` |

自动忽略包含 `/Trace/`、`/App/Login`、`/App/Ping`、`/stardust/browser-config`、`/stardust/browser-token` 的请求与上报地址本身，避免自监控递归。服务端按名称首段推导种类，因此新名称会自动落到 `http`、`page`、`error`、`vital`。

升级兼容：旧版 SDK 上报的 `GET /api/users`、`page.load`、`page.view /users`、`js.error`、`resource.error`、`web.vital.*` 保留在存量数据中，服务端不会改写历史名称。`excludes` 会同时匹配新名称和对应旧名称（如 `web.vital.*`、`GET /api/*`），便于逐步迁移；平台中已写死旧名称的跟踪项聚合规则需另外调整，不能靠 SDK 别名自动迁移。

fetch/XHR 出站请求自动注入 `traceparent`（`00-<traceId>-<spanId>-01`），使用出站 Span 的 TraceId/SpanId；手动设置的 `traceparent` 不会被覆盖。浏览器侧可使用 `tracer.withSpan(name, fn)` 建立手动上下文。

手动安装：

```js
const { installBrowserInterceptors } = require('@newlifex/stardust/browser');
installBrowserInterceptors(tracer);
```

---

## 手动埋点 API

```js
const span = tracer.newSpan('operation-name', parentId);
span.setTag('key=value');
span.setError(err);
span.finish(); // 幂等，重复调用只结算一次

// 上下文选项（Node 与浏览器一致）
const child = tracer.newSpan('child', { parentId: '...', traceId: '...' });

// 自动管理上下文与结束（支持同步与 Promise）
const result = await tracer.withSpan('operation-name', async (span) => {
    span.setTag('key=value');
    return doSomething();
});
```

- `newSpan(name, parentId?)` 返回 Span（`id`、`traceId`、`startTime` 等）；第二个参数也可传 `{ parentId, traceId }`。
- Node 下未显式指定时自动继承 `AsyncLocalStorage` 中的当前 Span；浏览器维护活动 Span 栈，`withSpan` 入栈、结束时出栈。
- `setTag` / `setError` 支持链式调用。
- 数据自动按名称聚合：调用次数、错误数、总耗时、最大/最小耗时、样本。

---

## 服务端响应参数

登录、心跳与上报响应中的以下字段会被自动应用：

| 字段 | 说明 |
|------|------|
| `Period` | 上报周期（秒）；变化时立即重建定时器 |
| `MaxSamples` | 最大正常样本数 |
| `MaxErrors` | 最大错误样本数 |
| `Timeout` | 超时判定阈值（毫秒） |
| `MaxTagLength` | 标签最大长度 |
| `RequestTagLength` | 请求标签最大长度 |
| `EnableMeter` | 是否在 Report 中携带 `Info` |
| `Excludes` | 排除的埋点名称数组 |
| `MaxBodySize` | 单次上报正文的 UTF-8 字节上限；超限时只裁样本明细并保留统计 |

- 只有登录/上报请求携带 `Version` 时，服务端才会返回 `Excludes` / `EnableMeter`；SDK 始终携带 `Version`。
- 浏览器读取 `browser-config` 与 `browser-token` 响应中的同名字段（兼容 camelCase 与 PascalCase），并在直报首批采集前、令牌刷新及每次上报响应后应用；平台调小条数时会立即裁掉已暂存的超限样本。
- 固定条数是“每周期、每埋点名称”的上限，不是全站只留 1 条；次数、错误数与耗时统计始终完整累计，因此错误率和吞吐不受样本裁剪影响。
- 令牌在 5 分钟内过期会主动重新登录；业务码或 HTTP 状态为 401 时重新登录并重试一次。

### 上报协议

- Node.js 普通上报：`POST /Trace/Report?Token=...`，JSON 正文。
- Node.js 大报文（正文 > 1024 字节）：`POST /Trace/ReportRaw?Token=...`，`Content-Type: application/x-gzip`，GZip 压缩正文。
- 浏览器直报：普通上报和离页上报均为 `POST /Trace/Report`，JSON 正文，令牌放 `Authorization: Bearer <token>` 请求头，不进入 URL；离页使用 `fetch keepalive`。
- 浏览器中转：`POST <reportUrl>`（通常为 `/stardust/collect`），不带星尘令牌；应用后端鉴权后转发到星尘 `POST /Trace/ReportRelay?Token=<应用JWT>`。
- 上报正文：

```json
{
  "AppId": "MyApp",
  "AppName": "MyApp",
  "ClientId": "192.168.1.100@12345",
  "Version": "1.1.0",
  "Info": { "Id": 12345, "Name": "MyApp", "Version": "1.1.0" },
  "Builders": [
    {
      "Name": "https://api.example.com/api/users",
      "StartTime": 1707744000000,
      "EndTime": 1707744060000,
      "Total": 150,
      "Errors": 3,
      "Cost": 45000,
      "MaxCost": 500,
      "MinCost": 50,
      "Samples": [],
      "ErrorSamples": []
    }
  ]
}
```

---

## 故障排查

| 现象 | 排查方向 |
|------|----------|
| 登录失败 | 检查 `server`、`appId`、`secret`；打开 `debug: true` 查看错误消息 |
| 数据未上报 | 确认调用了 `start()`；Node 退出前调用 `await tracer.stop()`；检查 `period` |
| 浏览器 CORS | 星尘 `CorsOrigins` 需包含页面域名；CORS 允许 `GET`/`POST` 与 `Content-Type: application/json`（跨域 JSON POST 会先发 OPTIONS 预检）；也可改用同域反代规避 |
| 浏览器 401 循环 | 检查 `tokenProvider` 返回值与过期时间；确认后端令牌接口可用 |
| 心跳无性能数据 | `enableMeter` 是否为 `true`；Node 心跳是否被 `excludes` 排除 |
| 上报走 `ReportRaw` | 正文超过 1024 字节时的正常行为，服务端需支持 `application/x-gzip` |
| ClientId 每次变化 | `localStorage` 是否被禁用或清理 |

---

## 测试

```bash
cd SDK/JavaScript
npm test
```

等价于依次执行：

```bash
node test/test.js
node test/integration.test.js
node test/browser.test.js
node test/instrument.test.js
node test/loader.test.js
node test/esm.test.mjs
```

- `test/test.js`：Span、SpanBuilder、Tracer 配置与导出。
- `test/integration.test.js`：本地 HTTP Mock 验证登录/心跳/上报字段、GZip、动态 Period、401 重登录、stop/flush。
- `test/browser.test.js`：伪造浏览器全局，验证 ClientId、登录版本、心跳 Info、上报、Beacon、fetch/XHR、路由与 JS 错误埋点，以及 `bootstrap` 拉配置/令牌、中转与本地回退。
- `test/instrument.test.js`：本地 HTTP 服务器与伪造 `pg`/`mysql2`/`redis`/`ioredis` 模块，验证 traceparent 解析/注入、出入站链路、中间件复用、排除规则、`autoInstrument:false` 以及数据库/Redis 埋点名称与错误。
- `test/loader.test.js`：loader 的 `data-*` 解析、`currentScript` 为空时的多脚本回退、配置端点合并与令牌地址解析。
- `test/esm.test.mjs`：把包复制到临时消费者 `node_modules/@newlifex/stardust`，验证 ESM `import`（Node/浏览器/loader/中间件子路径与 `browser` 条件）与 CommonJS `require`。

语法检查：

```bash
node --check src/browser.js
node --check src/tracer.js
```

---

## 发布（维护者）

`.github/workflows/publish-npm.yml` 使用 Node 24（npm ≥ 11.5.1），零依赖不需要 `npm install`：

| 触发 | dist-tag | 版本处理 |
|------|----------|----------|
| push `master`（SDK/脚本变更） | `beta` | `scripts/npm-set-beta-version.mjs` 追加 `-beta.YYYYMMDDHHMMSS`（UTC），并同步源码 `VERSION` 常量 |
| push `v*` 标签 | `latest` | 版本不高于 npm latest 时跳过，避免降级 |
| 手动 `workflow_dispatch` | 默认 `latest`，可选 `beta` / `auto` | `auto`：master→beta，其余→latest |

流程：`npm test` → `node scripts/npm-pack-check.mjs` → 计算 dist-tag → 稳定版守卫（`scripts/npm-release-guard.mjs`）→ 写 beta 版本 → 版本已存在则跳过 → OIDC `npm publish --provenance`（失败回退 `NPM_TOKEN`）→ GitHub Packages 附加发布（失败不阻断）。所有脚本都在本仓库 `scripts/npm-*.mjs`。

一次性前置条件：

1. 在 npm 包 Settings → **Trusted Publisher** 填仓库 `NewLifeX/Stardust`、workflow `publish-npm.yml`，授予 `npm publish`；保存后需在截止时间前成功走一次 OIDC 发布完成 Pending validation。
2. 可选在仓库 Secrets 配置 `NPM_TOKEN`（具备该包发布权限的 granular token）作为 OIDC 验证完成前的兜底；GitHub Packages 使用内置 `github.token`，无需额外配置。
3. 首次发布新包可能进入 npm **staged publishing**（暂存审批）：安装 npm ≥ 11.21 后执行 `npm stage list @newlifex/stardust`、`npm stage approve <stage-id>`，审批后再用 `npm view @newlifex/stardust dist-tags` 确认 `latest` 指向真实版本。
4. 稳定版发版前把 `SDK/JavaScript/package.json` 的 `version` 与 `src/browser.js` 的 `VERSION`、`src/tracer.js` 的 `DEFAULT_VERSION`、`src/app-info.js` 默认版本一起升级（`node test/test.js` 会校验一致）；beta 发布由 CI 脚本自动同步。

---

## 许可证

MIT License

## 相关链接

- [星尘监控平台](http://star.newlifex.com)
- [GitHub 仓库](https://github.com/NewLifeX/Stardust)
- [完整文档](https://newlifex.com)
