# MONITOR-26 前端埋点发布与魔方全皮肤接入

> 所属子系统：**MONITOR 监控中心**（原 APM）
> 版本：v1.0 | 日期：2026-12-23
> 对应功能：MONITOR-18（浏览器埋点）、MONITOR-19（应用后端中转）、MONITOR-26（npm 发布）、MONITOR-27（魔方全皮肤接入）
> 相关文档：[MONITOR-18 浏览器埋点方案](MONITOR-18-浏览器埋点方案.md) | [SDK/JavaScript README](../SDK/JavaScript/README.md) | [NewLife.Cube 内置前端皮肤](https://github.com/NewLifeX/NewLife.Cube/blob/master/Doc/Api/内置前端皮肤.md)

## 0. 一分钟看懂

前端埋点的采集与两条上报链路已经实现，缺的是“能装到 npm 上”和“所有魔方皮肤默认可用”。

- **采集与上报已可用**：浏览器 SDK 支持页面加载、SPA 路由、JS/资源错误、fetch/XHR、Web Vitals、`sendBeacon` 离页冲刷和 W3C `traceparent` 透传；默认直报星尘，也可切换 `mode: 'relay'` 经应用后端转发。
- **npm 包已发布并可安装**：`@newlifex/stardust` 补齐 ESM/CJS/类型入口、异步 `bootstrap` 引导和发布流水线；2026-12-23 已发布 `1.1.0`（`latest`）与 `1.1.0-beta.20261223014027`（`beta`），`npm install @newlifex/stardust@1.1.0` 及 ESM/CJS 导入验证通过。
- **魔方皮肤采用宿主统一注入**：第三代 API 魔方的 11 套皮肤都由 NewLife.Cube 核心输出同一份 SPA 入口页，因此只在宿主做一次 loader 注入和 relay 端点，全部皮肤自动获得能力，不在 11 个前端里复制埋点代码。

## 1. 原状盘点

| 部分 | 原先完成度 | 证据与缺口 |
|------|-----------|------------|
| 浏览器自动埋点 | 已完成 | 页面、路由、错误、资源、fetch/XHR、Web Vitals 均已实现；SDK 全部 JS 测试通过 |
| 直报星尘 | 已完成 | 星尘服务端 `GET /stardust/browser-config`、`POST /stardust/browser-token` 与 `POST /Trace/Report` 均可用；短期 `bw_` 签名令牌绑定应用和来源 |
| 应用后端中转 | 已完成 | `POST /Trace/ReportRelay` 只接受应用令牌并强制归属应用；`Stardust.Monitors.BrowserRelayClient` 已提供转发客户端与测试 |
| 采样与开关 | 已完成（SDK 侧） | `sampleRate`、`ignoreUrls`、`disabled`、`excludes` 生效；未命中采样时异常仍上报 |
| npm 分发 | 部分完成 | 包名和元数据已经存在，但 `@newlifex/stardust` 在 npm 查询为 404，也没有发布流水线 |
| 魔方皮肤接入 | 未开始 | 11 套皮肤构建产物均无星尘 loader；宿主有服务端星尘连接能力但没有浏览器注入 |

审计发现的代码缺口已在本轮修复：

1. `loader.js` 在 `defer`/`async` 下 `document.currentScript` 为空时原先回退到最后一个 `<script>`，页面后面还有入口模块时会读错配置。
2. README 的 npm 示例把 `configUrl`/`tokenUrl` 传给同步 `init`，但浏览器构造函数并不消费它们，示例实际不会申请令牌。
3. 方案文档曾写入尚未实现的 `startSpan`、`beforeSend`、`setUser`、`optIn/optOut` 等能力，已按真实 API 纠正。
4. 星尘服务端原先只能靠外部 CDN 或自建静态服务托管 loader，浏览器直报/中转没有自托管脚本来源。

## 2. 方案选择

| 方案 | 做法 | 风险/成本 | 结论 |
|------|------|-----------|------|
| A. 每个皮肤各改一份 | 11 个前端各自引入 SDK、各自写初始化和配置 | 11 份重复代码；升级、采样策略和安全修复要同步 11 处；容易漏皮肤 | 不采用 |
| B. 把监控塞进 `@newlifex/cube` 前端包 | 共享包新增 `monitor` 子路径，各皮肤升级后调用 | 需要重新发布 `@newlifex/cube`，并修改依赖它的各皮肤 lockfile；仍要逐仓改入口；与埋点本身的可选性耦合 | 不作为主路径 |
| **C. 在魔方宿主统一注入（采用）** | NewLife.Cube 核心在 SPA 回退输出 `index.html` 时按设置注入星尘 loader，并提供 relay 端点 | 能力随 NewLife.Cube 包升级生效，需要一次核心发布和各皮肤升级依赖；修改集中在一个仓库 | **采用** |

选择 C 的关键理由：10 套独立皮肤和官方 Vue 都通过 `CubeSkinService` 的 `index.html` 回退输出入口页；宿主还已经通过 `AddStardust`/`StarSetting` 持有星尘服务地址与应用凭据。把注入放在这里，一次实现覆盖所有皮肤，也不要求每个前端再引入一个运行期依赖。

`@newlifex/stardust` 仍是独立的 npm 包：非魔方项目可用 npm 的 `bootstrap`/`init`，魔方宿主通过自托管 loader 消费同一份源码，两者行为一致。

## 3. 目标结构

### 3.1 直报模式（默认）

1. 魔方宿主输出入口页时注入 `<script src="{server}/stardust/sdk/loader.js" data-stardust-* defer>`；如果当前请求存在 `DefaultSpan.Current`，同时注入 `<meta name="traceparent">`，让 `page.load` 接上后端链路。
2. 星尘服务端的 `BrowserSdkController` 直接托管 `loader.js` 与 `browser.js`，不依赖外部 CDN。
3. loader 拉取配置端点、按契约申请 10 分钟短期 `bw_` 令牌，把埋点上报到星尘 `/Trace/Report`；浏览器的应用密钥为空。

### 3.2 中转模式

1. 宿主注入 `data-stardust-mode="relay"` 与 `data-stardust-report="/stardust/collect"`。
2. 浏览器把埋点 POST 到魔方宿主自己的 `/stardust/collect`，不携带星尘令牌。
3. 宿主用 `StarSetting` 的应用凭据创建 `BrowserRelayClient`，转发到星尘 `/Trace/ReportRelay`；星尘强制把数据归属到令牌对应应用，并保留浏览器真实 IP。

### 3.3 配置与安全边界

- 浏览器埋点默认关闭；在魔方设置中显式开启，且需要配置星尘服务地址与应用标识（可由现有 `StarSetting` 的 `Server`/`AppKey` 提供）。
- 直报跨域需要星尘服务端 `CorsOrigins` 允许魔方页面来源，并放行携带 `Authorization` 头的预检；生产必须启用 HTTPS。
- 中转端点只接受 POST/JSON、限制报文大小、校验来源并做基础限流；前端埋点是公开可写通道，数据可作为信号，不能当审计证据。
- 采集内容遵守最小化：默认不含 Cookie、Authorization、请求/响应体、表单值和 DOM 文本；URL 去掉查询串与 fragment。

## 4. 实施切片

| 切片 | 内容 | 验收 |
|------|------|------|
| S1 SDK 发布就绪 | 修 loader 自身脚本定位；新增异步 `bootstrap` 与 ESM 入口、类型声明；整理导出；README 纠偏 | `npm test` 92 通过；`node scripts/npm-pack-check.mjs` 通过；按包名真实 import 成功 |
| S2 星尘服务端自托管 | `/stardust/sdk/loader.js`、`/stardust/sdk/browser.js` 从程序集内嵌资源提供 | 新增 11 个端点用例通过；内容与 SDK 源码逐字节一致 |
| S3 npm 发布流水线 | master 发 beta、标签/手动发 latest；OIDC + token 兜底 + GitHub Packages；版本守卫与暂存审批说明 | 本地 YAML、pack、beta 版脚本与版本守卫均验证通过；待推送 GitHub 后真实运行；本地 `npm publish` 返回 `E404`，尚未上架 |
| S4 魔方宿主注入与 relay | CubeSetting 配置、SPA 回退注入、traceparent、中转端点与测试 | NewLife.Cube 构建通过；`StardustBrowserTests` 17 例、相关 Cube 测试合计 30 通过；中转经本地 OAuth/ReportRelay 桩验证；`publish-beta` 已推送 `NewLife.Cube 6.17.2026.1223-beta0142` 到 nuget.org 与 GitHub Packages |
| S5 全皮肤验证与文档 | 检查 11 套入口模板均具备注入位置且无重复 loader；更新功能清单与方案文档 | 11 套已构建入口均被真实 `CubeStardustBrowser.Inject` 成功注入到 `</head>` 前；官方 Vue 随 Cube 发布，10 套独立皮肤已升级 `NewLife.Cube` 依赖到 `6.17.2026.1223-beta0142`，本地源码与 nuget.org 还原两种方式均构建通过；功能清单、架构决策、MONITOR-18 与 Cube 接入文档已更新 |

## 5. 实际发布与运维

2026-12-23 的发布记录：

- `master` 推送触发 `publish-npm`（run 51220517814）：OIDC 发布因 `ENEEDAUTH` 失败，仓库 Secret `NPM_TOKEN` 兜底成功，发布 `@newlifex/stardust@1.1.0-beta.20261223014027` 到 npmjs（`beta` 标签）；GitHub Packages 同步发布成功。
- 手动触发 `workflow_dispatch`、`channel=latest`（run 51221448616）：兜底发布 `1.1.0`（`latest` 标签），GitHub Packages 同步成功。
- npm registry 查询确认 `dist-tags`：`latest=1.1.0`、`beta=1.1.0-beta.20261223014027`；全新消费者目录执行 `npm install @newlifex/stardust@1.1.0` 后，`@newlifex/stardust/browser` 的 ESM `bootstrap`/`init` 与 CommonJS 导入均返回函数，版本为 `1.1.0`。
- 本地 `npm publish` 仍因本机 npm 登录态失效返回 `E404`，不要用本机 token 直接发布；统一通过 GitHub Actions 的 `NPM_TOKEN` 兜底。OIDC Trusted Publisher 尚未完成验证，后续可在 npm 设置并移除 Secret 依赖。
- 魔方宿主随 NewLife.Cube `master` 推送触发 `publish-beta`（run 51220820658），成功发布 `NewLife.Cube 6.17.2026.1223-beta0142`（nuget.org 与 GitHub Packages，含 Core/Swagger/Vue）；nuget.org 索引可见后，10 套独立皮肤的 csproj 已升级到该版本并逐仓通过 NuGet 还原构建，提交已推送到各皮肤仓库 `master`。
- 后续核对修正：`BrowserController.GetConfig` 不再下发固定默认 `sampleRate=1.0`。此前该非空默认值会在 loader 合并配置时覆盖页面注入的 `data-stardust-sample`，导致魔方 `StardustBrowserSampleRate` 在直报模式下不生效；修正后服务端未配置应用级采样策略时省略该字段，本地采样率生效。Cube 侧无需改代码或重新发包。
