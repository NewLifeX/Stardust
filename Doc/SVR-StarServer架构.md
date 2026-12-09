# StarServer 架构

> 所属子系统：**SVR 服务端基础（横切）**（原 SVR）  
> 版本：v1.0 | 日期：2026-07-15  
> 对应模块：APP 应用管理 · CFG 配置中心 · REG 注册中心 · LOG 应用日志 · PLT 平台管理 · DBM 数据中间件 · SVR 基础能力  

---

## 1. 概述

StarServer（`Stardust.Server`）是星尘平台的服务端核心，提供所有面向客户端和 StarWeb 的 API 接口。基于 ASP.NET Core 构建，可横向扩展部署。

**核心职责：**
- 接受 StarAgent/App 客户端的登录、心跳、数据上报
- 接受 StarWeb 的管理操作请求
- 处理监控数据的统计计算
- 管理节点/应用/配置/注册/日志的生命周期

---

## 2. 分层架构

```
┌─────────────────────────────────────────────────────────────────┐
│                    Controller 层 (API 接口)                      │
│  NodeController  AppController  ConfigController  TraceController│
│  LogController   DeployController  GatewayController  OAuthCtrl  │
│  AgentDeployController  CubeController  ApiController            │
└──────────────────────────────┬──────────────────────────────────┘
                               │
┌──────────────────────────────┴──────────────────────────────────┐
│                    Service 层 (业务逻辑)                         │
│  NodeService  NodeOnlineService  NodeSessionManager              │
│  ConfigService  RegistryService  DeployService  GatewayService   │
│  TraceStatService  TraceItemStatService  AppDayStatService       │
│  MonitorService  AlarmService  AppOnlineService                  │
│  DataRetentionService  DotNetSyncService                         │
│  AgentDeployService  FileStorageService  RedisService            │
│  MySqlService  UplinkService  ApolloService  AIService           │
└──────────────────────────────┬──────────────────────────────────┘
                               │
┌──────────────────────────────┴──────────────────────────────────┐
│                    Stardust.Data (数据层)                        │
│  Nodes/  Entity/  Configs/  Monitors/  Deployment/  Gateway/    │
└──────────────────────────────┬──────────────────────────────────┘
                               │
┌──────────────────────────────┴──────────────────────────────────┐
│                    基础设施 (MySQL/SQLite/Redis/文件)            │
└─────────────────────────────────────────────────────────────────┘
```

---

## 3. 核心组件

### 3.1 API 控制器

| 控制器 | 路由 | 说明 | 对应模块 |
|--------|------|------|----------|
| `NodeController` | `/node` | 节点注册/心跳/升级/命令 | NODE |
| `AppController` | `/app` | 应用注册/心跳 | APP |
| `ConfigController` | `/config` | 配置拉取/设置 | CFG |
| `TraceController` | `/trace` | 监控数据上报 | APM |
| `LogController` | `/log` | 日志接收 | LOG |
| `DeployController` | `/deploy` | 发布接口 | PUB |
| `GatewayController` | `/gateway` | 网关配置下发 | GW |
| `OAuthController` | `/oauth` | OAuth 令牌服务 | PLT |
| `AgentDeployController` | `/agentdeploy` | Agent 远程部署 | NODE |
| `CubeController` | `/cube` | 魔方数据接口（附件等） | PUB |
| `OpenAIController` | `/v1` | OpenAI 兼容对话（`chat/completions`，非流式与SSE流式） | SVR |
| `ApiController` | `/api` | 系统信息/接口列表 | SVR |

### 3.2 核心服务

| 服务 | 说明 |
|------|------|
| `NodeService` | 节点管理：注册、心跳处理、在线状态 |
| `NodeOnlineService` | 节点在线会话管理 |
| `NodeStatService` | 节点统计计算 |
| `NodeSessionManager` | 节点 WebSocket 会话管理 |
| `ConfigService` | 配置中心核心：配置存储/版本/作用域 |
| `RegistryService` | 注册中心核心：服务注册/发现/解析 |
| `DeployService` | 发布核心：版本匹配/证书匹配/依赖检查 |
| `GatewayService` | 网关配置管理 |
| `TraceStatService` | 追踪统计（核心引擎，80% 资源） |
| `TraceItemStatService` | 埋点项统计 |
| `AppDayStatService` | 应用天统计 |
| `MonitorService` | 监控数据处理 |
| `AlarmService` | 告警触发服务 |
| `AppOnlineService` | 应用在线管理 |
| `AppSessionManager` | 应用会话管理 |
| `AppTokenService` | 应用令牌管理 |
| `OnlineService` | 在线状态基类 |
| `DataRetentionService` | 数据保留与清理 |
| `DotNetSyncService` | .NET 运行时同步 |
| `AgentDeployService` | 远程部署服务 |
| `FileStorageService` | 文件存储服务 |
| `RedisService` | Redis 代理服务 |
| `MySqlService` | MySQL 代理服务 |
| `ShardTableService` | 分表服务 |
| `UplinkService` | 上行链路服务 |
| `ApolloService` | Apollo 配置集成 |
| `AIService` | AI对话转发：OpenAI 兼容上游调用、模型白名单、错误收敛，支持非流式与 SSE 流式 |

### 3.3 注册中心与公共服务

- **外网服务**：服务信息开启 `Extranet` 后，注册中心使用提供者的公网出口 IP 作为服务地址主机；提供者上报回环地址（`localhost`/`127.0.0.1`/`[::1]`）时自动替换为公网 IP，`*`/`+`/`0.0.0.0`/`[::]` 通配地址同样替换。若提供者上报 `ExternalAddress`，优先使用用户实际访问的外网地址。
- **匿名访问边界**：`App/Login` 允许匿名，`AppAutoRegister`（默认开启）时新应用可自动注册并取得令牌；服务注册与发现接口仍需应用令牌，避免公网拓扑泄露。地图等公共服务由服务自身以 `[AllowAnonymous]` 暴露接口，匿名调用不经过注册中心。

---

## 4. 关键配置

通过 `StarServerSetting` 管理（存储在数据库 `StarServer` 分类）：

| 配置项 | 默认值 | 说明 |
|--------|--------|------|
| Port | 6600 | 服务端口 |
| DefaultLanguage | — | 登录/心跳/`/api` 下发的默认语言，留空时沿用核心配置 DefaultLanguage；应用通道按 `AppKind` 决定是否下发（Desktop/Mobile/Frontend 不下发，Web 服务端按服务端处理），节点通道仍下发；客户端可用 `StarOptions.AcceptPlatformLanguage=false` 或 `StarClient.AcceptPlatformLanguage=false` 忽略，`/api` 语言只影响进程内 |
| TokenSecret | — | JWT 令牌密钥 |
| TokenExpire | 7200 | 令牌有效期（秒） |
| SessionTimeout | 600 | 会话超时（秒） |
| AutoRegister | true | 节点自动注册 |
| AppAutoRegister | true | 应用自动注册 |
| WhiteIP | — | 准入白名单 |
| MonitorFlowPeriod | 5 | 监控流统计周期（秒） |
| MonitorBatchPeriod | 30 | 监控批统计周期（秒） |
| MonitorSavePeriod | 300 | 监控落盘周期（秒） |
| MonitorPatrolPeriod | 600 | 非热门应用巡检重算周期（秒） |
| MeterSampleTarget | 1000 | 心跳性能历史采样目标实例数；在线实例超过该值时按 ClientId 稳定哈希采样，0 表示不限制 |
| DataRetention | 3 | 数据保留天数 |
| EnableAI | false | 启用 AI 对话接口，已登录应用可调用 `/v1/chat/completions` |
| AIUrl | — | OpenAI 兼容上游地址，可填基础地址、`/v1` 地址或完整 chat/completions 地址 |
| AIKey | — | 上游访问密钥，作为 Bearer 令牌发送；留空表示上游免鉴权 |
| AIModels | — | 允许的模型清单，逗号分隔；首个为默认模型，请求未指定时使用；留空视为未配置 |
| AISystemPrompt | — | 默认系统提示词，消息未带 system 时追加到平台上下文之后 |

### 4.1 集群配置同步

StarServer 与 StarWeb 共用数据库时，`NewLife.Setting`（Core）、`SysConfig`、`XCodeSetting`、`StarSetting` 等启动期配置文件通过 `ConfigSyncManager`（NewLife.XCode）下发：

- Parameter 表 `Category={AppId}-{Scope}`，每键一行；StarWeb 用 `StarWeb-Core`，StarServer 用 `StarServer-Core`，互不冲突。
- StarWeb 的配置页优先读 Parameter，保存时同时写 Parameter 与本地；StarServer 无界面，可在 StarWeb 的「字典参数」页维护 `StarServer-*` 分类。
- 各实例启动完成后每 60 秒比较 Parameter 最新 `UpdateTime` 与本地文件/`.applied`；Parameter 更新则整份覆盖本地文件，本地更新则保留。
- 启用：

```csharp
services.AddConfigSync(o =>
{
    o.AppId = "StarServer";
    o.AddCommon();
    o.Add<StarSetting>("Star", skip: [nameof(StarSetting.Secret)]);
});
```

StarWeb 使用 Cube 提供的同名扩展，`AppId` 设为 `StarWeb`。事件经 `IEventBusFactory` 广播加速，无总线时轮询兜底；`StarServerSetting` 已是数据库 Provider，不参与文件同步。详见 XCode 文档《配置同步（ConfigSync）》。

> 本地联调：Cube/XCode 的新 API 尚未发布 NuGet 时，用 `-p:UseLocalNewLifeSource=true` 让 `Stardust.Data`/`Stardust.Web` 引用同级源码项目；正式发版时升级 `NewLife.XCode` 与 `NewLife.Cube.Core` 包版本。

---

## 5. 通信协议

### 5.1 客户端令牌鉴权

```
请求: POST /node/login  { code, secret, node: { UUID, ... } }
响应: { token, expire, code, secret }

后续请求: Authorization: Bearer {token}
```

### 5.2 心跳协议

```
请求: POST /node/ping  { token, ... }
响应: { time, config, commands: [...] }
```

### 5.3 配置拉取协议

```
请求: GET /config/getall?appId=xxx&token=xxx&version=N&scope=xxx
响应: { version, scope, configs: {...}, nextVersion, updateTime }
```

### 5.4 AI 对话协议

对外遵循 OpenAI Chat Completions 协议，单端点 + `stream` 开关，已登录应用以登录令牌作为 `api_key`：

```
请求: POST /v1/chat/completions
      Authorization: Bearer {appToken}
      { model?, messages: [{ role, content }], temperature?, max_tokens?, stream? }
响应: 200 application/json
      { id, object: "chat.completion", created, model, choices: [{ index, message, finish_reason }], usage }
错误: { error: { message, type, code } }，HTTP 状态码同步 400/401/403/429/500
```

流式对话（`stream: true`）：

```
请求: POST /v1/chat/completions  Authorization: Bearer {appToken}  { ..., "stream": true }
响应: text/event-stream
      data: { id, object: "chat.completion.chunk", created, model, choices: [{ index, delta: { role } }] }
      data: { ..., choices: [{ index, delta: { content } }] }
      data: { ..., choices: [{ index, delta: {}, finish_reason }] }
      data: [DONE]
错误: 未开始输出时回退 OpenAI 错误 JSON；已开始输出时写 data: { error }
```

> 上游地址与密钥由平台设置统一维护；转发前统一注入一条携带平台、应用与团队信息的 `system` 消息，详见 [AI-AI对话接口](AI-对话接口.md)。

> 详见各子模块架构文档。
