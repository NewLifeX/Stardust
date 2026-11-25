# 追踪小时统计（Monitors/TraceHourStat）

> 块：监控调用链
> MVC：`Stardust.Web/Areas/Monitors/Controllers/TraceHourStatController.cs`
> WebApi：`Stardust.WebApi/Areas/Monitors/Controllers/TraceHourStatController.cs`
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(0, false)]`（`Stardust.Web/Areas/Monitors/Controllers/TraceHourStatController.cs:14`，不进监控中心区域菜单）。

按小时查看单应用、单埋点（或跨应用汇总）的调用次数、环比、错误、耗时与自定义数值；在同时指定应用与埋点且列表有数据时，表格上方展示调用/错误/数值曲线、表格下方展示耗时曲线（ECharts）。可从 Trace 分钟/天统计搜索区的粒度切换、本列表「操作名」列钻入，并继续下钻到小时追踪明细（`TraceData`）、采样明细（`SampleData`）或跨系统调用链（`/trace`）。

实体描述：「跟踪小时统计。每应用每接口每小时统计，用于分析接口健康状况」（`Stardust.Data/Monitors/跟踪小时统计.cs:16-19`）。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 |
|------|----------|
| 列表（Index / GetPage） | `/Monitors/TraceHourStat` 或 `/Monitors/traceHourStat`（常用查询参数：`appId`、`itemId`、`name`、`date` 或 `dtStart`/`dtEnd`、排序分页） |
| 跨系统追踪 | GET `/Monitors/TraceHourStat/Trace?id={统计行 ID}` |
| Cube 只读详情 | GET `/Monitors/TraceHourStat/Detail/{id}`（控制器未重写；视图目录无 `_Form_*.cshtml`） |

### 谁链进来

| 来源 | 文案 | URL 模板 | 证据 |
|------|------|----------|------|
| Trace 分钟统计搜索区 | 每小时 | 同 Area 下 `traceHourStat`，参数 `appId`、`itemId` | `Stardust.Web/Areas/Monitors/Views/TraceMinuteStat/_List_Search.cshtml:31-32` |
| Trace 天统计搜索区 | 每小时 | 同上 | `Stardust.Web/Areas/Monitors/Views/TraceDayStat/_List_Search.cshtml:32-33` |
| 本页搜索区 | 每小时 | 同上（当前页） | `Stardust.Web/Areas/Monitors/Views/TraceHourStat/_List_Search.cshtml:31-32` |
| 本页列表 | 操作名 | `/Monitors/traceHourStat?appId={AppId}&itemId={ItemId}` | `Stardust.Web/Areas/Monitors/Views/TraceHourStat/_List_Data.cshtml:55`、`73` |
| `_App_Nav.cshtml` | — | 未链到本页 | 全文件无 `TraceHourStat` / `traceHourStat`（`Stardust.Web/Views/Shared/_App_Nav.cshtml` 检索） |
| `_Node_Nav.cshtml` | — | 未链到本页 | 全文件无 `TraceHourStat` / `traceHourStat`（`Stardust.Web/Views/Shared/_Node_Nav.cshtml` 检索） |
| `_Project_Nav.cshtml` | — | 未链到本页 | 全文件无 `TraceHourStat` / `traceHourStat`（`Stardust.Web/Views/Shared/_Project_Nav.cshtml` 检索） |

说明：`TraceItem`、`SampleData`、`AppDayStat`、`TraceData` 列表在 `Stardust.Web` 源码中未 grep 到直达 `traceHourStat` 的链接（已检索 `Stardust.Web` 下 `traceHourStat`/`TraceHourStat`）。

本页搜索区在已带 `appId`、`itemId` 时，与 Trace 分钟/天统计互相链入（`Stardust.Web/Areas/Monitors/Views/TraceHourStat/_List_Search.cshtml:28-34`）。

### 本页链出去

| 入口 | 文案 | 目标 URL | 证据 |
|------|------|----------|------|
| 搜索区（`itemId > 0`） | 埋点项名按钮 | `traceItem?Id={itemId}` | `Stardust.Web/Areas/Monitors/Views/TraceHourStat/_List_Search.cshtml:14-19` |
| 搜索区（`appId > 0`） | 应用名按钮 | `appDayStat?monitorId={appId}` | `_List_Search.cshtml:21-26` |
| 搜索区 | 每5分钟 / 每小时 / 每天 | `traceMinuteStat`、`traceHourStat`、`traceDayStat`，参数 `appId`、`itemId` | `_List_Search.cshtml:31-33` |
| 列表列 | 操作名 | `/Monitors/traceHourStat?appId={AppId}&itemId={ItemId}` | `_List_Data.cshtml:55`、`73` |
| 列表列 | 总次数 | `/Monitors/traceData?appId={AppId}&itemId={ItemId}&kind=hour&time={StatTime:yyyy-MM-dd HH:mm}` | `_List_Data.cshtml:54`、`74` |
| 列表列 | 错误数（`Errors > 0`） | 上式 + `&minError=1` | `_List_Data.cshtml:56`、`77-79` |
| 列表列 | 明细 | `/Monitors/SampleData?appId={AppId}&itemId={ItemId}&&kind=hour&time={StatTime:yyyy-MM-dd HH:mm:ss}` | `_List_Data.cshtml:91` |
| 列表列 | 追踪 | `/Monitors/TraceHourStat/Trace?id={ID}` | `_List_Data.cshtml:92` |
| 列表行操作 | Cube 默认 `_List_Data_Action` | 由 Cube 只读列表渲染（Stardust.Web 未提供 TraceHourStat 专属 `_List_Data_Action.cshtml`） | `_List_Data.cshtml:95-99` |

`Trace` 成功最终浏览器地址：`/trace?id={traceId}`（`Stardust.Web/Areas/Monitors/Controllers/TraceHourStatController.cs:159`）。

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| THS-01 | 打开追踪小时统计列表 | 外链、搜索区切换 | GET `/Monitors/TraceHourStat`（Cube Index） | 见 THS-02～THS-07 | 渲染 Cube 列表壳 + `_List_Search` / `_List_Data`；数据来自 `Search` | Cube 全局鉴权（未登录、无权）：未在源码确认 |
| THS-02 | 按「应用」下拉筛选 | 搜索区下拉 | GET 同上（搜索提交） | `appId`（控件 `_List_Search.cshtml:37-39`；服务端 `TraceHourStatController.cs:27`） | `TraceHourStat.Search(...)`，`appId >= 0` 时过滤应用（`Stardust.Data/Monitors/跟踪小时统计.Biz.cs:145`） | 选「全部」时 `appId` 为 `-1`：`appId >= 0` 不成立，不按应用过滤（`145`） |
| THS-03 | 按日期范围查询 | 搜索区 `_DateRange` | GET 同上 | `dtStart`、`dtEnd`（控制器 `TraceHourStatController.cs:31-32`；默认日粒度 `yyyy-MM-dd`：`Cube/NewLife.CubeNC/Views/Shared/_DateRange.cshtml:4-4`、`28-28`、`43-43`） | `StatTime` 区间 `Between(start, end)`（`跟踪小时统计.Biz.cs:148`） | 未填日期时 `Between` 边界：未在源码确认 |
| THS-04 | 日期范围上一段 / 下一段 / 空日期点日历填今天 | `_DateRange` | GET 带新 `dtStart`/`dtEnd` | 步长 `(dtEnd-dtStart).Days+1`（`_DateRange.cshtml:10-10`、`20-21`、`33-34`）；空日期脚本填当天（`46-61`） | 整段平移或客户端填当天后再搜索 | 仅 `yyyy-MM-dd` 且起止均已填时显示上一段/下一段箭头（`17-17`、`30-30`） |
| THS-05 | URL 带 `date` 单日（或单点）筛选 | 外链 | GET | `date`（`TraceHourStatController.cs:33-34`） | 当 `dtStart`、`dtEnd` 年均 `< 2000` 时，`start = end = date` | — |
| THS-06 | URL 带 `itemId`、`name` 筛选 | 外链 | GET | `itemId`、`name`（`TraceHourStatController.cs:28-29`） | 实体 `Search` 追加条件（`跟踪小时统计.Biz.cs:146-147`） | 页面上无 `itemId`、`name` 输入框 |
| THS-07 | 关键字 `Q` 模糊匹配操作名 | 未在 cshtml 出现 | GET | `p["Q"]`（`TraceHourStatController.cs:56`） | `Name.Contains(key)`（`跟踪小时统计.Biz.cs:149`） | 无搜索框，仅 URL/API 可传 |
| THS-08 | 显示埋点项 / 应用快捷按钮与粒度切换 | 搜索区 | — | 需 `itemId > 0` / `appId > 0` / 两者皆有 | 黄钮链 `traceItem`；绿钮链 `appDayStat`；ActionLink 分钟/小时/天 | 条件见 `_List_Search.cshtml:14-34` |
| THS-09 | 无有效起始日期且已指定应用时默认排序 | 打开带 `appId` 的列表 | GET | `appId >= 0` 且 `dtStart` 无效年且未指定排序 | `Sort=StatTime`，`Desc=true`，`PageSize=24*7`（`TraceHourStatController.cs:37-41`） | — |
| THS-10 | 指定应用、未指定埋点且选了有效日期时默认排序 | 打开列表 | GET | `appId >= 0` 且 `itemId < 0` 且 `start.Year > 2000` 且未指定排序 | `Sort=Total`，`Desc=true`，`PageSize=100`（`TraceHourStatController.cs:44-48`） | — |
| THS-11 | 浏览列表时标记热门应用 | `Search` 内 | GET | `appId > 0` | `_hotApp.SetHotAppAsync(appId)`（`TraceHourStatController.cs:54`） | `appId <= 0` 不调用 |
| THS-12 | 列表汇总行 | `Search` | GET | `p.RetrieveState = true`（`TraceHourStatController.cs:51`） | Cube 聚合写入 `page.State`；`_List_Data` 底部「总计」行（`_List_Data.cshtml:103-135`） | 无数据或 Cube 未聚合时无总计行：未在源码确认聚合规则 |
| THS-13 | 指定应用与埋点且列表非空时展示调用量/错误/数值曲线 | 列表上方图表区 | GET Index（`Search` 内） | `appId >= 0` 且 `itemId > 0` 且 `list.Count > 0`（`TraceHourStatController.cs:58`） | `ViewBag.Charts`：数据按 `StatTime` 升序（`60`）；X=`StatTime`（`69`）；Y 轴标题数组动态：`调用次数` 必有（`74`）；若存在 `Errors > 0` 追加 `错误数` 序列（`75-81`）；若存在 `TotalValue > 0` 追加 `数值` 序列（`83-88`）；`Total` 折线 + DataZoom（`70-71`）；`Errors` 递增 `YAxisIndex`，`itemStyle` 红色半透明（`78-80`）；`TotalValue` 递增 `YAxisIndex`（`86-87`）；仅一条 Y 时 `Grid.Right = -3`（`91`）；Tooltip（`92`）；高 400（`67`） | 未同时满足应用+埋点或无数据不绘图 |
| THS-14 | 指定应用与埋点且列表非空时展示耗时曲线 | 列表下方图表区 | GET Index | 同 THS-13 | `ViewBag.Charts2`：X=`StatTime`（`101`）；左 Y「耗时（ms）」、右 Y「最大耗时（ms）」，轴标签 `{value}ms`（`102`）；`Cost` 折线 + DataZoom（`107-108`）；`MinCost` 序列（`109`）；`MaxCost` 右轴 `YAxisIndex=1`（`111-112`）；Tooltip（`114`）；高 400（`99`） | 同 THS-13 |
| THS-15 | 页面标题带埋点或应用名 | 浏览器标题/页眉 | GET Index | `TraceItem.FindById(itemId)` 或 `AppTracer.FindByID(appId)` | 埋点存在：`ViewBag.Title = "{TraceItem}每小时统计"`（`119-121`）；否则应用存在：`"{AppTracer}每小时统计"`（`124-125`） | 均找不到时不改标题（`122-126`） |
| THS-16 | 按列头排序 | 列表表头链接 | GET | `Sort` 字段名 | Cube `page.GetSortUrl`（`_List_Data.cshtml:25-43`） | — |
| THS-17 | 按错误率高亮行 | 列表 tbody | — | 行 `ErrorRate` | `>= 0.01` → class `danger`；`>= 0.001` → `warning`（`_List_Data.cshtml:58-61`） | — |
| THS-18 | 条件隐藏「应用」列 | 列表 | — | query `appId <= 0` 时显示 | `AppName` 列（`_List_Data.cshtml:27-30`、`69-72`） | URL `appId > 0` 隐藏 |
| THS-19 | 点击「追踪」打开调用链 | 列表「追踪」列 | GET | `id`（统计行 ID） | 解析/刷新 `TraceId` 后 302 到 `/trace?id={traceId}`（`TraceHourStatController.cs:132-159`） | 无统计：`Content("找不到统计数据")`（`135`）；无追踪数据：`Content("找不到追踪数据")`（`143`）；无采样：`Content(L.T("Sample data not found."))`（`146`）；需 `[EntityAuthorize(PermissionFlags.Detail)]`（`131`） |
| THS-20 | 「追踪」解析 TraceId 时回写数据库 | `Trace` 内 | GET | — | `TraceData.Search(st.AppId, st.ItemId, "hour", st.StatTime, 20)` + `SampleData.FindAllByDataIds` 取首条 `TraceId`，`st.Update()`（`TraceHourStatController.cs:142-151`） | `traceId` 仍空且异常则 rethrow（`153-155`） |
| THS-21 | 标准 Cube 只读行级操作 | 操作列 | GET Cube 标准路由 | `Id` | `_List_Data_Action`（`_List_Data.cshtml:95-99`）；需 Detail/Update/Delete 之一才显示操作列（`44-47`） | 控制器无 `OnInsert`/`OnUpdate`/`Valid` 重写；继承 `ReadOnlyEntityController`（`16`） |

## 4. 列表

视图目录存在 `_List_Search.cshtml`、`_List_Data.cshtml`；无 `Index.cshtml`、无 `_List_Toolbar_Custom.cshtml`、无 `_List_Toolbar_Batch.cshtml`、无 `_Form_*.cshtml`。列表壳、分页与图表槽位沿用 Cube 默认（`Cube/NewLife.CubeNC/Views/Shared/List.cshtml:37-44`：`ViewBag.Charts` 在表上方；`52-59`：`ViewBag.Charts2` 在表下方）。

### 搜索控件

| 控件 | 参数 | 证据 |
|------|------|------|
| 埋点项快捷按钮 | 链出 `Id={itemId}` | `Stardust.Web/Areas/Monitors/Views/TraceHourStat/_List_Search.cshtml:14-19`（`itemId > 0`） |
| 应用快捷按钮 | 链出 `monitorId={appId}` | `_List_Search.cshtml:21-26`（`appId > 0`） |
| 每5分钟 / 每小时 / 每天 | 链出 `appId`、`itemId` | `_List_Search.cshtml:28-34`（`appId > 0 && itemId > 0`） |
| 应用名下拉 | `appId` | `_List_Search.cshtml:36-39` |
| 日期范围（共享 `_DateRange`） | `dtStart`、`dtEnd` | `_List_Search.cshtml:40` |

未在 `_List_Search.cshtml` 出现的查询参数：`itemId`、`name`、`date`、`Q` 仍由控制器传入实体 `Search`（`TraceHourStatController.cs:27-29`、`33-34`、`56`；`跟踪小时统计.Biz.cs:146-149`）。

### 列

表头与 `_List_Data.cshtml:20-48` 一致；「应用」列条件见 THS-18。

| 列名（表头文案） | 排序字段 | 备注 |
|------------------|----------|------|
| （多选） | — | `EnableSelect` 时（`21-24`、`63-65`） |
| 编号 | ID | `25`、`67` |
| 统计时间 | StatTime | 显示 `yyyy-MM-dd HH:mm`（`26`、`68`） |
| 应用 | AppId | 仅 `page["appId"] <= 0`（`27-30`、`69-72`）；显示 `AppName` |
| 操作名 | Name | title「操作名。接口名或埋点名」；链到同应用埋点小时统计（`31`、`73`） |
| 总次数 | Total | 链 `traceData`（`kind=hour`）（`32`、`74`）；`n0` |
| 环比 | RingRate | title「环比。今天与昨天同期相比」；`p2`（`33`、`75`） |
| 错误数 | Errors | `Errors>0` 链 `traceData&minError=1`（`34`、`76-83`）；`n0` |
| 错误率 | ErrorRate | `p2`（`35`、`85`） |
| 平均耗时 | Cost | title「平均耗时。总耗时除以总次数」（表头）；实体算法见 `跟踪小时统计.Biz.cs:34-51` |
| 最大耗时 | MaxCost | title「最大耗时。单位毫秒」（`37`） |
| 最小耗时 | MinCost | title「最小耗时。单位毫秒」（`38`） |
| 数值 | TotalValue | title「总数值。用户自定义标量」（`39`） |
| 明细 | — | 链 `SampleData`（`40`、`91`） |
| 追踪 | — | 链 `Trace` Action（`41`、`92`） |
| 创建时间 | CreateTime | `FullString`（`42`、`93`） |
| 更新时间 | UpdateTime | `43`、`94` |
| 操作 | — | Cube 默认（`44-47`、`95-99`） |

### 总计行

| 项目 | 内容 |
|------|------|
| 出现条件 | `page.State is TraceHourStat`（`_List_Data.cshtml:103`） |
| 第一列文案 | 「总计」（`112`） |
| 汇总前处理 | `entity.Valid(false)`（`106`） |
| 有数值的列 | 总次数、错误数、错误率、平均耗时、最大耗时、最小耗时、数值（`119-125`） |
| 空单元格 | 多选、编号、统计时间、应用（条件列）、操作名、环比、明细、追踪、创建时间、更新时间、操作（`108-118`、`126-134`） |

说明：表头含「环比」列（`33`），总计行在总次数之后直接输出错误数（`119-120`），未单独输出环比单元格，与表头列数不对齐（`_List_Data.cshtml:119-120`）。

### 行操作

无 TraceHourStat 专属 `_List_Data_Action.cshtml`；操作列为 Cube 默认 `_List_Data_Action`（`_List_Data.cshtml:98`）。

### 工具栏

无（视图目录无 `_List_Toolbar_*.cshtml`）。

### 图表

| 图表 | 位置 | 出现条件 | X 维（时间） | Y 轴（控制器显式标题） | 序列（实体字段 → 图例/轴） |
|------|------|----------|--------------|------------------------|------------------------------|
| 调用与错误/数值 | 表上方 `ViewBag.Charts` | `appId >= 0` 且 `itemId > 0` 且 `list.Count > 0`（`TraceHourStatController.cs:58`） | `StatTime`（子集 `list2` 按 `StatTime` 升序，`60`） | 动态：`调用次数`（`74`）；若任一 `Errors > 0` 加 `错误数`（`77`）；若任一 `TotalValue > 0` 加 `数值`（`85`） | `Total` 折线（主 Y，`AddLine`，`71`）；`Errors`（`Add`，递增 `YAxisIndex`，红色半透明 `itemStyle`，`78-80`）；`TotalValue`（`Add`，递增 `YAxisIndex`，`86-87`） |
| 耗时 | 表下方 `ViewBag.Charts2` | 同上 | `StatTime`（`101`） | 左「耗时（ms）」、右「最大耗时（ms）」，刻度 `{value}ms`（`102`） | `Cost` 折线（左轴，`AddLine`，`108`；实体 DisplayName「平均耗时」`跟踪小时统计.cs:107-113`）；`MinCost`（左轴，`Add`，`109`；DisplayName「最小耗时」`123-129`）；`MaxCost`（右轴 `YAxisIndex=1`，`Add`，`111-112`；DisplayName「最大耗时」`115-121`） |

公共交互：高度 400（`67`、`99`）、DataZoom（`70`、`107`）、Tooltip（`92`、`114`）。图表数据子集为当前 `Search` 返回的 `list` 按 `StatTime` 排序（`60`），与列表分页排序可不一致：未在源码确认是否仅当前页。

## 5. 表单与副作用

视图目录无 `_Form_*.cshtml`。控制器无 `OnInsert` / `OnUpdate` / `Valid` 重写。

实体 `Valid` 会补全 `Name`、重算 `ErrorRate`、`Cost`（`Stardust.Data/Monitors/跟踪小时统计.Biz.cs:34-51`）；总计行展示前调用 `Valid(false)`（`_List_Data.cshtml:106`）。

`Trace` 在解析到新 `TraceId` 时 `st.Update()` 写回统计行（`TraceHourStatController.cs:148-151`）。

`Search` 在 `appId > 0` 时调用 `_hotApp.SetHotAppAsync`（`54`），副作用为缩短该应用统计计算周期：具体机制未在本控制器展开。

**无**加密字段、**无**保存表单时自动创建关联对象、**无**本页专属隐藏/只读表单字段。

## 6. 接口一览

| 类型 | 动词 | 路径 | 鉴权 | 返回 |
|------|------|------|------|------|
| 列表 | GET | `/Monitors/TraceHourStat` / GetPage | Cube 默认 | 视图 + `Search` 结果；MVC 额外注入 Charts/Title |
| 追踪 | GET | `/Monitors/TraceHourStat/Trace` | `[EntityAuthorize(PermissionFlags.Detail)]`（`131`） | 成功：`Redirect` → `/trace?id={traceId}`（`159`）；失败：`Content` 文案（`135`、`143`、`146`） |
| Cube 标准只读 | GET | Index、GetPage、Detail、Get | Cube 默认 | 本控制器仅重写 `Search` 与自定义 `Trace` |

## 7. WebApi 差异

| 项 | MVC | WebApi |
|----|-----|--------|
| `Search` 内 ECharts | 构建 `ViewBag.Charts`、`ViewBag.Charts2`（`TraceHourStatController.cs:62-115`） | 无图表逻辑，注释标明已删除（`Stardust.WebApi/Areas/Monitors/Controllers/TraceHourStatController.cs:62-63`） |
| 动态标题 | `ViewBag.Title`（MVC `119-126`） | 无（WebApi `65` 注释） |
| 默认排序、PageSize、`RetrieveState`、热门应用、实体 `Search` | MVC `37-56` | WebApi `37-57`，逻辑一致 |
| `Trace` 成功 | 302 `/trace?id={traceId}`（MVC `159`） | `JsonRefresh(new { traceId })`（WebApi `98`） |
| `Trace` 失败 | `Content("…")` / 本地化文案（MVC `135`、`143`、`146`） | `JsonRefresh("…")` / 同文案（WebApi `74`、`82`、`85`） |
| `Trace` 写库 | 一致 | WebApi `88-90` |
| 列表列/搜索/总计行/链出 URL | MVC `_List_*` | WebApi 无 cshtml；消费方需自行还原 |

自定义 Action `Trace` 在 WebApi **有**对应；**缺失** MVC 视图侧行为：`Search` 的双 ECharts、`ViewBag.Title`，以及 `Trace` 的浏览器重定向（改为 JSON）。

备注：WebApi 文件物理路径在 `Stardust.WebApi/...`，`namespace` 仍为 `Stardust.Web.Areas.Monitors.Controllers`（WebApi 文件 `11` 行）。

### 2026-11-04 WebApi 补齐记录

- **修改**：同 TraceDayStat —— `MonitorSearchHelper.ResolveDateRange(appId, itemId, date, …)` 替换无条件 date 兜底；`p.RetrieveState = MonitorSearchHelper.NeedState(appId)` 替换无条件 true。
- `Trace`（`JsonRefresh({traceId})`）逻辑一致，未改；图表/标题不补。

## 8. 新前端必须保留

- [ ] 不进主菜单（`Menu(0,false)`），保留从 Trace 分钟/天统计粒度切换、本页操作名列、Trace 分钟/天搜索区「每小时」链接的入口 URL
- [ ] 搜索：应用下拉 `appId`；`dtStart`/`dtEnd` + `_DateRange` 上一段/下一段/点日历填今天
- [ ] URL 级 `date`：当起止日期均未填时与控制器 `start=end=date` 一致
- [ ] `itemId>0` / `appId>0` 时快捷按钮（`traceItem`、`appDayStat`）与分钟/小时/天切换
- [ ] 查询默认排序：`StatTime` 降序、`PageSize=168`（有应用无有效起始日期）；或 `Total` 降序、`PageSize=100`（有应用有日期且无埋点）
- [ ] `appId>0` 标记热门应用；列表汇总行字段与 MVC 一致（含环比列与总计行未填环比的现状）
- [ ] `appId>=0` 且 `itemId>0` 且有数据时：上方调用/错误/数值图 + 下方耗时图（X=`StatTime`；轴标题、条件序列、Errors 红色右轴、DataZoom）
- [ ] 动态标题 `{TraceItem|AppTracer}每小时统计`
- [ ] 列表全列、条件隐藏「应用」列、错误率行底色、数字格式与排序
- [ ] 列链：`traceHourStat`（操作名）、`traceData`（总次数/错误，`kind=hour`+`time`）、`SampleData`（明细，含源码双 `&&`）、`Trace`→`/trace`
- [ ] `Trace`：Detail 权限；解析 TraceId 写库；成功跳转 `/trace?id=`
- [ ] URL 级筛选：`itemId`、`name`、`Q` 与实体 `Search` 一致

## 9. 证据

- `Stardust.Web/Areas/Monitors/Controllers/TraceHourStatController.cs`
- `Stardust.Web/Areas/Monitors/Views/TraceHourStat/_List_Search.cshtml`
- `Stardust.Web/Areas/Monitors/Views/TraceHourStat/_List_Data.cshtml`
- `Stardust.Web/Areas/Monitors/Views/TraceMinuteStat/_List_Search.cshtml`
- `Stardust.Web/Areas/Monitors/Views/TraceDayStat/_List_Search.cshtml`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`（检索，无本页链接）
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`（检索，无本页链接）
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`（检索，无本页链接）
- `Stardust.Data/Monitors/跟踪小时统计.cs`
- `Stardust.Data/Monitors/跟踪小时统计.Biz.cs`
- `Stardust.WebApi/Areas/Monitors/Controllers/TraceHourStatController.cs`
- `Cube/NewLife.CubeNC/Views/Shared/_DateRange.cshtml`
- `Cube/NewLife.CubeNC/Views/Shared/List.cshtml`
