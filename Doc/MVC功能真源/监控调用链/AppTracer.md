# 应用跟踪器（Monitors/AppTracer）

> 块：监控调用链
> MVC：`Stardust.Web/Areas/Monitors/Controllers/AppTracerController.cs`
> WebApi：`Stardust.WebApi/Areas/Monitors/Controllers/AppTracerController.cs`
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(90)]`（`AppTracerController.cs:17`），未写第二参数是否进侧栏，**未在源码确认**默认是否显示；区域为「监控中心」`MonitorsArea`（`MonitorsArea.cs:9-10`）。实体描述为「应用跟踪器。负责追踪的应用管理和参数设置」（`Stardust.Data/Monitors/应用跟踪器.cs:19`）；控制器类注释为管理采样率、周期、WebHook 等（`AppTracerController.cs:16`）。

维护每个接入应用在调用链监控侧的跟踪器配置：采样与过滤、告警阈值、统计汇总字段，并从列表进入每日监控、埋点（跟踪项）、审计日志。带 `appId` 进入时可视为应用页签「监控中心」主列表；首次访问可自动补建跟踪器记录。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL | 证据 |
|------|-----|------|
| 列表 | GET `/Monitors/AppTracer` | Cube `MonitorsArea` 默认路由；无 `Index.cshtml`（视图目录仅 `_List_Search.cshtml`、`_List_Toolbar_Batch.cshtml`） |
| 列表（按项目） | GET `/Monitors/AppTracer?projectId={projectId}` | `AppTracerController.cs:113-123`；`_Project_Nav.cshtml:22` |
| 列表（按注册应用） | GET `/Monitors/AppTracer?appId={appId}&monitorId={monitorId}` | `AppTracerController.cs:92-111`；`_App_Nav.cshtml:83` |
| 列表（单条，按跟踪器 Id） | GET `/Monitors/AppTracer?monitorId={id}` 或 `?id={id}` | `AppTracerController.cs:85-91` |
| 编辑 | GET/POST `/Monitors/AppTracer/Edit?Id={id}` | Cube 默认；`ListFields.RemoveCreateField()` 仅禁列表「添加」（`AppTracerController.cs:28`） |
| 详情 | GET `/Monitors/AppTracer/Detail?id={id}` | Cube 默认，**未在源码确认**行操作文案 |
| 批量修正 | POST `/Monitors/AppTracer/Fix` | `AppTracerController.cs:188-207`；`_List_Toolbar_Batch.cshtml:9-10` |
| 修正旧数据 | POST `/Monitors/AppTracer/FixOldData` | `AppTracerController.cs:209-259`；`_List_Toolbar_Batch.cshtml:12-13` |

### 谁链进来

| 来源 | 页签/文案 | URL |
|------|-----------|-----|
| 监控中心侧栏 | 菜单序 90 对应项（显示名**未在源码确认**，通常为实体「应用跟踪器」） | GET `/Monitors/AppTracer`（`AppTracerController.cs:17`） |
| 项目导航 | 监控 | `/Monitors/AppTracer?projectId={projectId}`（`_Project_Nav.cshtml:22`） |
| 应用导航 | 监控中心 | `/Monitors/AppTracer?appId={appId}&monitorId={monitor?.ID}`（`_App_Nav.cshtml:77-83`） |
| 应用导航 | 监控大屏（非本控制器，同上下文） | `/Monitors/AppDayStat?appId={appId}&monitorId={monitor.ID}`（`_App_Nav.cshtml:84-87`） |

从 `/Monitors/AppTracer` 或 `/Monitors/AppDayStat` 进入且 query 仅有 `monitorId` 时，导航解析 `appId`（`_App_Nav.cshtml:30-35`）。

`_Node_Nav.cshtml` **未在源码确认**含指向 `/Monitors/AppTracer` 的链接（本次已读 `_App_Nav`、`_Project_Nav` 全文）。

### 本页链出去

| 入口 | 列头/文案 | 目标 URL | 证据 |
|------|-----------|----------|------|
| 列表列 | 项目（ProjectName） | `/Platform/GalaxyProject?Id={ProjectId}`，`_frame` | `AppTracerController.cs:31-34` |
| 列表列 | 每日监控（DayMonitor） | `/Monitors/AppDaystat?monitorId={ID}`，`_frame` | `AppTracerController.cs:36-42` |
| 列表列 | 跟踪项数字（ItemCount，显示 `{ItemCount}`） | `/Monitors/TraceItem?appId={ID}`，`_frame` | `AppTracerController.cs:45-51`（`appId` 参数值为跟踪器主键 `ID`） |
| 列表列 | 审计日志（Log） | `/Admin/Log?category=应用跟踪器&linkId={ID}`，`_frame` | `AppTracerController.cs:70-75` |
| 编辑/列表（带 appId） | 应用顶栏 `_App_Nav` | 实例、历史、命令、性能、注册中心、服务消费、配置中心、发布中心、监控中心、监控大屏等 | `_App_Nav.cshtml:44-87` |
| 编辑/列表（带 projectId） | 项目顶栏 `_Project_Nav` | 节点、应用、监控、配置、发布等 | `_Project_Nav.cshtml:15-24` |

源码中注释掉、**当前不生效**的列表链：`在线实例` → `/registry/AppOnline?appId={AppId}`（`AppTracerController.cs:53-60`）；`性能` → `/Registry/AppMeter?appId={ID}`（`AppTracerController.cs:62-68`）。

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| AT01 | 打开应用跟踪器列表 | 监控中心侧栏 `[Menu(90)]` | GET `/Monitors/AppTracer` | Cube 分页 | 渲染 Cube 默认列表 + `_List_Search` + `_List_Toolbar_Batch` | 未在源码确认权限粒度 |
| AT02 | 按项目查看跟踪器 | 项目导航「监控」 | GET `/Monitors/AppTracer?projectId=` | `projectId` | `Search` 传入 `AppTracer.Search`（`AppTracerController.cs:113-123`）；`NavView=_Project_Nav`（`WebEntityController.cs:27-31`） | `projectId` 无效时 `projectId >= 0` 条件不过滤（`应用跟踪器.Biz.cs:187`） |
| AT03 | 应用上下文「监控中心」 | 应用导航「监控中心」 | GET `/Monitors/AppTracer?appId=&monitorId=` | `appId`、`monitorId` 可选 | `NavView=_App_Nav`（`WebEntityController.cs:17-25`）；列表隐藏项目/应用名/类别列（`WebEntityController.cs:48-49`） | `appId` 无效时不挂载应用顶栏 |
| AT04 | 只查看一条跟踪器 | URL `monitorId` 或 `id` | GET `/Monitors/AppTracer` | `monitorId` 或 `id` | `FindByKey` 后仅返回该实体数组（`AppTracerController.cs:85-91`） | Id 无效时走后续普通查询 |
| AT05 | 按注册应用首次进入自动建跟踪器 | URL `appId` 且尚无记录 | GET `/Monitors/AppTracer?appId=` | `appId` | `FindAllByAppId` 为空时从 `App` 复制 Name、ProjectId、Category 并 `Insert`（`AppTracerController.cs:92-110`） | `App.FindById` 为空则不插入 |
| AT06 | 条件查询列表 | 搜索区 + Cube 查询 | GET `/Monitors/AppTracer` | 见 §4；`Search` 另读 `projectId`、`appId`、`monitorId`、`id`、`Q`（`AppTracerController.cs:85-123`） | `AppTracer.Search(...)`；`p.RetrieveState=true`（`AppTracerController.cs:120-123`） | 关键字 `Q` 匹配 Name、DisplayName、Category、CreateUser、CreateIP、UpdateUser、UpdateIP（`应用跟踪器.Biz.cs:194`） |
| AT07 | 编辑保存 | 行操作编辑 | GET+POST `/Monitors/AppTracer/Edit?Id=` | 表单字段 | POST 时若 `AppId==0` 则按 `Name` 匹配 `App` 补 `AppId`（`AppTracerController.cs:150-156`）；Update 时先 `entity.Fix()` 再 `entity.Update()` 再 `base.Valid`（`AppTracerController.cs:164-167`）；`LogOnChange=true`（`AppTracerController.cs:25`） | 未在源码确认字段级校验文案 |
| AT08 | 删除跟踪器 | 行删除 | POST `/Monitors/AppTracer/Delete` | `keys` | `OnDelete` 事务内删 `AppDayStat`、按应用删 `TraceDayStat`（`AppTracerController.cs:125-140`）；`Valid` Delete 后再删 `AppDayStat`、`TraceItem`、`TraceDayStat`（`AppTracerController.cs:175-183`） | 需 Delete 权限，Cube 默认 |
| AT09 | 批量修正统计 | 批量「批量修正」 | POST `/Monitors/AppTracer/Fix` | `keys` | 每条：`ITraceItemStatService.Process(app.ID, 30)`、`app.Fix()`、`app.Update()`（`AppTracerController.cs:192-203`）；`JsonRefresh("成功！")` | `[EntityAuthorize(Update)]`（`AppTracerController.cs:188`）；未选行按钮 `disabled`（`_List_Toolbar_Batch.cshtml:9`） |
| AT10 | 批量修正旧统计数据 | 批量「修正旧数据」 | POST `/Monitors/AppTracer/FixOldData` | `keys` | 补全 `TraceDayStat`/`TraceHourStat` 的 `ItemId`、修正 `TraceItem.CreateTime`、重算 `Days`/`Total`/`ItemCount`（`AppTracerController.cs:220-255`）；`JsonRefresh("成功！")` | 同 AT09 权限与选中要求（`AppTracerController.cs:210`、`_List_Toolbar_Batch.cshtml:12`） |
| AT11 | 从列表进入每日监控 | 列「每日监控」 | GET `/Monitors/AppDaystat?monitorId=` | 跟踪器 `ID` | 新框架 `_frame` 打开（`AppTracerController.cs:40-41`） | 未在源码确认目标页权限 |
| AT12 | 从列表进入埋点列表 | 列 ItemCount 数值链接 | GET `/Monitors/TraceItem?appId=` | 跟踪器 `ID` 作为 `appId` | 新框架打开（`AppTracerController.cs:49-50`） | 同上 |
| AT13 | 从列表查看变更审计 | 列「审计日志」 | GET `/Admin/Log?category=应用跟踪器&linkId=` | 跟踪器 `ID` | 新框架打开（`AppTracerController.cs:73-74`） | 同上 |
| AT14 | 从列表进入项目 | 列「项目」 | GET `/Platform/GalaxyProject?Id=` | `ProjectId` | 新框架打开（`AppTracerController.cs:32-34`） | 同上 |

标准 Cube **GetPage / Detail** 无额外钩子；列表 **无** `RemoveCreateField` 以外的自定义 Index Action。

## 4. 列表

### 搜索控件（以 cshtml 为准）

| 控件 | 字段名 | 证据 |
|------|--------|------|
| 分类下拉（含「全部」） | `category` | `_List_Search.cshtml:11-12` |
| 启用（Partial `_Enable`） | `enable` | `_List_Search.cshtml:14`；`AppTracerController.cs:115` |
| 日期范围（Partial `_DateRange`） | 未在 Stardust.Web 仓库找到 `_DateRange.cshtml` 路径；后端使用 `dtStart`、`dtEnd` | `_List_Search.cshtml:15`；`AppTracerController.cs:117-118` |

以下参数在 `Search` 中使用，**本页 `_List_Search.cshtml` 未画出对应控件**：`Q`（关键字，通常为 Cube 默认搜索框）、`projectId`、`appId`、`monitorId`、`id`（由入口 URL 带入）。

### 列

静态构造从列表移除：`AppId`、`TimeoutExcludes`、`VipClients`、`Nodes`、`AlarmRobot`、`WhiteList`、`Excludes`（`AppTracerController.cs:27`）。`RemoveCreateField` 去掉列表「添加」列（`AppTracerController.cs:28`）。

请求带 `appId>0` 时额外隐藏列：`ProjectName`、`AppName`、`Category`（`WebEntityController.cs:48-49`）。请求带 `projectId>0` 时隐藏：`ProjectName`（`WebEntityController.cs:51-52`）。

其余实体字段按 Cube 默认顺序展示；扩展列与链接如下：

| 列/显示名 | 字段或虚拟列 | 行为 |
|-----------|--------------|------|
| 编号 | ID | 默认 |
| 项目 | ProjectName | 链 `/Platform/GalaxyProject?Id={ProjectId}`（`AppTracerController.cs:31-34`） |
| 应用 | AppName | 默认；`appId` 上下文下隐藏 |
| 名称 | Name | 默认 |
| 显示名 | DisplayName | 默认 |
| 类别 | Category | 默认；`appId` 上下文下隐藏 |
| 每日监控 | DayMonitor（插在 Category 后） | 固定文案「每日监控」；链 `/Monitors/AppDaystat?monitorId={ID}`（`AppTracerController.cs:36-42`） |
| 跟踪项 | ItemCount | 单元格显示 `{ItemCount}` 数值；链 `/Monitors/TraceItem?appId={ID}`（`AppTracerController.cs:45-51`） |
| 天数 | Days | 默认 |
| 总次数 | Total | 默认 |
| 启用 | Enable | 默认 |
| 跟踪模式 | Mode | 默认 |
| 采样周期 | Period | 默认 |
| 正常数 | MaxSamples | 默认 |
| 异常数 | MaxErrors | 默认 |
| 性能收集 | EnableMeter | 默认 |
| 超时时间 | Timeout | 默认 |
| 最长标签 | MaxTagLength | 默认 |
| 请求标签长度 | RequestTagLength | 默认 |
| 钩子地址 | WebHook | 默认 |
| 告警阈值 | AlarmThreshold | 默认 |
| 告警错误率 | AlarmErrorRate | 默认 |
| 单项阈值 | ItemAlarmThreshold | 默认 |
| 单项错误率 | ItemAlarmErrorRate | 默认 |
| 创建者 | CreateUser | 默认 |
| 创建者 | CreateUserID | 默认 |
| 创建时间 | CreateTime | 默认 |
| 创建地址 | CreateIP | 默认 |
| 更新者 | UpdateUser | 默认 |
| 审计日志 | Log（锚在 UpdateUser 后） | 文案「审计日志」；链 `/Admin/Log?category=应用跟踪器&linkId={ID}`（`AppTracerController.cs:70-75`） |
| 更新人 | UpdateUserID | 默认 |
| 更新时间 | UpdateTime | 默认 |
| 更新地址 | UpdateIP | 默认 |

列表中不展示但仍在表单中的字段包括：`WhiteList`、`Excludes`、`VipClients`、`AlarmRobot` 等（自 `AppTracerController.cs:27` 移除列表）。

### 行操作

Cube 默认行操作（编辑、删除等）**未在源码确认**具体按钮文案；本目录无 `_List_Data` 定制。

### 工具栏

| 按钮 | 条件 | 证据 |
|------|------|------|
| 批量修正 | `PageSetting.EnableSelect` 为 true | `_List_Toolbar_Batch.cshtml:7-11` |
| 修正旧数据 | 同上 | `_List_Toolbar_Batch.cshtml:7-14` |

批量按钮初始 `disabled`，选中行后由 Cube 前端启用（`data-fields="keys"`，`AppTracerController.cs` 使用 `SelectKeys`）。Cube 默认刷新、导出等**未在源码确认**。

### 图表

无。

## 5. 表单与副作用

无 `_Form_*.cshtml` 定制，编辑为 Cube 默认表单（列表隐藏的字段仍在表单中）。

| 副作用 | 说明 | 证据 |
|--------|------|------|
| 关联应用 | 保存 Insert/Update 时 `AppId==0` 则 `App.FindByName(entity.Name)` 补 Id | `AppTracerController.cs:150-156` |
| 更新时重算汇总 | Update POST 在 `Valid` 内调用 `Fix()`：按 `TraceDayStat` 重算 `Days`、`Total`、`ItemCount` | `AppTracerController.cs:164-167`；`应用跟踪器.Biz.cs:366-375` |
| 删除级联 | 删跟踪器时删应用日统计、跟踪项、按应用日/项统计 | `AppTracerController.cs:125-140`、`175-183` |
| 审计 | `LogOnChange = true` | `AppTracerController.cs:25` |
| 自动建档 | 仅查询阶段：`appId>0` 且无跟踪器时 Insert | `AppTracerController.cs:92-110` |

## 6. 接口一览

| 类型 | 动词 | 路径 | 权限 | 返回 |
|------|------|------|------|------|
| 标准 CRUD | GET/POST | `/Monitors/AppTracer`、`/Edit`、`/Detail`、`/Delete` 等 | Cube `[EntityAuthorize]` 默认 | 页面或 JSON |
| Fix | POST | `/Monitors/AppTracer/Fix` | `[EntityAuthorize(PermissionFlags.Update)]`（`AppTracerController.cs:188`） | `JsonRefresh("成功！")`（`AppTracerController.cs:206`） |
| FixOldData | POST | `/Monitors/AppTracer/FixOldData` | `[EntityAuthorize(PermissionFlags.Update)]`（`AppTracerController.cs:210`） | `JsonRefresh("成功！")`（`AppTracerController.cs:258`） |

`Search` / `Valid` / `OnDelete` 重写行为见 §3，无额外公开 Action。

## 7. WebApi 差异

| 项 | MVC | WebApi |
|----|-----|--------|
| 基类 | `MonitorsEntityController<AppTracer>`（`AppTracerController.cs:19`） | `WebEntityController<AppTracer>`（`Stardust.WebApi/Areas/Monitors/Controllers/AppTracerController.cs:20`） |
| 静态 ListFields、`Search`、`Valid`、`OnDelete`、`Fix`、`FixOldData` | 有 | 与 MVC 同源逻辑（WebApi 文件 `84-259` 行与 MVC 一致） |

**WebApi 缺失自定义 Action：无**（`Fix`、`FixOldData` 均存在）。命名空间仍为 `Stardust.Web.Areas.Monitors.Controllers`（WebApi 文件 `15` 行），**未在源码确认**路由前缀是否与 MVC 不同。

### 2026-11-04 WebApi 补齐记录

- 复核：MVC 与 WebApi 逐行 diff。`Search`（monitorId/id 精确、appId 自动补建、projectId/category/enable/日期/Q、p.RetrieveState）、`Valid`（Id 关联 + `Fix`）、`OnDelete`（事务删 AppDayStat + TraceDayStat.DeleteByAppAndItem）、`Fix`（`_traceItemStatService.Process(30)`）、`FixOldData`（补 ItemId/CreateTime/Days/Total/ItemCount）逻辑全一致，**无需修改**。
- 列表链接列（ProjectName/DayMonitor/ItemCount/审计日志）为元数据与视图横切，不补。

## 8. 新前端必须保留

- [ ] 监控中心侧栏进入应用跟踪器列表（`AppTracerController.cs:17`）
- [ ] 项目导航「监控」→ `?projectId=`（`_Project_Nav.cshtml:22`）
- [ ] 应用导航「监控中心」→ `?appId=&monitorId=`（`_App_Nav.cshtml:83`）
- [ ] `monitorId`/`id` 单条列表模式（`AppTracerController.cs:85-91`）
- [ ] `appId` 首次访问自动创建跟踪器（`AppTracerController.cs:92-110`）
- [ ] 搜索：分类、启用、日期范围（`_List_Search.cshtml:11-15`）及关键字 `Q`（`应用跟踪器.Biz.cs:194`）
- [ ] 列表列链：项目、每日监控、ItemCount→TraceItem、审计日志（`AppTracerController.cs:31-75`）
- [ ] `appId`/`projectId` 上下文下列裁剪（`WebEntityController.cs:46-61`）
- [ ] 无列表「添加」入口（`AppTracerController.cs:28`）；保留编辑与删除
- [ ] 保存时按名称关联 `AppId`、Update 时 `Fix()`（`AppTracerController.cs:150-167`）
- [ ] 删除级联日统计与跟踪项（`AppTracerController.cs:125-183`）
- [ ] 批量「批量修正」：`Process(30)` + `Fix`（`AppTracerController.cs:188-207`、`_List_Toolbar_Batch.cshtml:9-10`）
- [ ] 批量「修正旧数据」（`AppTracerController.cs:209-259`、`_List_Toolbar_Batch.cshtml:12-13`）
- [ ] 变更审计 `LogOnChange`（`AppTracerController.cs:25`）
- [ ] 应用/项目顶栏与 README 约定 URL 一致（`_App_Nav.cshtml:83`、`_Project_Nav.cshtml:22`）

## 9. 证据

- `Stardust.Web/Areas/Monitors/Controllers/AppTracerController.cs`
- `Stardust.Web/Areas/Monitors/Views/AppTracer/_List_Search.cshtml`
- `Stardust.Web/Areas/Monitors/Views/AppTracer/_List_Toolbar_Batch.cshtml`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Stardust.Web/Areas/WebEntityController.cs`
- `Stardust.Web/Areas/Monitors/MonitorsArea.cs`
- `Stardust.Data/Monitors/应用跟踪器.cs`
- `Stardust.Data/Monitors/应用跟踪器.Biz.cs`
- `Stardust.WebApi/Areas/Monitors/Controllers/AppTracerController.cs`
