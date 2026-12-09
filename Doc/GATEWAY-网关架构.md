# 网关中心 - StarGateway 架构

> 所属子系统：**GATEWAY 网关中心**（原 GW）  
> 版本：v1.0 | 日期：2026-07-15  
> 对应模块：GATEWAY 网关中心  
> 相关文档：[需求文档](需求文档.md) §3.11 | [功能清单](功能清单.md) §GW | [GW-7-网关竞品分析](GATEWAY-7-网关竞品分析.md) | [GW-8-网关使用指南](GATEWAY-8-网关使用指南.md)  

---

## 1. 定位与范围

StarGateway 是星尘的**流量入口**，服务对象是"星尘托管的 Web 应用"，不是通用 Web 服务器。

| # | 目标能力 | 不做 |
|:--:|---|---|
| 1 | **HTTP 转发**：域名/路径路由，支持 WebSocket 与静态文件 | ❌ HTTP/2、HTTP/3 |
| 2 | **SSL 证书**：平台管理并下发，网关终结 TLS | ❌ ACME 自动签发（由平台侧完成） |
| 3 | **与 Agent 联动**：空闲停应用、有请求秒起 | ❌ 限流熔断、Lua 扩展、邮件代理 |

**为什么要联动**：一台 4 GB 的小服务器上跑五六个 Web 应用，全部常驻会让内存吃紧；全部关掉又没人能访问。网关 + Agent 让"没人访问就睡，有访问就醒"成为默认行为，不需要人工干预。

**与 Nginx 的关系**：Nginx 是通用 Web 服务器，覆盖面极大；StarGateway 只覆盖"星尘托管的 Web 应用"这一个场景，把三件事做扎实。需要 Nginx 全功能时，二者可以并存（Nginx 在前，StarGateway 在后）。

---

## 2. 系统整体架构图

展示 StarGateway、StarAgent 与业务应用之间的拓扑关系与职责划分。

```mermaid
flowchart TD
    Internet((互联网流量\n*.newlifex.com)) -->|HTTP/HTTPS\n80/443| SG

    subgraph Server [单台服务器 / 节点]
        direction TB
        
        SG["🛡️ StarGateway\n域名路由 | SSL终结 | WebSocket代理\n负载均衡 | 空闲计时 | 端口探测"]
        
        SA["🤖 StarAgent\n系统级服务 | 进程守护\n本地 API: 127.0.0.1"]

        subgraph Apps [业务应用池 - 按需启停]
            direction LR
            AppA[App-A :5001\n🟢 运行中]
            AppB[App-B :5002\n⚪ 已休眠]
            AppC[App-C :5003\n🟢 运行中]
        end
    end

    %% 流量转发
    SG ==>|直接转发| AppA
    SG ==>|直接转发| AppC
    
    %% 控制与守护
    SG <-->|本地 HTTP API\n通知启停 / 状态同步| SA
    
    SA -.->|守护/异常拉起| SG
    SA -.->|启停控制| AppA
    SA -.->|启停控制| AppB
    SA -.->|启停控制| AppC

    %% 样式
    classDef gateway fill:#2c3e50,stroke:#3498db,stroke-width:2px,color:#fff;
    classDef agent fill:#8e44ad,stroke:#9b59b6,stroke-width:2px,color:#fff;
    classDef appRun fill:#27ae60,stroke:#2ecc71,stroke-width:2px,color:#fff;
    classDef appSleep fill:#95a5a6,stroke:#bdc3c7,stroke-width:2px,color:#fff,stroke-dasharray:5;
    
    class SG gateway;
    class SA agent;
    class AppA,AppC appRun;
    class AppB appSleep;
```

---

## 3. 请求唤醒流程（冷启动）

展示当应用处于休眠状态时，流量到达后的完整交互时序。

```mermaid
sequenceDiagram
    actor User as 用户浏览器
    participant SG as StarGateway
    participant SA as StarAgent (本地API)
    participant App as 目标应用 (App-B)

    User->>SG: 1. 请求 https://app-b.newlifex.com
    SG->>SG: 2. 域名路由匹配 -> 目标 :5002
    SG->>SG: 3. TCP 探测 :5002 端口
    
    alt 端口已监听 (应用运行中 🟢)
        SG-->>User: 直接转发请求，返回 200 OK
    else 端口未监听 (应用已休眠 ⚪)
        SG-->>User: 4. 返回 503 Service Unavailable (或加载中提示页)
        SG->>SA: 5. POST /api/start {app: "app-b"}
        SA->>App: 6. 启动进程 (App-B)
        SA-->>SG: 7. 返回 202 Accepted (启动中)
        
        loop 每秒探测一次 (直至 StartupTimeout)
            SG->>SG: 8. TCP 探测 :5002
        end
        
        SG->>SG: 9. 端口就绪，重置空闲计时器
        Note over User,SG: 10. 用户刷新或前端自动重试
        User->>SG: 11. 重试请求
        SG->>App: 12. 转发请求
        App-->>User: 13. 返回 200 OK
    end
```

---

## 4. 空闲回收流程（自动休眠）

展示应用长时间无流量时的资源回收时序。

```mermaid
sequenceDiagram
    participant SG as StarGateway
    participant SA as StarAgent (本地API)
    participant App as 目标应用 (App-B)

    Note over SG: App-B 持续无流量访问
    SG->>SG: 1. 空闲计时器达到 15 分钟 (可配)
    
    SG->>SA: 2. POST /api/stop {app: "app-b"}
    SA->>App: 3. 发送 SIGTERM (请求优雅关闭)
    
    alt 进程在超时前正常退出
        App-->>SA: 4a. 进程退出
    else 超时未退出
        SA->>App: 4b. 发送 SIGKILL (强制杀死)
        App-->>SA: 5b. 进程退出
    end
    
    SA-->>SG: 6. 返回 200 OK (已停止)
    SG->>SG: 7. 标记 App-B 为休眠状态 ⚪
    Note over SG,App: 8. 内存释放完成 ♻️
```

---

## 5. WebSocket 代理流程（升级握手）

展示客户端通过 HTTP Upgrade 机制建立 WebSocket 长连接的完整交互。

```mermaid
sequenceDiagram
    actor Client as 客户端 (浏览器/WS客户端)
    participant SG as StarGateway
    participant Backend as 后端应用

    Client->>SG: 1. HTTP GET /ws
    Note over Client,SG: Headers: Connection: Upgrade\nUpgrade: websocket\nSec-WebSocket-Key: xxx\nSec-WebSocket-Version: 13

    SG->>SG: 2. 路由匹配 -> 目标 :5002
    SG->>SG: 3. 检查路由允许 WebSocket ✅
    SG->>SG: 4. 首次记录访问日志 + APM Span
    SG->>Backend: 5. 透传原始 Upgrade 请求
    Note over SG,Backend: 保留所有 Sec-WebSocket-* 头部

    Backend-->>SG: 6. HTTP 101 Switching Protocols
    Note over Backend,SG: Headers: Connection: upgrade\nUpgrade: websocket\nSec-WebSocket-Accept: xxx\nSec-WebSocket-Protocol: (可选)

    SG-->>Client: 7. 透传 101 响应
    Note over SG: 标记连接为 "已升级" ✅
    Note over SG: 后续帧跳过 HTTP 解析/日志/Span

    par 双向帧转发 (TCP 透传)
        Client->>SG: 8a. WebSocket 数据帧 (掩码)
        SG->>Backend: 8b. 原样转发 (去除掩码由客户端协议处理)
        Backend-->>SG: 9a. WebSocket 数据帧
        SG-->>Client: 9b. 原样转发
    end

    Note over Client,Backend: Ping / Pong / 关闭帧同样透明转发

    Client->>SG: 10. Close 帧
    SG->>Backend: 11. 透传 Close 帧
    Backend-->>SG: 12. Close 帧回应
    SG-->>Client: 13. 透传 Close 帧回应
    Note over SG: 连接关闭，释放资源
```

## 6. 设计亮点总结

1. **TCP 探测解耦**：Gateway 不依赖 Agent 回报状态，直接探测端口，最真实反映应用是否具备服务能力。
2. **503 降级与重试**：冷启动期间不阻塞 Gateway 线程，通过 503 状态码让客户端（或前端 JS）自动重试，体验平滑。
3. **优雅与强制结合**：停止应用时先发 `SIGTERM` 给 .NET 应用处理收尾工作，超时再 `SIGKILL`，保证数据不丢失。
4. **WebSocket 零开销透传**：升级握手完成后，Gateway 在 TCP 层面透明转发帧数据，不解析帧内容、不产生额外日志和 APM Span，对长连接场景零性能影响。
5. **路由级 WebSocket 开关**：每路由可独立控制是否允许 WebSocket 升级，避免非目标路由被利用为 WebSocket 隧道。
6. **仅首次日志规则**：WebSocket 升级请求以外的帧不产生访问日志和链路追踪 Span，大幅降低长连接日志量。

---

## 7. 实现细节

### 7.1 代码结构

```
StarGateway/
├─ Program.cs              宿主启动
├─ Host.cs                 主循环与配置刷新
├─ InitService.cs          初始化：从 StarServer 拉配置
├─ MyService.cs            后台服务（空闲巡检）
├─ Setting.cs              StarGatewaySetting（端口/空闲时长/刷新周期）
├─ Proxy/
│  ├─ ProxyServer.cs       监听与连接接入
│  ├─ ProxySession.cs      单连接会话状态机
│  ├─ HttpReverseProxy.cs  HTTP 解析、路由、转发、联动 Agent
│  ├─ StaticFileHandler.cs 静态文件与 SPA fallback
│  └─ NATProxy.cs          TCP/UDP 转发（预留，未接入入口）
└─ Locales/                多语言词表
```

### 7.2 本机联动的实现

Gateway 与 Agent 之间走**本机 UDP RPC**，而非 HTTP。原因：

- 回环 UDP 不经过 TCP 握手，延迟低；
- Agent 的本地 API（`LocalApiServer`）本来就以 UDP 暴露；
- 局域网广播发现与健康探测用匿名 `Info`，启停等敏感操作必须带令牌。

```
StarGateway                                    StarAgent
    │                                              │
    │  ApiClient("udp://127.0.0.1:5500")            │
    │  InvokeAsync<ServiceOperationResult>(         │
    │     "StartService",                           │
    │     { serviceName, token = LocalApiToken.Read() })
    ├─────────────────────────────────────────────▶│
    │                                              │ 常量时间校验 token
    │                                              │ 启动服务进程
    │◀─────────────────────────────────────────────┤ {Success, Message}
    │                                              │
    │  之后每秒 TCP 探测目标端口，最多等 StartupTimeout │
    │  端口就绪 → 转发请求                            │
```

**令牌来源**：Agent 启动时生成随机令牌，写入自身目录（Linux 0600、Windows 仅 SYSTEM/管理员/当前用户），并复制到系统共享位置；Gateway 以相同路径读取（`LocalApiToken.Read()`）。`StartService`/`StopService`/`GetServices`/`RestartService`/`SetServer` 全部做常量时间校验。

### 7.3 空闲回收的实现

`HttpReverseProxy.CheckIdleBackends()` 由后台服务周期调用：

| 参数 | 默认 | 说明 |
|---|:---:|---|
| `IdleTimeout` | 900 秒 | 超过此时长无请求的上游视为空闲 |
| `HealthCheckInterval` | 10 秒 | 端口探测间隔 |
| `ConfigRefreshInterval` | 15 秒 | 从 StarServer 刷新路由与证书的间隔 |
| `StartupTimeout` | 可配 | 冷启动后等待端口就绪的最长时间 |

**判定条件**：`(now - lastAccess) > IdleTimeout && !node.IsHealthy`。必须同时满足"长时间无流量"和"当前未运行"，避免把正在处理长请求的应用误停。

### 7.4 与注册中心的协同

路由的目标地址可以来自两种来源：

| 来源 | 场景 | 更新方式 |
|---|---|---|
| 静态路由 | 固定 IP/端口的上游 | 控制台维护 |
| 服务发现 | 注册中心里的服务名 | 按 `Service` 解析出健康实例 |

服务发现模式下，Gateway 定期向 StarServer 请求解析结果，把 `Healthy && Enable` 的实例作为上游池，天然获得负载均衡与故障剔除。

### 7.5 当前进度与差距

| 能力 | 状态 | 说明 |
|---|:---:|---|
| HTTP 转发 | ✅ | 含 WebSocket、静态文件、SPA fallback |
| SSL 证书 | ✅ | 证书由 StarServer 管理并下发，网关终结 TLS |
| 空闲回收 | ✅ | `CheckIdleBackends` + `IdleTimeout` |
| 冷启动拉起 | ✅ | 本机 RPC `StartService` + 端口轮询 |
| 路由/集群/节点管理 | ✅ | 控制台与配置下发 |
| **联动路径自动化测试** | ❌ | 目前只有手工验证，是最大缺口 |
| 健康检查主动探测 | 🟡 | 有端口探测，缺 HTTP 语义探测（如 `/health`） |
| NAT 转发 | 🟡 | `NATProxy` 已实现但未接入运行入口 |
| HTTP/2、限流熔断 | ❌ | 明确不在范围内 |

---

## 8. 数据模型

网关配置集中在 Stardust.Data/Gateway/，全部由 StarServer 管理，网关启动时拉取。

| 实体 | 关键字段 | 说明 |
|---|---|---|
| GatewayRoute（网关路由） | ProjectId、Name、Enable、Priority、Domain、Path、Methods、Headers、ClusterId、WebSocket | 路由规则。Priority 决定匹配顺序；ClusterId 指向上游集群 |
| GatewayCluster（网关集群） | Name、Enable、Remark | 上游集群定义，一组负载均衡目标 |
| GatewayNode（网关节点） | ClusterId/Code、Address、Weight、Healthy、LastActive | 集群内的上游实例，Weight 用于加权负载均衡 |
| GatewayCert（网关证书） | Domain、CertFile、KeyFile、Expire、Enable | SSL 证书，按域名匹配 |
| GatewayConfig | — | 网关本地兜底配置（服务端不可达时使用） |

### 8.1 路由匹配能力

| 字段 | 作用 | 例子 |
|---|---|---|
| Domain | 域名匹配 | pp.example.com，留空匹配全部 |
| Path | 路径前缀匹配 | /api |
| Methods | HTTP 方法过滤 | GET,POST |
| Headers | 请求头匹配 | X-Tenant: a |
| Priority | 匹配优先级 | 数值越大越先匹配 |
| StripPrefix | 转发时是否剥离路径前缀 | 用于 /api/xx → 上游 /xx |
| AddHeaders | 追加请求头 | 透传租户、追踪 ID |

### 8.2 静态与 SPA

| 字段 | 作用 |
|---|---|
| StaticRoot | 静态文件根目录，非空时走静态处理 |
| IndexFile | 默认首页文件（默认 index.html） |
| DirectoryBrowse | 是否允许目录浏览（默认关闭） |
| IsStaticRoute | 标记为纯静态路由，不转发到上游 |
| SPAFallback | 未命中的路径回退到 IndexFile（Vue/React 路由必需） |

**SPAFallback 为什么必要**：SPA 的前端路由（如 /apps/1）在服务端不存在对应文件，没有 fallback 会 404。

### 8.3 关系图

`
┌──────────────┐
│ GatewayRoute │ 路由规则（域名/路径/方法/头 + Priority）
└──────┬───────┘
       │ ClusterId
       ▼
┌──────────────┐
│GatewayCluster│ 上游集群
└──────┬───────┘
       │ 1:N
       ▼
┌──────────────┐
│ GatewayNode  │ 上游实例（Address/Weight/Healthy）
└──────────────┘

┌──────────────┐
│ GatewayCert  │ 证书（按 Domain 匹配）
└──────────────┘
`

**配置下发**：网关启动时调用 GatewayController.GetConfig（6600）拉取；之后每 ConfigRefreshInterval（默认 15 秒）刷新一次。服务端不可达时使用本地 gateway.json 兜底，保证已配置的应用继续可访问。

---

## 9. 配置项速查

`StarGatewaySetting`（`appsettings.json` 或网关目录下的配置文件）：

| 配置 | 默认 | 作用 | 调错会怎样 |
|---|:---:|---|---|
| `Port` | 8800 | 监听端口 | 改了要和路由/防火墙同步 |
| `StarServer` | 空 | 中心服务端地址 | 空则无法拉配置，只能读本地 `gateway.json` |
| `LocalConfigFile` | `gateway.json` | 本地兜底配置 | 服务端不可达时用它对内提供服务 |
| `TokenSecret` | 空 | 与 StarServer 通信的凭据 | 错误则配置拉取被拒 |
| `AdminToken` | 空 | 管理接口令牌 | 空则管理接口关闭 |
| `HealthCheckInterval` | 10 秒 | 上游健康探测间隔 | 太小增加探测开销，太大故障发现慢 |
| `ConfigRefreshInterval` | 15 秒 | 拉取路由与证书的间隔 | 改完路由要等这么久生效 |
| `IdleTimeout` | 900 秒 | 空闲多久停应用 | 太小会把低频访问应用反复启停，反而更耗资源 |
| `Debug` | true | 详细日志 | 生产建议关，日志量大 |

**调优建议**：`IdleTimeout` 不要低于 300 秒。低于这个值时，一个每小时被访问一次的应用会经历"停 → 起 → 停"的循环，冷启动的开销可能超过它省下的内存。

---

## 10. 故障排查

| 现象 | 可能原因 | 排查步骤 |
|---|---|---|
| 全部请求 502 | 上游应用未启动且联动失败 | ① 手工 `curl` 上游端口；② 看网关日志有无 `Failed to start service`；③ 检查 `local.token` 是否可读 |
| 请求第一次 503，刷新后正常 | 这是**预期行为**（冷启动） | 若频繁出现，说明 `IdleTimeout` 太小 |
| 配置改了不生效 | 未到 `ConfigRefreshInterval` | 等 15 秒或重启网关 |
| 网关启动后无路由 | 拉配置失败 | 检查 `StarServer` 地址与 `TokenSecret`；看日志有无鉴权失败 |
| 应用被反复启停 | `IdleTimeout` 过小，或空闲判定的"未运行"条件误判 | 调大 `IdleTimeout`；检查应用是否真的在跑 |
| WebSocket 连不上 | 路由未开启 WebSocket | 在路由配置里勾选允许升级 |
| 证书浏览器报警 | 证书未下发或已过期 | 控制台查看证书状态；重新下发 |

**日志关键字**：`Idle recycle`（空闲回收）、`Cold start: trying to wake`（冷启动）、`StarAgent StartService`（联动结果）、`Failed to start service`（联动失败）。

---

## 11. 相关文档

| 想知道什么 | 看这份 |
|---|---|
| 竞品对比 | [GATEWAY-7-网关竞品分析](GATEWAY-7-网关竞品分析.md) |
| 安装配置 | [GATEWAY-8-网关使用指南](GATEWAY-8-网关使用指南.md) |
| 节点代理与本机 API | [StarAgent 架构](NODE-StarAgent架构.md) |
| 证书管理 | [DEPLOY-24-证书下发](DEPLOY-24-证书下发.md) |
| 功能状态 | [功能清单](功能清单.md) §GATEWAY |
