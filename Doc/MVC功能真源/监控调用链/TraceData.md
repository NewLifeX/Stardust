# 追踪数据（Monitors/TraceData）

> 块：监控调用链
> MVC：`Stardust.Web/Areas/Monitors/Controllers/TraceDataController.cs`
> WebApi：`Stardust.WebApi/Areas/Monitors/Controllers/TraceDataController.cs`
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

`[Menu(0, false)]`（`Stardust.Web/Areas/Monitors/Controllers/TraceDataController.cs:16`）——不进系统菜单，从接口/应用各级统计页的总次数链入，或在列表内按应用、实例、操作名继续收窄。

按应用与埋点项聚合的调用统计（次数、错误、耗时、采样数），支撑从汇总下钻到单条 TraceData 明细、采样数据与全链路追踪页；在同时指定 `appId` 与 `itemId` 且结果多于一条时，列表上下方展示按开始时间排序的 ECharts 曲线。控制器继承 `ReadOnlyEntityController<TraceData>`（`18`），无本控制器内的增删改钩子。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 |
|------|----------|
| 列表 | `/Monitors/TraceData` 或 `/Monitors/traceData`（Cube 标准 Index；常用查询参数见 §4） |
| 跨系统追踪 | GET `/Monitors/TraceData/Trace?id={TraceData.Id}`（`TraceDataController.cs:127-139`） |
| 屏蔽操作名 | GET `/Monitors/TraceData/Exclude?id={TraceData.Id}`（`142-157`；列表 UI 已注释，见 §4） |
| 详情 | `/Monitors/TraceData/Detail/{Id}`（Cube 只读详情；本控制器未重写 `Find`） |

### 谁链进来

| 来源 | 列/文案 | URL 模板 | 证据 |
|------|---------|----------|------|
| 应用分钟统计 AppMinuteStat | 总次数 | `/Monitors/traceData?appId={AppId}&kind=minute&time={StatTime:yyyy-MM-dd HH:mm:ss}` | `Stardust.Web/Areas/Monitors/Views/AppMinuteStat/_List_Data.cshtml:45`、`60` |
| 接口天统计 TraceDayStat | 总次数 | `/Monitors/traceData?appId={AppId}&itemId={ItemId}&date={StatDate:yyyy-MM-dd}` | `Stardust.Web/Areas/Monitors/Views/TraceDayStat/_List_Data.cshtml:55`、`89` |
| 接口天统计 TraceDayStat | 错误数（仅 Errors>0） | 上式 + `&minError=1` | `_List_Data.cshtml:57`、`94` |
| 接口小时统计 TraceHourStat | 总次数 | `/Monitors/traceData?appId={AppId}&itemId={ItemId}&kind=hour&time={StatTime:yyyy-MM-dd HH:mm}` | `Stardust.Web/Areas/Monitors/Views/TraceHourStat/_List_Data.cshtml:54`、`74` |
| 接口小时统计 TraceHourStat | 错误数（仅 Errors>0） | 上式 + `&minError=1` | `_List_Data.cshtml:56`、`79` |
| 接口分钟统计 TraceMinuteStat | 总次数 | `/Monitors/traceData?appId={AppId}&itemId={ItemId}&kind=minute&time={StatTime:yyyy-MM-dd HH:mm:ss}` | `Stardust.Web/Areas/Monitors/Views/TraceMinuteStat/_List_Data.cshtml:53`、`73` |
| 接口分钟统计 TraceMinuteStat | 错误数（仅 Errors>0） | 上式 + `&minError=1` | `_List_Data.cshtml:55`、`77` |
| 应用天统计 AppDayStat | — | 链到 traceData 的代码已注释 | `Stardust.Web/Areas/Monitors/Views/AppDayStat/_List_Data.cshtml:58` |
| `_App_Nav.cshtml` | — | 未链到本页 | 全文件无 `TraceData`/`traceData` |
| `_Node_Nav.cshtml` | — | 未链到本页 | 全文件无 `TraceData`/`traceData` |
| `_Project_Nav.cshtml` | — | 未链到本页 | 全文件无 `TraceData`/`traceData` |

### 本页链出去

| 入口 | 文案 | 目标 URL | 证据 |
|------|------|----------|------|
| 搜索区（`itemId>0`） | 跟踪项名按钮 | `traceMinuteStat?appId={appId}&itemId={itemId}` | `TraceData/_List_Search.cshtml:14-18` |
| 搜索区（`appId>0`） | 应用名按钮 | `appMinuteStat?appId={appId}` | `_List_Search.cshtml:21-26` |
| 列表列 | 应用 | `?appId={AppId}`（`target="_frame"`） | `_List_Data.cshtml:80` |
| 列表列 | 实例 | `/Monitors/traceData?appid={AppId}&clientId={ClientId}&itemId={itemId}` | `_List_Data.cshtml:55-58`、`82` |
| 列表列 | 应用节点 | `/Nodes/Node?Id={Node.ID}`（`target="_blank"`） | `_List_Data.cshtml:82` |
| 列表列 | 操作名 | `/Monitors/traceData?appid={AppId}&itemId={itemId}` | `_List_Data.cshtml:55`、`83` |
| 列表列 | 追踪 | `/Monitors/TraceData/Trace?id={Id}` | `_List_Data.cshtml:84` |
| 列表列 | 总数 | `/Monitors/SampleData?dataid={LinkId>0 ? LinkId : Id}` | `_List_Data.cshtml:57`、`85` |
| 列表列 | 正常 | 同上 + `&success=1` | `_List_Data.cshtml:91` |
| 列表列 | 异常 | 同上 + `&success=0` | `_List_Data.cshtml:92` |
| `Trace` Action | — | `/trace?id={SampleData[0].TraceId}` | `TraceDataController.cs:139` |

说明：列表内部分 URL 使用小写 `appid`（`_List_Data.cshtml:55`、`58`），`Search` 读取 `p["appId"]`（`TraceDataController.cs:31`）；ASP.NET 查询键大小写不敏感，与链入方 `appId` 混用并存。

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| TD-01 | 打开追踪数据列表 | 统计页总次数链入、直接 URL | GET `/Monitors/TraceData`（Cube Index / GetPage） | 见 TD-02～TD-07 | 渲染自定义 `_List_Search`、`_List_Data`；数据来自 `Search` | Cube 全局鉴权：未在源码确认 |
| TD-02 | 条件分页查询 | 搜索提交、链入 URL | GET 同上 | `appId`、`itemId`、`clientId`、`name`、`kind`、`minError`、`searchTag`、`dtStart`、`dtEnd`、`date`、`time`、`Q`（`TraceDataController.cs:31-66`） | `TraceData.Search(...)`（`66`）；实体过滤见 `Stardust.Data/Monitors/跟踪数据.Biz.cs:193-240` | 分表 `CreateShard(start)` 依赖有效 `start` |
| TD-03 | 起止日期均未填 | 打开列表无 `dtStart`/`dtEnd`/`date`/`time` | GET 同上 | — | `start=end=DateTime.Today`，写回 `p["dtStart"]`/`p["dtEnd"]`（`TraceDataController.cs:51-57`） | — |
| TD-04 | `dtStart`/`dtEnd` 无效时用单点日期/时刻 | URL 带 `date` 或 `time` | GET 同上 | `date`、`time`（`42-45`） | 两者均无效年时用 `date`；仍无效则用 `time` 作为起止 | — |
| TD-05 | 指定应用时放大页大小 | URL `appId>0` 且默认页大小 20 | GET 同上 | `appId` | `PageSize` 改为 `100`（`60`） | 用户已改 `PageSize` 且非 20 时不改 |
| TD-06 | 默认排序 | 未指定 `Sort` | GET 同上 | — | `OrderBy = _.Id.Desc()`（`61`） | — |
| TD-07 | 标记热门应用 | URL `appId>0` | GET 同上 | `appId` | `_hotApp.SetHotAppAsync(appId)`（`64`） | — |
| TD-08 | 查看调用量/错误曲线 | 列表上方图表区（Cube `ViewBag.Charts`） | GET Index（`Search` 内） | `appId>0` 且 `itemId>0` 且 `list.Count>1`（`68`） | ECharts：X=`StartTime` 本地 `ToFullString`（`81`）；左 Y「调用次数」、右 Y「错误数」（`84-85`）；`Total` 折线（`87`）；`Errors` 右轴、红色半透明（`89-91`）；高 400、Tooltip（`76-79`、`93`） | 条件不满足不绘图 |
| TD-09 | 查看耗时曲线 | 列表下方图表区（`ViewBag.Charts2`） | GET Index | 同 TD-08 | X 同 TD-08（`103`）；左 Y「耗时（ms）」、右 Y「最大耗时（ms）」（`106-107`）；`Cost` 折线（`109`）；`MinCost`（`110`）；`MaxCost` 右轴（`112-113`）；Tooltip（`115`） | 同 TD-08 |
| TD-10 | 动态标题 | 浏览器标题/页眉 | GET Index | `appId` 能解析出 `AppTracer` | `ViewBag.Title = "{AppTracer}追踪"`（`120-121`） | `AppTracer.FindByID` 为空时不设置 |
| TD-11 | 勾选「搜索数据标签」 | 搜索区复选框 | GET 提交 | `searchTag` | 与 `Q` 组合时走 `SampleData.SearchSql` 子查询（`跟踪数据.Biz.cs:205-214`） | 未勾选时 `Q` 仅匹配 `ClientId` 或 `Name`（`217`） |
| TD-12 | 选日期范围 | `_DateRange` | GET 提交 | `dtStart`、`dtEnd`（日格式 `yyyy-MM-dd`） | 参与 TD-02；`appId>0` 时用 `StatDate`/`StatHour`/`StatMinute` 字段区间（`220-234`） | 未在 `_List_Search` 画出的 `appId`/`name`/`clientId`/`kind`/`minError` 仅 URL 带入 |
| TD-13 | 日期上一段 / 下一段 / 点日历填今天 | `_DateRange` 控件 | GET | 步长与脚本见 `_DateRange.cshtml` | 与 AppDayStat 等行为一致 | `Cube/NewLife.CubeNC/Views/Shared/_DateRange.cshtml:17-43`、`46-61` |
| TD-14 | 跳转接口分钟统计 | 搜索区绿色按钮（`itemId>0`） | GET | `appId`、`itemId` | 进入 `traceMinuteStat` | `itemId<=0` 不显示按钮（`_List_Search.cshtml:14-19`） |
| TD-15 | 跳转应用分钟统计 | 搜索区绿色按钮（`appId>0`） | GET | `appId` | 进入 `appMinuteStat` | `appId<=0` 不显示（`_List_Search.cshtml:21-26`） |
| TD-16 | 按应用收窄 | 列表「应用」列 | GET 本页 | `appId` | 同页筛选 | — |
| TD-17 | 按实例收窄 | 列表「实例」列 | GET 本页 | `appid`、`clientId`、`itemId` | 同页筛选 | — |
| TD-18 | 打开节点详情 | 列表「应用节点」列 | GET | `Node.Id` | 新窗口节点页 | 解析不到节点时链为空文本（`_List_Data.cshtml:60-73`） |
| TD-19 | 按操作名下钻并看图 | 列表「操作名」列 | GET 本页 | `appid`、`itemId` | 同页；满足 TD-08 条件时出现双图 | — |
| TD-20 | 跨系统追踪 | 列表「追踪」列 | GET `/Monitors/TraceData/Trace` | `id` | 见 TD-24 | 无采样时异常（TD-24） |
| TD-21 | 查看采样明细 | 列表「总数」「正常」「异常」 | GET `/Monitors/SampleData` | `dataid`、`success` | 进入采样数据列表 | — |
| TD-22 | 查看底部总计行 | 列表 tbody 末行 | GET Index | — | `page.State is TraceData` 时渲染「总计」及数值列（`_List_Data.cshtml:105-136`） | 本控制器 **未** 设置 `p.RetrieveState`（对比 `AppDayStatController.cs:58`）；是否出现 `page.State`：**未在源码确认** |
| TD-23 | 列头排序 | 表头链接 | GET 本页 | `Sort`/`Desc`（Cube `GetSortUrl`） | 服务端按字段排序 | — |
| TD-24 | `Trace`：解析 TraceId 并打开全链路页 | 列表「追踪」或直链 | GET `/Monitors/TraceData/Trace?id=` | `id` | `LinkId>0` 时用 `LinkId`（`129-130`）；`SampleData.Search` 近 30 天、`PageSize=1000`（`133-135`）；重定向 `/trace?id={TraceId}`（`139`） | `list.Count==0` 抛 `InvalidDataException`（`136`） |
| TD-25 | `Exclude`：操作名加入应用排除名单 | 无列表按钮（原「屏蔽」列已注释 `_List_Data.cshtml:42-42`、`93-93`）；可直链 | GET `/Monitors/TraceData/Exclude?id=` | `id` | `app.AddExclude(td.Name)` 后 `app.Update()`（`147-151`）；有 `Referer` 则 `Redirect` 回去（`154-155`），否则 `RedirectToAction("Index")`（`157`） | `app` 空或 `Name` 空时不写库 |
| TD-26 | 只读 Cube 标准能力 | 行操作 / API | GET Detail、GetPage | 主键 | 无 `OnInsert`/`OnUpdate`/`Valid`/`Find` 重写；静态构造 `ListFields.RemoveField("ID")`（`24`） | 新增/编辑/删除 UI 由只读基类禁用：未在本控制器显式设置 `PageSetting` |

## 4. 列表

### 搜索控件

| 控件 | 参数 | 证据 |
|------|------|------|
| 搜索数据标签 | `searchTag`（复选框） | `TraceData/_List_Search.cshtml:32-34` |
| 日期范围（共享 `_DateRange`，日粒度 `yyyy-MM-dd`） | `dtStart`、`dtEnd` | `_List_Search.cshtml:36`；`Cube/NewLife.CubeNC/Views/Shared/_DateRange.cshtml:28`、`43` |
| 接口分钟统计快捷按钮 | 链出 `appId`、`itemId` | `_List_Search.cshtml:14-18`（`itemId>0`） |
| 应用分钟统计快捷按钮 | 链出 `appId` | `_List_Search.cshtml:21-26`（`appId>0`） |

已注释、页面上不呈现：应用下拉 `appId`（`_List_Search.cshtml:28-31`）。

下列参数 **`Search` 会读但本页 cshtml 无对应控件**，多由统计页链入 URL 带入：`appId`、`itemId`、`clientId`、`name`、`kind`、`minError`、`date`、`time`、`Q`（`TraceDataController.cs:31-66`）。

### 列

表头与 `_List_Data.cshtml` 一致（`28-44`）；「操作」列在具备 Detail/Update/Delete 权限时显示（`45-48`、`97-101`）。

| 列名（表头文案） | 排序字段 | 链接 | 证据 |
|------------------|----------|------|------|
| （多选） | — | 否 | `EnableSelect` 时（`24-27`、`76-78`） |
| 应用 | AppId | 是 → `?appId=` | `28`、`80` |
| 实例 | ClientId | 是 → 本页带 `clientId` | `29`、`82` |
| 应用节点 | — | 是 → `/Nodes/Node?Id=` | `30`、`82` |
| 操作名 | Name | 是 → 本页带 `appid`+`itemId` | `34`、`83` |
| 追踪 | — | 是 → `/Monitors/TraceData/Trace?id=` | `35`、`84` |
| 总数 | Total | 是 → SampleData `dataid` | `36`、`85` |
| 错误 | Errors | 否 | `37`、`86` |
| 平均 | Cost | 否 | `35-36`、`87` |
| 最大 | MaxCost | 否 | `36`、`88` |
| 最小 | MinCost | 否 | `37`、`89` |
| 数值 | TotalValue | 否 | `38`、`90` |
| 正常 | Samples | 是 → SampleData + `success=1` | `39`、`91` |
| 异常 | ErrorSamples | 是 → SampleData + `success=0` | `40`、`92` |
| 开始时间 | Start | 否 | `41`、`94`（展示 `entity.Start`，映射 `StartTime`，`跟踪数据.Biz.cs:91-92`） |
| 创建时间 | CreateTime | 否 | `43`、`95` |
| 创建地址 | CreateIP | 否（`title` 为 IP 地理） | `44`、`96` |
| 操作 | — | Cube `_List_Data_Action` | `45-48`、`100` |

已注释列：屏蔽 → `TraceData/Exclude`（`42`、`93`）。

### 总计行

| 项目 | 内容 |
|------|------|
| 出现条件 | `page.State is TraceData`（`_List_Data.cshtml:105`） |
| 第一列文案 | 「总计」（`113`） |
| 汇总前处理 | **无** `Valid(false)`（对比 `TraceDayStat/_List_Data.cshtml:121`） |
| 有数值的列 | 总数、错误、平均、最大、最小、数值、正常、异常（`118-125`） |
| 空单元格 | 多选、实例、应用节点、操作名、追踪、开始时间、创建时间、创建地址、操作（`109-117`、`126-135`） |

### 行操作

无自定义行按钮片段；操作列为 Cube `_List_Data_Action`（`_List_Data.cshtml:100`）。具体按钮文案：未在本 Area 视图覆盖，未在源码确认。

### 工具栏

视图目录无 `_List_Toolbar_Custom.cshtml`、无 `_List_Toolbar_Batch.cshtml`；本控制器未在 `Search` 内改 `PageSetting.EnableAdd` 等。

### 图表

| 图表 | 位置 | 条件 | X 维 | Y 轴 | 序列 |
|------|------|------|------|------|------|
| 调用与错误 | 表上方 `ViewBag.Charts` | `appId>0` 且 `itemId>0` 且 `list.Count>1` | `StartTime`（本地 `ToFullString`） | 左「调用次数」、右「错误数」 | 总次数（`Total` 折线）；错误数（`Errors`，右轴，`rgba(255,0,0,0.5)`） |
| 耗时 | 表下方 `ViewBag.Charts2` | 同上 | 同上 | 左「耗时（ms）」、右「最大耗时（ms）」 | 平均耗时（`Cost` 折线）；最小耗时（`MinCost`）；最大耗时（`MaxCost`，右轴） |

证据：`TraceDataController.cs:68-117`；字段 DisplayName：`Stardust.Data/Monitors/跟踪数据.cs`（`Total` `121`、`Errors` `129`、`Cost` `145`、`MinCost` `161`、`MaxCost` `153`）。列表按 `StartTime` 升序子集 `list2`（`70`）。图表渲染 partial 在 Cube 皮肤（如其它盘点引用的 `ViewBag.Charts` / `Charts2` 列表布局），本仓库 `Stardust.Web` 无 TraceData 专属 Index 覆盖。

## 5. 表单与副作用

视图目录无 `_Form_*.cshtml`、无 `Index.cshtml`。控制器无 `OnInsert` / `OnUpdate` / `Valid` 重写。

`Exclude` 副作用：向所属 `AppTracer` 写入排除操作名（`TraceDataController.cs:149-151`），持久化 `AppTracer.Update()`。

实体 `Valid` 截断 `Name`、重算 `Cost`（含 Total≥50 时去掉 MaxCost 再平均）（`跟踪数据.Biz.cs:46-66`）；分表 `TimeShardPolicy`（`21-28`）。上述为数据层规则，非本页表单保存。

**无**加密字段、**无**保存时自动创建关联对象；相对标准 Cube 只读列表，额外副作用仅 **`Exclude` 写应用排除名单**。

## 6. 接口一览

| 类型 | 动词 | 路径 | 鉴权 | 返回 |
|------|------|------|------|------|
| 列表 | GET | `/Monitors/TraceData` / GetPage | Cube 默认 | 视图 + `Search` 结果；MVC 额外注入 `Charts`/`Charts2`/`Title` |
| 跨系统追踪 | GET | `/Monitors/TraceData/Trace` | `[EntityAuthorize(PermissionFlags.Detail)]`（`126`） | MVC：`Redirect` 至 `/trace?id={traceId}`（`139`） |
| 屏蔽操作名 | GET | `/Monitors/TraceData/Exclude` | `[EntityAuthorize(PermissionFlags.Detail)]`（`142`） | MVC：`Redirect` Referer 或 Index（`154-157`） |
| Detail / Get | GET | `/Monitors/TraceData/Detail/{id}`、`/api/Monitors/TraceData/{id}` | Cube 只读默认 | 未重写 |
| Insert / Update / Delete | — | Cube 标准 | 只读基类 | 本控制器无重写 |

## 7. WebApi 差异

| 项 | MVC | WebApi |
|----|-----|--------|
| `Search` 内 ECharts | 构建 `ViewBag.Charts`、`ViewBag.Charts2`（`TraceDataController.cs:68-117`） | 无图表，注释「原 MVC 图表绘制已删除」（`Stardust.WebApi/Areas/Monitors/Controllers/TraceDataController.cs:72-73`） |
| 动态标题 | `ViewBag.Title`（MVC `120-121`） | 无 |
| `Trace` | 重定向 `/trace?id=`（MVC `139`） | `JsonRefresh(new { traceId })`（WebApi `91`） |
| `Exclude` | Referer 或 Index 重定向（MVC `154-157`） | `JsonRefresh("成功！")`（WebApi `106`） |
| `Search` 查询逻辑 | `31-66` | WebApi `31-66`，与 MVC 一致 |
| `ListFields.RemoveField("ID")` | `24` | WebApi `24` |
| 列表列/搜索/总计行 | MVC `_List_*` | WebApi 无对应 cshtml |

自定义 Action **`Trace`、`Exclude` 在 WebApi 均有对应方法**；主要缺失为 **Search 的 MVC 视图侧行为**（双 ECharts、`ViewBag.Title`）及 **Trace/Exclude 的浏览器跳转语义**。

备注：WebApi 文件物理路径在 `Stardust.WebApi/...`，`namespace` 仍为 `Stardust.Web.Areas.Monitors.Controllers`（WebApi 文件 `13` 行）。

### 2026-11-04 WebApi 补齐记录

- 复核：MVC 与 WebApi 逐行 diff。`Search`（appId/itemId/clientId/name/minError/searchTag、kind/date/time、默认当天、appId 放大 100、热门应用标记）与 `Trace`（LinkId 解析 + SampleData.Search + 返回 `{traceId}`）、`Exclude`（app.AddExclude + Update）逻辑一致，Redirect 已按约定改 `JsonRefresh`，**无需修改**。
- 双 ECharts 曲线与 `ViewBag.Title`（"{应用}追踪"）为视图横切，不补。

## 8. 新前端必须保留

- [ ] 不进菜单 `[Menu(0, false)]`；从 AppMinuteStat、TraceDayStat、TraceHourStat、TraceMinuteStat 总次数（及错误数 `minError=1` 链）进入
- [ ] 搜索区：`searchTag` 复选框、`dtStart`/`dtEnd`（含 `_DateRange` 上一段/下一段/点日历填今天）
- [ ] `itemId>0` 时显示跳转 `traceMinuteStat`；`appId>0` 时显示跳转 `appMinuteStat`
- [ ] 查询参数与 `Search` 一致；日期默认今天；`date`/`time` 回退；`appId>0` 且 `PageSize==20` 时改为 100；默认 `Id` 降序；`appId>0` 标记 HotApp
- [ ] `appId>0` 且 `itemId>0` 且结果条数>1：上方调用/错误图 + 下方耗时图（轴标题、序列、`Errors` 右轴红色样式）
- [ ] 动态标题 `{AppTracer}追踪`
- [ ] 列表列集、链接目标、排序字段、数字 `n0` 格式、节点解析与缓存逻辑
- [ ] 底部总计行字段（与 `page.State` 聚合行为对齐；MVC 是否启用 `RetrieveState` 待与后端约定）
- [ ] 「追踪」→ 解析 `LinkId`、查 SampleData、打开 `/trace?id=`
- [ ] 「总数/正常/异常」→ SampleData `dataid` 与 `success`
- [ ] `Exclude` 能力（列表 UI 当前无入口，API 需保留写排除名单）
- [ ] 只读：无新增/编辑；外链 URL 习惯（`appId`/`appid` 混用）

## 9. 证据

- `Stardust.Web/Areas/Monitors/Controllers/TraceDataController.cs`
- `Stardust.Web/Areas/Monitors/Views/TraceData/_List_Search.cshtml`
- `Stardust.Web/Areas/Monitors/Views/TraceData/_List_Data.cshtml`
- `Stardust.Web/Areas/Monitors/Views/AppMinuteStat/_List_Data.cshtml`
- `Stardust.Web/Areas/Monitors/Views/TraceDayStat/_List_Data.cshtml`
- `Stardust.Web/Areas/Monitors/Views/TraceHourStat/_List_Data.cshtml`
- `Stardust.Web/Areas/Monitors/Views/TraceMinuteStat/_List_Data.cshtml`
- `Stardust.Web/Areas/Monitors/Views/AppDayStat/_List_Data.cshtml`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Stardust.Data/Monitors/跟踪数据.cs`
- `Stardust.Data/Monitors/跟踪数据.Biz.cs`
- `Cube/NewLife.CubeNC/Views/Shared/_DateRange.cshtml`
- `Stardust.WebApi/Areas/Monitors/Controllers/TraceDataController.cs`
