# 采样数据2（Monitors/SampleData2）

> 块：监控调用链
> MVC：`Stardust.Web/Areas/Monitors/Controllers/SampleData2Controller.cs`
> WebApi：`Stardust.WebApi/Areas/Monitors/Controllers/SampleData2Controller.cs`
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

`[Menu(0, false)]`（`Stardust.Web/Areas/Monitors/Controllers/SampleData2Controller.cs:10`）——不进系统菜单。类注释为「采样备份，用于链路分析与异常追踪」（`9`）。

浏览 **SampleData2** 备份表中的 Span 级采样行（与主表 `SampleData` 字段结构相近），按 **TraceId** 或关键字筛选，列表中可跳到全链路追踪页 `/trace`。数据可由 `TraceController` 查询链路时调用 `SampleData2.Backup` 写入（`Stardust.Web/Controllers/TraceController.cs:271-278`），本控制器 **未** 提供写入 UI。继承 `ReadOnlyEntityController<SampleData2>`（`12`），无本控制器内增删改钩子。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 |
|------|----------|
| 列表 | `/Monitors/SampleData2`（Cube 标准 Index；查询参数见 §4） |
| 详情 | `/Monitors/SampleData2/Detail/{Id}`（Cube 只读详情；本控制器 **未** 重写 `Find`） |

### 谁链进来

| 来源 | 文案 | URL 模板 | 证据 |
|------|------|----------|------|
| 全仓库 `.cshtml` | — | **无**指向 `/Monitors/SampleData2` 的链接 | 已对 `Stardust.Web` 下全部 `.cshtml` 检索 `SampleData2`，无匹配 |
| `_App_Nav.cshtml` | — | 未链到本页 | `Stardust.Web/Views/Shared` 下无 `SampleData2` 引用 |
| `_Node_Nav.cshtml` | — | 未在源码确认是否含本页链接；Shared 检索无 `SampleData2` | 同上 |
| `_Project_Nav.cshtml` | — | 未在源码确认是否含本页链接；Shared 检索无 `SampleData2` | 同上 |
| TraceData / TraceDayStat / TraceHourStat / TraceMinuteStat | — | 链到 **`/Monitors/SampleData`**，非本控制器 | 见 `Doc/MVC功能真源/监控调用链/SampleData.md` §2 |

用户需 **直接输入 URL** 或由文档/书签进入；与 `SampleData` 不同，监控统计与 TraceData 下钻 **不** 打开本页。

### 本页链出去

| 入口 | 文案 | 目标 URL | 证据 |
|------|------|----------|------|
| 列表列 | 追踪（字段 `trace`，绑定 `TraceId`） | `/trace?id={TraceId}` | `SampleData2Controller.cs:19-22` |

本页 **无**「应用→appDayStat」「操作名→traceDayStat」列链接（`SampleData` 有，见 §与 SampleData 的差别）。

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| SD2-01 | 打开采样数据2列表 | 直接 URL | GET `/Monitors/SampleData2`（Cube Index / GetPage） | — | 渲染 Cube 默认列表（无本控制器视图目录）；数据来自 `Search` | 未登录等 Cube 全局鉴权：未在源码确认 |
| SD2-02 | 按 TraceId 查备份采样 | URL 或列表刷新 | GET 同上 | `traceId`（`Search` 读 `p["traceId"]`：`30`） | 调用 `SampleData2.Search(traceId, p["Q"], p)`（`39`）；实体按 `TraceId` 精确匹配（`Stardust.Data/Monitors/采样数据2.Biz.cs:99`） | `traceId` 空则不过滤 TraceId |
| SD2-03 | 指定 TraceId 时放大分页 | 同 SD2-02 且 `traceId` 非空 | GET 同上 | `traceId`；分页 | 若 `PageSize==20` 则改为 `500`（`33-36`） | `traceId` 空则不改动 PageSize |
| SD2-04 | 关键字搜索 | Cube 默认 `Q`（若渲染）或 URL | GET 同上 | `Q`（`39`） | 实体 `Search`：`Name`、`SpanId`、`ParentId`、`Tag`、`Error`、`CreateIP` 包含匹配（`采样数据2.Biz.cs:100`） | — |
| SD2-05 | 列表默认排序 | 打开列表未指定排序 | GET 同上 | — | `Sort` 为空时 `OrderBy = SampleData2._.Id.Desc()`（`37`） | — |
| SD2-06 | 点击「追踪」列 | 列表 trace 链接 | GET `/trace?id=…` | 行内 `TraceId` | 打开全链路追踪页 | — |
| SD2-07 | 查看单条详情 | 列表行 Detail（Cube 默认） | GET `/Monitors/SampleData2/Detail/{key}` | 主键 | 基类 `Find`，查 **SampleData2** 表；**无** `SampleData`↔`SampleData2` 互填逻辑 | 记录不存在时 Cube 默认错误：未在本控制器重写 |
| SD2-08 | 只读 CRUD 边界 | Cube 标准 | — | — | 无 `OnInsert` / `OnUpdate` / `Valid` / `OnGetFields` / `Find` 重写 | 新增/编辑/删除是否 UI 禁用：沿用 Cube 只读默认 |

## 4. 列表

### 搜索控件

视图目录 **`Stardust.Web/Areas/Monitors/Views/SampleData2` 不存在**（目录下 **0** 个 `.cshtml`），无 `Index.cshtml`、无 `_List_Search.cshtml`、无 `_List_Toolbar_Custom.cshtml`；列表壳与搜索区沿用 **Cube 默认**。

下列为 **`Search` 实际读取的查询参数**（不等同于页面上全部都有搜索框）：

| 参数 | 用途 | 证据 |
|------|------|------|
| `traceId` | 按追踪标识查 | `SampleData2Controller.cs:30`、`39` |
| `Q` | 关键字 | `39`；匹配字段见 `采样数据2.Biz.cs:100` |

本控制器 **不** 读取 `dataId`、`appId`、`itemId`、`success`、`kind`、`date`、`time`（与 `SampleDataController.Search` 对比见 §与 SampleData 的差别）。实体另有 `Search(traceId, success, start, end, key, page)`（`采样数据2.cs:265-275`），**本 MVC 未调用**。

Cube 默认是否渲染关键字框 `Q`：未在源码确认（无本页 `_List_Search.cshtml`）。

### 列

静态构造：`ListFields.RemoveField("ID")`（`16`）、`RemoveField("DataId")`（`17`）。新增列表字段 `trace` 绑定 `TraceId`（`19-22`）。**未** 像 `SampleData` 那样移除 `ItemId`、`SpanId`、`ParentId`、`EndTime`、`End`，**未** 调整 `Tag` 列顺序，**未** 配置应用/操作名列链接。

下列为实体字段在移除 `Id`、`DataId` 后仍可能出现在 Cube 默认列表中的项（DisplayName 来自 `Stardust.Data/Monitors/采样数据2.cs`；是否全部展示取决于 Cube 默认列集，未在本 Area 视图覆盖）：

| 列名（Header / DisplayName） | 字段 | 链接 | 证据 |
|------------------------------|------|------|------|
| 应用 | AppId | 否 | `采样数据2.cs:41-47` |
| 跟踪项 | ItemId | 否 | `采样数据2.cs:49-55` |
| 操作名 | Name | 否 | `采样数据2.cs:57-63`（Master） |
| 正常 | Success | 否 | `采样数据2.cs:65-71` |
| 开始时间 | StartTime | 否 | `采样数据2.cs:73-79` |
| 结束时间 | EndTime | 否 | `采样数据2.cs:81-87` |
| 耗时 | Cost | 否 | `采样数据2.cs:89-95` |
| 数值 | Value | 否 | `采样数据2.cs:97-103` |
| 实例 | ClientId | 否 | `采样数据2.cs:105-111` |
| 追踪 | TraceId（列表字段名 `trace`） | 是，链接文案「追踪」→ `/trace?id={TraceId}` | `SampleData2Controller.cs:19-22`；字段 `采样数据2.cs:113-119` |
| 唯一标识 | SpanId | 否 | `采样数据2.cs:121-127` |
| 父级标识 | ParentId | 否 | `采样数据2.cs:129-135` |
| 数据标签 | Tag | 否 | `采样数据2.cs:137-143` |
| 错误信息 | Error | 否 | `采样数据2.cs:145-151` |
| 创建者 | CreateUser | 否 | `采样数据2.cs:153-160` |
| 创建者 | CreateUserID | 否 | `采样数据2.cs:162-169` |
| 创建地址 | CreateIP | 否 | `采样数据2.cs:171-178` |
| 创建时间 | CreateTime | 否 | `采样数据2.cs:180-187` |

扩展属性 `AppName`（`采样数据2.Biz.cs:54-55`）、`Start` / `End`（`57-63`）未在控制器 `ListFields` 中显式加入；是否出现在列表：未在源码确认。

### 行操作

无自定义 `_List_Data.cshtml`；行操作为 Cube 默认（含 Detail）：未在本 Area 视图目录覆盖，未在源码确认具体按钮文案。

### 工具栏

无 `_List_Toolbar_Custom.cshtml`；本控制器未在 `Search` 内改 `PageSetting`。

### 图表

无。本控制器未设置 `ViewBag.Charts` / `ViewBag.Charts2`。

## 5. 表单与副作用

视图目录无 `_Form_*.cshtml`。控制器无 `OnInsert` / `OnUpdate` / `Valid` 重写。

**无特殊副作用**（相对标准 Cube 只读详情）。备份写入发生在 `TraceController` 与 `SampleData2.Backup`（`采样数据2.Biz.cs:123-149`），非本页用户保存表单。

实体层：`Valid` 截断 `TraceId` / `Tag` / `Error` 长度（`采样数据2.Biz.cs:34-41`）；`TimeInterceptor`、`IPInterceptor`（`23-24`）。

## 6. 接口一览

无命名 **自定义** `public ActionResult` / 具名 Action 方法；均为 `ReadOnlyEntityController<SampleData2>` / Cube 标准端点，仅 `Search` 重写（`28-40`）：

| 类型 | 说明 |
|------|------|
| Index / GetPage | GET `/Monitors/SampleData2`（及 API `/api/Monitors/SampleData2`），`Search`（`28-40`） |
| Detail / Get | GET `/Monitors/SampleData2/Detail/{id}`（及 API `/api/Monitors/SampleData2/{id}`），基类 `Find` |
| Meta | GET `/api/Monitors/SampleData2/meta`（基类；测试见 `Stardust.WebApiTests/Areas/MonitorsTests.cs:25`） |

鉴权：列表/详情沿用 `[EntityAuthorize(PermissionFlags.Detail)]`（基类 Index/Detail）；未在源码确认 Monitors 区域额外限制。

## 7. WebApi 差异

| 项 | MVC | WebApi |
|----|-----|--------|
| 基类 | `ReadOnlyEntityController<SampleData2>`（`SampleData2Controller.cs:12`） | `WebReadOnlyEntityController<SampleData2>`（`Stardust.WebApi/Areas/Monitors/Controllers/SampleData2Controller.cs:13`） |
| `ListFields`（移除 Id/DataId、trace 列链接） | `16-22` | `17-23`，与 MVC 一致 |
| `Search`（traceId、PageSize 500、Id 降序、`SampleData2.Search(traceId,Q,p)`） | `28-40` | `29-41`，与 MVC 一致 |
| 导航与列表字段裁剪（基类） | 本控制器 **未** 继承 `WebEntityCompat`；**无** `OnGetFields` | `WebReadOnlyEntityController` 在 `appId>0` 时 `NavView=_App_Nav`、`EnableNavbar=false`（`Stardust.WebApi/Areas/WebEntityController.cs:41-76`）；列表另 `TrimFields` 移除 `ProjectName`、`AppName`、`Category`（`94-109`）——本页 `Search` 不读 `appId`，仅当 URL 带 `appId>0` 时可能生效 |

**无** WebApi 缺失的命名自定义 Action（两边均无 Trace/AppMeter 式自定义 Action）。差异在 **基类** 带来的 Meta 导航与条件性列表字段裁剪，不在 `SampleData2Controller` 方法体。

备注：WebApi 文件 `namespace` 仍为 `Stardust.Web.Areas.Monitors.Controllers`（`Stardust.WebApi/Areas/Monitors/Controllers/SampleData2Controller.cs:8`）。

## 与 SampleData 的差别

| 维度 | SampleData（`SampleDataController.cs`） | SampleData2（本控制器） |
|------|----------------------------------------|-------------------------|
| 数据表 / 用途 | 主表采样，分表策略见 `采样数据.Biz.cs` | 备份表 `SampleData2`，注释「采样备份」（`SampleData2Controller.cs:9`） |
| 菜单 | `[Menu(0,false)]`（`SampleDataController.cs:12`） | 同（`10`） |
| 外链入口 | TraceData 采样列、TraceDayStat/Hour/Minute「明细」→ `/Monitors/SampleData` | **无** `.cshtml` 链入本列表 URL |
| `Search` 参数 | `dataId`、`traceId`、`appId`、`itemId`、`success`、`kind`、`date`、`time`、`Q`；近 30 天窗口；下钻 `TraceData.SearchSql`（`69-98`） | 仅 `traceId`、`Q`（`30`、`39`） |
| 列表列移除 | `Id`、`DataId`、`ItemId`、`SpanId`、`ParentId`、`EndTime`、`End`（`18`） | 仅 `ID`、`DataId`（`16-17`） |
| 列表列链接 | 应用→`appDayStat`、操作名→`traceDayStat`、追踪→`/trace`（`21-47`） | **仅** 追踪→`/trace`（`19-22`）；**无** AppName/Name 链接 |
| `Tag` 列 | 插入在 `CreateIP` 前（`19`） | 未配置 |
| `OnGetFields` | `appId>0` 隐藏应用列；`itemId>0` 隐藏 ItemName/Name（`50-60`） | **无** |
| `Find` | 主表找不到时从 `SampleData2` 拷贝到 `SampleData` 展示（`101-117`） | **无** 重写；详情只查 SampleData2 |
| 与 Trace 页关系 | 列表链出 `/trace`；详情可被 SampleData 借用备份行 | 列表链出 `/trace`；`TraceController` 主库空时读 SampleData2、并可 `Backup`（`TraceController.cs:243-278`） |
| WebApi 控制器逻辑 | `Search`/`Find`/`OnGetFields` 与 MVC 对齐 | `Search`/`ListFields` 与 MVC 对齐；均无 `Find`/`OnGetFields` |

### 2026-11-04 WebApi 补齐记录

- 复核：MVC 与 WebApi 逐行 diff，仅基类差异；`Search`（traceId 放大 500、Q、Id 降序）逻辑一致，**无需修改**。备份写入仍由调用链查询侧（MVC 根 TraceController → 现已同步移植到 WebApi 根 `TraceController.Graph` 的 Search）承担。

## 8. 新前端必须保留

- [ ] 不进主菜单（`Menu(0,false)`），无 TraceData/统计页默认下钻（与 SampleData 分流）
- [ ] 列表 URL `/Monitors/SampleData2`；查询 `traceId`、`Q`
- [ ] `traceId` 非空且 `PageSize==20` 时提升到 500
- [ ] 无排序时 Id 降序
- [ ] 列表列：隐藏 Id、DataId；追踪列文案「追踪」→ `/trace?id=`
- [ ] **不** 要求 appDayStat/traceDayStat 列链接（除非产品另行决定对齐 SampleData）
- [ ] 详情只读，**无** SampleData 互填；主键查 SampleData2
- [ ] 备份写入仍由 Trace 查询链路侧 `Backup` 承担，非本页表单
- [ ] 无列表图表

## 9. 证据

- `Stardust.Web/Areas/Monitors/Controllers/SampleData2Controller.cs`
- `Stardust.WebApi/Areas/Monitors/Controllers/SampleData2Controller.cs`
- `Stardust.Web/Areas/Monitors/Controllers/SampleDataController.cs`（对照 SampleData）
- `Stardust.Data/Monitors/采样数据2.cs`
- `Stardust.Data/Monitors/采样数据2.Biz.cs`
- `Stardust.Web/Controllers/TraceController.cs`（Backup / 读备份）
- `Stardust.WebApi/Areas/WebEntityController.cs`（WebApi 基类差异）
- `Stardust.WebApiTests/Areas/MonitorsTests.cs`（meta 路径）
- `Doc/MVC功能真源/监控调用链/SampleData.md`（SampleData 入口对照）

（已确认 **`Stardust.Web/Areas/Monitors/Views/SampleData2` 目录不存在**，无 `.cshtml` 可读。）
