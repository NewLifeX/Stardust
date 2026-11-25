# 应用每日统计 / 监控大屏（Monitors/AppDayStat）

> 块：监控调用链
> MVC：`Stardust.Web/Areas/Monitors/Controllers/AppDayStatController.cs`
> WebApi：`Stardust.WebApi/Areas/Monitors/Controllers/AppDayStatController.cs`
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(80)]`（`Stardust.Web/Areas/Monitors/Controllers/AppDayStatController.cs:17`，未写 `false`，按 Cube 惯例进入「监控中心」区域菜单；菜单显示名称为实体描述「应用每日统计」（`Stardust.Data/Monitors/应用每日统计.cs:19`）。

在应用上下文顶栏中，文案为「监控大屏」（`Stardust.Web/Views/Shared/_App_Nav.cshtml:86`），按天查看单应用或全部应用的调用量、错误、耗时与各类型调用分布；选定应用且列表有数据时，表格上方/下方展示两张 ECharts 日曲线。支持按日期范围筛选、勾选多行触发后台重算统计，并钻取到当日操作级监控（`TraceDayStat`）。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 |
|------|----------|
| 列表（Index / GetPage） | `/Monitors/AppDayStat`（常用查询参数：`appId`、`monitorId`、`dtStart`、`dtEnd`、分页排序） |
| 批量重算 | POST `/Monitors/AppDayStat/RetryStat`（Cube `data-action`，字段 `keys`） |
| 标准编辑/详情 | `/Monitors/AppDayStat/Edit/{Id}`、`/Monitors/AppDayStat/Detail/{Id}`（控制器未重写；视图目录无 `_Form_*.cshtml`，行操作走 Cube 默认 `_List_Data_Action`） |

### 谁链进来

| 来源 | 文案 | URL 模板 | 证据 |
|------|------|----------|------|
| 应用顶栏 | 监控大屏 | `/Monitors/AppDayStat?appId={appId}&monitorId={monitor.ID}` | `Stardust.Web/Views/Shared/_App_Nav.cshtml:86` |
| 应用顶栏 | 监控中心（同上下文，非本页） | `/Monitors/AppTracer?appId={appId}&monitorId={monitor?.ID}` | `Stardust.Web/Views/Shared/_App_Nav.cshtml:83` |
| 监控中心区域菜单 | 应用每日统计（`[Menu(80)]`） | `/Monitors/AppDayStat` | `AppDayStatController.cs:17`；区域 `MonitorsArea` `Stardust.Web/Areas/Monitors/MonitorsArea.cs:8-11` |
| 采样数据列表 | 应用（列 `AppName`） | `/Monitors/appDayStat?monitorId={AppId}` | `Stardust.Web/Areas/Monitors/Controllers/SampleDataController.cs:22-26` |
| 应用分钟统计搜索区 | 每天 | 同控制器 `appDayStat`，参数 `appId` | `Stardust.Web/Areas/Monitors/Views/AppMinuteStat/_List_Search.cshtml:17` |
| 应用分钟统计列表 | 应用名按钮链 | `/Monitors/appDayStat?monitorId={entity.AppId}` | `Stardust.Web/Areas/Monitors/Views/AppMinuteStat/_List_Data.cshtml:44` |
| Trace 分钟/小时/日统计搜索 | 应用按钮 | `appDayStat?monitorId=@appId` | `TraceMinuteStat/_List_Search.cshtml:25`；`TraceHourStat/_List_Search.cshtml:25`；`TraceDayStat/_List_Search.cshtml:26` |
| Trace 分钟/小时列表 | 行内链 | `/Monitors/appDayStat?monitorId={entity.AppId}` | `TraceMinuteStat/_List_Data.cshtml:52`；`TraceHourStat/_List_Data.cshtml:53` |
| 调用链视图 | 应用链 | `/Monitors/appDayStat?monitorId={entity.AppId}` | `Stardust.Web/Views/Trace/_AppChain.cshtml:55` |
| 调用链视图 | 调用链 | `/Monitors/appDayStat?monitorId={entity.AppId}` | `Stardust.Web/Views/Trace/_CallChain.cshtml:68` |
| Trace 详情 | — | `/Monitors/appDayStat?monitorId={entity.AppId}` | `Stardust.Web/Views/Trace/Detail.cshtml:42` |
| 工作台 Widget | 今日调用量 / 今日错误 | `/Monitors/AppDayStat` | `Stardust.Web/Widgets/TodayCallWidget.cs:23`；`ErrorTodayWidget.cs:23` |
| `_Node_Nav.cshtml` | — | 未链到本页 | 全文件无 `AppDayStat` |
| `_Project_Nav.cshtml` | — | 未链到本页 | 全文件无 `AppDayStat` |

`_App_Nav` 在 `appId > 0` 时渲染（`Stardust.Web/Views/Shared/_App_Nav.cshtml:89-122`）；路径 `/Monitors/AppDayStat` 时若 query 仅有 `monitorId`，导航脚本会把 `appId` 补全（`30-35`）。

### 本页链出去

| 入口 | 文案 | 目标 URL |
|------|------|----------|
| 搜索区（`appId > 0`） | 应用名按钮 | `appTracer?appId={appId}&monitorId={monitorId}` | `Stardust.Web/Areas/Monitors/Views/AppDayStat/_List_Search.cshtml:33` |
| 搜索区 | 每分钟 | `AppMinuteStat`，参数 `appId={monitorId}` | `_List_Search.cshtml:36` |
| 搜索区 | 每天 | 本页 `appDayStat`，参数 `appId`、`monitorId` | `_List_Search.cshtml:37` |
| 列表列 | 当日监控 | `/Monitors/traceDayStat?appId={entity.AppId}&date={yyyy-MM-dd}`，`target=_frame` | `_List_Data.cshtml:57-57`、`75` |
| 列表列 | 接口数 | 上式 + `&type=api` | `_List_Data.cshtml:84` |
| 列表列 | Http请求 | 上式 + `&type=http` | `_List_Data.cshtml:85` |
| 列表列 | 数据库 | 上式 + `&type=db` | `_List_Data.cshtml:86` |
| 列表列 | 消息队列 | 上式 + `&type=mq` | `_List_Data.cshtml:87` |
| 列表列 | Redis缓存 | 上式 + `&type=redis` | `_List_Data.cshtml:88` |
| 列表列 | 其它 | 上式 + `&type=other` | `_List_Data.cshtml:89` |
| 列表行操作 | Cube 默认 | Edit / Detail / Delete 等 | `_List_Data.cshtml:95` → `_List_Data_Action` |

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| ADS-01 | 打开应用每日统计列表 | 监控中心菜单、应用顶栏「监控大屏」、外链 | GET `/Monitors/AppDayStat`（Cube Index） | 可选 `appId`、`monitorId`、`dtStart`、`dtEnd`、排序分页 | 渲染 Cube 列表壳 + 本目录 `_List_Search` / `_List_Data` / `_List_Toolbar_Batch`；数据来自 `Search` | 未登录等 Cube 全局鉴权：未在源码确认 |
| ADS-02 | 按「应用」下拉筛选 | 搜索区下拉 | GET 同上（搜索提交） | `monitorId`（`AppDayStatController.cs:44-45`；控件 `_List_Search.cshtml:41-42`） | `AppDayStat.Search(appId, start, end, Q, p)`，`appId >= 0` 时过滤应用（`Stardust.Data/Monitors/应用每日统计.Biz.cs:118`） | 选「全部」时 `monitorId` 空：`appId` 解析为 `-1` 后 `appId >= 0` 仍成立，查全部应用：未在源码确认边界 |
| ADS-03 | 按日期范围查询 | 搜索区 `_DateRange` | GET 同上 | `dtStart`、`dtEnd`（日格式 `yyyy-MM-dd`，`Cube/NewLife.CubeNC/Views/Shared/_DateRange.cshtml:4-4`、`28-28`、`43-43`；控制器 `AppDayStatController.cs:47-48`） | `StatDate` 区间过滤（`应用每日统计.Biz.cs:119`） | 未填日期时 `Between` 行为：未在源码确认 |
| ADS-04 | 日期范围上一段 / 下一段 | `_DateRange` 日历箭头 | GET 带新 `dtStart`/`dtEnd` | 步长 = `(dtEnd-dtStart).Days+1`（`_DateRange.cshtml:10-10`、`20-21`、`33-34`） | 整段平移 | 仅 `yyyy-MM-dd` 且起止均已填时显示箭头（`17-17`、`30-30`） |
| ADS-05 | 空日期时点日历图标填「今天」 | `_DateRange` 脚本 | 仅客户端填输入框 | `dtStart`、`dtEnd` 设为当天（`_DateRange.cshtml:46-61`） | 用户再点搜索提交 | 仅 `dtStart`、`dtEnd` 均未填时注入脚本（`46-46`） |
| ADS-06 | URL 同时带 `appId`/`monitorId` 时在搜索区解析监控对象 | 进入列表 | GET | `appId`、`monitorId`（`_List_Search.cshtml:13-28`） | 仅 `appId` 时把 `monitorId` 对齐为监控 ID 并反查注册 `appId`；两者都有时用 `monitorId` 查 `AppTracer` | `appId <= 0` 时不显示应用按钮与分钟/天切换（`30-38`） |
| ADS-07 | 指定应用时显示监控切换与返回监控详情 | 搜索区 | — | 需 `appId > 0` | 绿色按钮链 `appTracer`；「每分钟」「每天」ActionLink | `appId <= 0` 隐藏（`_List_Search.cshtml:30-38`） |
| ADS-08 | 列表查询解析 `monitorId` 与 `appId` | 服务端 `Search` | GET Index | `p["monitorId"]` 优先，否则 `p["appId"]`（`AppDayStatController.cs:44-45`） | 与实体 `Search` 一致 | — |
| ADS-09 | 无日期且已指定应用时默认排序与页大小 | 打开带 `appId`/`monitorId` 的列表 | GET | `appId >= 0` 且 `dtStart` 无效年且未指定排序 | `Sort=StatDate`，`Desc=true`，`PageSize=30`（`AppDayStatController.cs:51-55`） | — |
| ADS-10 | 浏览列表时标记热门应用 | `Search` 内 | GET | `appId > 0` | `_hotApp.SetHotAppAsync(appId)`（`AppDayStatController.cs:62-62`） | `appId <= 0` 不调用 |
| ADS-11 | 列表启用多选与汇总行 | `Search` | GET | `p.RetrieveState = true`（`58`）；`PageSetting.EnableSelect = true`（`59`） | Cube 聚合写入 `page.State`；`_List_Data` 底部渲染「总计」行（`_List_Data.cshtml:100-137`） | 无数据或 Cube 未聚合时无总计行：未在源码确认聚合规则 |
| ADS-12 | 指定应用且列表非空时展示调用量曲线 | 列表上方图表区 | GET Index（`Search` 内） | `appId > 0` 且 `list.Count > 0`（`AppDayStatController.cs:66-66`） | `ViewBag.Charts`：X=`StatDate`（`77`）；左 Y「调用次数」、右 Y「错误数」（`78-78`）；序列：`Total` 折线（`82`）、`Apis`、`Https`、`Dbs`、`Mqs`、`Redis`、`Others`（`84-89`）、`Errors` 右轴且红色半透明（`91-93`）；高 400、DataZoom、Tooltip（`75-75`、`79-79`、`95-95`） | 未选应用或无数据不绘图 |
| ADS-13 | 指定应用且列表非空时展示耗时曲线 | 列表下方图表区 | GET Index | 同 ADS-12 | `ViewBag.Charts2`：X=`StatDate`（`104`）；左 Y「耗时（ms）」、右 Y「最大耗时（ms）」（`106-109`）；`Cost` 折线（`111`）、`MinCost`（`112`）、`MaxCost` 右轴（`114-115`）；DataZoom、Tooltip（`110-110`、`117-117`） | 同 ADS-12 |
| ADS-14 | 页面标题带应用名 | 浏览器标题/页眉 | GET Index | `AppTracer.FindByID(appId)` 非空 | `ViewBag.Title = "{AppTracer}每日统计"`（`122-123`） | 找不到监控对象时不改标题 |
| ADS-15 | 禁用新增 | 工具栏 | — | — | `PageSetting.EnableAdd = false`（`36-36`，`OnActionExecuting`） | — |
| ADS-16 | 按列头排序 | 列表表头链接 | GET | `Sort` 字段名 | Cube `page.GetSortUrl`（`_List_Data.cshtml:25-47`） | — |
| ADS-17 | 按错误率高亮行 | 列表 tbody | — | 行 `ErrorRate` | `>= 0.01` 行 class `danger`；`>= 0.001` 为 `warning`（`_List_Data.cshtml:60-63`） | — |
| ADS-18 | 查看「应用」列 | 列表 | — | 仅当 query `appId <= 0` | 显示 `AppName` 列（`_List_Data.cshtml:27-30`、`71-73`） | URL 带 `appId > 0` 时隐藏该列 |
| ADS-19 | 批量重算统计 | 工具栏「批量统计」 | POST `/Monitors/AppDayStat/RetryStat` | 表单 `keys`（选中行 ID）；需 `PermissionFlags.Detail`（`AppDayStatController.cs:128-128`） | 对每条：`AppDayStatService.Add(StatDate)`；该日每 5 分钟 `_traceStat.Add(AppId, time)`（`138-145`）；`JsonRefresh("成功！")`（`149`） | 未勾选时按钮 `disabled`（`_List_Toolbar_Batch.cshtml:9-9`）；无 Detail 权限时服务端拒绝：未在源码确认提示文案 |
| ADS-20 | 标准 Cube 行级查看/编辑/删除 | 操作列 | GET/POST 标准路由 | `Id` | `_List_Data_Action`（`_List_Data.cshtml:92-96`）；需 Detail/Update/Delete 之一才显示操作列（`48-51`） | 控制器无 `OnInsert`/`OnUpdate`/`Valid` 重写 |

## 4. 列表

视图目录无 `Index.cshtml`、无 `_List_Toolbar_Custom.cshtml`；列表壳、分页与图表槽位沿用 Cube 默认（例如 `Cube/NewLife.Cube.AdminLTE/Views/AdminLTE/List.cshtml:21-41`：`Charts` 在表上方，`Charts2` 在表下方）。

### 搜索控件

| 控件 | 参数 | 证据 |
|------|------|------|
| 应用名下拉 | `monitorId` | `Stardust.Web/Areas/Monitors/Views/AppDayStat/_List_Search.cshtml:41-42` |
| 日期范围（共享 `_DateRange`，日粒度 `yyyy-MM-dd`） | `dtStart`、`dtEnd` | `_List_Search.cshtml:44`；`Cube/NewLife.CubeNC/Views/Shared/_DateRange.cshtml:28-28`、`43-43` |
| 应用快捷按钮 + 「每分钟」「每天」 | 链出时带 `appId`、`monitorId` | `_List_Search.cshtml:30-38`（仅 `appId > 0`） |

未在 `_List_Search.cshtml` 出现的参数：`p["Q"]` 虽传入 `AppDayStat.Search`（`AppDayStatController.cs:64`），实体 `Search` 的 `WhereExpression` 未使用 `key`（`应用每日统计.Biz.cs:114-121`），页面上无关键字搜索框。

### 列

表头与 `_List_Data.cshtml` 一致（`19-51`）；「应用」列条件见 ADS-18。

| 列名（表头文案） | 排序字段 | 备注 |
|------------------|----------|------|
| （多选） | — | `EnableSelect` 时（`21-24`、`65-67`） |
| 编号 | ID | `25-25` |
| 统计日期 | StatDate | 显示 `yyyy-MM-dd`（`70-70`） |
| 应用 | AppId | 仅 `page["appId"] <= 0`（`27-30`、`71-73`） |
| 当日监控 | — | 链接 `traceDayStat`（`75`） |
| 埋点数 | Names | 右对齐 `n0`（`76`） |
| 总次数 | Total | `77` |
| 环比 | RingRate | title「环比。今天与昨天相比」；`p2`（`34-34`、`78`） |
| 错误数 | Errors | `79` |
| 错误率 | ErrorRate | `p2`（`80`） |
| 平均耗时 | Cost | title「平均耗时。总耗时除以总次数」（表头）；实体算法见 `应用每日统计.Biz.cs:43-50` |
| 最大耗时 | MaxCost | title「最大耗时。单位毫秒」（`38-38`） |
| 最小耗时 | MinCost | title「最小耗时。单位毫秒」（`39-39`） |
| 接口数 | Apis | 可点击带 `type=api`（`84`） |
| Http请求 | Https | 可点击 `type=http`（`85`） |
| 数据库 | Dbs | `type=db`（`86`） |
| 消息队列 | Mqs | `type=mq`（`87`） |
| Redis缓存 | Redis | `type=redis`（`88`） |
| 其它 | Others | `type=other`（`89`） |
| 创建时间 | CreateTime | `FullString`（`90`） |
| 更新时间 | UpdateTime | `91` |
| 操作 | — | Cube 默认（`48-51`、`92-96`） |

### 总计行

| 项目 | 内容 |
|------|------|
| 出现条件 | `page.State is AppDayStat`（`_List_Data.cshtml:100-100`） |
| 第一列文案 | 「总计」（`109`） |
| 汇总前处理 | `entity.Valid(false)`（`103`） |
| 有数值的列 | 埋点数、总次数、环比、错误数、错误率、平均耗时、最大耗时、最小耗时、接口数、Http请求、数据库、消息队列、Redis缓存、其它（`116-129`） |
| 空单元格 | 多选、编号、统计日期、应用（条件列）、当日监控、创建时间、更新时间、操作（`105-115`、`130-136`） |

### 行操作

无自定义行按钮片段；操作列为 Cube `_List_Data_Action`（`_List_Data.cshtml:95`）。

### 工具栏

| 控件 | 说明 | 证据 |
|------|------|------|
| 批量统计 | POST `RetryStat`，`data-fields="keys"`，初始 `disabled` | `_List_Toolbar_Batch.cshtml:7-11` |
| 新增 | 关闭 | `AppDayStatController.cs:36` |

### 图表

| 图表 | 位置 | 条件 | X 维 | Y 轴 | 序列（图例名来自字段 DisplayName，轴标题见控制器） |
|------|------|------|------|------|-----------------------------------------------------|
| 调用与错误 | 表上方 `ViewBag.Charts` | `appId > 0` 且 `list.Count > 0` | `StatDate` | 左「调用次数」、右「错误数」 | 总次数（`Total` 折线）；接口数；Http请求；数据库；消息队列；Redis；其它；错误数（右轴，红色半透明） |
| 耗时 | 表下方 `ViewBag.Charts2` | 同上 | `StatDate` | 左「耗时（ms）」、右「最大耗时（ms）」 | 平均耗时（`Cost` 折线）；最小耗时；最大耗时（右轴） |

证据：`AppDayStatController.cs:66-119`；字段 DisplayName：`Stardust.Data/Monitors/应用每日统计.cs`（如 `Total` `60`、`Errors` `76`、`Cost` `100` 等）。交互：高度 400、DataZoom、Tooltip（`75-79`、`95`、`110-117`）。

## 5. 表单与副作用

视图目录无 `_Form_*.cshtml`。控制器无 `OnInsert` / `OnUpdate` / `Valid` 重写。

实体 `Valid` 在非新增时会重算 `ErrorRate`、`Cost`（`应用每日统计.Biz.cs:36-50`）；总计行展示前调用 `Valid(false)`（`_List_Data.cshtml:103`）。

`RetryStat` 副作用：按选中行重跑日统计与当日每 5 分钟 Trace 统计（`AppDayStatController.cs:138-145`），不写回列表以外的 UI 状态。

**无**加密字段、**无**保存时自动创建关联对象、**无**本页专属隐藏/只读表单字段。

## 6. 接口一览

| 类型 | 动词 | 路径 | 鉴权 | 返回 |
|------|------|------|------|------|
| 列表 | GET | `/Monitors/AppDayStat` / GetPage | Cube 默认 | 视图 + `Search` 结果；MVC 额外注入 Charts/Title |
| 批量重算 | POST | `/Monitors/AppDayStat/RetryStat` | `[EntityAuthorize(PermissionFlags.Detail)]`（`128`） | `JsonRefresh("成功！")`（`149`） |
| Get / Edit / Add / Delete | GET/POST | Cube 标准 | 未在源码确认 | 无控制器级重写 |

## 7. WebApi 差异

| 项 | MVC | WebApi |
|----|-----|--------|
| `Search` 内 ECharts | 构建 `ViewBag.Charts`、`ViewBag.Charts2`（`AppDayStatController.cs:66-119`） | 无图表逻辑，直接 `return list`（`Stardust.WebApi/Areas/Monitors/Controllers/AppDayStatController.cs:64-66`） |
| 动态标题 | `ViewBag.Title`（MVC `122-123`） | 无 |
| 禁用新增 | `PageSetting.EnableAdd = false`（MVC/WebApi 均在 `OnActionExecuting`，WebApi `36-36`） | 一致 |
| 多选与 `RetrieveState` | MVC `58-59` | WebApi `58-59` |
| 热门应用 | MVC `62` | WebApi `62` |
| 默认排序/PageSize | MVC `51-55` | WebApi `51-55` |
| `RetryStat` | MVC `128-149` | WebApi `69-90`，逻辑一致 |
| 列表列/搜索/总计行 | MVC 视图 `_List_*` | WebApi 无对应 cshtml；API  consumer 需自行还原 |

自定义 Action `RetryStat` 在 WebApi **有**对应；主要缺失为 **Search 的 MVC 视图侧行为**（双图表、`ViewBag.Title`）。

备注：WebApi 文件物理路径在 `Stardust.WebApi/...`，`namespace` 仍为 `Stardust.Web.Areas.Monitors.Controllers`（WebApi 文件 `14` 行）。

### 2026-11-04 WebApi 补齐记录

- **修改**：MVC `Search` 现经 `MonitorSearchHelper.ResolveDateRange(appId, -1, default, ref start, ref end)` 做日期兜底（未选时间时跨应用默认只查当天，防全表扫描/溢出），WebApi 缺失 → 已新增 `Stardust.WebApi/Areas/Monitors/MonitorSearchHelper.cs`（与 MVC 逐行同）并在 `AppDayStatController.Search` 接入。
- `p.RetrieveState = true`、`PageSetting.EnableSelect`、`RetryStat`（_appStat.Add + 每5分钟 _traceStat.Add 全天循环）MVC/WebApi 本就一致，未改。
- 双 ECharts 日曲线、`ViewBag.Title`（"{应用}每日统计"）为服务端视图横切，不补（前端用 GetPage 行数据自绘）。

## 8. 新前端必须保留

- [ ] 监控中心菜单 `[Menu(80)]` 与应用顶栏「监控大屏」进入同一能力
- [ ] 搜索：应用下拉 `monitorId`、日期 `dtStart`/`dtEnd`（含 `_DateRange` 上一段/下一段/点日历填今天）
- [ ] URL `appId`/`monitorId` 解析与 MVC `_List_Search` 一致；`appId>0` 时显示返回监控、每分钟/每天切换
- [ ] 查询：`monitorId` 优先 fallback `appId`；默认 `StatDate` 降序、`PageSize=30`（无有效起始日期时）
- [ ] `appId>0` 时标记热门应用；列表可多选；底部总计行字段与 MVC 一致
- [ ] `appId>0` 且有数据时：上方调用/错误多序列图 + 下方耗时图（轴标题、序列、Errors 右轴红色样式与 DataZoom）
- [ ] 动态标题 `{AppTracer}每日统计`
- [ ] 列表列集、条件隐藏「应用」列、错误率行底色、各列排序与数字格式
- [ ] 「当日监控」与分类型数字链到 `traceDayStat`（含 `type=api|http|db|mq|redis|other`）
- [ ] 工具栏「批量统计」→ `RetryStat`（Detail 权限、多选 keys）
- [ ] 禁用新增；行操作 Cube 标准 Detail/Edit/Delete 语义
- [ ] 外链入口：SampleData、Trace 各页、Widget 等到本页的 URL 参数习惯（尤其 `monitorId`）

## 9. 证据

- `Stardust.Web/Areas/Monitors/Controllers/AppDayStatController.cs`
- `Stardust.Web/Areas/Monitors/Views/AppDayStat/_List_Search.cshtml`
- `Stardust.Web/Areas/Monitors/Views/AppDayStat/_List_Data.cshtml`
- `Stardust.Web/Areas/Monitors/Views/AppDayStat/_List_Toolbar_Batch.cshtml`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`（已读，无本页链接）
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`（已读，无本页链接）
- `Stardust.Web/Areas/Monitors/MonitorsArea.cs`
- `Stardust.Web/Areas/Monitors/Controllers/SampleDataController.cs`
- `Stardust.Web/Areas/Monitors/Views/AppMinuteStat/_List_Search.cshtml`
- `Stardust.Web/Areas/Monitors/Views/AppMinuteStat/_List_Data.cshtml`
- `Stardust.Web/Areas/Monitors/Views/TraceMinuteStat/_List_Search.cshtml`
- `Stardust.Web/Areas/Monitors/Views/TraceHourStat/_List_Search.cshtml`
- `Stardust.Web/Areas/Monitors/Views/TraceDayStat/_List_Search.cshtml`
- `Stardust.Web/Areas/Monitors/Views/TraceMinuteStat/_List_Data.cshtml`
- `Stardust.Web/Areas/Monitors/Views/TraceHourStat/_List_Data.cshtml`
- `Stardust.Web/Views/Trace/_AppChain.cshtml`
- `Stardust.Web/Views/Trace/_CallChain.cshtml`
- `Stardust.Web/Views/Trace/Detail.cshtml`
- `Stardust.Web/Widgets/TodayCallWidget.cs`
- `Stardust.Web/Widgets/ErrorTodayWidget.cs`
- `Stardust.Data/Monitors/应用每日统计.cs`
- `Stardust.Data/Monitors/应用每日统计.Biz.cs`
- `Cube/NewLife.CubeNC/Views/Shared/_DateRange.cshtml`
- `Cube/NewLife.Cube.AdminLTE/Views/AdminLTE/List.cshtml`
- `Stardust.WebApi/Areas/Monitors/Controllers/AppDayStatController.cs`
