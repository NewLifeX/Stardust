# SRV — App 服务端架构

> 所属子系统：**SVR 服务端基础（横切）**（原 SRV）
> **版本**：v3.8 | **日期**：2026-07-26
> **覆盖模块**：AppController + RegistryService（应用接入服务端）
> **关联文档**：[Node服务端架构](SVR-Node服务端架构.md) · [Remoting服务端架构](SRV-Remoting架构.md)
> **定位**：本文档用于梳理 AppClient 应用从接入到下线的服务端全链路串联关系，非 API 参考手册。

---

## 1. 分层架构总览

```
AppController                RegistryService               CMD 层
（HTTP 入口）                （业务逻辑）                   （长连接下发）

/App/Login      ──→  RegistryService.Login       ──→  SessionManager
/App/Ping       ──→  RegistryService.Ping             ├─ AppSessionManager
/App/Logout     ──→  RegistryService.Logout           └─ AppCommandSession
/App/Notify     ──→  RegistryService.SetOnline            (WebSocket 全双工)
/App/SendCmd    ──→  RegistryService.SendCommand
/App/PostEvent  ──→  RegistryService.PostEvents
```

**关键关系**：
- `AppController` 继承 `BaseController`，接入 `BaseController.OnActionExecuting` 管线
- `RegistryService` 继承 `DefaultDeviceService<App, AppOnline>`，但与 NodeService 有显著差异
- `AppSessionManager` 继承 `SessionManager`，Topic=`AppCommands`，话题隔离
- `AppOnlineService` 独立维护应用在线记录的内存缓存（不经过 DefaultDeviceService 缓存层）

---

## 2. 控制器管线（每请求）

与 [Remoting 服务端架构](SRV-Remoting架构.md) 第 2 节一致。每个请求到达时：

```
OnActionExecuting
  ├─ 从对象池取 DeviceContext
  ├─ 提取 Token → DecodeToken → Jwt.Subject = app.Name
  ├─ GetDevice(name) → App.FindByName → ctx.Device = app
  └─ GetOnline(ctx) → AppOnline.FindBySessionID → ctx.Online = online
```

App 特有：`OnAuthorize` 中额外执行 IP 黑白名单校验（`app.MatchIp` + `project.MatchIp`），而非硬件指纹。

---

## 3. Node vs App 关键差异总览

| 维度 | NodeService | RegistryService |
|------|-------------|-----------------|
| **设备实体** | `Node` / `NodeOnline` | `App` / `AppOnline` |
| **SessionId 规则** | `ctx.Code`（节点编码 `359AB559`） | `ctx.ClientId`（应用实例 ID） |
| **GetOnline** | 按 Code 查 | 按 ClientId 查 |
| **鉴权方式** | 硬件指纹 `CheckNode` + 密钥 | IP 黑白名单 + 密钥 |
| **注册方式** | `BuildCode`（UUID散列→编码） | 应用名直接注册 |
| **登录 OnLogin** | 不自行持久化（交基类） | 自行调 `online.Update()`（需关联节点） |
| **心跳** | 更新 Node 表（Frameworks等）+ NodeOnline | 仅更新 AppOnline |
| **注销** | 检查下线告警 | 清理 AppOnlineService 内存缓存 |
| **额外功能** | DDNS、升级推送、dotNet安装 | **服务注册发现、健康检查** |
| **集群角色** | 被管理节点 | 服务提供者/消费者 |

---

## 4. 核心业务流程

### 4.1 登录 → 注册

```
POST /App/Login (Body: AppModel JSON, [AllowAnonymous])
    │
    ▼
AppController.Login(model)
    ├─ App.FindByName(model.AppId) → ctx.Device = app
    │
    └─ registryService.Login(ctx, request, "Http")
        │
        ├─ Authorize(ctx, request)                  ← RegistryService 重写
        │   ├─ app.MatchIp(ip) — IP 黑白名单
        │   ├─ app.Project.MatchIp(ip) — 项目 IP 过滤
        │   ├─ !app.Enable → 拒绝
        │   └─ 密钥验证（明文 → passwordProvider）
        │
        ├─ Register(ctx, request)                   ← 动态注册
        │   ├─ App.GetOrAdd(name) → 新应用
        │   ├─ 生成 Secret（Rand.NextString(16)）
        │   └─ Enable = AppAutoRegister 配置
        │
        ├─ OnLogin(ctx, request)                    ← RegistryService 重写
        │   ├─ app.DisplayName/Compile/Version 更新
        │   ├─ app.LastLogin/LastIP → app.Update()
        │   ├─ ctx.Online = GetOnline(ctx) ?? CreateOnline(ctx)
        │   ├─ online.NodeId = Node.FindByCode(inf.NodeCode)?.Id
        │   │   └─ 回退：Node.SearchByIP(inf.IP).FirstOrDefault()
        │   ├─ online.Version/Compile 更新
        │   └─ online.Update()                      ← 自行持久化（含节点关联）
        │
        ├─ (device as IEntity)?.Update()            ← 基类 Login 持久化设备
        └─ (ctx.Online as IEntity)?.Update()        ← 基类 Login 持久化在线
```

> **差异**：`RegistryService.OnLogin` 自行调用 `online.Update()`，因为需要关联节点信息（`online.NodeId`）。`NodeService.OnLogin` 不自行 Update，交给基类统一处理。

### 4.2 心跳流程

```
POST /App/Ping (Body: AppInfo JSON)
    │
    ▼
AppController.Ping(inf)
    └─ registryService.Ping(ctx, inf, null)
        └─ base.OnPing(ctx, request)                ← DefaultDeviceService
            └─ online2.Save(request, ctx)
                ├─ Fill(appInfo) + Save
                └─ AppMeter.WriteData（性能数据）
        │
        └─ AcquireCommands(ctx)                     ← 查询待下发命令
```

与 Node 心跳的差异：
- 不更新 App 表（Node 需要更新 Frameworks）
- 额外写 `AppMeter` 性能数据
- `Ping` 请求体中包含服务注册信息（`Service` 数组）
- 服务端始终按平台设置下发 `DefaultLanguage`，不区分应用；客户端可通过 `StarOptions.AcceptPlatformLanguage=false` 忽略
- 匿名 `/api` 的语言由客户端只应用到当前进程，不写入 `Core.config`；登录/心跳下发的语言才持久化

客户端侧的 `AppClient.OnPing` 在心跳成功后，取走 `Data/AppEvents.csv` 台账分批上报，成功后删除；上报失败时保留台账并追加失败事件，等待下一次心跳重试。节点与应用各用各的台账文件（`Data/NodeEvents.csv` / `Data/AppEvents.csv`），互不串扰。

### 4.3 注销流程

```
GET /App/Logout?reason=xxx
    │
    ▼
registryService.Logout(ctx, reason, "Http")
    ├─ base.Logout(ctx, reason, "Http")              ← DefaultDeviceService
    │   └─ SettleOnline + LongLink=false → Update
    │
    └─ _appOnline.RemoveOnline(ctx.ClientId)         ← AppOnlineService 内存缓存清理
```

---

## 5. 服务注册与发现（App 特有核心功能）

### 5.1 服务注册

App 心跳时携带 `Service[]` 数组，每个元素描述一个提供的服务：

```
Ping → RegisterService(app, service, model, online, ip)
    │
    ├─ 查找已有 AppService（按 ServiceId + Client 匹配）
    ├─ Singleton 模式：Client = 本地 IP（去进程 ID）
    │
    ├─ 新建/更新：
    │   ├─ Enable = app.AutoActive
    │   ├─ Scope = AppRule.CheckScope（作用域匹配）
    │   ├─ Tag / Version / Address 更新
    │   ├─ 地址处理：
    │   │   ├─ Extranet → 来源 IP
    │   │   ├─ 其他 → model.IP → localIp → 来源 IP
    │   │   └─ "://*" → 替换为实际 IP
    │   └─ svc.Save()
    │
    ├─ service.Providers = services.Count → Save
    └─ 新增实例 → HealthCheck(svc) 异步健康检测
```

### 5.2 服务发现

```
App Ping → Service[] 中的 Consume 字段
    └─ ResolveService(service, model, scope)
        ├─ AppService.FindAllByService(service.Id)
        ├─ 过滤：Enable + Healthy + Match(minVersion, scope, tags)
        ├─ 每个匹配实例 → ServiceModel { Address, Version, ... }
        └─ 返回 ServiceModel[]
```

### 5.3 服务注销

```
App Logout → UnregisterService(app, service, model, ip)
    ├─ 按 ServiceId + Client 查找 AppService
    ├─ svc.Enable = false → svc.Update()
    └─ service.Providers 更新 → Save
```

### 5.4 健康检查

```
RegisterService 中新实例 → HealthCheck(svc)
    ├─ 从 service.HealthAddress 拼装健康检查 URL
    ├─ HttpClient.GetStringAsync(url)
    ├─ 成功 → svc.Healthy = true, svc.CheckResult = response
    └─ 失败 → svc.Healthy = false, svc.CheckResult = exception
        └─ svc.CheckTimes++; svc.LastCheck = now → Update
```

### 5.5 服务变更通知

```
RegisterService/UnregisterService → NotifyConsumers(service, command)
    ├─ AppConsume.FindAllByService → 找出所有订阅者
    ├─ 对每个订阅应用 → SendCommand(app, "registry/register", model)
    └─ 消费者收到命令 → 重新 ResolveService → 刷新服务地址列表
```

---

## 6. 指令下发管线

```
外部平台 → POST /App/SendCommand (CommandInModel)
    │
    ▼ [AllowAnonymous] 但需应用令牌
AppController.SendCommand(model)
    └─ registryService.SendCommand(ctx, model)
        ├─ App.FindByName(model.Code) → 验证应用
        ├─ DecodeToken → Jwt → App.FindByName → 验证权限
        ├─ AllowControlNodes 权限检查
        └─ 回退到 SendCommand(app, model, user) 内部方法
            ├─ AppCommand 实体（就绪状态）→ Insert
            └─ sessionManager.PublishAsync(code, cmd, timeout)
                │
                ▼ 事件总线广播
            AppCommandSession 收到
                └─ WebSocket.SendAsync(commandJson)
                    │
                    ▼ 应用执行
            POST /App/CommandReply (HTTP)
                └─ registryService.CommandReply(ctx, model)
                    ├─ AppCommand.Status/Result 更新
                    └─ PublishResponseAsync → 广播回发起方
```

---

## 7. 会话与令牌

### 令牌颁发

App 登录成功后由 Controller 自行颁发令牌（不同于 Node 由基类颁发）：

```
AppController.Login
    ├─ registryService.Login(...) → 鉴权成功
    ├─ app.Enable → TokenService.IssueToken(app.Name, clientId)
    └─ LoginResponse { Token, Expire, Code?, Secret? }
```

### WebSocket 通知

与 Node 同构，`AppController.Notify()` → `HandleNotify(socket)`：

```
AppCommandSession
    ├─ Code = $"{app.Name}@{ctx.ClientId}"
    ├─ SetOnline = online => registryService.SetOnline(ctx, online)
    └─ WaitAsync() ← 长期持有
```

WebSocket 升级请求同样走完整 HTTP 管线（`OnAuthorize` → `ctx.Online` 已设置）。

---

## 8. RegistryService 重写清单

| 方法 | 用途 | 核心逻辑 |
|------|------|---------|
| `Authorize` | 鉴权 | IP 黑白名单 `app.MatchIp` + 密钥验证 |
| `Register` | 自动注册 | `App.GetOrAdd(name)` + 生成 Secret |
| `OnLogin` | 登录处理 | `app.Update`、关联 NodeId、`online.Update` 自行持久化 |
| `Logout` | 注销 | 基类结算 + `appOnline.RemoveOnline` 清理缓存 |
| `QueryDevice` | 查设备 | `App.FindByName` |
| `QueryOnline` | 查在线 | `AppOnline.FindBySessionId` |
| `GetSessionId` | 会话标识 | 返回 `ctx.ClientId`（应用实例 ID） |
| `AcquireCommands` | 查询命令 | 缓存 1000 条 + AppId 匹配过滤 |
| `CommandReply` | 命令响应 | AppCommand.Status/Result 更新 |
| `CreateEvent` | 事件实体 | 创建 AppHistory 并关联 NodeId/Client |
| `WriteHistory` | 写历史 | 创建 AppHistory + NodeId/Client 关联 |

### 业务方法（非虚方法重写）

| 方法 | 用途 |
|------|------|
| `RegisterService` | 服务注册 → AppService 新建/更新 |
| `UnregisterService` | 服务注销 → svc.Enable=false |
| `ResolveService` | 服务发现 → 过滤返回可用实例 |
| `HealthCheck` | 健康检查 → HTTP GET health URL |
| `NotifyConsumers` | 服务变更通知 → SendCommand 给所有订阅者 |
| `SendCommand(App, ...)` | 内部命令下发 → NodeCommand.Insert + PublishAsync |

---

## 9. 接口速查

| 端点 | 方法 | 用途 | 关键参数 |
|---|---|---|---|
| `/app/Login` | POST | 应用登录，返回 JWT + 平台语言 + 配置版本 | `AppId`、`Secret`、`Kind`、`Version` |
| `/app/Ping` | POST | 心跳，携带性能快照 | `Token`、`AppInfo{CPU, Memory, ...}` |
| `/app/Logout` | POST | 登出 | `Reason` |
| `/app/PostEvents` | POST | 上报事件 | `EventModel[]` |
| `/app/notify` | WS | 长连接通道（命令、配置变更） | `Token` |
| `/app/SendCommand` | POST | 向应用实例下发命令 | `CommandInModel` |
| `/app/CommandReply` | POST | 命令回执 | `CommandReplyModel` |
| `/app/RegisterService` | POST | 注册服务提供者 | `PublishServiceInfo{ServiceName, Address, Extranet}` |
| `/app/UnregisterService` | POST | 注销服务 | `PublishServiceInfo` |
| `/app/ResolveService` | POST | 服务发现 | `ConsumeServiceInfo{ServiceName, Scope}` |
| `/app/SearchService` | POST | 按名搜索服务 | `serviceName`、`key` |

**鉴权**：除 `Login` 外全部要求 `Authorization: Bearer {token}`。

---

## 10. 故障排查

### 10.1 应用登录失败

| 返回 | 原因 | 处理 |
|---|---|---|
| 401 密钥错误 | `Secret` 不匹配 | 检查配置；若策略允许可自助重注册（见 `ReRegisterModes`） |
| 401 应用不存在 | `AppId` 拼写错误 | 先在控制台创建应用 |
| 403 应用已禁用 | 管理员停用了应用 | 控制台启用 |
| 400 缺少 Kind | 旧版客户端未声明类型 | 客户端升级或显式指定 `Kind` |

### 10.2 应用在线但看板没数据

```
1. 检查 AppOnline 是否有该实例快照
   ├─ 无 → 心跳未建立（看 10.1）
   └─ 有但指标为空
        ├─ 埋点链路：检查 AppTracer.EnableMeter 与 TraceRule 黑名单
        └─ 心跳链路：检查应用是否真的在 Ping（看心跳计数）
```

### 10.3 服务发现返回空

| 检查项 | 说明 |
|---|---|
| `AppService.Healthy` | 健康检查失败会被置为不健康，解析时被过滤 |
| `AppService.Enable` | 被注销的服务 `Enable=false` |
| `Service.Scope` | 作用域不匹配（例如生产环境查了测试的服务名） |
| `Extranet` | 外网服务与内网服务的地址整形逻辑不同 |

### 10.4 服务注册后消费方拿不到地址

- 检查 **地址整形**：外网服务注册回环地址（127.0.0.1/localhost）时，服务端会用提供者真实公网 IP 替换，如果提供者本身没有公网 IP，替换会失败；
- 检查变更通知是否送达（`NotifyConsumers` 按"应用+命令+服务名"合并，可能延迟）；
- 让消费方主动调一次 `ResolveService` 验证。

### 10.5 应用实例日志拉不下来

| 现象 | 原因 |
|---|---|
| 下发后无回执 | 实例不在线，或客户端版本太旧不支持 `app/reportLog` |
| 回执成功但查不到 | 日志超出当天范围；只读实例自身日志目录 |
| 401 | 携带的 `X-Token` 与在线实例不匹配（旧客户端不带令牌则跳过校验） |

**边界**：只读实例自身日志目录、只上传当天尾部（默认 256KB、上限 512KB），不做节点任意文件浏览。

### 10.6 令牌频繁过期

- 检查客户端版本：旧版本可能未实现续期；
- 检查 `App.Period` 与令牌有效期是否匹配（心跳周期不应长于令牌有效期）；
- 服务端时间偏差会导致令牌提前失效，检查服务器时钟。

---

## 11. 相关文档

| 想知道什么 | 看这份 |
|---|---|
| 应用中心整体架构 | [APP 应用中心架构](APP-应用中心架构.md) |
| 节点侧接入链路 | [SVR-Node服务端架构](SVR-Node服务端架构.md) |
| 服务端整体 | [StarServer 架构](SVR-StarServer架构.md) |
| 重注册策略 | [APP 应用中心架构](APP-应用中心架构.md) §3.2 |
| 服务发现与健康检查 | [APP 应用中心架构](APP-应用中心架构.md) §4 |
| 实例日志 | [APP-2-应用实例日志上报](APP-2-应用实例日志上报.md) |
| 功能状态 | [功能清单](功能清单.md) §APP |
