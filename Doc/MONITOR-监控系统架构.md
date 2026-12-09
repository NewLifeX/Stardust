# 监控中心 - 星尘监控系统架构

> 所属子系统：**MONITOR 监控中心**（原 APM）
> **版本**：v2.2 | **更新时间**：2026-12-09 | **文档状态**：最新稳定版
> 对应模块：MONITOR 监控中心
>
> **先读**：[APM-监控中心总览](MONITOR-监控中心总览.md) —— 用一页讲清"调用链追踪 + 埋点统计"两条主线
> **本文**：深入到组件、线程、队列、SQL 层面的技术细节
>
> 相关文档：[APM-3-链路追踪统计](MONITOR-3-链路追踪统计.md) | [APM-17-监控接入API](MONITOR-17-监控接入API.md) | [APM-18-浏览器埋点方案](MONITOR-18-浏览器埋点方案.md)

---

## 1. 概述

星尘（Stardust）是一个轻量级分布式监控平台，为企业提供应用性能监控（APM）能力。系统采用**客户端采样统计 + 服务端多级汇总**的架构，在保证监控精度的同时，大幅降低了网络传输和存储成本。

监控中心由**两条主线**构成，它们同源不同用：

| 主线 | 回答的问题 | 关键表 | 本文对应章节 |
|---|---|---|---|
| **调用链追踪** | 这一次请求走的哪条路、哪一段慢、哪里出错 | `TraceData` / `SampleData` | §3.1、§5.1 |
| **埋点统计数据** | 这个埋点过去一分钟/一小时/一天调了多少、多慢、错多少 | `TraceMinute/Hour/DayStat`、`AppMinute/DayStat` | §4.2~4.4 |

同一次上报在接入层被拆成两份：原始记录落盘供追踪排查，聚合增量进统计服务供看板与告警。**追踪是离散、可下钻、有保留期的；统计是连续、聚合、长期保留的。**

### 1.1 核心设计理念

与传统 APM 系统（如 SkyWalking、Jaeger）全量采集不同，星尘采用：

| 特性 | 传统 APM | 星尘 |
|------|---------|------|
| 数据采集 | 全量采集，服务端聚合 | 客户端采样+统计，服务端汇总 |
| 网络开销 | 高（每次调用上报） | 低（周期性批量上报统计） |
| 存储压力 | 极高 | 可控 |
| 实时性 | 高 | 分钟级 |

### 1.2 系统定位

- **目标用户**：企业内部部署
- **典型规模**：
  - 应用数量：20~100 个
  - 埋点总数（TraceItem）：几十万个（建议控制在 10 万以内）
  - 单应用埋点数：100~300 个（不建议超过 1000 个）
  - 每日跟踪数据（TraceData）：2000~5000 万行
  - 每日埋点统计调用：10 亿+ 次

---

## 2. 系统架构

### 2.1 整体架构图

```
┌─────────────────────────────────────────────────────────────────────────────┐
│                              应用层（客户端）                                 │
├─────────────────────────────────────────────────────────────────────────────┤
│  ┌─────────────┐  ┌─────────────┐  ┌─────────────┐  ┌─────────────┐        │
│  │   App A     │  │   App B     │  │   App C     │  │   App ...   │        │
│  └──────┬──────┘  └──────┬──────┘  └──────┬──────┘  └──────┬──────┘        │
│         │                │                │                │               │
│         │     ┌──────────┴────────────────┴────────────────┘               │
│         │     │   StarTracer（每实例一个）                                  │
│         │     │   - 自动埋点：DB/Redis/HTTP/WebAPI                         │
│         │     │   - 周期采样（默认60秒）                                    │
│         │     │   - 本地统计：次数/耗时/错误                                │
│         └─────┴──→ ProcessSpans() 上报                                     │
└───────────────────────────────────┬─────────────────────────────────────────┘
                                    │ HTTP POST (JSON/GZip)
                                    │ 每应用每分钟上报一次
                                    ▼
┌─────────────────────────────────────────────────────────────────────────────┐
│                            服务端（Stardust.Server）                         │
├─────────────────────────────────────────────────────────────────────────────┤
│  ┌─────────────────────────────────────────────────────────────────────┐   │
│  │                        TraceController                               │   │
│  │  Report() / ReportRaw() → ProcessData()                               │   │
│  │  1.过滤异常埋点 2.GetOrAddItem 3.生成TraceData 4.生成SampleData 5.批量插入│  │
│  └──────────────────────────────────────────────────────────────────────┘   │
│                                              │                              │
│                    ┌─────────────────────────┼─────────────────────────┐    │
│                    ▼                         ▼                         ▼    │
│  ┌─────────────────────────┐  ┌─────────────────────────┐  ┌────────────┐  │
│  │   TraceStatService      │  │   AppDayStatService     │  │ ItemStat   │  │
│  │   追踪统计服务           │  │   应用天统计服务         │  │ 埋点统计   │  │
│  │   (80%资源占用)         │  │                         │  │            │  │
│  └─────────────────────────┘  └─────────────────────────┘  └────────────┘  │
└─────────────────────────────────────────────────────────────────────────────┘
```

### 2.2 数据流向

```
客户端采样周期（60秒） → SpanBuilder[] → TraceController.Report()
    → ProcessData → TraceData/SampleData（批量INSERT）
    → 统计队列 → TraceStatService（流式+批量）
    → TraceMinuteStat → TraceHourStat → TraceDayStat → AppDayStat
```

> 注：2026-09 起统计计算分为**告警链 / 汇总链**两层：分钟级为告警链（全量）；小时/日级为汇总链（热门应用实时、非热门由巡检按周期重算）。详见 §4.3。

---

## 3. 客户端架构

### 3.1 StarTracer 核心组件

`StarTracer` 是星尘监控客户端的核心实现，继承自 `DefaultTracer`，位于 `Stardust\Monitors\StarTracer.cs`。

#### 核心职责

| 职责 | 说明 |
|------|------|
| 自动埋点 | 通过 DI 注入后，自动为 DB/Redis/HTTP/WebAPI 等建立埋点 |
| 本地统计 | 在采样周期内收集调用次数、耗时、错误等统计信息 |
| 数据上报 | 通过 `ProcessSpans()` 将统计数据上传到星尘服务端 |
| 参数同步 | 接收服务端下发的采样参数（周期、采样数等） |

#### 关键配置参数

| 参数 | 默认值 | 说明 |
|------|--------|------|
| `Period` | 60秒 | 采样周期，每周期上报一次 |
| `MaxSamples` | 1 | 每周期正常采样数 |
| `MaxErrors` | 10 | 每周期异常采样数 |
| `MaxFails` | 2880 | 最大失败队列长度（约2天） |
| `TrimSelf` | true | 剔除埋点上报自身的调用 |
| `EnableMeter` | true | 埋点上报是否携带性能信息；不影响心跳性能采集 |
| `EnableOpenTelemetry` | true | 是否采集第三方组件的 OpenTelemetry 埋点 |
| `EnableTagSanitize` | true | 上报前是否脱敏标签里的连接串与凭据 |

心跳性能与埋点性能是两条链路：`/App/Ping` 每次心跳携带性能信息，`AppOnline` 更新每实例最新快照；`AppMeter` 按应用的有效心跳周期落历史，并在在线实例超过 `MeterSampleTarget`（默认 1000）时按 `ClientId` 稳定哈希采样。`AppTracer.EnableMeter` 只控制埋点上报是否携带性能信息，不控制心跳性能采集。

### 3.2 上报数据结构

每个 `SpanBuilder` 包含该埋点在本周期内的统计信息：

```json
{
  "Name": "/api/user/info",
  "Total": 1000,        // 本周期总次数
  "Errors": 5,          // 错误次数
  "TotalCost": 15000,   // 总耗时(ms)
  "MaxCost": 200,
  "MinCost": 5,
  "Samples": [...]      // 正常采样
}
```

**关键理解**：客户端在本地已完成统计汇总，一个埋点在一个周期内无论调用1000次还是10000次，都只上报一条 SpanBuilder。

采样明细的 `Tag` 记录请求信息；.NET 入口在已登录时还会写入 `user={id}({账号})`，多租户时再写入 `tenant={id}({租户名})`，用于排查“谁在哪个租户调用了这个很少触发的接口”。`Tag` 只是采样明细的附加信息，不是审计日志。

### 3.3 埋点名称与自动截断

WebApi 请求的埋点名称由 `TracerMiddleware`（`Stardust.Extensions\TracerMiddleware.cs`）生成。名称是客户端本地聚合的键：**同名埋点在采样周期内只上报一条 SpanBuilder**，因此命名必须在客户端完成参数归并。否则"参数进路径"的系统会产生大量唯一点名，上报体积随参数基数膨胀。

自动截断规则（默认启用，可通过 `TracerMiddleware.EnableAutoName` 关闭并回退到传统规则——WebApi保留两段、魔方保留三段）：

| 规则 | 说明 |
|------|------|
| 完整URL为基准 | 路径各段稳定时使用完整URL作名称，如 `/v1/chat/completions`（查询串不参与命名） |
| 统计学习 | 某前缀下"不同子值"数量达到16个（`TracerMiddleware.MinDistinct` 可调），即判定其后为可变参数区；数字ID、GUID、随机字符串等一切可变值统一由此识别 |
| 放行路径 | 魔方区域（`AreaNames` 首段命中）与自定义规则（`TracerMiddleware.AllowPaths`，`IList`、支持*模糊匹配、可运行时追加）命中的路径保留完整URL，且不参与学习统计 |
| 学习持久化 | 判定结果自动写入 `Config\Star.config` 的 `TraceNamePrefixes`（分号隔开），跨进程复用，支持手工调整与热更新 |
| 名称上限 | 200字符，与跟踪数据 Name 字段保持一致 |

学习只使用本地观察到的原始路径，不增加上报数据量。冷启动时每个参数前缀最多产生16个瞬态名称（之后归并；已持久化配置的前缀不产生瞬态名称）。典型效果：

| 请求 | 埋点名称 |
|------|----------|
| `/v1/chat/completions` 调用1000次（查询串不同） | `/v1/chat/completions`，单条 SpanBuilder 上报 |
| `/api/order/{id}`（1000个不同ID） | `/api/order` |
| `/Admin/User/Edit` | `/Admin/User/Edit` |

**下游定制**：最终名称经 `ITracer.Resolver.ResolveName(name, HttpContext)` 产出，应用可继承 `StarTracerResolver` 重写该方法自定义 WebApi 埋点名称，返回空时跳过该埋点。

### 3.4 无效请求的埋点丢弃

扫描探测（`/wp-login.php`、`/.env`、随机路径等）的路径各不相同，即使有自动截断，仍会在星尘平台堆积大量没有意义的 TraceItem。`TracerMiddleware` 对这类请求调用 `ISpan.Abandon()` 丢弃埋点，埋点不计入统计也不上报。

**判定条件是「状态码404 且 未命中路由终结点」**（`ctx.GetEndpoint() == null`），而不是单纯看状态码：

| 请求 | 命中终结点 | 状态码 | 处置 |
|------|-----------|--------|------|
| `/wp-login.php`、`/.env` | 否 | 404 | 丢弃，路径不存在，属扫描探测 |
| `/api/user/1`（资源不存在） | 是 | 404 | **保留**，业务主动返回的404是正常业务行为，其埋点有观测价值 |
| `/api/user/1` | 是 | 200 | 保留 |

`TracerMiddleware.ShouldAbandon` 可完全接管该规则（`Func<HttpContext, Boolean>`），用于把 405 等其它探测流量一并纳入，或反向保留404埋点；设置后默认规则不再生效，需要保留时请在委托内自行包含。

应用若未启用终结点路由（如传统 `UseMvc` 路由），终结点恒为空，判定退化为只按状态码404，即与调整前一致。

三点边界：

- **只丢弃当前片段**：同一条链路里由 `DiagnosticListener`、`OpenTelemetryCollector`、XCode 产生的片段不受影响，需要整链过滤时应在采集端按 TraceId 处理。
- **只省上报不省创建**：埋点对象与请求头标签已经产生，扫描洪峰下的创建开销依然存在；要在创建前拦截，可让 `ITracer.Resolver.ResolveName` 对探测路径返回空以跳过埋点。
- **星尘档是落地能力**：`DefaultSpan.Abandon` 会归还片段上下文；OpenTelemetry 档的活动归 SDK 管理，不作为承诺。

### 3.5 OpenTelemetry 埋点采集与治理

`StarTracer.AttachGlobal()` 挂载 NewLife.Core 的 `OpenTelemetryCollector`，把进程内第三方组件的 `Activity` 转成星尘埋点，命名规则为 `{ActivitySource}:{DisplayName}`。

**默认排除已被自研埋点覆盖的源**（`StarTracer.DefaultExcludeSources`，在采集器自带排除项之上追加）：

| 活动源 | 与谁重复 |
|--------|----------|
| `Microsoft.AspNetCore*` | 追踪中间件产出的服务端埋点。两者是同一父级下的兄弟节点（实测同一次请求出现两条同耗时段），按“父耗时减子耗时”计算时会重复计入 |
| `connector-net*`、`MySqlConnector`、`NewLife.MySql`、`Npgsql`、`Oracle.ManagedDataAccess*` | XCode 的 `db:库:操作:实体` 埋点（带实体语义，信息量更大）；驱动跨度与 XCode 埋点成对出现，同一段数据库耗时重复计入，连接活动还会把连接串写进标签，泄漏内网库地址与账号 |

> 通过 `AddStardust` 接入的应用必定带追踪中间件，排除后不会丢失入站埋点。需要采集时，可在调用 `AttachOpenTelemetry()` 之前自行给 `OpenTelemetry` 赋值，或从 `DefaultExcludeSources` 移除条目。

**上报前脱敏**：`ProcessSpans` 在组装上报数据前调用 `SanitizeTags`，遮蔽 `connection_string` 整行以及 `password`/`pwd`/`secret`/`token`/`api_key` 等键值；`StarTracer.EnableTagSanitize` 默认开启，可关闭。

---

## 4. 服务端架构

### 4.1 TraceController 数据接收

位于 `Stardust.Server\Controllers\TraceController.cs`。

#### 接口定义

| 接口 | 方法 | 说明 |
|------|------|------|
| `/Trace/Report` | POST | 接收普通埋点数据（JSON） |
| `/Trace/ReportRaw` | POST | 接收压缩后的大数据量（GZip） |
| `/Trace/ReportRelay` | POST | 应用后端中转浏览器埋点（需应用 JWT，强制归属令牌主体并保留客户端 IP） |

#### ProcessData 核心处理流程

```
1. 数据过滤：跟踪规则黑名单 / 应用排除项 / 时间范围 / 名称长度
2. 获取跟踪项：GetOrAddItem（已知性能瓶颈点，已有10分钟缓存）
3. 生成入库数据：TraceData + SampleData
4. 批量入库：支持自动分表
5. 加入统计队列：触发 TraceStatService / AppDayStatService / ItemStatService
```

### 4.2 TraceStatService 统计服务

位于 `Stardust.Server\Services\TraceStatService.cs`，是星尘服务端的**核心性能瓶颈**，占用约80%的服务器资源。

#### 双模式统计策略

| 模式 | 周期 | 方法 | 说明 |
|------|------|------|------|
| 流式计算 | **5秒** | `DoFlowStat()` | 增量累加：分钟/应用分钟全量；小时/日级统计仅热门应用 |
| 批量计算 | **30秒** | `DoBatchStat()` | 覆盖重算：按登记包修正分钟统计；小时/日登记包仅热门应用 |

> 周期均可通过 `MonitorFlowPeriod` / `MonitorBatchPeriod` 配置热更新。

#### 多级统计汇总

```
TraceData → TraceMinuteStat（5分钟粒度）→ TraceHourStat → TraceDayStat → AppDayStat
```

#### 延迟队列机制

使用 `EntityDeferredQueue` 实现批量数据库更新，四个队列共享一个落盘周期，查看页面会触发即时落盘：

| 队列 | 落盘周期 | 说明 |
|------|---------|------|
| MinuteQueue | `MonitorSavePeriod`（默认300秒） | 分钟统计，告警数据源（告警读取内存实时值，不受落盘周期影响） |
| AppMinuteQueue | `MonitorSavePeriod`（默认300秒） | 应用分钟统计 |
| HourQueue | `MonitorSavePeriod`（默认300秒） | 小时统计 |
| DayQueue | `MonitorSavePeriod`（默认300秒） | 天统计 |

---

### 4.3 统计计算机制与降载设计

> 2026-09 引入“分层降载”：把统计链路分为**告警链**与**汇总链**，用“内存实时值 + 稀疏落盘 + 巡检重算”替代高频全量重算，目标是降低监控统计自身对数据库的写压力。

#### 总体数据流

```mermaid
flowchart TD
    TC["TraceController\n埋点上报"] -->|"批量INSERT"| RAW[("TraceData 原始表\n保留3天")]
    TC -->|"stat.Add"| TS["TraceStatService\n流式5s + 批算30s"]

    TS -->|"分钟/应用分钟\n全量流式+批算"| MIN[("TraceMinuteStat\nAppMinuteStat")]
    TS -->|"热门应用流式\n非热门巡检600s"| HOUR[("TraceHourStat\nTraceDayStat")]

    MIN -->|"落盘 300s"| DBM[("数据库")]
    HOUR -->|"落盘 300s"| DBM
    DBM -.->|"汇总重算"| FULL[("AppDayStat\nTraceItem")]
    DBM -->|"每分钟扫描\n当前+上一桶"| ALM["AlarmService\n告警扫描"]
    DBM --> WEB["监控页面"]
    classDef db fill:#e8f5e9,stroke:#2e7d32,color:#1b5e20
    classDef svc fill:#e3f2fd,stroke:#1565c0,color:#0d47a1
    class RAW,MIN,HOUR,DBM,FULL db
    class TC,TS,ALM,WEB svc
```

#### 热门应用与巡检分层

```mermaid
flowchart TD
    A["埋点数据到达"] --> Q{"应用是否热门？\n（600秒内被查看）"}
    Q -->|"是"| HOT["实时链\n分钟/小时/日全部流式更新\n查看页面即时刷新"]
    Q -->|"否"| COLD["巡检链\n仅保留分钟级流式\n小时/日由巡检每600秒重算"]
    COLD -->|"打开页面"| HOT
```

- **热门窗口**：查看监控页面时，`HotAppService` 通过事件总线 `Star-HotApp` 通知服务端 `SetHotApp`，窗口（600秒）内保持流式实时，并立即登记重算（分钟槽+当前小时+当天）、触发队列落盘；
- **巡检**：非热门应用不登记小时/日重算包，由巡检按 `MonitorPatrolPeriod`（默认600秒）对活跃窗口（巡检周期×3，默认30分钟）内的应用重算当前小时与当天统计；小时切换后延迟一轮从分钟统计收尾上一小时（覆盖巡检间隙数据）；跨天后由首个巡检补算昨日最终值；
- **幂等重算**：所有聚合均为“从下层全量覆盖”：分钟←原始数据、小时←分钟、日←小时、应用日←日统计，任意时刻可重建。

### 4.4 重启与数据一致性

统计数据在落盘前驻留内存，进程重启会丢失未落盘的聚合增量。系统通过“原始数据 + 幂等重算 + 三件套防护”保证不丢数：

```mermaid
sequenceDiagram
    participant P as StarServer 进程
    participant DB as 数据库
    participant R as 原始 TraceData
    P->>DB: 运行中：延迟队列按周期落盘（默认300秒）
    Note over P: 进程重启，未落盘的内存增量丢失
    P->>R: 首次巡检兼作启动补算（启动后首个批周期）
    R-->>P: 重算最近窗口分钟槽 → 当前小时 → 当天/昨日统计
    P->>DB: 补算结果触发紧急落盘
    Note over P,DB: 缺口闭合；此后巡检每600秒覆盖活跃应用
```

| 内存状态 | 丢失后果 | 恢复路径 |
|---------|---------|---------|
| `_queue` 未消费原始数据 | 分钟增量少计 | 启动补算/巡检按原始数据重算 |
| 延迟队列缓冲（≤落盘周期） | 分钟/小时/日少计 | 同上（分钟由原始数据重建） |
| 活跃登记与热窗口 | 巡检/实时性下降 | 随新数据与页面访问自动重建 |

优雅停机时通过 `IHostApplicationLifetime.ApplicationStopping` 触发 `Flush()`，把四个延迟队列的缓冲同步落盘，进一步缩小重启缺口。

### 4.5 告警链路与延迟预算

告警服务 `AlarmService` 每 `AlarmPeriod`（默认30秒）扫描一次：应用告警读 `AppMinuteStat`、埋点告警读 `TraceMinuteStat`。

- **内存实时值优先**：告警通过 `ITraceStatService.GetLiveMinute/GetLiveAppMinute` 直接读取延迟队列中的内存实体，未命中时回落数据库。落盘周期（默认300秒）不再约束告警时效；
- **错误率现场计算**：`ErrorRate` 列在保存校验时计算，内存实体需按`错误数/总次数`现场计算；
- **传输层中断不计错**：客户端提前断开、WebSocket 对端未完成关闭握手等由 `ErrorSampleFilter` 统一识别，不计入错误率；异常采样压缩为“首行 + 首个业务堆栈帧”，避免长堆栈淹没监控样本与告警消息；
- **回溯桶**：固定检查当前与上一个5分钟桶，兜底进程重启或数据晚到落库的场景；
- **紧急落盘**：告警触发后调用 `TriggerFlush()` 立即提交分钟级队列，保证告警依据及时入库。

延迟预算（默认配置）：

| 环节 | 耗时 |
|------|------|
| 上报 → 流式增量入内存 | ≤5秒（FlowPeriod） |
| 告警扫描周期 | ≤30秒（AlarmPeriod） |
| **端到端（内存判定）** | **≈35秒** |
| 数据库落盘（不影响告警） | ≤300秒（MonitorSavePeriod） |

---

## 5. 数据存储

### 5.1 核心数据表

按用途分两组：**追踪明细**与**统计聚合**。

#### 追踪明细（短保留，用于破案）

| 表名 | 说明 | 分表策略 | 每日数据量 |
|------|------|----------|-----------|
| `TraceData` | 跟踪数据（原始，每个埋点一行） | 31张表（按天） | 2000~5000万行 |
| `SampleData` / `SampleData2` | 采样数据（完整链路样本，含参数与堆栈） | 31张表（按天） | 几千万行 |

#### 统计聚合（长保留，用于趋势与告警）

| 表名 | 说明 | 维度 | 每日数据量 |
|------|------|----------|-----------|
| `TraceMinuteStat` | 埋点分钟统计，**告警主数据源** | 应用 × 埋点 × 分钟 | < 200万行 |
| `TraceHourStat` | 埋点小时统计 | 应用 × 埋点 × 小时 | < 20万行 |
| `TraceDayStat` | 埋点天统计 | 应用 × 埋点 × 天 | < 10万行 |
| `AppMinuteStat` | 应用分钟统计（整体指标） | 应用 × 分钟 | < 3万行 |
| `AppDayStat` | 应用天统计（排除 `ws`/`block`） | 应用 × 天 | < 100行 |

#### 配置与告警

| 表名 | 说明 | 每日数据量 |
|------|------|-----------|
| `TraceItem` | 跟踪项（埋点定义与聚合） | < 10万行 |
| `AppTracer` | 应用跟踪器配置（周期/采样/EnableMeter） | < 1000行 |
| `TraceRule` | 埋点规则（黑名单/超时阈值/排除） | < 数千行 |
| `AlarmGroup` | 告警组（成员 + 通知方式） | 少量 |
| `AlarmHistory` | 告警触发历史 | 取决于告警量 |
| `AlarmRecord` | 当前报警记录（含 `AckTime`/`SilenceTime`） | 取决于告警量 |

> **两组表的关系**：`TraceData` 是"发生了什么"的流水账，`TraceMinuteStat` 是"发生了多少次、平均多久"的账本。前者由后者重建（分钟←原始），因此明细保留 3 天，统计保留 30~300 天。

### 5.2 分表策略

`TraceData` 和 `SampleData` 采用按天分表（31张循环）。

### 5.3 数据保留策略

| 保留天数 | 适用场景 |
|---------|---------|
| 3~7天 | 数据库压力大 |
| 7~15天 | 标准配置 |
| 15~30天 | 高配环境 |

### 5.4 数据库优化

- **MySQL 压缩表**：`ROW_FORMAT=COMPRESSED`
- **XCode 累加字段**：`UPDATE SET Total=Total+@Total`
- **延迟队列**：批量提交减少IO

---

## 6. 性能分析与优化

### 6.1 性能瓶颈点

| 瓶颈点 | 严重程度 | 说明 |
|--------|---------|------|
| 延迟队列 UPDATE | **严重** | 4个延迟队列批量提交，数据库CPU和IO高 |
| 流式计算频率 | 中等 | 每5秒执行一次，过于频繁 |
| GetOrAddItem | 中等 | 埋点查找/创建涉及数据库 |

### 6.2 已实施的优化

1. **参数调优**：默认配置 5秒/30秒（流式/批算），支持运行时热更新
2. **流式计算精简**：小时/日统计仅热门应用流式更新，其余交给巡检重算（小时切换后收尾上一小时）
3. **分层落盘**：分钟级 300 秒、汇总级 120 秒；告警读取内存实时值，不再等待落盘
4. **巡检替代事件重算**：非热门应用的小时/日统计由 600 秒巡检重算（原先每个批周期全量重算，造成写放大）
5. **内存告警 + 紧急落盘**：告警触发后立即提交分钟级队列，回溯桶兜底晚到数据
6. **重启防护**：启动补算 + 巡检自愈 + 优雅停机 Flush，重启不丢统计

### 6.3 配置参数

| 参数 | 默认值 | 说明 |
|------|--------|------|
| MonitorFlowPeriod | 5秒 | 流式计算周期 |
| MonitorBatchPeriod | 30秒 | 批量计算周期（分钟级纠偏） |
| MonitorSavePeriod | 300秒 | 落盘周期（告警读内存实时值、查看页面即触发落盘） |
| MonitorPatrolPeriod | 600秒 | 非热门应用巡检重算周期（活跃窗口=周期×3） |
| AlarmPeriod | 30秒 | 告警扫描周期 |

全部参数存储在数据库 `StarServer` 配置分类（`StarServerSetting`），修改后热更新生效（统计服务参数通过 `Provider.Changed` 回写，部分参数下一周期生效）。

> 其余细节为代码内常量：热门窗口600秒、内存队列上限10万条、跟踪项统计1800秒；告警固定检查“当前桶+上一桶”。

---

## 7. 两条主线的分工

| 问题 | 调用链追踪 | 埋点统计 |
|---|---|---|
| 我关心什么 | 单次调用的耗时分布与错误点 | 埋点的调用量/耗时/错误率趋势 |
| 数据来源 | `TraceData` / `SampleData` | `TraceMinuteStat` 及其上层聚合 |
| 是否采样 | 统计全量，明细按 `MaxSamples`/`MaxErrors` 采样 | 全量累加，不采样 |
| 保留期 | 3 天 | 30 天 / 300 天 |
| 谁在消费 | 追踪详情页、关系图、分享链接 | 看板、告警、容量规划 |
| 失败排查能力 | 强（可下钻到具体 Span） | 弱（只能看到聚合异常） |

两条主线**共享同一次上报**，因此排查流程是：

```
看板发现某埋点错误率上升  →  点进埋点统计页看清时间窗
     →  从异常样本跳转到追踪详情  →  在 Span 瀑布里定位到出问题的环节
```

这个闭环是星尘监控中心的核心价值：**趋势定位到埋点，追踪定位到代码**。

### 7.1 同一次上报如何拆成两份

```
TraceController.Report(model)
   │
   ├─ 校验身份 → 规则过滤 → 名称截断
   │
   ├─ 路径 A（明细）：生成 TraceData + SampleData → 批量写天库
   │     └─ 供追踪详情页按 traceId 查询
   │
   └─ 路径 B（聚合）：stat.Add(traces) → 内存队列
         └─ 流式 5 秒累加进 TraceMinuteStat → 小时 → 天
               └─ 供看板趋势与告警判定
```

**为什么必须拆**：明细查询要"某一次调用的完整链路"，聚合查询要"某埋点在一段时间的汇总"。用一份数据同时满足两种查询会导致索引互相拖累。

### 7.2 数据量为什么能压缩 90%

| 层 | 一条上报产生 | 说明 |
|---|---|---|
| 原始明细 | N 条 `TraceData`（N = 该周期内的调用次数） | 每条都写 |
| 明细样本 | 1~10 条 `SampleData` | 按 `MaxSamples`/`MaxErrors` 采样 |
| 分钟统计 | 1 条（每埋点每分钟） | 累加，与调用次数无关 |

一个每分钟被调用 10 万次的接口，明细是 10 万行/分钟，但统计只有 1 行/分钟。这正是"客户端采样 + 服务端聚合"能把成本降下来的原因。

---

## 8. 附录

### 8.1 关键代码位置

| 功能 | 文件路径 |
|------|---------|
| 客户端核心 | `Stardust\Monitors\StarTracer.cs` |
| 服务端接收 | `Stardust.Server\Controllers\TraceController.cs` |
| 追踪统计服务 | `Stardust.Server\Services\TraceStatService.cs` |
| 应用天统计服务 | `Stardust.Server\Services\AppDayStatService.cs` |
| 埋点项统计 | `Stardust.Server\Services\TraceItemStatService.cs` |
| 告警服务 | `Stardust.Server\Services\AlarmService.cs` |
| 异常过滤 | `Stardust.Server\Services\ErrorSampleFilter.cs` |
| 应用跟踪器 | `Stardust.Data\Monitors\应用跟踪器.Biz.cs` |

### 8.2 后续计划

| 项目 | 优先级 | 说明 |
|------|--------|------|
| 按需计算 | 已完成 | 查看页面自动标记热门，即时登记重算并加速落盘（§4.3） |
| GetOrAddItem优化 | 中 | 延长缓存、批量预热 |
| 智能调度 | 中 | 根据负载动态调整频率 |
| 时序数据库支持 | 低 | 考虑 InfluxDB/TimescaleDB |
| 智能诊断接入 | 规划 | 告警触发时自动关联追踪，见 [AI 中心](AI-MCP架构.md) §10.2 |
