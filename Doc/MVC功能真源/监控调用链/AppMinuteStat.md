# 应用分钟统计（Monitors/AppMinuteStat）

> 块：监控调用链
> MVC：`Stardust.Web/Areas/Monitors/Controllers/AppMinuteStatController.cs`
> WebApi：`Stardust.WebApi/Areas/Monitors/Controllers/AppMinuteStatController.cs`
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(0, false)]`（`Stardust.Web/Areas/Monitors/Controllers/AppMinuteStatController.cs:12`，不进区域菜单）。

按 **5 分钟粒度** 查看各监控应用（`AppTracer`）的调用量、错误、耗时；选定单个应用且列表有数据时，表格上方/下方各一张 ECharts 时间曲线。可选日期范围与应用下拉筛选；在 `t=dash` 且未选应用时，进入精简监控视图（隐藏导航与多选等）并展示按应用聚合的横向堆叠柱图。页面只读，无新增与批量自定义操作。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 |
|------|----------|
| 列表（Index / GetPage） | `/Monitors/AppMinuteStat` 或 `/Monitors/appMinuteStat`（常用查询参数：`appId`、`dtStart`、`dtEnd`、`minError`、`t=dash`、排序分页） |
| 标准详情 | `/Monitors/AppMinuteStat/Detail/{Id}`（控制器未重写；无 `_Form_*.cshtml`） |

### 谁链进来

| 来源 | 文案 | URL 模板 | 证据 |
|------|------|----------|------|
| 应用每日统计搜索区 | 每分钟 | 同 Area `appMinuteStat`，参数 `appId={monitorId}` | `Stardust.Web/Areas/Monitors/Views/AppDayStat/_List_Search.cshtml:36` |
| 追踪数据搜索区 | 应用名按钮（title「应用最近的监控图表」） | `appMinuteStat?appId={appId}` | `Stardust.Web/Areas/Monitors/Views/TraceData/_List_Search.cshtml:25` |
| 告警 Markdown | 「更多信息」类链接（服务端拼接） | `Monitors/appMinuteStat?appId={st.AppId}&minError=1` | `Stardust.Server/Services/AlarmService.cs:211` |
| 监控中心区域菜单 | — | 无（`[Menu(0, false)]`） | `AppMinuteStatController.cs:12` |
| `_App_Nav.cshtml` | — | 全文件无 `AppMinuteStat` / `appMinuteStat` | 已读检索 |
| `_Node_Nav.cshtml` | — | 全文件无本页 | 已读检索 |
| `_Project_Nav.cshtml` | — | 全文件无本页 | 已读检索 |

`Stardust.Web` 内 **未找到** 带 `t=dash` 链入本控制器的 cshtml；该模式仅在 `Search` 内识别（`AppMinuteStatController.cs:46-46`、`116-116`）。

### 本页链出去

| 入口 | 文案 | 目标 URL |
|------|------|----------|
| 搜索区（`appId > 0`） | 每分钟 | 本页 `appMinuteStat`，参数 `appId` | `Stardust.Web/Areas/Monitors/Views/AppMinuteStat/_List_Search.cshtml:16` |
| 搜索区 | 每天 | `appDayStat`，参数 `appId` | `_List_Search.cshtml:17` |
| 列表列「应用」 | `AppName`（title「应用最近的监控图表」） | `/Monitors/appDayStat?monitorId={entity.AppId}` | `_List_Data.cshtml:44`、`59` |
| 列表列「总次数」 | 数字（title「该应用操作在该日的所有监控追踪数据」） | `/Monitors/traceData?appId={entity.AppId}&kind=minute&time={StatTime:yyyy-MM-dd HH:mm:ss}` | `_List_Data.cshtml:45`、`60` |
| 列表行操作 | Cube 默认 | `_List_Data_Action` | `_List_Data.cshtml:71` |

`_List_Data.cshtml:46` 定义 `url3` 指向 `/Monitors/appMinuteStat?appId=…`，**未绑定到任何列或按钮**。

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| AMS-01 | 打开应用分钟统计列表 | 外链、日统计/追踪页切换 | GET `/Monitors/AppMinuteStat`（Cube Index） | 可选 `appId`、`dtStart`、`dtEnd`、`minError`、`t`、`Q`、排序分页 | 渲染 Cube 列表壳 + 本目录 `_List_Search` / `_List_Data`；数据来自 `Search` | 未登录等 Cube 全局鉴权：未在源码确认 |
| AMS-02 | 按「应用」下拉筛选 | 搜索区下拉 | GET 同上（搜索提交） | `appId`（控件 `_List_Search.cshtml:21-22`；服务端 `AppMinuteStatController.cs:25`） | `appId >= 0` 时 `AppMinuteStat.Search` 过滤应用（`Stardust.Data/Monitors/应用分钟统计.Biz.cs:153`） | 选「全部」时 `appId` 为 `-1`：不按应用过滤（`153`） |
| AMS-03 | 按日期范围查询 | 搜索区 `_DateRange` | GET 同上 | `dtStart`、`dtEnd`（默认格式 `yyyy-MM-dd`，`Cube/NewLife.CubeNC/Views/Shared/_DateRange.cshtml:4-4`、`28-28`、`43-43`；控制器 `AppMinuteStatController.cs:28-29`） | `StatTime` 区间 `Between(start, end)`（`应用分钟统计.Biz.cs:155`） | 未填日期时 `Between` 行为：未在源码确认 |
| AMS-04 | 日期范围上一段 / 下一段 | `_DateRange` 日历箭头 | GET 带新 `dtStart`/`dtEnd` | 步长 = `(dtEnd-dtStart).Days+1`（`_DateRange.cshtml:10-10`、`20-21`、`33-34`） | 整段平移 | 仅 `yyyy-MM-dd` 且起止均已填时显示箭头（`17-17`、`30-30`） |
| AMS-05 | 空日期时点日历图标填「今天」 | `_DateRange` 脚本 | 客户端填输入框 | `dtStart`、`dtEnd` 设为当天（`_DateRange.cshtml:46-61`） | 用户再点搜索提交 | 仅起止均未填时注入脚本（`46-46`） |
| AMS-06 | 指定应用时显示「每分钟 / 每天」切换 | 搜索区 | — | 需 `appId > 0`（`_List_Search.cshtml:13-18`） | ActionLink 链本页与 `appDayStat` | `appId <= 0` 不渲染该块 |
| AMS-07 | URL 带 `minError` 时只查达到最小错误数的行 | 告警等外链 | GET Index | `minError`（`AppMinuteStatController.cs:26`） | `minError > 0` 时 `Errors >= minError`（`应用分钟统计.Biz.cs:154`） | 页面上无 `minError` 控件；未传或 `<=0` 不按错误数过滤 |
| AMS-08 | 已选应用、未选有效起始日期时默认排序与页大小 | 打开带 `appId` 的列表 | GET | `appId >= 0` 且 `dtStart` 无效年且 `Sort` 空 | `Sort=StatTime`，`Desc=true`，`PageSize=24`（`2*60/5`，`AppMinuteStatController.cs:32-36`） | — |
| AMS-09 | 已选应用且选了有效日期时默认排序与页大小 | GET Index | 同上且 `start.Year > 2000` | `Sort=Total`，`Desc=true`，`PageSize=288`（`24*60/5`，`39-43`） | — | — |
| AMS-10 | 监控视图（未选应用 + `t=dash`）默认时间与排序 | GET Index | `appId < 0` 且 `t=dash`（`46-46`） | 无有效 `dtStart` 时 `start` = 当前时间对齐到 5 分钟整再减 5 分钟（`49-54`） | `OrderBy=Errors desc, Total desc`，`PageSize=20`（`56-57`） | 非 `dash` 或未同时满足 `appId < 0` 时不走此分支 |
| AMS-11 | 监控视图关闭导航与列表交互项 | `Search` 内 | GET `t=dash` 且 `appId < 0` | — | `PageSetting.EnableNavbar/EnableAdd/EnableKey/EnableSelect = false`（`59-62`） | 其它模式不修改上述四项 |
| AMS-12 | 列表启用汇总状态 | `Search` | GET | `p.RetrieveState = true`（`65`） | Cube 可写入 `page.State`；`_List_Data` 底部「总计」行（`_List_Data.cshtml:76-101`） | 无数据或未聚合时无总计行：未在源码确认聚合规则 |
| AMS-13 | 浏览列表时标记热门应用 | `Search` | GET | `appId > 0` | `_hotApp.SetHotAppAsync(appId)`（`68`） | `appId <= 0` 不调用 |
| AMS-14 | 已选应用且列表非空时展示调用量/错误曲线 | 表上方 `ViewBag.Charts` | GET Index | `list.Count > 0` 且 `appId >= 0`（`72-72`） | 见 §4 图表「单应用·调用与错误」 | 未满足条件不绘图 |
| AMS-15 | 已选应用且列表非空时展示耗时曲线 | 表下方 `ViewBag.Charts2` | GET Index | 同 AMS-14 | 见 §4 图表「单应用·耗时」 | 同 AMS-14 |
| AMS-16 | 监控视图且列表非空时展示按应用聚合横向柱图 | 表上方 `ViewBag.Charts` | GET Index | `appId < 0`、`t=dash`、`list.Count > 0`（`116-116`） | 见 §4 图表「监控视图·应用对比」 | 单应用模式不显示此图 |
| AMS-17 | 页面标题带应用名 | 浏览器标题/页眉 | GET Index | `AppTracer.FindByID(appId)` 非空 | `ViewBag.Title = "{AppTracer}分钟统计"`（`170-171`） | `appId` 无效或找不到监控对象时不改标题 |
| AMS-18 | 按列头排序 | 列表表头链接 | GET | `Sort` 字段名 | Cube `page.GetSortUrl`（`_List_Data.cshtml:24-34`） | — |
| AMS-19 | 按错误率高亮行 | 列表 tbody | — | 行 `ErrorRate` | `>= 0.01` → class `danger`；`>= 0.001` → `warning`（`48-51`） | — |
| AMS-20 | 查看应用列、总次数列钻取 | 列表链接 | GET 目标页 | — | 链至 `appDayStat`、`traceData`（见 §2） | — |
| AMS-21 | 标准 Cube 行级查看/编辑/删除 | 操作列 | GET/POST 标准路由 | `Id` | `_List_Data_Action`（`_List_Data.cshtml:71`）；需 Detail/Update/Delete 之一才显示操作列（`35-38`） | 继承 `ReadOnlyEntityController`；控制器无 `OnInsert`/`OnUpdate`/`Valid` 重写 |
| AMS-22 | 总计行重算展示字段 | 列表底部 | GET Index | `page.State is AppMinuteStat` | `Valid(false)` 后输出 Total、Errors、ErrorRate、Cost、MaxCost、MinCost（`_List_Data.cshtml:78-94`） | 无 `page.State` 时不显示总计行 |

## 4. 列表

视图目录无 `Index.cshtml`、无 `_List_Toolbar_Custom.cshtml`、无 `_Form_*.cshtml`；列表壳、分页与图表槽位沿用 Cube 默认（`Cube/NewLife.CubeNC/Views/Shared/List.cshtml:37-44`：`Charts` 在表上方，`Charts2` 在表下方 `52-59`）。

### 搜索控件

| 控件 | 参数 | 证据 |
|------|------|------|
| 「每分钟 / 每天」ActionLink | 链出时带 `appId` | `Stardust.Web/Areas/Monitors/Views/AppMinuteStat/_List_Search.cshtml:13-18`（仅 `appId > 0`） |
| 应用下拉（`AppTracer` 全量缓存字典） | `appId` | `_List_Search.cshtml:20-22` |
| 日期范围（共享 `_DateRange`，日粒度 `yyyy-MM-dd`） | `dtStart`、`dtEnd` | `_List_Search.cshtml:24`；`Cube/NewLife.CubeNC/Views/Shared/_DateRange.cshtml:28-28`、`43-43` |

未在 `_List_Search.cshtml` 出现的参数：`minError`（仅服务端与外链，`AppMinuteStatController.cs:26`）；`p["Q"]` 传入 `AppMinuteStat.Search`（`70`）但实体 `Search` 的 `WhereExpression` 未使用 `key`（`应用分钟统计.Biz.cs:149-157`），页面上无关键字搜索框。

### 列

| 列名（表头文案） | 排序字段 | 备注 |
|------------------|----------|------|
| （多选） | — | `set.EnableSelect` 时（`_List_Data.cshtml:20-23`、`53-56`）；`t=dash` 且未选应用时控制器关闭多选（`AppMinuteStatController.cs:62`） |
| 编号 | ID | `_List_Data.cshtml:24` |
| 统计时间 | StatTime | 显示 `yyyy-MM-dd HH:mm:ss`（`58`） |
| 应用 | AppId | 显示 `AppName`，链 `appDayStat`（`26-26`、`59`） |
| 总次数 | Total | 链 `traceData`（`27-27`、`60`） |
| 错误数 | Errors | `n0`（`61`） |
| 错误率 | ErrorRate | `p2`（`62`） |
| 平均耗时 | Cost | title「平均耗时。总耗时除以总次数」（表头 `30`）；实体算法见 `应用分钟统计.Biz.cs:38-48` |
| 最大耗时 | MaxCost | title「最大耗时。单位毫秒」（`31-31`） |
| 最小耗时 | MinCost | title「最小耗时。单位毫秒」（`32-32`） |
| 创建时间 | CreateTime | `FullString`（`66`） |
| 更新时间 | UpdateTime | `FullString`（`67`） |
| 操作 | — | Cube 默认（`35-38`、`70-72`） |

### 总计行

| 项目 | 内容 |
|------|------|
| 出现条件 | `page.State is AppMinuteStat`（`_List_Data.cshtml:76`） |
| 第一列文案 | 「总计」（`85`） |
| 汇总前处理 | `entity.Valid(false)`（`79`） |
| 有数值的列 | 总次数、错误数、错误率、平均耗时、最大耗时、最小耗时（`88-93`） |
| 空单元格 | 多选、编号、统计时间、应用、创建时间、更新时间、操作（`81-87`、`94-99`） |

### 行操作

无自定义行按钮片段；操作列为 Cube `_List_Data_Action`（`_List_Data.cshtml:71`）。

### 工具栏

无本目录自定义工具栏片段；沿用 Cube 默认 `_List_Toolbar`。控制器未设置 `EnableAdd = false`（与 `AppDayStat` 不同）。

### 图表

#### 单应用·调用与错误（`ViewBag.Charts`，表上方）

| 项 | 内容 |
|----|------|
| 条件 | `appId >= 0` 且 `list.Count > 0`（`AppMinuteStatController.cs:72-72`） |
| 数据序 | `list` 按 `StatTime` 升序（`74`） |
| 高度 | 400（`81`） |
| X 维 | `StatTime`（`83`） |
| Y 轴 | 左「调用次数」、右「错误数」（`84`） |
| 序列 | `Total`：折线，主 Y 轴（`85`）；`Errors`：折线/线序列，**Y 轴索引 1**，项样式 `rgba(255, 0, 0, 0.5)`（`87-89`） |
| 交互 | `SetTooltip()`（`91`） |

字段含义：`Total` 总次数、`Errors` 错误数（`Stardust.Data/Monitors/应用分钟统计.cs:50-64`）。

#### 单应用·耗时（`ViewBag.Charts2`，表下方）

| 项 | 内容 |
|----|------|
| 条件 | 同「单应用·调用与错误」 |
| 高度 | 400（`98`） |
| X 维 | `StatTime`（`100`） |
| Y 轴 | 左「耗时（ms）」、右「最大耗时（ms）」，均为 `value` 类型（`102-105`） |
| 序列 | `Cost`：折线，主 Y 轴（`106`）；`MinCost`：主 Y 轴（`107`）；`MaxCost`：**Y 轴索引 1**（`109-110`） |
| 交互 | `SetTooltip()`（`112`） |

字段含义：`Cost` 平均耗时（ms，Total≥50 时去掉 Max 再均分，见 `应用分钟统计.Biz.cs:41-48`）；`MinCost`/`MaxCost` 最小/最大耗时 ms（`应用分钟统计.cs:90-104`）。

#### 监控视图·应用对比（`ViewBag.Charts`，表上方，与单应用图互斥场景）

| 项 | 内容 |
|----|------|
| 条件 | `appId < 0` 且 `p["t"] == "dash"` 且 `list.Count > 0`（`116-116`） |
| 聚合 | 按 `AppId` 合并：同一应用 `Total`、`Errors` 累加（`118-126`）；排序 `Errors` 升序再 `Total` 升序（`127`） |
| 高度 | 800（`132`） |
| 图例 | 「总数」「错误数」（`135`） |
| 坐标 | **X**：`type=value` 数值轴（`138`）；**Y**：`type=category`，类目为各 `AppName`（`139-144`） |
| 序列「错误数」 | 横向柱 `bar`，堆叠组名「总量」，数据为 **`-Errors` 取负** 显示在左侧，标签 `position=left`，红色半透明（`149-157`） |
| 序列「总数」 | 横向柱 `bar`，同堆叠组「总量」，数据为 `Total`，标签显示（`158-165`） |
| 布局 | `grid`：`left=3%`、`right=4%`、`bottom=3%`、`containLabel=true`（`136`） |
| 交互 | `SetTooltip("axis", "shadow")`（`134`） |

## 5. 表单与副作用

视图目录无 `_Form_*.cshtml`。控制器无 `OnInsert` / `OnUpdate` / `Valid` 重写。

实体 `Valid` 会重算 `ErrorRate`、`Cost`（`应用分钟统计.Biz.cs:38-48`）；总计行展示前调用 `Valid(false)`（`_List_Data.cshtml:79`）。

`Search` 副作用：`appId > 0` 时 `_hotApp.SetHotAppAsync(appId)`（`AppMinuteStatController.cs:68`），缩短该应用统计计算周期。

**无**加密字段、**无**保存时自动创建关联对象、**无**本页专属隐藏/只读表单字段。

## 6. 接口一览

| 类型 | 动词 | 路径 | 鉴权 | 返回 |
|------|------|------|------|------|
| 列表 | GET | `/Monitors/AppMinuteStat` / GetPage | Cube 默认 | 视图 + `Search` 结果；MVC 额外注入 Charts/`ViewBag.Title` |
| Detail / Get | GET | Cube 标准 | 未在源码确认 | 无控制器级重写 |
| Insert / Update / Delete | — | 只读基类 | — | 未在控制器重写 |

**无**控制器内自定义 public Action（仅 `protected override Search`）。

## 7. WebApi 差异

| 项 | MVC | WebApi |
|----|-----|--------|
| `Search` 内 ECharts | 单应用双图（`ViewBag.Charts`、`Charts2`，`AppMinuteStatController.cs:72-114`）与 `t=dash` 横向柱图（`116-167`） | 无图表逻辑，直接 `return list`（`Stardust.WebApi/Areas/Monitors/Controllers/AppMinuteStatController.cs:72`） |
| 动态标题 | `ViewBag.Title`（MVC `170-171`） | 无 |
| 默认排序 / PageSize / `t=dash` 时间与 `OrderBy` | MVC `32-57` | WebApi `32-57`，一致 |
| 监控视图 `PageSetting` 四项 | MVC `59-62` | WebApi `59-62`，一致 |
| `RetrieveState`、热门应用 | MVC `65-68` | WebApi `65-68`，一致 |
| 实体查询 `AppMinuteStat.Search` | MVC `70` | WebApi `70`，一致 |
| 列表列 / 搜索 / 总计行 / 外链 | MVC 视图 `_List_*` | WebApi 无对应 cshtml；消费方需自行还原 |

自定义 public Action：**均无**；WebApi 与 MVC 均仅重写 `Search`。主要缺失为 **Search 的 MVC 视图侧行为**（三套 ECharts、`ViewBag.Title`）。

备注：WebApi 文件物理路径在 `Stardust.WebApi/...`，`namespace` 仍为 `Stardust.Web.Areas.Monitors.Controllers`（WebApi 文件 `9` 行）。

### 2026-11-04 WebApi 补齐记录

- **修改**：MVC 非 dash 视图经 `MonitorSearchHelper.ResolveDateRange` 默认只查当天（dash 视图跳过以保留"最近5分钟"逻辑），WebApi 缺失 → 已接入同一 helper（`if (p["t"] != "dash") MonitorSearchHelper.ResolveDateRange(appId, -1, default, ref start, ref end);`）。
- dash 聚合柱图（`AppMinuteStatChart.BuildDashboard`）、双 ECharts 曲线、`ViewBag.Title` 为视图横切，不补；`t=dash` 的精简视图 PageSetting 开关属服务端渲染，API 侧无对应。

## 8. 新前端必须保留

- [ ] 不进菜单（`[Menu(0, false)]`），但保留从日统计、追踪数据、告警链入的路径与参数习惯（`appId`、`minError=1`）
- [ ] 搜索：应用下拉 `appId`、日期 `dtStart`/`dtEnd`（含 `_DateRange` 上一段/下一段/点日历填今天）
- [ ] `appId > 0` 时「每分钟 / 每天」切换；`appDayStat` 仅带 `appId`（与 MVC `_List_Search.cshtml:17` 一致）
- [ ] 查询：`minError > 0` 过滤；无 UI 控件但需支持 URL 参数
- [ ] 默认分页：无有效日期且已选应用 → `StatTime` 降序、`PageSize=24`；有日期 → `Total` 降序、`PageSize=288`
- [ ] `appId < 0` 且 `t=dash`：默认近 5 分钟窗口、`Errors desc, Total desc`、`PageSize=20`；隐藏导航/新增/主键/多选
- [ ] `appId > 0` 时标记热门应用；`RetrieveState` 与底部总计行字段一致
- [ ] `appId >= 0` 且有数据：上方「调用次数+错误数」双 Y 折线（Errors 右轴红色）；下方耗时图（Cost/MinCost/MaxCost 双 Y）
- [ ] `t=dash` 且无应用：按应用聚合的横向堆叠柱（错误数为负半轴、总数为正半轴）
- [ ] 动态标题 `{AppTracer}分钟统计`
- [ ] 列表列集、错误率行底色、排序与数字格式；应用链 `appDayStat`、总次数链 `traceData`（`kind=minute`+时间）
- [ ] 只读语义；行操作与 Cube Detail 等一致

## 9. 证据

- `Stardust.Web/Areas/Monitors/Controllers/AppMinuteStatController.cs`
- `Stardust.Web/Areas/Monitors/Views/AppMinuteStat/_List_Search.cshtml`
- `Stardust.Web/Areas/Monitors/Views/AppMinuteStat/_List_Data.cshtml`
- `Stardust.Web/Areas/Monitors/Views/AppDayStat/_List_Search.cshtml`
- `Stardust.Web/Areas/Monitors/Views/TraceData/_List_Search.cshtml`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`（检索，无本页链接）
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`（检索，无本页链接）
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`（检索，无本页链接）
- `Stardust.Data/Monitors/应用分钟统计.cs`
- `Stardust.Data/Monitors/应用分钟统计.Biz.cs`
- `Cube/NewLife.CubeNC/Views/Shared/_DateRange.cshtml`
- `Cube/NewLife.CubeNC/Views/Shared/List.cshtml`
- `Stardust.Server/Services/AlarmService.cs`
- `Stardust.WebApi/Areas/Monitors/Controllers/AppMinuteStatController.cs`
