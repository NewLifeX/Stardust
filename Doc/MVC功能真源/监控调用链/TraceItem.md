# 跟踪项 / 埋点项（Monitors/TraceItem）

> 块：监控调用链
> MVC：`Stardust.Web/Areas/Monitors/Controllers/TraceItemController.cs`
> WebApi：`Stardust.WebApi/Areas/Monitors/Controllers/TraceItemController.cs`
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(65, false)]`（`Stardust.Web/Areas/Monitors/Controllers/TraceItemController.cs:14`），第二参数为 `false`，**不进**监控中心侧栏菜单；区域为「监控中心」`MonitorsArea`（`Stardust.Web/Areas/Monitors/MonitorsArea.cs:9-10`）。控制器摘要为「埋点项。每个应用各自的埋点名清单，用于配置采样率、超时与告警」（`TraceItemController.cs:13`）；实体描述为「跟踪项。应用下的多个埋点」（`Stardust.Data/Monitors/跟踪项.cs:19`）。

运维从应用跟踪器列表的「监控项数量」链入本页，按应用、类别、启用状态与更新时间范围筛选埋点清单，维护每条埋点的显示名、规则、超时与告警阈值；可批量启用/禁用、从日统计重算「天数/总次数」、或按节点规则批量补全显示名，并从列表钻取到接口日统计与审计日志。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | GET `/Monitors/TraceItem` | Cube 标准 `Index`；`[MonitorsArea]` 路由前缀 |
| 新增 | GET/POST `/Monitors/TraceItem/Add` | Cube 标准 `Add` |
| 编辑 | GET/POST `/Monitors/TraceItem/Edit` | Cube 标准 `Edit` |
| 删除 | POST `/Monitors/TraceItem/Delete` | Cube 标准 `Delete` |
| 批量启用 | POST `/Monitors/TraceItem/EnableSelect` | `_List_Toolbar_Batch.cshtml:9-11` → Cube `EnableSelect` |
| 批量禁用 | POST `/Monitors/TraceItem/DisableSelect` | `_List_Toolbar_Batch.cshtml:12-14` |
| 批量修正统计 | POST `/Monitors/TraceItem/Fix` | `_List_Toolbar_Batch.cshtml:15-17`；`TraceItemController.cs:76-97` |
| 批量修正显示 | POST `/Monitors/TraceItem/FixDisplay` | `_List_Toolbar_Batch.cshtml:18-20`；`TraceItemController.cs:99-137` |

### 谁链进来

| 来源 | 文案/列 | URL 模板 | 证据 |
|------|---------|----------|------|
| 应用跟踪器列表 `AppTracer` | `ItemCount` 列（DisplayName 为 `{ItemCount}`，Title「{AppName}监控项。应用下的所有监控项（埋点）」） | GET `/Monitors/TraceItem?appId={ID}`，`target=_frame` | `Stardust.Web/Areas/Monitors/Controllers/AppTracerController.cs:44-50` |
| `_App_Nav.cshtml` | — | 未链到本页（已读 `:1-122`，无 `TraceItem`、无 `/Monitors/TraceItem`） | |
| `_Node_Nav.cshtml` | — | 未链到本页（全文件无 `TraceItem`） | 与 `AlarmRecord.md` 盘点惯例一致 |
| `_Project_Nav.cshtml` | — | 未链到本页（全文件无 `TraceItem`） | 同上 |
| 系统菜单 | — | `[Menu(65, false)]` 不进菜单 | `TraceItemController.cs:14` |

### 本页链出去

| 入口 | 文案 | 目标 URL | 证据 |
|------|------|----------|------|
| 列表列「每日监控」（虚拟列 `Monitor`，挂在 `Name` 上） | 每日监控 | GET `/Monitors/TraceDayStat?appId={AppId}&itemId={Id}` | `TraceItemController.cs:28-32` |
| 列表列「审计日志」（虚拟列 `Log`，挂在 `CreateUser` 上） | 审计日志 | GET `/Admin/Log?category=跟踪项&linkId={Id}`，`target=_frame` | `TraceItemController.cs:34-39` |

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| TI-01 | 打开跟踪项列表 | `AppTracer` 监控项数链、直接 URL | GET `/Monitors/TraceItem` | 可选查询见 TI-02～TI-08 | 渲染 Cube 默认列表壳 + `_List_Search` + `_List_Toolbar_Batch`；数据来自重写 `Search` | 权限走 Cube 实体默认，未在源码确认 |
| TI-02 | 按主键精确查一条 | URL 带 `Id` | GET `/Monitors/TraceItem` | `Id`（`TraceItemController.cs:47-51`） | `Id > 0` 时 `TraceItem.FindById`，有则只返回该条数组 | `Id` 无效或找不到则走 TI-03 全量条件查询 |
| TI-03 | 按应用筛选 | 搜索区「应用」下拉 | GET 同上（搜索提交） | `appId`（`TraceItemController.cs:54`；控件 `_List_Search.cshtml:12-13`） | `appId >= 0` 时过滤（`Stardust.Data/Monitors/跟踪项.Biz.cs:134`） | 选「全部」时 `appId` 解析为 `-1`，`appId >= 0` 不成立则不过滤应用：见 `:134` |
| TI-04 | 按类别筛选 | 搜索区「类别」下拉 | GET 同上 | `kind`（`TraceItemController.cs:56`；`_List_Search.cshtml:16-17`） | 非空时 `_.Kind == kind`（`跟踪项.Biz.cs:136`） | 选「全部」时不加类别条件 |
| TI-05 | 按启用状态筛选 | 搜索区共享 `_Enable` | GET 同上 | `enable`（`TraceItemController.cs:57`；`_List_Search.cshtml:19` → `Cube/NewLife.CubeNC/Views/Shared/_Enable.cshtml:10-10`、`29-31`） | 有值时 `_.Enable == enable`（`跟踪项.Biz.cs:137`） | 选「全部」时 `enable` 为 null，不加条件 |
| TI-06 | 按更新时间范围筛选 | 搜索区共享 `_DateRange` | GET 同上 | `dtStart`、`dtEnd`（`TraceItemController.cs:59-60`；`_List_Search.cshtml:20` → `Cube/NewLife.CubeNC/Views/Shared/_DateRange.cshtml:28-28`、`43-43`） | `_.UpdateTime.Between(start, end)`（`跟踪项.Biz.cs:138`） | 未填日期时 `ToDateTime()` 边界行为未在 Stardust 源码确认 |
| TI-07 | 关键字搜索 | Cube 默认列表关键字框（若渲染） | GET 同上 | `Q`（`TraceItemController.cs:64`） | 非空时在 `Name`、`DisplayName`、`Rules`、`CreateIP`、`UpdateUser`、`UpdateIP`、`Remark` 上 Contains（`跟踪项.Biz.cs:139`） | `_List_Search.cshtml` 未画 `Q` 控件；是否另有 Cube 默认搜索框未在 cshtml 确认 |
| TI-08 | 按操作名精确过滤（仅服务端） | URL 手工带入 | GET 同上 | `name`（`TraceItemController.cs:55`） | 非空时 `_.Name == name`（`跟踪项.Biz.cs:135`） | 搜索区**无** `name` 输入框（`_List_Search.cshtml` 全文无 `name`） |
| TI-09 | 分页与列表状态 | 列表翻页 | GET 同上 | Cube 分页、`RetrieveState` | `p.RetrieveState = true`（`TraceItemController.cs:62`） | — |
| TI-10 | 新增跟踪项 | Cube 标准「新增」 | GET/POST `/Monitors/TraceItem/Add` | 表单字段见 §5 | 标准插入；实体 `Valid` 补 `Kind`、规范化 `Rules`（`跟踪项.Biz.cs:45-47`）；`LogOnChange = true` 记变更日志（`TraceItemController.cs:20`） | 实体校验失败抛异常；权限未在源码确认 |
| TI-11 | 编辑跟踪项 | 列表行编辑 | GET/POST `/Monitors/TraceItem/Edit` | `Id` 与表单字段 | 同 TI-10 保存侧效应；无控制器 `OnUpdate` 重写 | 同 TI-10 |
| TI-12 | 删除跟踪项 | 列表行删除 | POST `/Monitors/TraceItem/Delete` | `Id` | 标准删除；`post && Delete` 时 `TraceDayStat.DeleteByAppAndItem(entity.AppId, entity.Id)`（`TraceItemController.cs:71`；`Stardust.Data/Monitors/跟踪每日统计.Biz.cs:314`） | 无权限时 Cube 拒绝，未在源码确认提示 |
| TI-13 | 批量启用 | 工具栏「批量启用」 | POST `/Monitors/TraceItem/EnableSelect` | 表单 `keys`（选中行主键，`_List_Toolbar_Batch.cshtml:9-11`） | Cube 基类 `EnableSelect`：将选中行 `Enable` 置 true（本控制器未重写） | 按钮初始 `disabled`，需勾选行；需 `PageSetting.EnableSelect` 为 true 才渲染工具栏（`_List_Toolbar_Batch.cshtml:7-7`）；本控制器未显式设 `EnableSelect`，默认是否开启未在 Stardust 源码确认 |
| TI-14 | 批量禁用 | 工具栏「批量禁用」 | POST `/Monitors/TraceItem/DisableSelect` | `keys`（`_List_Toolbar_Batch.cshtml:12-14`） | Cube 基类 `DisableSelect` | 同 TI-13 |
| TI-15 | 批量修正统计 | 工具栏「修正统计」 | POST `/Monitors/TraceItem/Fix` | `keys`；需 `PermissionFlags.Update`（`TraceItemController.cs:76-76`） | 对每个 key：`TraceItem.FindById`；用 `TraceDayStat.FindAllByAppAndItem` 重算 `Days`（按 `StatDate.Date` 去重计数）与 `Total`（`Total` 求和）（`TraceItemController.cs:87-90`）；`Update`（`92`）；`JsonRefresh("成功！")`（`96`） | `ti == null` 跳过；未选行按钮 `disabled`（`_List_Toolbar_Batch.cshtml:15-17`） |
| TI-16 | 批量修正显示名 | 工具栏「修正显示」 | POST `/Monitors/TraceItem/FixDisplay` | `keys`；需 `PermissionFlags.Update`（`TraceItemController.cs:99-100`） | 加载启用且按 `Priority` 降序的 `NodeRule`（`102-103`）；对每个 key：仅当 `DisplayName` 为空（`108-109`）；从 `Name` 去掉 `://` 前协议（`112-116`）；首个 `Rule.IsMatch` 命中则 `DisplayName = "{rule.Name 或 rule.Category}/{路径最后一段}"`（`118-127`）；`Update`（`128`）；`JsonRefresh("成功！")`（`136`） | 无启用规则时循环不执行仍返回成功；`DisplayName` 已有值跳过；无 `://` 或匹配失败则不更新；title 说明针对客户端对边缘服务的多样接口（`_List_Toolbar_Batch.cshtml:18-19`） |
| TI-17 | 跳转接口日统计 | 列表「每日监控」列 | GET `/Monitors/TraceDayStat` | `appId`、`itemId` 来自行 | 打开日统计列表 | — |
| TI-18 | 跳转审计日志 | 列表「审计日志」列 | GET `/Admin/Log` | `category=跟踪项`、`linkId={Id}` | 框架内打开日志 | — |

## 4. 列表

视图目录无 `Index.cshtml`、无 `_List_Data.cshtml`、无 `_List_Toolbar_Custom.cshtml`、无 `_Form_*.cshtml`；列表表格与行操作沿用 Cube 默认模板（包内 Razor，本仓库 Stardust.Web 视图目录仅 2 个片段）。

### 搜索控件（以 cshtml 为准）

| 控件 | 参数 | 证据 |
|------|------|------|
| 应用下拉 | `appId` | `Stardust.Web/Areas/Monitors/Views/TraceItem/_List_Search.cshtml:12-13`（选项来自 `AppTracer.FindAllWithCache()` `:9-9`） |
| 类别下拉 | `kind` | `_List_Search.cshtml:16-17`（`TraceItem.GetKinds()`） |
| 状态下拉（共享 `_Enable`，参数名 `enable`） | `enable` | `_List_Search.cshtml:19`；`Cube/NewLife.CubeNC/Views/Shared/_Enable.cshtml:10-10`、`29-31` |
| 日期范围（共享 `_DateRange`，日粒度 `yyyy-MM-dd`） | `dtStart`、`dtEnd` | `_List_Search.cshtml:20`；`Cube/NewLife.CubeNC/Views/Shared/_DateRange.cshtml:28-28`、`43-43` |

未在 `_List_Search.cshtml` 出现的参数：`Id`、`name`、`Q` 仍由 `Search` 读取（`TraceItemController.cs:47-55`、`64`），见 TI-02、TI-07、TI-08。

### 列与行操作

静态构造（`TraceItemController.cs:18-39`）：

- `ListFields.RemoveField("AlarmRobot")`（`:22`）
- `ListFields.RemoveCreateField()`（`:23`）——按 Cube 惯例隐藏创建者/创建时间类列（实现位于 NewLife.Cube，本仓库外）
- `ListFields.RemoveUpdateField()`（`:24`）——隐藏更新者/更新时间类列（同上）
- `ListFields.RemoveRemarkField()`（`:25`）
- 虚拟列 `Monitor` 挂在 `Name`：表头「每日监控」，链 `/Monitors/TraceDayStat?appId={AppId}&itemId={Id}`（`:28-32`）
- 虚拟列 `Log` 挂在 `CreateUser`：表头「审计日志」，链 `/Admin/Log?category=跟踪项&linkId={Id}`，`Target=_frame`（`:34-39`）

**未**在控制器 `RemoveField` 的实体字段（默认仍可能在列表展示，顺序与是否含 `AppName` 映射列未在 cshtml 确认）：编号 `Id`（`跟踪项.cs:27-32`）、应用 `AppId`（`:34-40`）、映射 `AppName`（`跟踪项.Biz.cs:63-64`）、种类 `Kind`（`跟踪项.cs:42-48`）、操作名 `Name`（`:50-56`，叠加「每日监控」链）、显示名 `DisplayName`（`:58-64`）、启用 `Enable`（`:66-72`）、规则 `Rules`（`:74-80`）、克隆 `Cloned`（`:82-88`）、超时 `Timeout`（`:90-96`）、天数 `Days`（`:98-104`）、总次数 `Total`（`:106-112`）、错误数 `Errors`（`:114-120`）、平均耗时 `Cost`（`:122-128`）、告警阈值 `AlarmThreshold`（`:130-137`）、告警错误率 `AlarmErrorRate`（`:139-146`）、最大环比 `MaxRingRate`（`:148-155`）、最小环比 `MinRingRate`（`:157-164`）、告警组 `AlarmGroup`（`:166-173`）、追踪 `TraceId`（`:184-191`）。实体另有 `CreateIP`、`CreateTime`、`CreateUser`、`UpdateUser`、`UpdateUserID`、`UpdateTime`、`UpdateIP`、`Remark`、`AlarmRobot`，其中创建/更新/备注/告警机器人列已被上述 `Remove*` 命中或显式移除。

**行操作**：编辑、删除等由 Cube 默认列表提供，按钮文案未在 cshtml 确认。

### 工具栏

| 按钮 | 条件 | 目标 Action | 证据 |
|------|------|-------------|------|
| 批量启用 | `PageSetting.EnableSelect` | `EnableSelect` | `_List_Toolbar_Batch.cshtml:7-11` |
| 批量禁用 | 同上 | `DisableSelect` | `:12-14` |
| 修正统计 | 同上 | `Fix` | `:15-17` |
| 修正显示 | 同上 | `FixDisplay` | `:18-20` |

无 `_List_Toolbar_Custom.cshtml`。

### 图表

无。

## 5. 表单与副作用

无控制器级 `OnInsert` / `OnUpdate`；无 `_Form_*.cshtml`，表单字段与校验沿用 Cube 默认 + 实体元数据。

实体保存时（`Stardust.Data/Monitors/跟踪项.Biz.cs:37-47`）：

- `Kind` 为空或为 `redismq` 时按 `GetKind(Name)` 推断（`:45`）
- `Rules` 非空且不含 `=` 时自动加前缀 `name=`（`:47`）

删除副作用见 TI-12（级联删 `TraceDayStat`）。

拦截器：`UserInterceptor`、`TimeInterceptor`、`IPInterceptor`（`跟踪项.Biz.cs:27-29`）。

**无**控制器配置的加密、隐藏字段、只读字段；告警机器人 `AlarmRobot` 仅在列表隐藏，表单是否仍展示未在 cshtml 确认。

## 6. 接口一览

| 类型 | 动词 | 路径 | 权限 | 返回 |
|------|------|------|------|------|
| 标准 CRUD / 分页 | GET/POST | `/Monitors/TraceItem`、`/Add`、`/Edit`、`/Delete` 及 Cube `GetPage` | Cube 实体默认 | 列表经重写 `Search`（`TraceItemController.cs:45-65`）；变更记日志 `LogOnChange`（`:20`） |
| 批量启用 | POST | `/Monitors/TraceItem/EnableSelect` | Cube 默认 | 框架 JSON/刷新，本控制器未重写 |
| 批量禁用 | POST | `/Monitors/TraceItem/DisableSelect` | Cube 默认 | 同上 |
| 修正统计 | POST | `/Monitors/TraceItem/Fix` | `[EntityAuthorize(PermissionFlags.Update)]`（`:76-76`） | `JsonRefresh("成功！")`（`:96`） |
| 修正显示 | POST | `/Monitors/TraceItem/FixDisplay` | `[EntityAuthorize(PermissionFlags.Update)]`（`:99-100`） | `JsonRefresh("成功！")`（`:136`） |

## 7. WebApi 差异

| 对比项 | 说明 |
|--------|------|
| 基类 | WebApi 为 `WebEntityController<TraceItem>`（`Stardust.WebApi/Areas/Monitors/Controllers/TraceItemController.cs:17`），MVC 为 `EntityController<TraceItem>`（MVC `:16`） |
| `ListFields` | 与 MVC 相同：`RemoveField("AlarmRobot")`、`RemoveCreateField`、`RemoveUpdateField`、`RemoveRemarkField`、`Monitor` 链、`Log` 链（WebApi `:21-40`，MVC `:22-39`） |
| `Search` | 参数与调用一致：`Id`、`appId`、`name`、`kind`、`enable`、`dtStart`、`dtEnd`、`Q` → `TraceItem.Search(...)`（WebApi `:46-65`，MVC `:45-64`） |
| `Valid` | 删除时同样 `TraceDayStat.DeleteByAppAndItem`（WebApi `:68-74`，MVC `:67-73`） |
| 自定义 Action | WebApi 含 `Fix`、`FixDisplay`，逻辑与 MVC 一致（WebApi `:77-137`，MVC `:76-137`） |

**WebApi 相对 MVC 无缺失的自定义 Action 名称**（`Fix`、`FixDisplay` 均有对应）。WebApi 源文件命名空间仍为 `Stardust.Web.Areas.Monitors.Controllers`（WebApi `:12`），与路径 `Stardust.WebApi/...` 并存，行为以文件内代码为准。

### 2026-11-04 WebApi 补齐记录

- 复核：MVC 与 WebApi 逐行 diff。`Search`（Id 精确、appId/kind/enable/UpdateTime 区间/Q）、`Fix`（重算天数/总次数）、`FixDisplay`（按节点规则补全显示名）逻辑一致，**无需修改**。
- 「每日监控/审计日志」链接列与批量工具栏为列表元数据（`GetFields`/前端工具栏承担），视图横切不补。

## 8. 新前端必须保留

- [ ] 路由：跟踪项列表 `/Monitors/TraceItem`（不进侧栏菜单，须保留从 `AppTracer` 监控项数链入）
- [ ] 列表查询：`appId`、`kind`、`enable`、`dtStart`、`dtEnd`、`Q` 与分页；支持 URL `Id` 单条、`name` 精确（即使 UI 不提供 `name` 框）
- [ ] 搜索区控件：应用、类别、启用状态、更新时间范围（与 `_List_Search.cshtml` 一致）
- [ ] 列表列：隐藏 `AlarmRobot` 与创建/更新/备注列；展示其余业务列；`Name` 列「每日监控」→ `TraceDayStat`；`CreateUser` 列「审计日志」→ `/Admin/Log?category=跟踪项&linkId={Id}`
- [ ] 批量：启用、禁用、修正统计、修正显示（选中行 + Update 权限；修正显示规则与 `FixDisplay` 一致）
- [ ] 删除：同步删除该应用+项下 `TraceDayStat`
- [ ] 保存：实体 `Kind`/`Rules` 自动修补；变更审计 `LogOnChange`
- [ ] 标准新增/编辑/删除
- [ ] 不与 `_App_Nav` / `_Node_Nav` / `_Project_Nav` 假造入口（源码未链本页）

## 9. 证据

- `Stardust.Web/Areas/Monitors/Controllers/TraceItemController.cs`
- `Stardust.WebApi/Areas/Monitors/Controllers/TraceItemController.cs`
- `Stardust.Web/Areas/Monitors/Views/TraceItem/_List_Search.cshtml`
- `Stardust.Web/Areas/Monitors/Views/TraceItem/_List_Toolbar_Batch.cshtml`
- `Stardust.Web/Areas/Monitors/Controllers/AppTracerController.cs`
- `Stardust.Web/Areas/Monitors/MonitorsArea.cs`
- `Stardust.Data/Monitors/跟踪项.cs`
- `Stardust.Data/Monitors/跟踪项.Biz.cs`
- `Stardust.Data/Monitors/跟踪每日统计.Biz.cs`
- `Cube/NewLife.CubeNC/Views/Shared/_Enable.cshtml`
- `Cube/NewLife.CubeNC/Views/Shared/_DateRange.cshtml`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
