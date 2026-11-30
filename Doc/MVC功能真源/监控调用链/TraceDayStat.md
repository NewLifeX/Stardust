# 追踪天统计（Monitors/TraceDayStat）

> 块：监控调用链
> MVC：`Stardust.Web/Areas/Monitors/Controllers/TraceDayStatController.cs`
> WebApi：`Stardust.WebApi/Areas/Monitors/Controllers/TraceDayStatController.cs`
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(0, false)]`（`Stardust.Web/Areas/Monitors/Controllers/TraceDayStatController.cs:14`，不进监控中心区域菜单）。

按天查看单应用、单埋点（或跨应用汇总）的调用次数、环比、错误、耗时与自定义数值；在同时指定应用与埋点且列表有数据时，表格上方/下方展示两张 ECharts 日曲线。可从应用日统计、埋点清单、采样数据、Trace 调用链视图等钻入，并继续下钻到当日追踪明细（`TraceData`）、采样明细（`SampleData`）或跨系统调用链（`/trace`）。

实体描述：「跟踪每日统计。每应用每接口每日统计，用于分析接口健康状况」（`Stardust.Data/Monitors/跟踪每日统计.cs:16-19`）。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 |
|------|----------|
| 列表（Index / GetPage） | `/Monitors/TraceDayStat` 或 `/Monitors/traceDayStat`（常用查询参数：`appId`、`itemId`、`type`、`name`、`date` 或 `dtStart`/`dtEnd`、排序分页） |
| 跨系统追踪 | GET `/Monitors/TraceDayStat/Trace?id={统计行 ID}` |
| 标准 Cube 只读详情等 | `/Monitors/TraceDayStat/Detail/{Id}` 等（控制器未重写；视图目录无 `_Form_*.cshtml`） |

### 谁链进来

| 来源 | 文案 | URL 模板 | 证据 |
|------|------|----------|------|
| 埋点项列表 | 每日监控 | `/Monitors/TraceDayStat?appId={AppId}&itemId={Id}` | `Stardust.Web/Areas/Monitors/Controllers/TraceItemController.cs:28-31` |
| 应用每日统计列表 | 当日监控 | `/Monitors/traceDayStat?appId={entity.AppId}&date={yyyy-MM-dd}` | `Stardust.Web/Areas/Monitors/Views/AppDayStat/_List_Data.cshtml:57` |
| 应用每日统计列表 | 接口数 / Http请求 / 数据库 / 消息队列 / Redis缓存 / 其它 | 上式 + `&type=api|http|db|mq|redis|other` | `AppDayStat/_List_Data.cshtml:84-89` |
| 采样数据列表 | 操作名 | `/Monitors/traceDayStat?appId={AppId}&itemId={ItemId}` | `Stardust.Web/Areas/Monitors/Controllers/SampleDataController.cs:36-40` |
| Trace 分钟统计搜索区 | 每天 | 同控制器 `traceDayStat`，参数 `appId`、`itemId` | `Stardust.Web/Areas/Monitors/Views/TraceMinuteStat/_List_Search.cshtml:33` |
| Trace 小时统计搜索区 | 每天 | 同上 | `Stardust.Web/Areas/Monitors/Views/TraceHourStat/_List_Search.cshtml:33` |
| 调用链视图 | （行内链） | `/Monitors/traceDayStat?appid={entity.AppId}&itemId={entity.ItemId}` | `Stardust.Web/Views/Trace/_CallChain.cshtml:69` |
| Trace 详情 | （行内链） | `/Monitors/traceDayStat?appid={entity.AppId}&itemId={entity.ItemId}` | `Stardust.Web/Views/Trace/Detail.cshtml:43` |
| `_App_Nav.cshtml` | — | 未链到本页 | 全文件无 `TraceDayStat` / `traceDayStat` |
| `_Node_Nav.cshtml` | — | 未链到本页 | 全文件无 `TraceDayStat` / `traceDayStat` |
| `_Project_Nav.cshtml` | — | 未链到本页 | 全文件无 `TraceDayStat` / `traceDayStat` |

本页搜索区在已带 `appId`、`itemId` 时，由 Trace 分钟/小时/日统计互相链入（`TraceDayStat/_List_Search.cshtml:29-35`）。

### 本页链出去

| 入口 | 文案 | 目标 URL |
|------|------|----------|
| 搜索区（`itemId > 0`） | 埋点项名按钮 | `traceItem?Id={itemId}` | `TraceDayStat/_List_Search.cshtml:15-20` |
| 搜索区（`appId > 0`） | 应用名按钮 | `appDayStat?monitorId={appId}` | `_List_Search.cshtml:22-27` |
| 搜索区 | 每5分钟 / 每小时 / 每天 | `traceMinuteStat`、`traceHourStat`、`traceDayStat`，参数 `appId`、`itemId` | `_List_Search.cshtml:31-34` |
| 列表列 | 种类 | `/Monitors/traceDayStat?appId={AppId}&type={Type}&date={yyyy-MM-dd}` | `_List_Data.cshtml:87` |
| 列表列 | 操作名 | `/Monitors/traceDayStat?appId={AppId}&itemId={ItemId}` | `_List_Data.cshtml:56-56`、`88-89` |
| 列表列 | 总次数 | `/Monitors/traceData?appId={AppId}&itemId={ItemId}&date={yyyy-MM-dd}` | `_List_Data.cshtml:55-55`、`89` |
| 列表列 | 错误数（`Errors > 0`） | 上式 + `&minError=1` | `_List_Data.cshtml:57-57`、`92-94` |
| 列表列 | 明细 | `/Monitors/SampleData?appId={AppId}&itemId={ItemId}&date={yyyy-MM-dd}` | `_List_Data.cshtml:106` |
| 列表列 | 追踪 | `/Monitors/TraceDayStat/Trace?id={ID}` | `_List_Data.cshtml:107` |
| 列表行操作 | Cube 默认 | Detail 等（只读控制器语义） | `_List_Data.cshtml:110-114` → `_List_Data_Action` |

`Trace` 成功最终浏览器地址：`/trace?id={traceId}`（`TraceDayStatController.cs:160`）。

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| TDS-01 | 打开追踪天统计列表 | 外链、搜索区切换 | GET `/Monitors/TraceDayStat`（Cube Index） | 见 TDS-03～TDS-06 | 渲染 Cube 列表壳 + `_List_Search` / `_List_Data`；数据来自 `Search` | 未登录等 Cube 全局鉴权：未在源码确认 |
| TDS-02 | 按「应用」下拉筛选 | 搜索区下拉 | GET 同上（搜索提交） | `appId`（控件 `_List_Search.cshtml:37-39`；服务端 `TraceDayStatController.cs:27`） | `TraceDayStat.Search(...)`，`appId >= 0` 时过滤应用（`Stardust.Data/Monitors/跟踪每日统计.Biz.cs:208`） | 选「全部」时 `appId` 为 `-1`：`appId >= 0` 不成立，不按应用过滤（`208`） |
| TDS-03 | 按日期范围查询 | 搜索区 `_DateRange`（仅 query `date` 为空时显示，`_List_Search.cshtml:41-43`） | GET 同上 | `dtStart`、`dtEnd`（控制器 `TraceDayStatController.cs:32-33`；日粒度行为同区域其它页，共享片段 `Cube/NewLife.CubeNC/Views/Shared/_DateRange.cshtml`：未在本仓库路径打开，引用方式见 `AppDayStat.md`） | `StatDate` 区间或单日（`跟踪每日统计.Biz.cs:213-216`） | URL 已带 `date` 时不渲染日期范围控件（`_List_Search.cshtml:41-43`），改由 TDS-06 |
| TDS-04 | 日期范围上一段 / 下一段 / 空日期点日历填今天 | `_DateRange` | GET 带新 `dtStart`/`dtEnd` | 共享 `_DateRange` 脚本参数 | 整段平移或客户端填当天后再搜索 | 行为以 `_DateRange.cshtml` 为准：未在本仓库打开文件 |
| TDS-05 | URL 仅带 `date` 单日筛选 | 外链（如 AppDayStat「种类」链） | GET | `date`（控制器 `TraceDayStatController.cs:34-35`） | 当 `dtStart`、`dtEnd` 年均 `< 2000` 时，`start = end = date` | — |
| TDS-06 | URL 带 `itemId`、`name`、`type` 筛选 | 外链 | GET | `itemId`、`name`、`type`（控制器 `TraceDayStatController.cs:28-30`） | 实体 `Search` 追加条件（`跟踪每日统计.Biz.cs:209-211`） | 页面上无 `name`、`type` 输入框 |
| TDS-07 | 关键字 `Q` 模糊匹配操作名 | 未在 cshtml 出现 | GET | `p["Q"]`（`TraceDayStatController.cs:57`） | `Name.Contains(key)`（`跟踪每日统计.Biz.cs:218`） | 无搜索框，仅 URL/API 可传 |
| TDS-08 | 搜索区用 `monitorId` 补全展示用 `appId` | 进入列表 | GET | `monitorId` 或 `appId`（`_List_Search.cshtml:11-12`） | `monitorId` 优先解析为 `appId`，用于按钮与粒度切换显示 | 不改变服务端 `Search` 读参：`Search` 不读 `monitorId`（`TraceDayStatController.cs:27`） |
| TDS-09 | 显示埋点项 / 应用快捷按钮与粒度切换 | 搜索区 | — | 需 `itemId > 0` / `appId > 0` / 两者皆有 | 黄钮链 `traceItem`；绿钮链 `appDayStat`；ActionLink 分钟/小时/天 | 条件见 `_List_Search.cshtml:15-35` |
| TDS-10 | 无有效起始日期且已指定应用时默认排序 | 打开带 `appId` 的列表 | GET | `appId >= 0` 且 `dtStart` 无效年且未指定排序 | `Sort=StatDate`，`Desc=true`，`PageSize=90`（`TraceDayStatController.cs:38-42`） | — |
| TDS-11 | 指定应用、未指定埋点且选了有效日期时默认排序 | 打开列表 | GET `/Monitors/TraceDayStat` | `appId >= 0` 且 `itemId < 0` 且 `start.Year > 2000` 且未指定排序 | `Sort=Total`，`Desc=true`，`PageSize=100`（`TraceDayStatController.cs:45-49`） | — |
| TDS-12 | 浏览列表时标记热门应用 | `Search` 内 | GET | `appId > 0` | `_hotApp.SetHotAppAsync(appId)`（`TraceDayStatController.cs:55`） | `appId <= 0` 不调用 |
| TDS-13 | 列表汇总行 | `Search` | GET | `p.RetrieveState = true`（`TraceDayStatController.cs:52`） | Cube 聚合写入 `page.State`；`_List_Data` 底部「总计」行（`_List_Data.cshtml:118-152`） | 无数据或 Cube 未聚合时无总计行：未在源码确认聚合规则 |
| TDS-14 | 指定应用与埋点且列表非空时展示调用量/错误/数值曲线 | 列表上方图表区 | GET Index（`Search` 内） | `appId >= 0` 且 `itemId > 0` 且 `list.Count > 0`（`TraceDayStatController.cs:59-59`） | `ViewBag.Charts`：数据按 `StatDate` 升序（`61-61`）；X=`StatDate`（`70`）；Y 轴标题数组动态：`调用次数` 必有（`75`）；若存在 `Errors > 0` 追加 `错误数` 序列（`76-81`）；若存在 `TotalValue > 0` 追加 `数值` 序列（`84-88`）；`Total` 折线带 DataZoom（`72-72`、`71-71`）；`Errors` 右轴且 `itemStyle` 红色半透明（`79-81`）；`TotalValue` 递增 `YAxisIndex`（`87-88`）；仅一条 Y 时 `Grid.Right = -3`（`92`）；Tooltip（`93`）；高 400（`68`） | 未同时满足应用+埋点或无数据不绘图 |
| TDS-15 | 指定应用与埋点且列表非空时展示耗时曲线 | 列表下方图表区 | GET Index | 同 TDS-14 | `ViewBag.Charts2`：X=`StatDate`（`102`）；左 Y「耗时（ms）」、右 Y「最大耗时（ms）」，刻度 `{value}ms`（`103`）；`Cost` 折线（`109`）；`MinCost` 序列（`110`）；`MaxCost` 右轴 `YAxisIndex=1`（`112-113`）；DataZoom、Tooltip（`108`、`115`）；高 400（`100`） | 同 TDS-14 |
| TDS-16 | 页面标题带埋点或应用名 | 浏览器标题/页眉 | GET Index | `TraceItem.FindById(itemId)` 或 `AppTracer.FindByID(appId)` | 埋点存在：`ViewBag.Title = "{TraceItem}每日统计"`（`120-122`）；否则应用存在：`"{AppTracer}每日统计"`（`125-126`） | 均找不到时不改标题（`123-127`） |
| TDS-17 | 按列头排序 | 列表表头链接 | GET | `Sort` 字段名 | Cube `page.GetSortUrl`（`_List_Data.cshtml:25-44`） | — |
| TDS-18 | 按错误率高亮行 | 列表 tbody | — | 行 `ErrorRate` | `>= 0.01` → class `danger`；`>= 0.001` → `warning`（`_List_Data.cshtml:72-75`） | — |
| TDS-19 | 按种类给操作名着色 | 列表 | — | `entity.Type` | `db`→orange；`mq`→mediumpurple；`redis`→palevioletred（`_List_Data.cshtml:59-70`、`89`） | 其它种类默认色 |
| TDS-20 | 条件隐藏「应用」列 | 列表 | — | query `appId <= 0` 时显示 | `AppName` 列（`_List_Data.cshtml:27-30`、`83-86`） | URL `appId > 0` 隐藏 |
| TDS-21 | 点击「追踪」打开调用链 | 列表「追踪」列 | GET | `id`（统计行 ID） | 解析/刷新 `TraceId` 后 302 到 `/trace?id={traceId}`（`TraceDayStatController.cs:132-160`） | 无统计：`Content("找不到统计数据")`（`136`）；无追踪数据：`Content("找不到追踪数据")`（`144`）；无采样：`Content(L.T("Sample data not found."))`（`147`）；需 `[EntityAuthorize(PermissionFlags.Detail)]`（`132`） |
| TDS-22 | 「追踪」解析 TraceId 时回写数据库 | `Trace` 内 | GET | — | `TraceData.Search` + `SampleData.FindAllByDataIds` 取首条 `TraceId`，`st.Update()`（`TraceDayStatController.cs:143-152`） | `traceId` 仍空且异常则 rethrow（`154-156`） |
| TDS-23 | 标准 Cube 只读行级查看 | 操作列 | GET 标准路由 | `Id` | `_List_Data_Action`（`_List_Data.cshtml:110-114`）；需 Detail/Update/Delete 之一才显示操作列（`45-48`） | 控制器无 `OnInsert`/`OnUpdate`/`Valid` 重写；继承 `ReadOnlyEntityController`（`16`） |

## 4. 列表

视图目录无 `Index.cshtml`、无 `_List_Toolbar_Custom.cshtml`、无 `_List_Toolbar_Batch.cshtml`、无 `_Form_*.cshtml`；列表壳、分页与图表槽位沿用 Cube 默认（`ViewBag.Charts` 表上方、`ViewBag.Charts2` 表下方，证据见同区域 `AppDayStat.md` 引用的 `Cube/NewLife.Cube.AdminLTE/Views/AdminLTE/List.cshtml`）。

### 搜索控件

| 控件 | 参数 | 证据 |
|------|------|------|
| 埋点项快捷按钮 | 链出 `Id={itemId}` | `Stardust.Web/Areas/Monitors/Views/TraceDayStat/_List_Search.cshtml:15-20`（`itemId > 0`） |
| 应用快捷按钮 | 链出 `monitorId={appId}` | `_List_Search.cshtml:22-27`（`appId > 0`） |
| 每5分钟 / 每小时 / 每天 | 链出 `appId`、`itemId` | `_List_Search.cshtml:29-35`（`appId > 0 && itemId > 0`） |
| 应用名下拉 | `appId` | `_List_Search.cshtml:37-39` |
| 日期范围（共享 `_DateRange`） | `dtStart`、`dtEnd` | `_List_Search.cshtml:41-43`（仅 `page["date"]` 为空时） |

未在 `_List_Search.cshtml` 出现的查询参数：`itemId`、`name`、`type`、`date`、`Q` 仍由控制器传入实体 `Search`（`TraceDayStatController.cs:27-30`、`34-35`、`57`；`跟踪每日统计.Biz.cs:209-218`）。

### 列

表头与 `_List_Data.cshtml:20-48` 一致；「应用」列条件见 TDS-20。

| 列名（表头文案） | 排序字段 | 备注 |
|------------------|----------|------|
| （多选） | — | `EnableSelect` 时（`21-24`、`77-79`） |
| 编号 | ID | `25-25`、`81` |
| 统计日期 | StatDate | 显示 `yyyy-MM-dd`（`26-26`、`82`） |
| 应用 | AppId | 仅 `page["appId"] <= 0`（`27-30`、`83-86`）；显示 `AppName` |
| 种类 | Type | title「种类。Api/Http/Db/Mq/Redis/Other」；可点击按种类+日过滤（`31-31`、`87`） |
| 操作名 | Name | title「操作名。接口名或埋点名」；链到同应用埋点日统计（`32-32`、`88-89`） |
| 总次数 | Total | 链 `traceData`（`33-33`、`89`）；`n0` |
| 环比 | RingRate | title「环比。今天与昨天相比」；`p2`（`34-34`、`90`） |
| 错误数 | Errors | `Errors>0` 链 `traceData&minError=1`（`35-35`、`91-99`）；`n0` |
| 错误率 | ErrorRate | `p2`（`36-36`、`101`） |
| 平均耗时 | Cost | title「平均耗时。总耗时除以总次数」（表头）；实体算法见 `跟踪每日统计.Biz.cs:43-50` |
| 最大耗时 | MaxCost | title「最大耗时。单位毫秒」（`38-38`） |
| 最小耗时 | MinCost | title「最小耗时。单位毫秒」（`39-39`） |
| 数值 | TotalValue | title「总数值。用户自定义标量」（`40-40`） |
| 明细 | — | 链 `SampleData`（`41-41`、`106`） |
| 追踪 | — | 链 `Trace` Action（`42-42`、`107`） |
| 创建时间 | CreateTime | `FullString`（`43-43`、`108`） |
| 更新时间 | UpdateTime | `43-44`、`109` |
| 操作 | — | Cube 默认（`45-48`、`110-114`） |

### 总计行

| 项目 | 内容 |
|------|------|
| 出现条件 | `page.State is TraceDayStat`（`_List_Data.cshtml:118-118`） |
| 第一列文案 | 「总计」（`127`） |
| 汇总前处理 | `entity.Valid(false)`（`121`） |
| 有数值的列 | 总次数、环比、错误数、错误率、平均耗时、最大耗时、最小耗时、数值（`135-142`） |
| 空单元格 | 多选、编号、统计日期、应用（条件列）、种类、操作名、明细、追踪、创建时间、更新时间、操作（`123-134`、`143-151`） |

### 行操作

无自定义行按钮片段；操作列为 Cube `_List_Data_Action`（`_List_Data.cshtml:113`）。

### 工具栏

无（视图目录无 `_List_Toolbar_*.cshtml`）。

### 图表

| 图表 | 位置 | 条件 | X 维 | Y 轴（控制器显式标题） | 序列（字段 → 图例/轴） |
|------|------|------|------|------------------------|-------------------------|
| 调用与错误/数值 | 表上方 `ViewBag.Charts` | `appId >= 0` 且 `itemId > 0` 且 `list.Count > 0` | `StatDate` | 动态：`调用次数`；若有错误数据加 `错误数`；若有数值加 `数值`（`TraceDayStatController.cs:75-91`） | `Total` 折线（主 Y，对应「调用次数」）；`Errors`（右轴，红色半透明，对应「错误数」）；`TotalValue`（递增右轴，对应「数值」） |
| 耗时 | 表下方 `ViewBag.Charts2` | 同上 | `StatDate` | 左「耗时（ms）」、右「最大耗时（ms）」，刻度 `{value}ms`（`103`） | `Cost` 折线（左轴）；`MinCost`（左轴，字段 DisplayName「最小耗时」`跟踪每日统计.cs:126-134`）；`MaxCost`（右轴 `YAxisIndex=1`，DisplayName「最大耗时」） |

公共交互：高度 400、DataZoom、Tooltip（`TraceDayStatController.cs:68-72`、`93-94`、`100-108`、`115-116`）。

## 5. 表单与副作用

视图目录无 `_Form_*.cshtml`。控制器无 `OnInsert` / `OnUpdate` / `Valid` 重写。

实体 `Valid` 会重算 `ErrorRate`、`Cost`、推断 `Type`（`Stardust.Data/Monitors/跟踪每日统计.Biz.cs:34-71`）；总计行展示前调用 `Valid(false)`（`_List_Data.cshtml:121`）。

`Trace` 在解析到新 `TraceId` 时 `st.Update()` 写回统计行（`TraceDayStatController.cs:149-152`）。

`Search` 在 `appId > 0` 时调用 `_hotApp.SetHotAppAsync`（`55`），副作用为缩短该应用统计计算周期：具体机制未在本控制器展开。

**无**加密字段、**无**保存表单时自动创建关联对象、**无**本页专属隐藏/只读表单字段。

## 6. 接口一览

| 类型 | 动词 | 路径 | 鉴权 | 返回 |
|------|------|------|------|------|
| 列表 | GET | `/Monitors/TraceDayStat` / GetPage | Cube 默认 | 视图 + `Search` 结果；MVC 额外注入 Charts/Title |
| 追踪 | GET | `/Monitors/TraceDayStat/Trace` | `[EntityAuthorize(PermissionFlags.Detail)]`（`132`） | 成功：`Redirect` → `/trace?id={traceId}`（`160`）；失败：`Content` 文案（`136`、`144`、`147`） |
| Get / Detail / Delete 等 | GET/POST | Cube 只读标准 | 未在源码确认 | 无控制器级重写 |

## 7. WebApi 差异

| 项 | MVC | WebApi |
|----|-----|--------|
| `Search` 内 ECharts | 构建 `ViewBag.Charts`、`ViewBag.Charts2`（`TraceDayStatController.cs:63-116`） | 无图表逻辑，注释标明已删除（`Stardust.WebApi/Areas/Monitors/Controllers/TraceDayStatController.cs:63-64`） |
| 动态标题 | `ViewBag.Title`（MVC `120-127`） | 无（WebApi `66-66` 注释） |
| 默认排序、PageSize、`RetrieveState`、热门应用、实体 `Search` | MVC `38-57` | WebApi `37-57`，逻辑一致 |
| `Trace` 成功 | 302 `/trace?id={traceId}`（MVC `160`） | `JsonRefresh(new { traceId })`（WebApi `98-99`） |
| `Trace` 失败 | `Content("…")` / 本地化文案（MVC `136`、`144`、`147`） | `JsonRefresh("…")` / 同文案（WebApi `75`、`83`、`86`） |
| `Trace` 写库 | 一致 | WebApi `88-91` |
| 列表列/搜索/总计行/链出 URL | MVC `_List_*` | WebApi 无 cshtml；消费方需自行还原 |

自定义 Action `Trace` 在 WebApi **有**对应；主要缺失为 **Search 的 MVC 视图侧行为**（双图表、`ViewBag.Title`）及 **Trace 的浏览器重定向语义**。

备注：WebApi 文件物理路径在 `Stardust.WebApi/...`，`namespace` 仍为 `Stardust.Web.Areas.Monitors.Controllers`（WebApi 文件 `11` 行）。

### 2026-11-04 WebApi 补齐记录

- **修改**：MVC `Search` 现用 `MonitorSearchHelper.ResolveDateRange(appId, itemId, date, ref start, ref end)`（date 优先；未选时间且跨应用才默认当天，选中应用时放开时间范围按 StatDate 展示趋势）+ `p.RetrieveState = MonitorSearchHelper.NeedState(appId)`（合计行仅选单应用时开启，防跨应用 SUM 溢出）；WebApi 原为「无条件 date 兜底 + 无条件 RetrieveState」→ 已对齐（新增 WebApi 版 `MonitorSearchHelper.cs`）。
- `Trace`（TraceData 搜索 + SampleData 回填 + `st.TraceId` 写库 + `JsonRefresh({traceId})`）逻辑一致，未改；图表/标题不补。

## 8. 新前端必须保留

- [ ] 不进主菜单（`Menu(0,false)`），保留从 AppDayStat、TraceItem、SampleData、Trace 视图、Trace 分粒度统计切换等入口 URL 习惯（含 `appid` 大小写混用外链）
- [ ] 搜索：应用下拉 `appId`；`date` 有值时隐藏日期范围、用单日；否则 `dtStart`/`dtEnd` + `_DateRange` 行为
- [ ] `monitorId` 仅用于搜索区展示补全，服务端查询仍以 `appId` 为准
- [ ] `itemId>0` / `appId>0` 时快捷按钮与分钟/小时/天切换
- [ ] 查询默认排序：`StatDate` 降序、`PageSize=90`（有应用无有效起始日期）；或 `Total` 降序、`PageSize=100`（有应用有日期且无埋点）
- [ ] `appId>0` 标记热门应用；列表汇总行字段与 MVC 一致
- [ ] `appId>=0` 且 `itemId>0` 且有数据时：上方调用/错误/数值图 + 下方耗时图（轴标题、条件序列、Errors 红色右轴、DataZoom）
- [ ] 动态标题 `{TraceItem|AppTracer}每日统计`
- [ ] 列表全列、条件隐藏「应用」列、错误率行底色、种类着色、数字格式与排序
- [ ] 列链：`traceDayStat`（种类/操作名）、`traceData`（总次数/错误）、`SampleData`（明细）、`Trace`→`/trace`
- [ ] `Trace`：Detail 权限；解析 TraceId 写库；成功跳转 `/trace?id=`
- [ ] URL 级筛选：`itemId`、`name`、`type`、`date`、`Q` 与实体 `Search` 一致

## 9. 证据

- `Stardust.Web/Areas/Monitors/Controllers/TraceDayStatController.cs`
- `Stardust.Web/Areas/Monitors/Views/TraceDayStat/_List_Search.cshtml`
- `Stardust.Web/Areas/Monitors/Views/TraceDayStat/_List_Data.cshtml`
- `Stardust.Web/Areas/Monitors/Controllers/TraceItemController.cs`
- `Stardust.Web/Areas/Monitors/Controllers/SampleDataController.cs`
- `Stardust.Web/Areas/Monitors/Views/AppDayStat/_List_Data.cshtml`
- `Stardust.Web/Areas/Monitors/Views/TraceMinuteStat/_List_Search.cshtml`
- `Stardust.Web/Areas/Monitors/Views/TraceHourStat/_List_Search.cshtml`
- `Stardust.Web/Views/Trace/_CallChain.cshtml`
- `Stardust.Web/Views/Trace/Detail.cshtml`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`（已读，无本页链接）
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`（已读，无本页链接）
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`（已读，无本页链接）
- `Stardust.Data/Monitors/跟踪每日统计.cs`
- `Stardust.Data/Monitors/跟踪每日统计.Biz.cs`
- `Stardust.WebApi/Areas/Monitors/Controllers/TraceDayStatController.cs`
- `Doc/MVC功能真源/监控调用链/AppDayStat.md`（`_DateRange`、List 壳引用）
- `Doc/MVC功能真源/监控调用链/SampleData.md`（与本页互链）
