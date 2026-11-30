# 应用性能（Registry/AppMeter）

> 块：应用注册
> MVC：`Stardust.Web/Areas/Registry/Controllers/AppMeterController.cs`
> WebApi：`Stardust.WebApi/Areas/Registry/Controllers/AppMeterController.cs`
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

`[Menu(0, false)]`（`Stardust.Web/Areas/Registry/Controllers/AppMeterController.cs:16`）——不进系统菜单，从应用上下文导航或在线实例列表进入。

按应用、实例（ClientId）、来源（Source）与时间范围查看历史上报的性能采样列表；在选定实例且有条目时，列表上方展示 ECharts 多指标时序曲线（内存、CPU 负载、线程、句柄、连接、堆内存、GC 等）。数据由应用/Agent 上报写入，页面侧重只读分析与钻取，不提供手工新增入口。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 |
|------|----------|
| 列表 | `/Registry/AppMeter`（Cube 标准 Index；常用查询参数：`appId`、`clientId`、`source`、`dtStart`、`dtEnd`） |
| 标准编辑/详情 | `/Registry/AppMeter/Edit/{Id}`、`/Registry/AppMeter/Detail/{Id}`（Cube 默认路由；本控制器未重写，视图目录无独立 Form 片段） |

### 谁链进来

| 来源 | 文案 | URL 模板 | 证据 |
|------|------|----------|------|
| 应用顶栏导航 | 性能 | `/Registry/AppMeter?appId={appId}` | `Stardust.Web/Views/Shared/_App_Nav.cshtml:48` |
| 应用在线列表 | 性能（列头/链接字段 Meter） | `/Registry/AppMeter?appId={AppId}&clientId={Client}` | `Stardust.Web/Areas/Registry/Controllers/AppOnlineController.cs:39-42` |
| `_Node_Nav.cshtml` | — | 未链到本页 | 全文件无 `AppMeter` |
| `_Project_Nav.cshtml` | — | 未链到本页 | 全文件无 `AppMeter` |

`_App_Nav` 在 `appId > 0` 时渲染（`Stardust.Web/Views/Shared/_App_Nav.cshtml:89-122`）；进入 `/Registry/AppMeter?appId=…` 时 query 带 `appId` 即可出现应用顶栏。

### 本页链出去

| 入口 | 文案 | 目标 URL |
|------|------|----------|
| 列表列 | 实例（字段 `ClientId`） | `/Registry/AppMeter?appId={AppId}&clientId={ClientId}` |
| 列表列 | 来源（字段 `Source`） | `/Registry/AppMeter?appId={AppId}&clientId={ClientId}&source={Source}` |

证据：`Stardust.Web/Areas/Registry/Controllers/AppMeterController.cs:23-29`。

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| AM-01 | 打开性能列表 | 菜单外链、导航、列链接 | GET `/Registry/AppMeter`（Cube Index / GetPage） | 可选 `appId`、`clientId`、`source`、`dtStart`、`dtEnd`、分页排序 | 渲染 Cube 默认列表 + `_List_Search`；数据来自 `Search` | 未登录等 Cube 全局鉴权：未在源码确认 |
| AM-02 | 按日期范围查询 | 搜索区日期控件 | GET 同上（搜索提交） | `dtStart`、`dtEnd`（`_List_Search.cshtml:13` 引用 `_DateRange`，格式 `yyyy-MM-dd`；参数名见 `AppMeterController.cs:51-52`） | 按 Snowflake `Id` 区间过滤（`Stardust.Data/Entity/应用性能.Biz.cs:124`） | 日期未填时行为随 Cube 默认：未在源码确认 |
| AM-03 | 按应用/实例/来源筛选 | URL 或列链接带入 | GET 同上 | `appId`（`AppMeterController.cs:40`）、`clientId`（`41-48` 多 IP 取逗号前一段）、`source`（`42`） | 调用 `AppMeter.Search(appId, clientId, source, start, end, Q, p)`（`87`） | `appId < 0` 时仍参与 `appId >= 0` 条件（`应用性能.Biz.cs:121`）：未在源码确认默认页是否不带 `appId` |
| AM-04 | 指定 `appId` 时默认「今天起、近约 24 小时」数据量 | 从应用导航进入 | GET `/Registry/AppMeter?appId=…` | 默认 `PageSize` 20 会被改为 `1440` 或 `24*3600/app.Period`（`AppMeterController.cs:57-66`）；`dtStart` 无效年时设为当天（`78-82`） | 列表一次拉取更密集的时间点 | 应用不存在或 `Period<=0` 时用 `1440` |
| AM-05 | 浏览列表时默认按编号降序 | 打开列表 | GET 同上 | 无排序参数时 `OrderBy = Id DESC`（`85`） | 新数据在前 | — |
| AM-06 | 点击「实例」列 | 列表 ClientId 链接 | GET `/Registry/AppMeter?appId=…&clientId=…` | 行内 `AppId`、`ClientId` | 同 AM-03，并可能触发 AM-08 | — |
| AM-07 | 点击「来源」列 | 列表 Source 链接 | GET `/Registry/AppMeter?appId=…&clientId=…&source=…` | 行内 `AppId`、`ClientId`、`Source` | 按来源过滤 | — |
| AM-08 | 查看性能时序图 | 列表加载后页面上方图表区 | GET Index（`Search` 内构建） | 需有列表数据且解析出非空 `clientId`（`90-94` 唯一实例自动推断；或 URL 已带 `clientId`） | `ViewBag.Charts` 注入 ECharts：标题 `应用名#clientId`（`106`），X 为采集时间（`109`），序列含 Memory、CpuUsage（右轴 %）、Threads、AvailableThreads、PendingItems、CompletedItems、Handles、Connections、HeapSize、GCCount（`116-128`），高 400、带 DataZoom（`107-115`） | 无数据、无 `clientId`、或 `App.FindById` 为空时不绘图（`96-132`） |
| AM-09 | 列表不提供「新增」 | 工具栏 | — | — | `PageSetting.EnableAdd = false`（`38`） | — |
| AM-10 | 指定 `appId` 时隐藏列表 Navbar | 带 `appId` 进入 | — | `appId > 0` | `PageSetting.EnableNavbar = false`（`76`） | `appId` 未指定时不改 Navbar：未在源码确认具体 UI |
| AM-11 | 标准 Cube 行级查看/编辑/删除 | 列表行操作（Cube 默认） | GET/POST `/Registry/AppMeter/Edit`、`Delete` 等 | `Id` | 控制器未重写 `OnInsert`/`OnUpdate`/`Valid`；实体 `InsertOnly = true`（`Stardust.Data/Entity/应用性能.Biz.cs:23`） | 手工改数/删数是否在前端隐藏：未在源码确认 |

## 4. 列表

### 搜索控件

| 控件 | 参数 | 证据 |
|------|------|------|
| 日期范围（共享 `_DateRange`，日格式 `yyyy-MM-dd`） | `dtStart`、`dtEnd` | `Stardust.Web/Areas/Registry/Views/AppMeter/_List_Search.cshtml:13`；`AppMeterController.cs:51-52` |
| 实例下拉（节点） | — | 已注释，页面上不渲染（`_List_Search.cshtml:9-12`） |

未在 `_List_Search.cshtml` 出现的参数（如 `appId`、`clientId`、`source`、关键字 `Q`）不作为搜索框；`Q` 仅在 `Search` 传入实体查询（`AppMeterController.cs:87`，`应用性能.Biz.cs:125`），MVC 页是否展示关键字框：未在源码确认。

视图目录无 `Index.cshtml`、无 `_List_Toolbar_Custom.cshtml`；列表壳与工具栏沿用 Cube 默认。

### 列

控制器静态构造仅 `ListFields.RemoveField("Id")`（`AppMeterController.cs:21`）。下列为实体字段 DisplayName（默认列表列集合以此为准；是否含 `AppName`/`NodeName` 映射列：未在源码确认）。

| 列名（DisplayName） | 字段 | 备注 |
|---------------------|------|------|
| 应用 | AppId | `Stardust.Data/Entity/应用性能.cs:35-38` |
| 实例 | ClientId | 可点击，URL 见 §2（`AppMeterController.cs:24-25`） |
| 节点 | NodeId | `应用性能.cs:51-54` |
| 来源 | Source | 可点击（`AppMeterController.cs:28-29`） |
| 内存 | Memory | `应用性能.cs:67-70` |
| 处理器 | ProcessorTime | ItemType TimeSpan（`78`） |
| CPU负载 | CpuUsage | ItemType percent（`83-86`） |
| 线程数 | Threads | `应用性能.cs:90-94` |
| 工作线程 | WorkerThreads | `99-102` |
| IO线程 | IOThreads | `107-110` |
| 活跃线程 | AvailableThreads | `115-118` |
| 挂起任务 | PendingItems | `123-126` |
| 完成任务 | CompletedItems | `131-134` |
| 句柄数 | Handles | `139-142` |
| 连接数 | Connections | `147-150` |
| GC次数 | GCCount | `155-158` |
| 堆内存 | HeapSize | `163-166` |
| 采集时间 | Time | `171-174` |
| 创建者 | Creator | Category 扩展（`179-183`） |
| 创建时间 | CreateTime | `188-192` |
| 创建地址 | CreateIP | `198-201` |

### 行操作

无自定义 `_List_*.cshtml` 行操作片段；行内链接见 ClientId、Source 列。其余行按钮为 Cube 默认：未在源码确认。

### 工具栏

无 `_List_Toolbar_Custom.cshtml`。`Search` 内关闭新增（`AppMeterController.cs:38`）。

### 图表

| 项目 | 内容 |
|------|------|
| 条件 | 列表非空且得到有效 `clientId`，且 `App.FindById(appId)` 非空（`AppMeterController.cs:96-101`） |
| 标题 | `{App.Name}#{clientId}`（`106`） |
| X 维 | `Time`，若 `Time.Year <= 2000` 用 `CreateTime` 字符串（`109`） |
| Y 轴 | 左：指标（value）；右：百分比（%）（`111-114`） |
| 序列 | Memory（线）；CpuUsage（线，右轴）；Threads；AvailableThreads；PendingItems；CompletedItems；Handles；Connections；HeapSize；GCCount（`116-128`） |
| 交互 | DataZoom（`115`）；Tooltip（`130`） |

## 5. 表单与副作用

视图目录无 `_Form_*.cshtml`。控制器无 `OnInsert`/`OnUpdate`/`Valid` 重写。

实体层：`InsertOnly = true`（`应用性能.Biz.cs:23`）；`TimeInterceptor`、`IPInterceptor`（`30-31`）；上报写入见 `WriteData`（`171-211`，非本 MVC 页用户动作）。

**无特殊副作用**（相对标准 Cube 表单）；页面侧重只读列表与图表。

## 6. 接口一览

无自定义 `public Action` 方法；均为 `RegistryEntityController<AppMeter>` / Cube 标准 API：

| 类型 | 说明 |
|------|------|
| Index / GetPage | GET `/Registry/AppMeter`，`Search` 重写（`AppMeterController.cs:36-136`） |
| Get / Edit / Add / Delete 等 | Cube 标准；本控制器无额外钩子 |

鉴权：未在源码确认（沿用 Registry 区域默认）。

## 7. WebApi 差异

| 项 | MVC | WebApi |
|----|-----|--------|
| ECharts | `Search` 内设置 `ViewBag.Charts`（`AppMeterController.cs:104-131`） | 已删除，注释「纯 API 无视图，原 MVC 图表(ECharts)已删除」（`Stardust.WebApi/Areas/Registry/Controllers/AppMeterController.cs:37,93`） |
| 禁用新增 | `PageSetting.EnableAdd = false`（MVC `38`） | WebApi `Search` 未设置 |
| 隐藏 Navbar | `PageSetting.EnableNavbar = false`（MVC `76`，当 `appId > 0`） | WebApi `Search` 未设置 |
| 查询逻辑 | clientId 截断、PageSize/dtStart、排序、单 client 推断 | 与 MVC 相同部分保留（WebApi `39-91`） |
| ListFields 链接 | ClientId、Source URL 与 MVC 相同 | 相同（WebApi `20-29`） |

无命名自定义 Action，故不存在「WebApi 缺某个 Action 方法」；差异在 `Search` 视图侧效果与 `PageSetting`。

备注：WebApi 文件物理路径在 `Stardust.WebApi/...`，但 `namespace` 仍为 `Stardust.Web.Areas.Registry.Controllers`（WebApi 文件 `11` 行），与 MVC 同名类：部署/编译关系未在源码确认。

### 2026-11-04 WebApi 补齐记录

- 已补：`Search` 开头补 `PageSetting.EnableAdd = false`（对齐 MVC `AppMeterController.cs:38` 禁新增）；该值经 `/api/Registry/AppMeter/meta` 的 `setting.EnableAdd` 下发，SPA 据此隐藏「新增」。
- **不补**：MVC `Search` 注入 `ViewBag.Charts` ECharts 双图（MVC `:96-133`）——服务端图表注入属视图横切；`appId>0` 时 `EnableNavbar=false`（MVC `:76`）已由 WebApi 基类 `WebEntityCompat.ApplyNav` 等价覆盖，无需重复。
- 查询逻辑（clientId 逗号取首段、指定 appId 时 PageSize≈24 小时、默认当天起始、Id 降序、单 client 推断）与 MVC 一致。
- 本轮新增/修改 Action 路由：无新增 Action；仅 `Search(Pager)` 行为对齐。

## 8. 新前端必须保留

- [ ] 不进主菜单（`Menu(0,false)`），从应用上下文进入
- [ ] 应用顶栏「性能」链到 `/Registry/AppMeter?appId=…`
- [ ] AppOnline「性能」链到带 `appId` + `clientId` 的性能页
- [ ] 搜索区仅日期范围（`dtStart`/`dtEnd`，日粒度）；不恢复已注释的实例下拉除非产品另定
- [ ] URL/列链接支持 `appId`、`clientId`（逗号多 IP 取首段）、`source` 钻取
- [ ] 指定 `appId` 时默认当天起始、PageSize 按约 24h（含 `Period`）拉取
- [ ] 列表默认 Id 降序；列集与 MVC 一致（无 Id 列）；ClientId、Source 可钻取
- [ ] 有数据且能确定实例时展示多指标时序图（与 MVC ECharts 序列、双 Y 轴一致）
- [ ] 列表禁用新增；带 `appId` 时 Navbar 行为与 MVC `EnableNavbar=false` 一致
- [ ] 数据只读语义（InsertOnly 上报写入，非页面录入）

## 9. 证据

- `Stardust.Web/Areas/Registry/Controllers/AppMeterController.cs`
- `Stardust.Web/Areas/Registry/Views/AppMeter/_List_Search.cshtml`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`（已读，无本页链接）
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`（已读，无本页链接）
- `Stardust.Web/Areas/Registry/Controllers/AppOnlineController.cs`（链入「性能」）
- `Stardust.Data/Entity/应用性能.cs`
- `Stardust.Data/Entity/应用性能.Biz.cs`
- `Stardust.WebApi/Areas/Registry/Controllers/AppMeterController.cs`
