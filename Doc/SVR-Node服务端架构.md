# SRV — Node 服务端架构

> 所属子系统：**SVR 服务端基础（横切）**（原 SRV）
> **版本**：v3.8 | **日期**：2026-07-26
> **覆盖模块**：NodeController + NodeService（节点接入服务端）
> **关联文档**：[App服务端架构](SVR-App服务端架构.md) · Remoting 服务端架构
> **定位**：本文档用于梳理 StarAgent 节点从接入到下线的服务端全链路串联关系，非 API 参考手册。

---

## 1. 分层架构总览

```
NodeController                NodeService                  CMD 层
（HTTP 入口）                 （业务逻辑）                  （长连接下发）

/Node/Login     ──→  NodeService.Login       ──→  SessionManager
/Node/Ping      ──→  NodeService.Ping             ├─ NodeSessionManager
/Node/Logout    ──→  NodeService.Logout           └─ NodeCommandSession
/Node/Notify    ──→  NodeService.SetOnline            (WebSocket 全双工)
/Node/Upgrade   ──→  NodeService.Upgrade
/Node/SendCmd   ──→  NodeService.SendCommand
/Node/PostEvent ──→  NodeService.PostEvents
```

**关键关系**：
- `NodeController` 继承 `BaseController`，接入 `BaseController.OnActionExecuting` 管线（令牌解码、Device/Online 预加载）
- `NodeService` 继承 `DefaultDeviceService<Node, NodeOnline>`，重写 `OnLogin/OnPing/Authorize/Register/SetOnline` 等方法实现节点特有逻辑
- `NodeSessionManager` 继承 `SessionManager`，Topic=`NodeCommands`，话题隔离
- WebSocket 升级请求也走完整 HTTP 管线，`ctx.Device` 和 `ctx.Online` 在 `HandleNotify` 中均已可用

---

## 2. 控制器管线（每请求）

与 Remoting 服务端架构 第 2 节一致。每个请求到达时：

```
OnActionExecuting
  ├─ 从对象池取 DeviceContext
  ├─ 提取 Token → DecodeToken → Jwt.Subject = node.Code (如 "359AB559")
  ├─ GetDevice(code) → Node.FindByCode → ctx.Device = node
  └─ GetOnline(ctx) → NodeOnline.FindBySessionID → ctx.Online = olt
```

Node 特有：`OnAuthorize` 重写中额外执行 `CheckNode`（硬件指纹校验：UUID/Guid/Serial/Mac/Disk）。

---

## 3. 核心业务流程

### 3.1 登录 → 注册 → LoginTime 持久化

```
POST /Node/Login (Body: LoginInfo JSON, [AllowAnonymous])
    │
    ▼
NodeController.Login(data)
    ├─ 反序列化 LoginInfo（兼容旧版 XCoder 请求体）
    ├─ Node.FindByCode(code) → ctx.Device = node
    │
    └─ nodeService.Login(ctx, request, "Http")
        │
        ├─ Authorize(ctx, request)                  ← NodeService 重写
        │   ├─ CheckNode 硬件指纹校验
        │   │   ├─ UUID/Guid/Serial/Mac/Disk 逐个比对
        │   │   └─ 匹配度 < NodeCodeLevel → 拒绝
        │   ├─ 密钥验证（明文 → MD5+盐值）
        │   └─ 失败 → Register(ctx, request)
        │       └─ AutoRegister
        │           ├─ BuildCode（NodeCodeFormula → CRC/MD5 → 8位hex）
        │           ├─ QueryByInfo（硬件指纹匹配旧节点）
        │           ├─ 生成 Secret（Rand.NextString(16)）
        │           └─ node.Save()
        │
        ├─ OnLogin(ctx, request)                    ← NodeService 重写
        │   ├─ node.ProductCode = inf.ProductCode
        │   ├─ node.FixNameByRule()
        │   ├─ node.Login(inf.Node, ip)
        │   │   ├─ node.Fill(di) → OS/Version/UUID/Macs/...
        │   │   ├─ node.Logins++; LastLogin/LastActive = now
        │   │   ├─ node.FixArea()（IP 转地区）
        │   │   └─ node.Save()
        │   ├─ ctx.Online = GetOnline(ctx) ?? CreateOnline(ctx)
        │   ├─ olt.LoginTime = DateTime.Now          ← 内存设置
        │   ├─ olt.Fill(inf.Node)                    ← IP/Gateway/Dns/Memory/...
        │   ├─ WriteHistory("节点鉴权", true)
        │   ├─ CheckOnline(node)                     ← 恢复上线告警
        │   └─ CheckNodeIPChange(node, ip, oldIp)    ← DDNS 检测
        │
        ├─ (device as IEntity)?.Update()             ← 基类 Login 持久化设备
        └─ (ctx.Online as IEntity)?.Update()         ← 基类 Login 持久化 LoginTime
            │
            ▼
        LoginResponse { Token, Expire, Name, ServerTime }
```

> **约定**：`OnLogin` 仅设置属性不持久化。LoginTime 和 Fill 数据由基类 `Login` 在 return 前统一 `Update`。

### 3.2 心跳流程

#### HTTP Ping（每 60 秒）

```
POST /Node/Ping (Body: PingInfo JSON)
    │
    ▼ BaseController 管线（令牌验证 → ctx.Device/ctx.Online 已加载）
    │
NodeController.Ping(inf)
    └─ nodeService.Ping(ctx, inf, response)
        │
        ├─ OnPing(ctx, request)                      ← NodeService 重写
        │   ├─ node.IP/Gateway 更新
        │   ├─ node.UpdateIP/FixArea/FixNameByRule
        │   ├─ node.Frameworks 更新（取最大版本）
        │   ├─ node.Update()                         ← 每 10 分钟
        │   └─ base.OnPing(ctx, request)             ← DefaultDeviceService
        │       └─ ctx.Online ?? CreateOnline(ctx)   ← Online 已有 → 跳过
        │           └─ online2.Save(request, ctx)
        │               ├─ Fill(ping) → CpuRate/Memory/Disk/Process/...
        │               ├─ CreateData(ping) → NodeData.Insert
        │               └─ Save() → NodeOnline.Update
        │
        ├─ AcquireCommands(ctx)                      ← 检查待下发命令
        └─ 令牌 10 分钟内到期（或临时放行下确认签名有效且已过期）→ IssueToken 续期
```

#### WebSocket 心跳（长连接，每 10 秒）

```
GET /Node/Notify (Upgrade: websocket, Authorization: Bearer xxx)
    │
    ▼ BaseController 管线（WS 升级也是 HTTP 请求 → OnAuthorize → ctx.Device/ctx.Online 已设）
    │
NodeController.Notify()
    └─ HandleNotify(socket)
        ├─ new NodeCommandSession(socket)
        │   ├─ Code = node.Code
        │   ├─ SetOnline = online => nodeService.SetOnline(ctx, online)
        │   └─ sessionManager.Add(session)
        └─ WaitAsync() ← 长期持有
            │
            ├─ 连接建立 → SetOnline(ctx, true)
            │   └─ olt.LongLink = true → olt.Update()
            │
            ├─ 心跳消息 → 复用 ctx.Online → 不触发 CreateOnline
            │
            ├─ 命令响应 → CommandReply(ctx, model)
            │
            └─ 断开 → SetOnline(ctx, false)
                ├─ 检查 session.Active（防旧会话覆盖新会话）
                └─ olt.LongLink = false → olt.Update()
```

### 3.3 注销 → 在线时长结算

```
GET /Node/Logout?reason=模拟运行停止
    │
    ▼
nodeService.Logout(ctx, reason, "Http")
    └─ base.Logout(ctx, reason, source)              ← DefaultDeviceService
        ├─ WriteHistory("Http设备下线", msg)
        │   └─ msg = "模拟运行停止 [X5/359AB559]登录于xxx，最后活跃于xxx"
        │
        ├─ SettleOnline(online, device)
        │   ├─ LoginTime > 2000 → OnSettleOnline(online, device)
        │   │   └─ delta = UpdateTime - LoginTime
        │   │   └─ node.OnlineTime += delta → node.Update()
        │   └─ LoginTime = DateTime.MinValue          ← 防重复结算守卫
        │
        ├─ LongLink = false
        └─ entity.Update()
            │
            ▼
        NodeOnlineService.CheckOffline(node, "注销")
            └─ AlarmOnOffline=true → 发送下线告警
```

### 3.4 升级检查

```
GET /Node/Upgrade?channel=Release
    │
    ▼
nodeService.Upgrade(ctx, channel)
    ├─ ProductRelease.GetValids(channel)
    │   └─ release.MatchPackage(node) → ProductPackage
    │       ├─ 匹配 OS/Kind/Runtime → 返回安装包
    │       └─ node.LastVersion 去重
    │
    └─ 回退：NodeVersion 旧逻辑
        └─ node.Match(version) → 返回版本
```

> 版本优先级：`ProductRelease` 一旦匹配到可用安装包，本次只走新路径；即使因去重、退避或最大下发次数被拦截而返回空，也不会再回退到 `NodeVersion`，避免产品版本与节点版本互相覆盖。

> 升级范围：`ProductRelease.Enable` 控制自动升级；上传发布总包默认不启用，管理员可通过产品版本列表的「升级到版本」选择节点手动升级，手动指定版本不要求该版本已启用（`MatchPackage(node, false)`）。

> 临时放行：`StarServerSetting.AllowAnonymousNodeAccess` 默认关闭。开启后，令牌校验失败（含过期）但令牌中解析出的节点存在且启用的请求，仍可调用 `Ping`、`Upgrade` 与 `Notify`，后续沿用正常心跳、升级和 WebSocket 命令通道流程（升级仍按原指纹去重并写升级记录）。用于救援无法自动重新登录的旧版 StarAgent，救回后关闭；不修改表结构。
> 若请求携带的访问令牌签名有效且确已过期，`Ping` 在临时放行时会补发新令牌，并写一条 `RefreshToken` 节点历史（备注含 `temporaryAccess=true` 与旧过期时间），节点据此恢复自动鉴权；常规到期前续期和普通心跳不写历史，签名无效或刷新令牌不换发访问令牌。
> `Notify` 放行恢复 WebSocket 命令通道；连接建立时若没有在线记录，会补建 `NodeOnline`（`LongLink=true`），后续由 WebSocket Ping 刷新，使节点在在线页可见并可被选中下发命令。它不代替 HTTP 心跳，不会刷新节点 `LastActive`、心跳次数等心跳指标；只剩 `Notify` 重连的旧代理可在在线页选择后推送 `node/restart` 救回，或由主机侧重启代理重新登录。

### 3.5 dotNet 运行时推送（节点特有）

```
登录或心跳中触发：
CheckDotNet(node, baseUri, ip)
    ├─ NodeVersion 策略匹配（ProductCode=dotNet、启用、Match(node)）
    ├─ 节流去重（nodeNet: 缓存 600 秒，避免重复推送）
    └─ 推送 "framework/install" 命令 → SendCommand
```

> DotNetPackage 安装包表只服务手工推送（节点框架页批量安装、框架推荐），不参与自动推送。
> 手工推送时版本可留空或选"自动（最新）"，按节点自动匹配最新启用包，并做操作系统与 GLIBC 兼容性检查，不兼容的节点跳过并回报原因。

### 3.6 DDNS 动态域名解析（节点特有）

```
登录/心跳中检查 IP 变化：
CheckNodeIPChange(node, ip, oldIp)
    ├─ 查找该节点的域名记录（DomainProvider + DomainRecord）
    ├─ IP 变化 → 调用阿里云/腾讯云/UCloud DNS API 更新 A 记录
    └─ 写历史 "更新DNS"
```

---

## 4. 指令下发管线

```
外部平台 → POST /Node/SendCommand (CommandInModel)
    │
    ▼ [AllowAnonymous] 但需应用令牌
NodeController.SendCommand(model)
    └─ nodeService.SendCommand(ctx, model)
        ├─ Node.FindByCode(model.Code) → 验证节点
        ├─ App.FindByName(Jwt.Subject) → 验证应用权限
        ├─ NodeCommand 实体（就绪状态）→ Insert
        └─ sessionManager.PublishAsync(code, cmd, timeout)
            │
            ▼ 事件总线广播（跨实例）
        NodeCommandSession 收到
            └─ WebSocket.SendAsync(commandJson)
                │
                ▼ 设备执行
        POST /Node/CommandReply (HTTP)
            └─ nodeService.CommandReply(ctx, model)
                ├─ NodeCommand.Status/Result 更新
                ├─ node/restart、node/reboot 到达终态时写一条节点历史（动作 Restart，记录操作人）
                └─ PublishResponseAsync → 广播回发起方
```

---

## 5. 在线会话生命周期

与 Remoting 服务端架构 第 6 节一致，Node 特有的扩展：

| 阶段 | Node 特有处理 |
|------|-------------|
| 创建 | `CheckNode` 硬件指纹、`FixArea` IP 转地区、`FixNameByRule` 命名规则 |
| 心跳更新 | 更新 `node.Frameworks`（运行时版本）、`NodeData.Insert`（性能历史） |
| 结算 | 累加 `node.OnlineTime`，用于统计节点总在线时长 |
| 销毁 | 基类 `RemoveOnline` 直接 `SettleOnline + Delete`，无需额外缓存清理 |

---

## 6. 超时清理

```
NodeOnlineService.CheckNodeOnline（每 30 秒定时器）
    ├─ NodeOnline.ClearExpire(sessionTimeout)
    ├─ 找到过期记录 → WriteHistory("超时下线")
    ├─ nodeService.RemoveOnline(new DeviceContext { Device=node, Online=online })
    │   └─ DefaultDeviceService.RemoveOnline
    │       ├─ SettleOnline → OnSettleOnline → node.OnlineTime += delta
    │       └─ entity.Delete()
    └─ CheckOffline(node) → 下线告警
```

---

## 7. NodeService 重写清单

| 方法 | 用途 | 核心逻辑 |
|------|------|---------|
| `Authorize` | 鉴权 | 硬件指纹 `CheckNode` + 密钥验证 |
| `Register` | 自动注册 | `BuildCode` 生成编码 + `QueryByInfo` 匹配旧节点 |
| `OnLogin` | 登录处理 | `node.Login`、设 `LoginTime`、`olt.Fill`、D DNS |
| `OnPing` | 心跳处理 | 更新 `node.Frameworks`、`node.Update`、DDNS |
| `OnSettleOnline` | 在线结算 | 累加 `node.OnlineTime` |
| `SetOnline` | WS 上下线 | 检查 `session.Active` 防旧会话覆盖 |
| `CreateOnline` | 创建在线 | 补充 `Token` 字段 |
| `AcquireCommands` | 查询命令 | 缓存 1000 条 + 节点匹配过滤 |
| `Upgrade` | 升级检查 | ProductRelease + NodeVersion 双路径 |
| `QueryDevice` | 查设备 | `Node.FindByCode` |
| `QueryOnline` | 查在线 | `NodeOnline.FindBySessionID` |
| `GetSessionId` | 会话标识 | 返回 `ctx.Code`（节点编码） |

---

## 8. 接口速查

| 端点 | 方法 | 用途 | 关键参数 |
|---|---|---|---|
| `/node/Login` | POST | 节点登录，返回 JWT | `Code`、`Secret`、`Node{UUID, MAC, OS, ...}` |
| `/node/Ping` | POST | 心跳，携带性能快照 | `Token`、`Info{CPU, Memory, Processes, ...}` |
| `/node/Logout` | POST | 登出，结算在线时长 | `Reason` |
| `/node/Upgrade` | POST | 升级检查，返回包地址与哈希 | `channel`、`version` |
| `/node/Bootstrap` | POST | 引导安装（原生 Agent 装 .NET 运行时） | 无参，按 OS/架构匹配 |
| `/node/PostEvents` | POST | 上报事件（自愈、升级等） | `EventModel[]` |
| `/node/notify` | WS | 长连接通道（命令、配置变更） | `Token` |
| `/node/SendCommand` | POST | 向节点下发命令 | `CommandInModel` |
| `/node/CommandReply` | POST | 命令回执 | `CommandReplyModel` |

**鉴权**：除 `Login` 外全部要求 `Authorization: Bearer {token}`；`/node/notify` 走 WebSocket 握手时的 Token 校验。

---

## 9. 故障排查

### 9.1 节点登录失败

| 返回 | 原因 | 处理 |
|---|---|---|
| 401 密钥错误 | `Code`/`Secret` 不匹配 | 服务端重置节点密钥后，节点会自动领取新密钥 |
| 401 令牌过期 | 长时间离线后 Token 失效 | 正常现象，节点会重新登录 |
| 400 参数错误 | 硬件信息不完整（缺 UUID 或 MAC） | 检查节点采集能力；极简设备可能缺项 |
| 403 公网受限 | 公网登录需要额外校验 | 检查是否在允许的公网节点白名单内 |

### 9.2 心跳偶发失败

**已知原因**：弱网客户端（家庭宽带/代理/休眠唤醒）延迟发送请求体，Kestrel 默认最低速率 240B/s、宽限 5 秒会把迟到的请求体误判为异常而断开。服务端已取消请求体最低速率限制，攻防由 IP 限流兜底。

### 9.3 命令下发超时

```
1. 检查 NodeCommand 表有无记录
   ├─ 无记录 → 下发链路问题（权限/参数校验未过）
   └─ 有记录但无回执
        ├─ WebSocket 通道在线 → 检查节点是否收到（节点日志）
        └─ WebSocket 离线 → 命令走 HTTP 降级，等待下次心跳回传
```

**注意**：`NodeCommand` 按 `UpdateTime` 保留 30 天，历史命令会被清理。

### 9.4 在线时长统计异常

- 检查是否落在 **900 秒宽限期**内（复用上一条在线记录）；
- 跨天或跨月的会话会在结算时按时间点切分；
- `NodeOnline.Offset` 是时钟漂移（毫秒），不是网络延迟。

### 9.5 升级不生效

| 检查项 | 说明 |
|---|---|
| `ProductRelease` 是否匹配 | 按 `ProductCode` 隔离，.NET 与原生 Agent 不互通 |
| `ProductPackage` 平台匹配 | 依赖 `OSKind`/`Architecture` |
| 升级指纹 | 同版本失败会退避，不会无限重试 |
| 旧代理令牌已过期且无法重新登录 | 临时开启 `StarServerSetting.AllowAnonymousNodeAccess`，让 `Ping`/`Upgrade`/`Notify` 通过鉴权；签名有效且确已过期的访问令牌会在放行心跳时补发新令牌并写一条 `RefreshToken` 节点历史；只剩 `Notify` 重连时建连会补建 `NodeOnline`，可在在线页选择并推送 `node/restart` 救援，救回后关闭开关 |
| 包下载失败 | 检查 `/files` 能否访问；内网需配外网中转 |

### 9.6 DDNS 不更新

- `DnsService` 定时检测节点公网 IP 变化；
- 检查供应商凭据（`DomainProvider`）是否有效；
- 检查节点是否上报了公网 IP（内网节点无意义）。

---

## 10. 相关文档

| 想知道什么 | 看这份 |
|---|---|
| 节点代理整体架构 | [StarAgent 架构](NODE-StarAgent架构.md) |
| 命令下发双通道 | [NODE-9-指令下发](NODE-9-指令下发.md) |
| 远程部署 | [NODE-15-StarAgent远程部署](NODE-15-StarAgent远程部署.md) |
| 多供应商 DDNS | [NODE-16-阿里云DNS动态域名解析](NODE-16-阿里云DNS动态域名解析.md) |
| 应用侧接入链路 | [SVR-App服务端架构](SVR-App服务端架构.md) |
| 服务端整体 | [StarServer 架构](SVR-StarServer架构.md) |
| 功能状态 | [功能清单](功能清单.md) §NODE |

| 方法 | 用途 | 核心逻辑 |
|------|------|---------|
| `Authorize` | 鉴权 | 硬件指纹 `CheckNode` + 密钥验证 |
| `Register` | 自动注册 | `BuildCode` 生成编码 + `QueryByInfo` 匹配旧节点 |
| `OnLogin` | 登录处理 | `node.Login`、设 `LoginTime`、`olt.Fill`、D DNS |
| `OnPing` | 心跳处理 | 更新 `node.Frameworks`、`node.Update`、DDNS |
| `OnSettleOnline` | 在线结算 | 累加 `node.OnlineTime` |
| `SetOnline` | WS 上下线 | 检查 `session.Active` 防旧会话覆盖 |
| `CreateOnline` | 创建在线 | 补充 `Token` 字段 |
| `AcquireCommands` | 查询命令 | 缓存 1000 条 + 节点匹配过滤 |
| `Upgrade` | 升级检查 | ProductRelease + NodeVersion 双路径 |
| `QueryDevice` | 查设备 | `Node.FindByCode` |
| `QueryOnline` | 查在线 | `NodeOnline.FindBySessionID` |
| `GetSessionId` | 会话标识 | 返回 `ctx.Code`（节点编码） |
