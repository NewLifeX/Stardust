# 配置中心架构

> 版本：v1.0 | 日期：2026-12-09  
> 所属子系统：**CONFIG 配置中心**（原 CFG）  
> 对应需求：[需求文档](需求文档.md) §3.4  
> 相关文档：[StarServer 架构](SVR-StarServer架构.md) | [SDK 架构](SDK-分布式核心SDK架构.md) | [功能清单](功能清单.md) §CONFIG  

---

## 1. 定位

配置中心解决三件事：

| 问题 | 方案 |
|---|---|
| 配置散落在各台机器的配置文件里，改一次要挨台重启 | 一处修改，热更新下发，客户端定时拉取增量 |
| 不同环境的配置混在一起，容易互相污染 | **作用域（Scope）**：按 IP / 机房 / 自定义规则自动匹配 |
| 改错了没法快速还原 | 版本 + 变更历史 + 一键回滚 + 定时发布 |

---

## 2. 数据模型

```
AppConfig（应用配置档：一个应用可有多个分类/作用域的配置集）
   │ 1:N
   ▼
ConfigData（配置项：Key / Value / Scope / Version / PublishTime）
   │
   │ 每次发布快照
   ▼
ConfigHistory（变更历史：可回滚）
```

| 实体 | 关键字段 | 说明 |
|---|---|---|
| `AppConfig` | AppId, Name, Category, Enable, PublishTime | 配置档。`Category` 用于区分 Core / Sys / XCode 等类别 |
| `ConfigData` | ConfigId, Key, Value, Scope, Version, PublishTime | 配置项。`Scope` 为空表示默认作用域；`Version` 用于增量拉取 |
| `ConfigHistory` | ConfigId, Version, ChangeType, ChangeUser, Remark | 每次发布/回滚留一条历史 |

---

## 3. 作用域解析

### 3.1 解析链路

`ConfigService.Resolve(app, cfg, scope)` 是核心入口，按优先级从具体到宽泛逐级回退：

```
请求作用域 scope
   │
   ├─ 1. 精确匹配 Scope == scope 的配置项
   │
   ├─ 2. 未命中 → 应用规则（AppRule.CheckScope）按 IP / 机房匹配作用域
   │
   ├─ 3. 仍未命中 → 回退到 Scope 为空的默认配置
   │
   └─ 4. 仍无 → 返回 null，不入结果集
```

**应用规则**（`AppRule`）把请求来源映射到作用域：

| 规则类型 | 匹配依据 | 典型用途 |
|---|---|---|
| IP 段 | 客户端源 IP 落在 CIDR 内 | 机房 A / 机房 B 不同数据库连接串 |
| 主机名 | 客户端主机名正则 | 同机房内按角色区分 |
| 自定义 | 客户端上报的标签 | 灰度环境 |

### 3.2 为什么不做"父子继承"

曾考虑让作用域 B 继承作用域 A 的配置，最终**放弃**：

- 继承链一旦形成，排查"这个值到底从哪来"要翻多层，运维成本高于收益；
- 回退到默认作用域 + 精确覆盖，已经覆盖 90% 的场景；
- 需要共享的配置放进默认作用域即可。

---

## 4. 发布与回滚

### 4.1 版本机制

客户端拉取时携带本地版本号，服务端只返回**版本号大于本地**的变更：

```
客户端                                    服务端
  │  GET /Config/GetAll?version=12          │
  ├───────────────────────────────────────▶│
  │                                        │ 查询 Version > 12 的 ConfigData
  │◀───────────────────────────────────────┤ 返回增量 + 新版本号
  │                                        │
  │  本地版本 = 新版本号                      │
```

**为什么用增量**：一个应用可能有几百个配置项，每次全量返回会让配置拉取成为心跳之外的第二大流量来源。

### 4.2 发布流程

```
管理员在控制台修改配置
   │
   ├─ 立即发布：PublishTime = 现在
   └─ 定时发布：PublishTime = 指定时间，后台定时任务到点自动发布
         │
         ▼
   ConfigService.Publish(appId)
   ├─ 1. 生成新的 Version
   ├─ 2. 快照写入 ConfigHistory
   ├─ 3. 更新 AppConfig.PublishTime
   └─ 4. 通过长连接向在线应用推送 config/publish 命令
```

### 4.3 回滚

`AppConfig.Rollback(historyId)`：

1. 读取历史快照；
2. 把 `ConfigData` 恢复成快照内容（新增当前版本）；
3. 再次发布并通知客户端。

**回滚也是发布**——不修改历史记录，只追加新版本，这样任何时候都能看到"谁在什么时候回滚到哪个版本"。

---

## 5. 集群配置同步

多实例部署时，不同进程的配置必须一致。

`ConfigSyncManager`（XCode 内置）+ `Stardust.Server.Services.ConfigSync` 协同：

| 机制 | 说明 |
|---|---|
| 同步范围 | 按 `{AppId}-{Scope}` 下发 Core / Sys / XCode / StarSetting 四类配置 |
| 机器本地字段 | `AddCommon()` 默认跳过（端口、路径等机器独占配置不能跨机同步） |
| 轮询周期 | 60 秒 |
| 触发加速 | 事件总线收到变更时立即同步 |
| StarWeb 配置页 | 双写，保证控制台改动能同步到所有实例 |

---

## 6. WorkerId 分配

雪花 ID 需要唯一的 WorkerId。配置中心负责分配：

`ConfigService.RefreshWorkerId(config, online)`

- 应用登录时检查是否已分配；
- 未分配则从配置中心取值，并在 `AppOnline` 记录；
- 应用重新登录时复用同一个 WorkerId；
- 配置键名可自定义（默认 `NewLife.WorkerId`）。

**为什么放在配置中心**：WorkerId 本质是"分配给我的配置"，和普通配置走同一条下发链路，不需要额外的协调服务。

---

## 7. 客户端拉取

`StarHttpConfigProvider`（见 [SDK 架构](SDK-分布式核心SDK架构.md)）：

| 行为 | 说明 |
|---|---|
| 首次拉取 | 全量拉取，建立本地缓存 |
| 后续拉取 | 携带版本号，只取增量 |
| 失败处理 | 保留上次成功的配置，不覆盖；记录失败次数并退避 |
| 热更新 | 收到新配置后触发 `ConfigChanged` 事件，业务代码按需订阅 |

配置拉取的**优先级低于登录**：登录成功后才开始拉取，避免应用启动时因配置中心不可用而卡住。

---

## 8. 关键设计决策

| 决策 | 说明 |
|---|---|
| 版本号增量拉取 | 全量返回会让配置拉取成为第二大流量 |
| 不做作用域继承 | 排查成本高于收益；精确覆盖 + 默认回退已够用 |
| 回滚即发布 | 历史只追加不修改，保留完整审计链 |
| WorkerId 由配置中心分配 | 复用同一链路，不引入协调服务 |
| 同步跳过机器本地字段 | 端口、路径等必须每台机器不同 |
| 定时发布 | 支持"下班前改好，凌晨生效"的运维习惯 |

---

## 9. 接口一览

| 端点 | 方法 | 用途 |
|---|---|---|
| `/Config/GetAll` | GET | 客户端拉取配置（支持版本号增量） |
| `/Config/SetAll` | POST | 客户端上报所用配置键与缺失键 |
| `/Config/Publish` | POST | 手动发布（控制台） |
| `/Config/Rollback` | POST | 按历史 ID 回滚（控制台） |
| `/Configs/AppConfig` | Web | 配置档管理 |
| `/Configs/ConfigData` | Web | 配置项管理 |
| `/Configs/ConfigHistory` | Web | 变更历史 |
| `/Configs/AppRule` | Web | 作用域规则 |

---

## 10. 相关文档

| 想知道什么 | 看这份 |
|---|---|
| 服务端整体架构 | [StarServer 架构](SVR-StarServer架构.md) |
| 客户端怎么拉配置 | [SDK 架构](SDK-分布式核心SDK架构.md) |
| 自动注册开关 | [功能清单](功能清单.md) §CONFIG（CONFIG-6/7） |
| 功能状态 | [功能清单](功能清单.md) §CONFIG |
