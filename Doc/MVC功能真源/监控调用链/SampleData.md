# 采样数据（Monitors/SampleData）

> 块：监控调用链
> MVC：`Stardust.Web/Areas/Monitors/Controllers/SampleDataController.cs`
> WebApi：`Stardust.WebApi/Areas/Monitors/Controllers/SampleDataController.cs`
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

`[Menu(0, false)]`（`Stardust.Web/Areas/Monitors/Controllers/SampleDataController.cs:12`）——不进系统菜单，从追踪埋点列表或接口统计页的「明细」链入。

按采样率保留的单次追踪内的 Span 级明细（操作名、耗时、成功/失败、Tag、错误、TraceId 等），用于从汇总统计或某条 TraceData 下钻到具体采样行，并可再跳到应用日统计、接口日统计或全链路追踪页。控制器继承 `ReadOnlyEntityController<SampleData>`（`14`），页面只读，无本控制器内的增删改钩子。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 |
|------|----------|
| 列表 | `/Monitors/SampleData`（Cube 标准 Index；常用查询参数见 §4 与下表） |
| 详情 | `/Monitors/SampleData/Detail/{Id}`（Cube 只读详情；`Find` 重写见 `SampleDataController.cs:101-117`） |

### 谁链进来

| 来源 | 文案 | URL 模板 | 证据 |
|------|------|----------|------|
| 追踪埋点列表 TraceData | 采样次数（列 `Total`，title 说明为采样样本） | `/Monitors/SampleData?dataid={LinkId 或 Id}` | `Stardust.Web/Areas/Monitors/Views/TraceData/_List_Data.cshtml:57`、`85` |
| 追踪埋点列表 TraceData | 正常采样数（列 `Samples`） | `/Monitors/SampleData?dataid={LinkId 或 Id}&success=1` | `_List_Data.cshtml:57`、`91` |
| 追踪埋点列表 TraceData | 异常采样数（列 `ErrorSamples`） | `/Monitors/SampleData?dataid={LinkId 或 Id}&success=0` | `_List_Data.cshtml:57`、`92` |
| 接口天统计 TraceDayStat | 明细 | `/Monitors/SampleData?appId={AppId}&itemId={ItemId}&date={StatDate:yyyy-MM-dd}` | `Stardust.Web/Areas/Monitors/Views/TraceDayStat/_List_Data.cshtml:106` |
| 接口小时统计 TraceHourStat | 明细 | `/Monitors/SampleData?appId={AppId}&itemId={ItemId}&&kind=hour&time={StatTime:yyyy-MM-dd HH:mm:ss}` | `Stardust.Web/Areas/Monitors/Views/TraceHourStat/_List_Data.cshtml:91` |
| 接口分钟统计 TraceMinuteStat | 明细 | `/Monitors/SampleData?appId={AppId}&itemId={ItemId}&&kind=minute&time={StatTime:yyyy-MM-dd HH:mm:ss}` | `Stardust.Web/Areas/Monitors/Views/TraceMinuteStat/_List_Data.cshtml:89` |
| `_App_Nav.cshtml` | — | 未链到本页 | 全文件无 `SampleData` |
| `_Node_Nav.cshtml` | — | 未在盘点范围单独检索；与 SampleData 无直接链接的惯例同 AppMeter 盘点 |
| `_Project_Nav.cshtml` | — | 未在盘点范围单独检索；与 SampleData 无直接链接的惯例同 AppMeter 盘点 |

说明：小时/分钟统计视图里 URL 含双写 `&&`（`TraceHourStat/_List_Data.cshtml:91`、`TraceMinuteStat/_List_Data.cshtml:89`），与源码一致。

### 本页链出去

| 入口 | 文案 | 目标 URL | 证据 |
|------|------|----------|------|
| 列表列 | 应用（字段 `AppName`，DisplayName `{AppName}`，Title「应用监控图表」） | `/Monitors/appDayStat?monitorId={AppId}` | `SampleDataController.cs:22-27` |
| 列表列 | 操作名（字段 `Name`，DisplayName `{Name}`，Title `{Tag}`） | `/Monitors/traceDayStat?appId={AppId}&itemId={ItemId}` | `SampleDataController.cs:36-41` |
| 列表列 | 追踪（字段 `TraceId`，Text「追踪」） | `/trace?id={TraceId}` | `SampleDataController.cs:44-47` |

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| SD-01 | 打开采样数据列表 | 外链、统计「明细」、TraceData 采样列 | GET `/Monitors/SampleData`（Cube Index / GetPage） | 见 SD-02～SD-05 | 渲染 Cube 默认列表（无本控制器视图目录）；数据来自 `Search` | 未登录等 Cube 全局鉴权：未在源码确认 |
| SD-02 | 按 TraceData 主键查采样 | TraceData 采样列链接 | GET 同上 | `dataId` 或 `dataid`（`Search` 读 `p["dataId"]`：`71`）；可选 `success`（`75`） | 调用 `SampleData.Search(dataId, traceId, itemId, success, start, end, Q, p)`（`98`）；`start`=今天-30天、`end`=今天（`84-85`） | `dataId` 无效时按其它条件过滤：见实体 `Stardust.Data/Monitors/采样数据.Biz.cs:152-166` |
| SD-03 | 按 TraceId 查采样 | URL 带入（如新前端 Trace 组件） | GET 同上 | `traceId`（`73`） | 同上 `Search` 分支（`98`）；若 `PageSize==20` 改为 `500`（`78-81`） | TraceId 空则不走放大分页 |
| SD-04 | 从接口统计下钻明细 | TraceDayStat / TraceHourStat / TraceMinuteStat「明细」 | GET 同上 | `appId`、`itemId`；下钻另需 `dataId<0` 且 `appId>0`（`88-89`）；`kind`、`date`、`time`（`90-93`）；`success`（`75`）；`Q`（`95`） | 当 `dataId < 0 && appId > 0` 时 `SampleData.Search(appId, itemId, success, kind, time, Q, p)`（`96`），按 `TraceData.SearchSql` 限定 `DataId` 并分表（`采样数据.Biz.cs:210-226`） | `time.Year < 2000` 时用 `date` 代替 `time`（`93-94`） |
| SD-05 | 列表默认排序 | 打开列表未指定排序 | GET 同上 | — | `Sort` 为空时 `OrderBy = SampleData._.Id.Desc()`（`82`） | — |
| SD-06 | 带 `appId` 时隐藏「应用」列 | URL 含 `appId>0` | GET 同上 | `appId` | `OnGetFields` 列表场景 `RemoveField("AppName")`（`56-57`） | — |
| SD-07 | 带 `itemId` 时隐藏跟踪项/操作名列 | URL 含 `itemId>0` | GET 同上 | `itemId` | `RemoveField("ItemName", "Name")`（`59-60`） | `ItemName` 是否默认出现在列表列集：未在 `SampleData` 实体 `.cs` 中定义，仅见移除逻辑 |
| SD-08 | 点击「应用」列 | 列表 AppName 链接 | GET `/Monitors/appDayStat?monitorId=…` | 行内 `AppId` | 进入应用日统计 | — |
| SD-09 | 点击「操作名」列 | 列表 Name 链接 | GET `/Monitors/traceDayStat?appId=…&itemId=…` | 行内 `AppId`、`ItemId` | 进入接口日统计 | `itemId>0` 时 Name 列已隐藏（SD-07） |
| SD-10 | 点击「追踪」列 | 列表 TraceId 链接 | GET `/trace?id=…` | 行内 `TraceId` | 打开全链路追踪页 | — |
| SD-11 | 查看单条详情 | 列表行 Detail（Cube 默认） | GET `/Monitors/SampleData/Detail/{key}` | 主键 | `Find`：先 `SampleData.FindByKeyForEdit(key)`（`105-106`）；若无则 `SampleData2.FindById` 拷贝到 `SampleData` 返回（`108-114`） | 两表均无则抛 `Data [{0}] not found.`（`116`） |
| SD-12 | 只读 CRUD 边界 | Cube 标准 | — | — | 无 `OnInsert`/`OnUpdate`/`Valid` 重写；继承只读控制器 | 新增/编辑/删除是否 UI 禁用：沿用 Cube 只读默认，未在本控制器显式设置 `PageSetting` |

## 4. 列表

### 搜索控件

视图目录 **`Stardust.Web/Areas/Monitors/Views/SampleData` 不存在**，无 `Index.cshtml`、无 `_List_Search.cshtml`、无 `_List_Toolbar_Custom.cshtml`；列表壳与搜索区沿用 **Cube 默认**。

下列为 **`Search` 实际读取的查询参数**（多由链入 URL 带入，**不等同**于页面上全部都有搜索框）：

| 参数 | 用途 | 证据 |
|------|------|------|
| `dataId` | 按 TraceData 关联查 | `SampleDataController.cs:71`、`98` |
| `traceId` | 按追踪标识查 | `73`、`98` |
| `appId` | 下钻与列裁剪 | `74`、`88-96`、`56-57` |
| `itemId` | 下钻过滤与列裁剪 | `74`、`96`、`59-60` |
| `success` | 成功/失败过滤 | `75`、`96`、`98` |
| `kind` | 下钻时间粒度（如 `hour`、`minute`；天统计链入未带 `kind`） | `90`、`96` |
| `date` | 下钻日期 | `91`、`93-94` |
| `time` | 下钻时刻 | `92-94`、`96` |
| `Q` | 关键字（下钻：`ClientId` 精确或 `Tag`/`Error` 包含；常规定义见 `采样数据.Biz.cs:161`、`218`） | `95`、`98` |

Cube 默认是否渲染关键字框 `Q`：未在源码确认（无本页 `_List_Search.cshtml`）。

### 列

静态构造移除列：`Id`、`DataId`、`ItemId`、`SpanId`、`ParentId`、`EndTime`、`End`（`SampleDataController.cs:19`）。`Tag` 插入在 `CreateIP` 前（`20`）。下列为实体字段及控制器配置的列表展示（默认列集 + 链接；**不含**已移除字段）。

| 列名（Header / DisplayName） | 字段 | 链接 | 证据 |
|------------------------------|------|------|------|
| 应用 | AppName | 是 → `/Monitors/appDayStat?monitorId={AppId}` | `22-27`；扩展属性 `采样数据.Biz.cs:78-79` |
| 操作名 | Name | 是 → `/Monitors/traceDayStat?appId={AppId}&itemId={ItemId}` | `36-41`；`Name` 来自 `TraceItem`（`采样数据.Biz.cs:71-72`） |
| 正常 | Success | 否 | `Stardust.Data/Monitors/采样数据.cs:52-58` |
| 开始时间 | StartTime | 否 | `采样数据.cs:60-66`（Unix 毫秒）；扩展 `Start` 为本地时间（`采样数据.Biz.cs:82-83`）列表是否用 `Start`：未在源码确认 |
| 耗时 | Cost | 否 | `采样数据.cs:76-82` |
| 数值 | Value | 否 | `采样数据.cs:84-90` |
| 实例 | ClientId | 否 | `采样数据.cs:92-98` |
| 追踪 | TraceId | 是，链接文案「追踪」→ `/trace?id={TraceId}` | `SampleDataController.cs:44-47`；字段定义 `采样数据.cs:100-106` |
| 数据标签 | Tag | 否 | `采样数据.cs:124-130` |
| 错误信息 | Error | 否 | `采样数据.cs:132-138` |
| 创建地址 | CreateIP | 否 | `采样数据.cs:140-147` |
| 创建时间 | CreateTime | 否 | `采样数据.cs:149-156` |

`appId>0` 时不展示 **应用** 列（SD-06）；`itemId>0` 时不展示 **ItemName**（若存在）与 **操作名** 列（SD-07）。

### 行操作

无自定义 `_List_Data.cshtml`；行操作为 Cube 默认（含 Detail 等）：未在本 Area 视图目录覆盖，未在源码确认具体按钮文案。

### 工具栏

无 `_List_Toolbar_Custom.cshtml`；本控制器未在 `Search` 内改 `PageSetting`。

### 图表

无。本控制器未设置 `ViewBag.Charts` / `ViewBag.Charts2`。

## 5. 表单与副作用

视图目录无 `_Form_*.cshtml`。控制器无 `OnInsert` / `OnUpdate` / `Valid` 重写。

详情加载时 `Find` 可能从 **SampleData2** 备份表拷贝字段到 `SampleData` 展示（`SampleDataController.cs:108-114`），不写入 SampleData 主表。

实体层：`Valid` 截断 `TraceId`/`Tag`/`Error` 长度并计算 `Cost`（`采样数据.Biz.cs:44-62`）；分表策略 `TimeShardPolicy`（`19-27`）。上述为数据层规则，非本 MVC 页用户触发表单保存。

**无特殊副作用**（相对标准 Cube 只读详情）；页面侧重列表下钻与外链。

## 6. 接口一览

无命名 **自定义** `public ActionResult` / 具名 Action 方法；均为 `ReadOnlyEntityController<SampleData>` / Cube 标准端点，`Search` / `OnGetFields` / `Find` 重写如下：

| 类型 | 说明 |
|------|------|
| Index / GetPage | GET `/Monitors/SampleData`（及 API `/api/Monitors/SampleData`），`Search`（`69-99`） |
| Detail / Get | GET `/Monitors/SampleData/Detail/{id}`（及 API `/api/Monitors/SampleData/{id}`），`Find`（`101-117`） |
| Meta | GET `/api/Monitors/SampleData/meta`（基类 `ReadOnlyEntityController`，本控制器未重写） |

鉴权：列表/详情沿用 `[EntityAuthorize(PermissionFlags.Detail)]`（基类 Index/Detail）；未在源码确认 Monitors 区域额外限制。

## 7. WebApi 差异

| 项 | MVC | WebApi |
|----|-----|--------|
| 基类 | `ReadOnlyEntityController<SampleData>`（`SampleDataController.cs:14`） | `WebReadOnlyEntityController<SampleData>`（`Stardust.WebApi/Areas/Monitors/Controllers/SampleDataController.cs:15`） |
| `ListFields` 链接（应用/操作名/追踪） | 与 WebApi 相同 | `17-48`，与 MVC `16-47` 一致 |
| `Search` / `Find` / `OnGetFields`（本控制器内逻辑） | 与 WebApi 相同 | `51-118`，与 MVC `50-117` 一致 |
| 导航与列裁剪（基类） | 本控制器 **未** 继承 `WebEntityCompat`；仅 `OnGetFields` 内按 `appId`/`itemId` 裁剪 | `WebReadOnlyEntityController` 在 `appId>0` 时 `NavView=_App_Nav`、`EnableNavbar=false`（`Stardust.WebApi/Areas/WebEntityController.cs:41-76`）；列表另 `TrimFields` 移除 `ProjectName`、`AppName`、`Category`（`94-109`），与 MVC 仅移除 `AppName` 相比 **多裁** `ProjectName`、`Category` |

**无** WebApi 缺失的命名自定义 Action（两边均无 Trace/AppMeter 式自定义 Action）。差异在 **基类** 带来的 Meta 导航与列表字段裁剪，不在 `SampleDataController` 方法体。

备注：WebApi 文件路径在 `Stardust.WebApi/...`，`namespace` 仍为 `Stardust.Web.Areas.Monitors.Controllers`（WebApi 文件 `10` 行）。

### 2026-11-04 WebApi 补齐记录

- 复核：MVC 与 WebApi 逐行 diff。`Search`（dataId/traceId 放大 500、appId+itemId+kind/time 分表下钻、success/Q、默认 30 天窗口）与 `Find`（SampleData2 回填）逻辑一致**无需修改**；唯一差异是「追踪」列文案 MVC 改为 `df.GetValue` 本地化，属纯展示。
- 本控制器是新控制台 `/trace/:traceId`（F14）的取数通道（GET `/api/Monitors/SampleData?traceId=`），已在线上使用。

## 8. 新前端必须保留

- [ ] 不进主菜单（`Menu(0,false)`），从 TraceData 采样列与 TraceDayStat / TraceHourStat / TraceMinuteStat「明细」进入
- [ ] TraceData：`/Monitors/SampleData?dataid={id}`，以及 `success=1` / `success=0` 分流
- [ ] TraceDayStat 明细：`appId`、`itemId`、`date`（日格式）
- [ ] TraceHourStat 明细：`appId`、`itemId`、`kind=hour`、`time`（含源码双 `&&` 兼容）
- [ ] TraceMinuteStat 明细：`appId`、`itemId`、`kind=minute`、`time`
- [ ] 列表列与链接：应用→`appDayStat`、操作名→`traceDayStat`、追踪→`/trace?id=`
- [ ] `appId>0` 隐藏应用列；`itemId>0` 隐藏操作名列（及 ItemName 若存在）
- [ ] `traceId` 查询时默认分页从 20 提升到 500
- [ ] 无排序时 Id 降序；常规定义近 30 天窗口；下钻走 `appId`+`TraceData.SearchSql` 分表逻辑
- [ ] 详情 `Find` 支持 SampleData2 回填
- [ ] 只读语义，无本页新增/编辑业务
- [ ] 无列表图表

## 9. 证据

- `Stardust.Web/Areas/Monitors/Controllers/SampleDataController.cs`
- `Stardust.WebApi/Areas/Monitors/Controllers/SampleDataController.cs`
- `Stardust.Web/Areas/Monitors/Views/TraceData/_List_Data.cshtml`
- `Stardust.Web/Areas/Monitors/Views/TraceDayStat/_List_Data.cshtml`
- `Stardust.Web/Areas/Monitors/Views/TraceHourStat/_List_Data.cshtml`
- `Stardust.Web/Areas/Monitors/Views/TraceMinuteStat/_List_Data.cshtml`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`（已读，无本页链接）
- `Stardust.Data/Monitors/采样数据.cs`
- `Stardust.Data/Monitors/采样数据.Biz.cs`
- `Stardust.WebApi/Areas/WebEntityController.cs`（WebApi 基类差异）
- `Cube/NewLife.Cube/Common/ReadOnlyEntityController.cs`（标准 Index/Detail/Meta）

（已确认 **`Stardust.Web/Areas/Monitors/Views/SampleData` 目录不存在**，无 `.cshtml` 可读。）
