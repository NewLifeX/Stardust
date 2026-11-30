# 告警历史（Monitors/AlarmHistory）

> 块：监控调用链
> MVC：`Stardust.Web/Areas/Monitors/Controllers/AlarmHistoryController.cs`
> WebApi：`Stardust.WebApi/Areas/Monitors/Controllers/AlarmHistoryController.cs`
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(0, false)]`（`AlarmHistoryController.cs:9`，第二个参数为 `false`，不进监控中心侧栏菜单）；区域为「监控中心」`MonitorsArea`（`AlarmHistoryController.cs:10`；`MonitorsArea.cs:9-10`）。

类注释：记录告警触发历史和处理情况，按告警组和时间检索（`AlarmHistoryController.cs:8`）。本页是只读列表，展示每条告警通知的执行记录（名称、告警组、渠道类别、操作、是否成功、内容、错误、创建者、创建时间）。数据表配置为仅插入（`告警历史.Biz.cs:16`），用户不能通过本 MVC 页新增或修改历史行。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Monitors/AlarmHistory` | Cube 默认 `Index`；本控制器无自定义 `Index`（`AlarmHistoryController.cs:11`） |
| 列表（按告警组过滤） | `/Monitors/AlarmHistory?groupId={groupId}` | `AlarmHistoryController.cs:18-23`；上游见下表 |
| 查看单行 | `/Monitors/AlarmHistory/Detail?id={id}` | Cube 默认 `Detail`；本控制器无重载 |
| 页面元数据 | `/Monitors/AlarmHistory/GetPage` | Cube 基类 `ReadOnlyEntityController` |
| 字段元数据 | `/Monitors/AlarmHistory/GetFields?kind={kind}` | 同上 |

视图目录 `Stardust.Web/Areas/Monitors/Views/AlarmHistory/` **不存在**（无 `Index.cshtml`、无 `_List_Search.cshtml`、无 `_List_Toolbar_Custom.cshtml`、无 `_Form_*.cshtml`），列表与详情 UI 为 Cube 默认 `List` / `Detail` 视图。

### 谁链进来

| 来源 | 列/文案 | URL | 文件:行号 |
|------|---------|-----|-----------|
| 告警组列表 | 「告警历史」 | `/Monitors/AlarmHistory?groupId={Id}`（`{Id}` 为告警组主键） | `Stardust.Web/Areas/Monitors/Controllers/AlarmGroupController.cs:27-30` |
| 报警记录列表 | 「告警历史」 | `/Monitors/AlarmHistory?groupId={GroupId}`（`{GroupId}` 为报警记录所属告警组） | `Stardust.Web/Areas/Monitors/Controllers/AlarmRecordController.cs:18-21` |

间接路径：监控侧栏「告警组」→ 告警组列表「告警历史」→ 本页（`AlarmGroupController.cs:12` 为 `[Menu(20)]`）；或侧栏「报警记录」→ 报警记录列表「告警历史」→ 本页（`AlarmRecordController.cs:9` 为 `[Menu(15, true, Icon = "fa-bell")]`）。

**三条共享导航未链到本页**

| 导航文件 | 是否含 `AlarmHistory` 或「告警历史」链到本页 | 文件:行号 |
|----------|---------------------------------------------|-----------|
| `_App_Nav.cshtml` | 否（监控相关为「监控中心」「监控大屏」，约 `83-87`） | `Stardust.Web/Views/Shared/_App_Nav.cshtml` |
| `_Node_Nav.cshtml` | 否（无 Monitors/AlarmHistory） | `Stardust.Web/Views/Shared/_Node_Nav.cshtml` |
| `_Project_Nav.cshtml` | 否（监控为 `/Monitors/AppTracer?projectId=`，约 `22`） | `Stardust.Web/Views/Shared/_Project_Nav.cshtml` |

Registry / Monitors 菜单：`[Menu(0, false)]` 不展示本控制器菜单项（`AlarmHistoryController.cs:9`）。

### 本页链出去

本控制器无静态构造函数、无 `ListFields.AddListField` 链接列或工具栏 URL（`AlarmHistoryController.cs:11-25`）。列表行内跳转、双击进详情等行为依赖 Cube 默认：**未在源码确认**（本页无自定义列表 cshtml）。

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| H01 | 从告警组列表打开某组的告警历史 | 告警组列表列「告警历史」 | GET `/Monitors/AlarmHistory?groupId={groupId}` | `groupId`（告警组 `AlarmGroup.Id`） | `Search` 读取 `groupId`、`dtStart`、`dtEnd`、`Q` 并调用 `AlarmHistory.Search`（`AlarmHistoryController.cs:16-23`）；`groupId >= 0` 时按组过滤（`告警历史.Biz.cs:106`） | 需 Cube 实体 `[EntityAuthorize(PermissionFlags.Detail)]` 访问 `Index`；鉴权失败表现：**未在源码确认** |
| H02 | 从报警记录列表打开同组告警历史 | 报警记录列表列「告警历史」 | GET `/Monitors/AlarmHistory?groupId={GroupId}` | `groupId`（`AlarmRecord.GroupId`） | 同 H01 | 同 H01 |
| H03 | 直接打开告警历史列表（无组过滤） | 地址栏、书签或新前端 `GET /Monitors/AlarmHistory` | GET `/Monitors/AlarmHistory` | 无 `groupId` 或 `groupId` 解析为 `< 0`（`AlarmHistoryController.cs:18`） | `groupId < 0` 时不加 `GroupId` 条件（`告警历史.Biz.cs:106`），仍按 `Id` 雪花时间区间与可选关键字过滤 | 同 H01；全表数据量性能：**未在源码确认** |
| H04 | 分页浏览列表 | Cube 默认分页控件 | GET `/Monitors/AlarmHistory`（刷新） | Cube 分页参数（经 `Pager`） | `Index` → `SearchData` → 重写 `Search`（`AlarmHistoryController.cs:16-23`） | 标准 Cube 行为 |
| H05 | 查看单条历史详情 | Cube 默认详情入口（链接或双击，具体控件：**未在源码确认**） | GET `/Monitors/AlarmHistory/Detail?id={id}` | `id`（`AlarmHistory.Id`，雪花时间主键） | 加载实体并渲染 Cube 默认 `Detail` 视图 | 数据不存在时基类抛异常；只读页无编辑提交 |
| H06 | 获取页面与字段元数据 | 前端或调试 | GET `/Monitors/AlarmHistory/GetPage`；GET `/Monitors/AlarmHistory/GetFields` | `GetFields` 需 `kind` | 返回列表/详情/搜索字段描述与页面设置 | MVC 侧基类 `GetPage` 常为 `[AllowAnonymous]`：**未在本控制器重载确认** |
| H07 | 标准只读实体能力（无本控制器自定义 Action） | Cube 工具栏 / 基类 | `Index`；`Detail`；`GetPage`；`GetFields`；导出 `ExportXml` / `ExportJson` / `ExportExcel` / `ExportExcelTemplate` / `ExportCsv` / `ExportZip`；WebApi `GET /api/Monitors/AlarmHistory` 等 | 随动作而异 | `ReadOnlyEntityController` 设置只读，无 `Insert` / `Update` / `Delete` 业务入口；列表列见 §4 | 本页无 `_List_Toolbar_*`；导出是否在 UI 暴露：**未在源码确认** |

`Search` 附加语义（无对应 cshtml 搜索区时仍可通过 URL 或 Cube 默认查询串生效）：`dtStart` / `dtEnd` 映射为雪花 `Id` 时间区间（`AlarmHistoryController.cs:20-21`、`告警历史.Biz.cs:107`）；`Q` 关键字匹配 `Name`、`Category`、`Action`、`Content`、`Creator`（`告警历史.Biz.cs:108`）。控制器**未**使用实体另一重载 `Search(..., Boolean? success, ...)`（`告警历史.cs:163-173`）。

本控制器无 `OnInsert` / `OnUpdate` / `Valid` 重写；无自定义 public Action。

## 4. 列表

### 搜索控件（以 cshtml 为准）

无。视图目录 `Stardust.Web/Areas/Monitors/Views/AlarmHistory/` 不存在，**未在页面上画出**告警组、日期区间、关键字等搜索控件。

URL 查询参数（非搜索区控件，可由上游或手工地址栏带入）：

| 参数 | 作用 | 文件:行号 |
|------|------|-----------|
| `groupId` | `groupId >= 0` 时 `GroupId == groupId` | `AlarmHistoryController.cs:18`、`告警历史.Biz.cs:106` |
| `dtStart` | 雪花 `Id` 区间起点 | `AlarmHistoryController.cs:20`、`告警历史.Biz.cs:107` |
| `dtEnd` | 雪花 `Id` 区间终点 | `AlarmHistoryController.cs:21`、`告警历史.Biz.cs:107` |
| `Q` | 关键字 OR 匹配多字段 | `AlarmHistoryController.cs:23`、`告警历史.Biz.cs:108` |

基类 `ReadOnlyEntityController` 的 `Search` 还可能支持其它通用查询键，但本页无 cshtml 控件对应：**不记为用户可见搜索项**。

### 列

本控制器未调用 `ListFields.RemoveField` / `AddListField`（`AlarmHistoryController.cs:11-25`）。实体字段及 `[DisplayName]` 如下（默认参与 Cube 列表元数据）：

| 表头（DisplayName） | 字段名 | 说明 |
|---------------------|--------|------|
| 编号 | Id | 雪花时间主键（`告警历史.cs:27-31`） |
| 名称 | Name | `Master = true`（`告警历史.cs:35-39`） |
| 告警组 | GroupId | （`告警历史.cs:43-47`） |
| 类别 | Category | 钉钉、企业微信（`告警历史.cs:51-55`） |
| 操作 | Action | （`告警历史.cs:59-63`） |
| 成功 | Success | Boolean（`告警历史.cs:67-71`） |
| 内容 | Content | （`告警历史.cs:75-79`） |
| 错误 | Error | （`告警历史.cs:83-87`） |
| 创建者 | Creator | 服务端节点；`Category("扩展")`（`告警历史.cs:91-96`） |
| 创建时间 | CreateTime | `Category("扩展")`（`告警历史.cs:100-105`） |

列在页面上的**完整顺序**、扩展字段是否默认隐藏：依赖 Cube `GetPage` / 默认列表视图，本页无自定义列表 cshtml，**未在源码确认**。

### 行操作

无 `_List_Data_Action.cshtml` 或行内自定义按钮；除 Cube 默认行为外无额外行操作配置。

### 工具栏

无 `_List_Toolbar_Custom.cshtml`、无 `_List_Toolbar_Batch.cshtml`。是否显示 Cube 默认导出等只读工具栏：**未在源码确认**。

### 图表

无。本控制器未注册 `ChartFields` 或自定义图表 Action。

## 5. 表单与副作用

无 `_Form_*.cshtml`；控制器未重写 `OnInsert` / `OnUpdate` / `Valid`。

只读控制器：用户不能通过本 MVC 页保存 `AlarmHistory` 记录。历史数据由告警发送等业务写入（如 `Stardust.Data/RobotHelper.cs` 构造 `AlarmHistory` 并插入），**非本页用户操作**。

实体 `AlarmHistory.Valid` 在插入/更新时截断超长 `Content`、`Error`（`告警历史.Biz.cs:37-41`）；表级 `InsertOnly = true`（`告警历史.Biz.cs:16`）。对本只读列表页用户无表单提交副作用。

## 6. 接口一览

| 接口 | 说明 | 权限 | 返回 |
|------|------|------|------|
| 标准 Cube 只读列表 | MVC `Index`；WebApi `GET /api/Monitors/AlarmHistory` | `[EntityAuthorize(PermissionFlags.Detail)]`（MVC Index，基类约定） | 分页数据 + 列表字段 |
| 标准查看 | MVC `Detail` | 同上 Detail 权限 | 详情视图 / JSON |
| 元数据 | `GetPage`、`GetFields`；WebApi `GET .../meta`（测试见 `Stardust.WebApiTests/Areas/MonitorsTests.cs:20`） | 见基类 | JSON 字段与页面设置 |
| 导出 | 基类 `ExportXml`、`ExportJson`、`ExportExcel`、`ExportExcelTemplate`、`ExportCsv`、`ExportZip` | 未在本控制器重载 | 文件下载 |

**本控制器无自定义 public Action**（除继承基类外，仅重写 `protected Search`）。

## 7. WebApi 差异

MVC 与 WebApi 控制器除基类类型外，`Search` 逻辑一致：

| 项 | MVC | WebApi |
|----|-----|--------|
| 基类 | `ReadOnlyEntityController<AlarmHistory>`（`AlarmHistoryController.cs:11`） | `WebReadOnlyEntityController<AlarmHistory>`（`Stardust.WebApi/Areas/Monitors/Controllers/AlarmHistoryController.cs:12`；定义于 `Stardust.WebApi/Areas/WebEntityController.cs:39`） |
| `[Menu(0, false)]` | 有（`AlarmHistoryController.cs:9`） | 有（`Stardust.WebApi/.../AlarmHistoryController.cs:10`） |
| `Search`（`groupId`、`dtStart`、`dtEnd`、`Q` → `AlarmHistory.Search`） | 有（`AlarmHistoryController.cs:16-23`） | 有（`Stardust.WebApi/.../AlarmHistoryController.cs:17-24`） |
| 静态 `ListFields` 定制 | 无 | 无 |

**自定义 Action 在 WebApi 均有对应**（本控制器无自定义 Action，**仅标准只读 CRUD / 元数据 / 导出**）。

### 2026-11-04 WebApi 补齐记录

- 复核：MVC 与 WebApi 逐行 diff，仅基类（`ReadOnlyEntityController` → `WebReadOnlyEntityController`）差异；`Search`（groupId/dtStart/dtEnd/Q）与只读边界一致，**无需修改**。

## 8. 新前端必须保留

- [ ] 不进侧栏菜单（等价 `[Menu(0, false)]`）
- [ ] 从告警组列表「告警历史」进入：`#/Monitors/AlarmHistory?groupId={AlarmGroup.Id}`（与 MVC `/Monitors/AlarmHistory?groupId=` 语义一致）
- [ ] 从报警记录列表「告警历史」进入：`#/Monitors/AlarmHistory?groupId={AlarmRecord.GroupId}`
- [ ] 列表过滤：`groupId >= 0` 时仅展示该告警组历史；`groupId < 0` 或不传时不加组条件（与 `告警历史.Biz.cs:106` 一致）
- [ ] 时间过滤：`dtStart` / `dtEnd` 映射雪花 `Id` 区间（与 `告警历史.Biz.cs:107` 一致）
- [ ] 关键字：`Q` 匹配 Name、Category、Action、Content、Creator（与 `告警历史.Biz.cs:108` 一致）
- [ ] 列表列展示：Id、Name、GroupId、Category、Action、Success、Content、Error、Creator、CreateTime（DisplayName 与实体一致）
- [ ] 只读：无新增、编辑、删除（与 `InsertOnly` 及只读控制器一致）
- [ ] 支持查看单条详情（主键 `Id`）
- [ ] 三条应用 / 节点 / 项目导航不出现本页入口（与 MVC 一致）

## 9. 证据

- `Stardust.Web/Areas/Monitors/Controllers/AlarmHistoryController.cs`
- `Stardust.WebApi/Areas/Monitors/Controllers/AlarmHistoryController.cs`
- `Stardust.Web/Areas/Monitors/Controllers/AlarmGroupController.cs`
- `Stardust.Web/Areas/Monitors/Controllers/AlarmRecordController.cs`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Stardust.Web/Areas/Monitors/MonitorsArea.cs`
- `Stardust.Data/Monitors/告警历史.cs`
- `Stardust.Data/Monitors/告警历史.Biz.cs`
- `Stardust.WebApi/Areas/WebEntityController.cs`
- `Stardust.WebApiTests/Areas/MonitorsTests.cs`

（已确认 `Stardust.Web/Areas/Monitors/Views/AlarmHistory/` 目录不存在。）
