# 追踪分钟统计（Monitors/TraceMinuteStat）

> 块：监控调用链
> MVC：`Stardust.Web/Areas/Monitors/Controllers/TraceMinuteStatController.cs`
> WebApi：`Stardust.WebApi/Areas/Monitors/Controllers/TraceMinuteStatController.cs`
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(0, false)]`（`Stardust.Web/Areas/Monitors/Controllers/TraceMinuteStatController.cs:14`，不进监控中心区域菜单）。

按每 5 分钟粒度查看单应用、单埋点（或跨应用汇总）的调用次数、错误、耗时与自定义数值；在同时指定应用与埋点且列表有数据时，表格上方/下方展示两张 ECharts 时间曲线。可从追踪数据列表（`TraceData/_List_Search.cshtml:18`）、Trace 小时统计搜索区（`TraceHourStat/_List_Search.cshtml:31`）、Trace 日统计搜索区（`TraceDayStat/_List_Search.cshtml:32`）、本页搜索区粒度切换（`TraceMinuteStat/_List_Search.cshtml:31`）、本页列表「操作名」列（`TraceMinuteStat/_List_Data.cshtml:72`）钻入，并继续下钻到该时段追踪明细（`TraceData`）、采样明细（`SampleData`）或跨系统调用链（`/trace`）。

实体描述：「跟踪分钟统计。每应用每接口每5分钟统计，用于分析接口健康状况」（`Stardust.Data/Monitors/跟踪分钟统计.cs:16-22`）。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 |
|------|----------|
| 列表（Index / GetPage） | `/Monitors/TraceMinuteStat` 或 `/Monitors/traceMinuteStat`（常用查询参数：`appId`、`itemId`、`name`、`minError`、`date` 或 `dtStart`/`dtEnd`、排序分页） |
| 跨系统追踪 | GET `/Monitors/TraceMinuteStat/Trace?id={统计行 ID}` |
| 标准 Cube 只读详情 | `/Monitors/TraceMinuteStat/Detail/{Id}`（控制器未重写；视图目录无 `_Form_*.cshtml`） |

### 谁链进来

| 来源 | 文案 | URL 模板 | 证据 |
|------|------|----------|------|
| 追踪数据列表搜索区 | 跟踪项名按钮 | `traceMinuteStat?appId={appId}&itemId={itemId}` | `Stardust.Web/Areas/Monitors/Views/TraceData/_List_Search.cshtml:14-18` |
| Trace 日统计搜索区 | 每5分钟 | 同 Area 下 `traceMinuteStat`，参数 `appId`、`itemId` | `Stardust.Web/Areas/Monitors/Views/TraceDayStat/_List_Search.cshtml:31-32` |
| Trace 小时统计搜索区 | 每5分钟 | 同上 | `Stardust.Web/Areas/Monitors/Views/TraceHourStat/_List_Search.cshtml:31-32` |
| 本页搜索区 | 每5分钟 | 同上（当前页） | `Stardust.Web/Areas/Monitors/Views/TraceMinuteStat/_List_Search.cshtml:31-31` |
| 本页列表 | 操作名 | `/Monitors/traceMinuteStat?appId={AppId}&itemId={ItemId}` | `Stardust.Web/Areas/Monitors/Views/TraceMinuteStat/_List_Data.cshtml:54-54`、`72-72` |
| `_App_Nav.cshtml` | — | 未链到本页 | 全文件无 `TraceMinuteStat` / `traceMinuteStat`（`Stardust.Web/Views/Shared/_App_Nav.cshtml` 检索） |
| `_Node_Nav.cshtml` | — | 未链到本页 | 全文件无 `TraceMinuteStat` / `traceMinuteStat`（`Stardust.Web/Views/Shared/_Node_Nav.cshtml` 检索） |
| `_Project_Nav.cshtml` | — | 未链到本页 | 全文件无 `TraceMinuteStat` / `traceMinuteStat`（`Stardust.Web/Views/Shared/_Project_Nav.cshtml` 检索） |

说明：`Stardust.Web` 内除上表与 `TraceMinuteStat` 视图目录外，无其他 `.cshtml` 直接链到 `traceMinuteStat`（已 grep `Stardust.Web`）。

### 本页链出去

| 入口 | 文案 | 目标 URL |
|------|------|----------|
| 搜索区（`itemId > 0`） | 埋点项名按钮 | `traceItem?Id={itemId}` | `TraceMinuteStat/_List_Search.cshtml:17-18` |
| 搜索区（`appId > 0`） | 应用名按钮 | `appDayStat?monitorId={appId}` | `_List_Search.cshtml:23-25` |
| 搜索区 | 每5分钟 / 每小时 / 每天 | `traceMinuteStat`、`traceHourStat`、`traceDayStat`，参数 `appId`、`itemId` | `_List_Search.cshtml:31-33` |
| 列表列 | 操作名 | `/Monitors/traceMinuteStat?appId={AppId}&itemId={ItemId}` | `_List_Data.cshtml:54-54`、`72-72` |
| 列表列 | 总次数 | `/Monitors/traceData?appId={AppId}&itemId={ItemId}&kind=minute&time={StatTime:yyyy-MM-dd HH:mm:ss}` | `_List_Data.cshtml:53-53`、`73-73` |
| 列表列 | 错误数（`Errors > 0`） | 上式 + `&minError=1` | `_List_Data.cshtml:55-55`、`75-78` |
| 列表列 | 明细 | `/Monitors/SampleData?appId={AppId}&itemId={ItemId}&&kind=minute&time={StatTime:yyyy-MM-dd HH:mm:ss}` | `_List_Data.cshtml:89-89` |
| 列表列 | 追踪 | `/Monitors/TraceMinuteStat/Trace?id={ID}` | `_List_Data.cshtml:90-90` |
| 列表行操作 | Cube 默认 | Detail（只读控制器语义） | `_List_Data.cshtml:95-97` → `_List_Data_Action` |

`Trace` 成功最终浏览器地址：`/trace?id={traceId}`（`TraceMinuteStatController.cs:160`）。

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| TMS-01 | 打开追踪分钟统计列表 | 外链、搜索区切换 | GET `/Monitors/TraceMinuteStat`（Cube Index） | 见 TMS-02～TMS-07 | 渲染 Cube 列表壳 + `_List_Search` / `_List_Data`；数据来自 `Search` | 未登录等 Cube 全局鉴权：未在源码确认 |
| TMS-02 | 按「应用」下拉筛选 | 搜索区下拉 | GET 同上（搜索提交） | `appId`（控件 `_List_Search.cshtml:37-38`；服务端 `TraceMinuteStatController.cs:27`） | `TraceMinuteStat.Search(...)`，`appId >= 0` 时过滤应用（`Stardust.Data/Monitors/跟踪分钟统计.Biz.cs:148`） | 选「全部」时 `appId` 为 `-1`：`appId >= 0` 不成立，不按应用过滤（`148`） |
| TMS-03 | 按日期范围查询 | 搜索区 `@await Html.PartialAsync("_DateRange")` | GET 同上 | `dtStart`、`dtEnd`（控制器 `TraceMinuteStatController.cs:32-33`；默认日粒度 `yyyy-MM-dd`：`Cube/NewLife.CubeNC/Views/Shared/_DateRange.cshtml:4-4`、`28-28`、`43-43`） | `StatTime` 落在 `[start,end]`（`跟踪分钟统计.Biz.cs:152`） | 未填日期时 `Between` 边界行为：未在源码确认 |
| TMS-04 | 日期范围上一段 / 下一段 / 空日期点日历填今天 | `_DateRange` | GET 带新 `dtStart`/`dtEnd` | 步长 = `(dtEnd-dtStart).Days+1`（`_DateRange.cshtml:10-10`、`20-21`、`33-34`）；空日期脚本填当天（`46-61`） | 整段平移或客户端填当天后再搜索 | 仅 `yyyy-MM-dd` 且起止均已填时显示箭头（`17-17`、`30-30`） |
| TMS-05 | URL 仅带 `date` 单日筛选 | 外链 | GET | `date`（控制器 `TraceMinuteStatController.cs:34-35`） | 当 `dtStart`、`dtEnd` 年均 `< 2000` 时，`start = end = date` | — |
| TMS-06 | URL 带 `itemId`、`name`、`minError` 筛选 | 外链（如总次数/错误数链） | GET | `itemId`、`name`、`minError`（控制器 `TraceMinuteStatController.cs:28-30`） | 实体 `Search` 追加条件（`跟踪分钟统计.Biz.cs:149-151`） | 页面上无 `name`、`minError` 输入框 |
| TMS-07 | 关键字 `Q` 模糊匹配操作名 | 未在 cshtml 出现 | GET | `p["Q"]`（`TraceMinuteStatController.cs:57`） | `Name.Contains(key)`（`跟踪分钟统计.Biz.cs:153`） | 无搜索框，仅 URL/API 可传 |
| TMS-08 | 显示埋点项 / 应用快捷按钮与粒度切换 | 搜索区 | — | 需 `itemId > 0` / `appId > 0` / 两者皆有 | 黄钮链 `traceItem`；绿钮链 `appDayStat`；ActionLink 分钟/小时/天 | 条件见 `_List_Search.cshtml:14-34` |
| TMS-09 | 无有效起始日期且已指定应用时默认排序 | 打开带 `appId` 的列表 | GET | `appId >= 0` 且 `start.Year < 2000` 且未指定排序 | `Sort=StatTime`，`Desc=true`，`PageSize=288`（即 `24*60/5`，`TraceMinuteStatController.cs:38-42`） | 源码注释写「升序」（`37`），实际 `Desc=true` 为降序 |
| TMS-10 | 指定应用、未指定埋点且选了有效日期时默认排序 | 打开列表 | GET | `appId >= 0` 且 `itemId < 0` 且 `start.Year > 2000` 且未指定排序 | `Sort=Total`，`Desc=true`，`PageSize=288`（`TraceMinuteStatController.cs:45-49`） | — |
| TMS-11 | 浏览列表时标记热门应用 | `Search` 内 | GET | `appId > 0` | `_hotApp.SetHotAppAsync(appId)`（`TraceMinuteStatController.cs:55`） | `appId <= 0` 不调用 |
| TMS-12 | 列表汇总行 | `Search` | GET | `appId > 0` 时 `p.RetrieveState = true`（`TraceMinuteStatController.cs:52`） | Cube 聚合写入 `page.State`；`_List_Data` 底部「总计」行（`_List_Data.cshtml:101-133`） | 无数据或 Cube 未聚合时无总计行：未在源码确认聚合规则 |
| TMS-13 | 指定应用与埋点且列表非空时展示调用量/错误/数值曲线 | 列表上方图表区 | GET Index（`Search` 内） | `appId >= 0` 且 `itemId > 0` 且 `list.Count > 0`（`TraceMinuteStatController.cs:59-59`） | `ViewBag.Charts`：数据按 `StatTime` 升序（`61-61`）；X=`StatTime`（`70`）；Y 轴标题数组动态：`调用次数` 必有（`75`）；若存在 `Errors > 0` 追加 `错误数` 序列（`76-81`）；若存在 `TotalValue > 0` 追加 `数值` 序列（`84-88`）；`Total` 折线带 DataZoom（`71-72`）；`Errors` 右轴且 `itemStyle` 红色半透明（`79-81`）；`TotalValue` 递增 `YAxisIndex`（`87-88`）；仅一条 Y 时 `Grid.Right = -3`（`92`）；Tooltip（`93`）；高 400（`68`） | 未同时满足应用+埋点或无数据不绘图 |
| TMS-14 | 指定应用与埋点且列表非空时展示耗时曲线 | 列表下方图表区 | GET Index | 同 TMS-13 | `ViewBag.Charts2`：X=`StatTime`（`102`）；左 Y「耗时（ms）」、右 Y「最大耗时（ms）」，刻度 `{value}ms`（`103`）；`Cost` 折线（`109`）；`MinCost` 序列（`110`）；`MaxCost` 右轴 `YAxisIndex=1`（`112-113`）；DataZoom、Tooltip（`108`、`115`）；高 400（`100`） | 同 TMS-13 |
| TMS-15 | 页面标题带埋点或应用名 | 浏览器标题/页眉 | GET Index | `TraceItem.FindById(itemId)` 或 `AppTracer.FindByID(appId)` | 埋点存在：`ViewBag.Title = "{TraceItem}每5分钟统计"`（`120-122`）；否则应用存在：`"{AppTracer}每5分钟统计"`（`125-126`） | 均找不到时不改标题（`123-127`） |
| TMS-16 | 按列头排序 | 列表表头链接 | GET | `Sort` 字段名 | Cube `page.GetSortUrl`（`_List_Data.cshtml:25-42`） | — |
| TMS-17 | 按错误率高亮行 | 列表 tbody | — | 行 `ErrorRate` | `>= 0.01` → class `danger`；`>= 0.001` → `warning`（`_List_Data.cshtml:57-60`） | — |
| TMS-18 | 条件隐藏「应用」列 | 列表 | — | query `appId <= 0` 时显示 | `AppName` 列（`_List_Data.cshtml:27-30`、`68-70`） | URL `appId > 0` 隐藏 |
| TMS-19 | 点击「追踪」打开调用链 | 列表「追踪」列 | GET | `id`（统计行 ID） | 解析/刷新 `TraceId` 后 302 到 `/trace?id={traceId}`（`TraceMinuteStatController.cs:132-160`） | 无统计：`Content("找不到统计数据")`（`136`）；无追踪数据：`Content("找不到追踪数据")`（`144`）；无采样：`Content(L.T("Sample data not found."))`（`147`）；需 `[EntityAuthorize(PermissionFlags.Detail)]`（`132`） |
| TMS-20 | 「追踪」解析 TraceId 时回写数据库 | `Trace` 内 | GET | — | `TraceData.Search(st.AppId, st.ItemId, "minute", st.StatTime, 20)` + `SampleData.FindAllByDataIds` 取首条 `TraceId`，`st.Update()`（`TraceMinuteStatController.cs:143-152`） | `traceId` 仍空且异常则 rethrow（`154-156`） |
| TMS-21 | 标准 Cube 只读列表/详情 | 操作列、标准路由 | GET 标准路由 | `Id` | `_List_Data_Action`（`_List_Data.cshtml:95-97`）；需 Detail/Update/Delete 之一才显示操作列（`43-46`） | 控制器无 `OnInsert`/`OnUpdate`/`Valid` 重写；继承 `ReadOnlyEntityController`（`16`） |

## 4. 列表

视图目录存在 `_List_Search.cshtml`、`_List_Data.cshtml`；无 `Index.cshtml`、无 `_List_Toolbar_Custom.cshtml`、无 `_List_Toolbar_Batch.cshtml`、无 `_Form_*.cshtml`。列表壳、分页与图表槽位沿用 Cube 默认（`Cube/NewLife.CubeNC/Views/Shared/List.cshtml:37-44`：`ViewBag.Charts` 在表上方；`52-59`：`ViewBag.Charts2` 在表下方）。

### 搜索控件

| 控件 | 参数 | 证据 |
|------|------|------|
| 埋点项快捷按钮 | 链出 `Id={itemId}` | `Stardust.Web/Areas/Monitors/Views/TraceMinuteStat/_List_Search.cshtml:14-19`（`itemId > 0`） |
| 应用快捷按钮 | 链出 `monitorId={appId}` | `_List_Search.cshtml:21-26`（`appId > 0`） |
| 每5分钟 / 每小时 / 每天 | 链出 `appId`、`itemId` | `_List_Search.cshtml:28-34`（`appId > 0 && itemId > 0`） |
| 应用名下拉 | `appId` | `_List_Search.cshtml:36-38` |
| 日期范围（共享 `_DateRange`，日粒度 `yyyy-MM-dd`） | `dtStart`、`dtEnd` | `_List_Search.cshtml:40`；`Cube/NewLife.CubeNC/Views/Shared/_DateRange.cshtml:28-28`、`43-43` |

未在 `_List_Search.cshtml` 出现的查询参数：`itemId`、`name`、`minError`、`date`、`Q` 仍由控制器传入实体 `Search`（`TraceMinuteStatController.cs:27-30`、`34-35`、`57`；`跟踪分钟统计.Biz.cs:149-153`）。

### 列

表头与 `_List_Data.cshtml:20-47` 一致；「应用」列条件见 TMS-18。

| 列名（表头文案） | 排序字段 | 备注 |
|------------------|----------|------|
| （多选） | — | `EnableSelect` 时（`21-24`、`62-64`） |
| 编号 | ID | `25-25`、`66` |
| 统计时间 | StatTime | 显示 `yyyy-MM-dd HH:mm:ss`（`26-26`、`67`） |
| 应用 | AppId | 仅 `page["appId"] <= 0`（`27-30`、`68-70`）；显示 `AppName` |
| 操作名 | Name | title「操作名。接口名或埋点名」；链到同应用埋点分钟统计（`31-31`、`72`） |
| 总次数 | Total | 链 `traceData`（`kind=minute` + `time`）（`32-32`、`73`）；`n0` |
| 错误数 | Errors | `Errors>0` 链 `traceData&minError=1`（`33-33`、`75-78`）；`n0` |
| 错误率 | ErrorRate | `p2`（`34-34`、`83`） |
| 平均耗时 | Cost | title「平均耗时。总耗时除以总次数」（表头 `35`）；实体 `Valid` 算法见 `跟踪分钟统计.Biz.cs:44-50`（表头文案与实体 Description 不完全一致：`跟踪分钟统计.cs:98-103`） |
| 最大耗时 | MaxCost | title「最大耗时。单位毫秒」（`36-36`） |
| 最小耗时 | MinCost | title「最小耗时。单位毫秒」（`37-37`） |
| 数值 | TotalValue | title「总数值。用户自定义标量」（`38-38`） |
| 明细 | — | 链 `SampleData`（`39-39`、`89`）；URL 含双写 `&&` |
| 追踪 | — | 链 `Trace` Action（`40-40`、`90`） |
| 创建时间 | CreateTime | `FullString`（`41-41`、`91`） |
| 更新时间 | UpdateTime | `42-42`、`92` |
| 操作 | — | Cube 默认（`43-46`、`95-97`） |

### 总计行

| 项目 | 内容 |
|------|------|
| 出现条件 | `page.State is TraceMinuteStat`（`_List_Data.cshtml:101-101`） |
| 第一列文案 | 「总计」（`110`） |
| 汇总前处理 | `entity.Valid(false)`（`104`） |
| 有数值的列 | 总次数、错误数、错误率、平均耗时、最大耗时、最小耗时、数值（`117-123`） |
| 空单元格 | 多选、编号、统计时间、应用（条件列）、操作名、明细、追踪、创建时间、更新时间、操作（`106-109`、`111-116`、`124-131`） |

### 行操作

无自定义行按钮片段；操作列为 Cube `_List_Data_Action`（`_List_Data.cshtml:96`）。

### 工具栏

无（视图目录无 `_List_Toolbar_*.cshtml`）。

### 图表

| 图表 | 位置 | 条件 | X 维（时间） | Y 轴（控制器显式标题） | 序列（字段 → 图例/轴） |
|------|------|------|--------------|------------------------|-------------------------|
| 调用与错误/数值 | 表上方 `ViewBag.Charts` | `appId >= 0` 且 `itemId > 0` 且 `list.Count > 0` | `StatTime`（5 分钟桶；子集 `list2` 按 `StatTime` 升序） | 动态：`调用次数`；若任一 `Errors > 0` 加 `错误数`；若任一 `TotalValue > 0` 加 `数值`（`TraceMinuteStatController.cs:75-91`） | `Total` 折线（主 Y，图例「调用次数」）；`Errors`（递增 `YAxisIndex`，`itemStyle` 为 `rgba(255, 0, 0, 0.5)`，图例「错误数」）；`TotalValue`（递增 `YAxisIndex`，图例「数值」） |
| 耗时 | 表下方 `ViewBag.Charts2` | 同上 | `StatTime` | 左「耗时（ms）」、右「最大耗时（ms）」，轴标签格式 `{value}ms`（`103`） | `Cost` 折线（左轴，对应「耗时（ms）」）；`MinCost`（左轴，DisplayName「最小耗时」`跟踪分钟统计.cs:114-119`）；`MaxCost`（右轴 `YAxisIndex=1`，DisplayName「最大耗时」`106-111`） |

公共交互：高度 400、DataZoom、Tooltip（`TraceMinuteStatController.cs:68-72`、`93-94`、`100-108`、`115-116`）。图表数据子集为 `list.OrderBy(e => e.StatTime)`（`61`），与列表分页排序可不一致：未在源码确认是否仅当前页。

## 5. 表单与副作用

视图目录无 `_Form_*.cshtml`。控制器无 `OnInsert` / `OnUpdate` / `Valid` 重写。

实体 `Valid` 会补全 `Name`、重算 `ErrorRate`、`Cost`（`Stardust.Data/Monitors/跟踪分钟统计.Biz.cs:39-50`）；总计行展示前调用 `Valid(false)`（`_List_Data.cshtml:104`）。

`Trace` 在解析到新 `TraceId` 时 `st.Update()` 写回统计行（`TraceMinuteStatController.cs:149-152`）。

`Search` 在 `appId > 0` 时调用 `_hotApp.SetHotAppAsync`（`55`），副作用为缩短该应用统计计算周期：具体机制未在本控制器展开。

**无**加密字段、**无**保存表单时自动创建关联对象、**无**本页专属隐藏/只读表单字段。

## 6. 接口一览

| 类型 | 动词 | 路径 | 鉴权 | 返回 |
|------|------|------|------|------|
| 列表 | GET | `/Monitors/TraceMinuteStat` / GetPage | Cube 默认 | 视图 + `Search` 结果；MVC 额外注入 Charts/Title |
| 追踪 | GET | `/Monitors/TraceMinuteStat/Trace` | `[EntityAuthorize(PermissionFlags.Detail)]`（`132`） | 成功：`Redirect` → `/trace?id={traceId}`（`160`）；失败：`Content` 文案（`136`、`144`、`147`） |
| Get / Detail / Delete | GET/POST | Cube 只读标准 | 未在源码确认 | 无控制器级重写 |

## 7. WebApi 差异

| 项 | MVC | WebApi |
|----|-----|--------|
| `Search` 内 ECharts | 构建 `ViewBag.Charts`、`ViewBag.Charts2`（`TraceMinuteStatController.cs:63-116`） | 无图表逻辑，注释标明已删除（`Stardust.WebApi/Areas/Monitors/Controllers/TraceMinuteStatController.cs:63-64`） |
| 动态标题 | `ViewBag.Title`（MVC `120-127`） | 无（WebApi `66-66` 注释） |
| 默认排序、PageSize、`RetrieveState`、热门应用、实体 `Search` | MVC `38-57` | WebApi `37-57`，逻辑一致 |
| `Trace` 成功 | 302 `/trace?id={traceId}`（MVC `160`） | `JsonRefresh(new { traceId })`（WebApi `98-99`） |
| `Trace` 失败 | `Content("…")` / 本地化文案（MVC `136`、`144`、`147`） | `JsonRefresh("…")` / 同文案（WebApi `75`、`83`、`86`） |
| `Trace` 写库 | 一致 | WebApi `88-91` |
| 列表列/搜索/总计行/链出 URL | MVC `_List_*` | WebApi 无 cshtml；消费方需自行还原 |

自定义 Action `Trace` 在 WebApi **有**对应；主要缺失为 **Search 的 MVC 视图侧行为**（双图表、`ViewBag.Title`）及 **Trace 的浏览器重定向语义**。

备注：WebApi 文件物理路径在 `Stardust.WebApi/...`，`namespace` 仍为 `Stardust.Web.Areas.Monitors.Controllers`（WebApi 文件 `11` 行）。

### 2026-11-04 WebApi 补齐记录

- **修改**：同 TraceDayStat —— `MonitorSearchHelper.ResolveDateRange(appId, itemId, date, …)` 替换无条件 date 兜底；`p.RetrieveState` 统一为 `MonitorSearchHelper.NeedState(appId)`（原 `if (appId > 0)` 判定语义等价，改走共享 helper）。
- `Trace`（`JsonRefresh({traceId})`）逻辑一致，未改；图表/标题不补。

## 8. 新前端必须保留

- [ ] 不进主菜单（`Menu(0,false)`），保留从 TraceData、Trace 小时/日/分钟粒度切换、本页操作名列入口 URL 习惯
- [ ] 搜索：应用下拉 `appId`；`dtStart`/`dtEnd` + `_DateRange` 上一段/下一段/点日历填今天
- [ ] URL 级 `date`：当起止日期均未填时与控制器 `start=end=date` 一致
- [ ] `itemId>0` / `appId>0` 时快捷按钮（`traceItem`、`appDayStat`）与分钟/小时/天切换
- [ ] 查询默认排序：`StatTime` 降序、`PageSize=288`（有应用无有效起始日期）；或 `Total` 降序、`PageSize=288`（有应用有日期且无埋点）
- [ ] `appId>0` 标记热门应用；列表汇总行字段与 MVC 一致
- [ ] `appId>=0` 且 `itemId>0` 且有数据时：上方调用/错误/数值图 + 下方耗时图（X=`StatTime`；轴标题、条件序列、Errors 红色右轴、DataZoom）
- [ ] 动态标题 `{TraceItem|AppTracer}每5分钟统计`
- [ ] 列表全列、条件隐藏「应用」列、错误率行底色、数字格式与排序
- [ ] 列链：`traceMinuteStat`（操作名）、`traceData`（总次数/错误，`kind=minute`+`time`）、`SampleData`（明细，`&&kind=minute` 与源码一致）、`Trace`→`/trace`
- [ ] `Trace`：Detail 权限；解析 TraceId 写库；成功跳转 `/trace?id=`
- [ ] URL 级筛选：`itemId`、`name`、`minError`、`date`、`Q` 与实体 `Search` 一致

## 9. 证据

- `Stardust.Web/Areas/Monitors/Controllers/TraceMinuteStatController.cs`
- `Stardust.Web/Areas/Monitors/Views/TraceMinuteStat/_List_Search.cshtml`
- `Stardust.Web/Areas/Monitors/Views/TraceMinuteStat/_List_Data.cshtml`
- `Stardust.Web/Areas/Monitors/Views/TraceData/_List_Search.cshtml`
- `Stardust.Web/Areas/Monitors/Views/TraceDayStat/_List_Search.cshtml`
- `Stardust.Web/Areas/Monitors/Views/TraceHourStat/_List_Search.cshtml`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`（检索，无本页链接）
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`（检索，无本页链接）
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`（检索，无本页链接）
- `Stardust.Data/Monitors/跟踪分钟统计.cs`
- `Stardust.Data/Monitors/跟踪分钟统计.Biz.cs`
- `Stardust.WebApi/Areas/Monitors/Controllers/TraceMinuteStatController.cs`
- `Cube/NewLife.CubeNC/Views/Shared/_DateRange.cshtml`
- `Cube/NewLife.CubeNC/Views/Shared/List.cshtml`
