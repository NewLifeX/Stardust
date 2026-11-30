# 报警记录（Monitors/AlarmRecord）

> 块：监控调用链
> MVC：`Stardust.Web/Areas/Monitors/Controllers/AlarmRecordController.cs`
> WebApi：`Stardust.WebApi/Areas/Monitors/Controllers/AlarmRecordController.cs`
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(15, true, Icon = "fa-bell")]`（`Stardust.Web/Areas/Monitors/Controllers/AlarmRecordController.cs:9`），第二参数为 `true`，进系统菜单；区域为「监控中心」`MonitorsArea`（`Stardust.Web/Areas/Monitors/MonitorsArea.cs:9-10`）。控制器摘要为「报警记录。记录报警的开始、持续和恢复，统计报警持续时间」（`AlarmRecordController.cs:8`）。

用户在监控中心打开报警记录列表，按告警组、类别、状态、时间窗与关键字检索每条告警的生命周期（开始、结束、持续时间、通知次数、内容等）；可从列表进入同告警组的告警历史页。告警数据主要由监控侧业务写入，本页以查询与标准实体维护为主。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Monitors/AlarmRecord` | Cube 标准 `Index`；`[MonitorsArea]` 路由前缀 |
| 编辑 | `/Monitors/AlarmRecord/Edit?Id={Id}` | Cube 标准 `Edit` |
| 新增 | `/Monitors/AlarmRecord/Add` | Cube 标准 `Add`；列表已 `RemoveCreateField`，是否仍暴露「新增」入口未在 cshtml 确认 |
| 删除 | POST `/Monitors/AlarmRecord/Delete` | Cube 标准 `Delete` |

**无独立视图目录**：`Stardust.Web/Areas/Monitors/Views/AlarmRecord` **不存在**（仓库内无该目录）。无 `Index.cshtml`、无 `_List_Search.cshtml`、无 `_List_Toolbar_Custom.cshtml`、无 `_Form_*.cshtml`。列表与表单沿用 Cube 默认模板（包内 Razor，本仓库未包含）。

### 谁链进来

| 来源 | 页签/文案 | URL |
|------|-----------|-----|
| `_App_Nav.cshtml` | — | 未链到本页（已读全文 `:1-122`，无 `AlarmRecord`、无 `/Monitors/AlarmRecord`） |
| `_Node_Nav.cshtml` | — | 未链到本页（已读全文 `:1-69`，无 `AlarmRecord`、无 `/Monitors/AlarmRecord`） |
| `_Project_Nav.cshtml` | — | 未链到本页（已读全文 `:1-59`；「监控」链 `/Monitors/AppTracer?projectId=...`，`:22`，非本页） |
| 系统菜单 | 菜单项文案未在 `[Menu]` 中显式指定 | GET `/Monitors/AlarmRecord`；显示名取自控制器摘要「报警记录」（`AlarmRecordController.cs:8-9`） |
| 工作台 KPI 组件 | 「报警中」指标点击 | GET `/Monitors/AlarmRecord`（`Stardust.Web/Widgets/AlarmingWidget.cs:24`） |

### 本页链出去

| 入口 | 目标 |
|------|------|
| 列表列「告警历史」（挂在 `Creator` 列上的链接字段 `History`） | GET `/Monitors/AlarmHistory?groupId={GroupId}`（`AlarmRecordController.cs:18-22`） |

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| A01 | 打开报警记录列表 | 系统菜单（`[Menu(15, true)]`）或 KPI「报警中」 | GET `/Monitors/AlarmRecord` | 可选 Query 见 A02 | 渲染 Cube 默认列表 | 权限与登录态走 Cube 默认，未在源码确认 |
| A02 | 按条件分页查询列表 | 列表加载、分页、排序、Cube 搜索区提交（若有） | GET `/Monitors/AlarmRecord` | `groupId`、`category`、`status`、`dtStart`、`dtEnd`、`Q` 及分页排序参数 | `Search` 调用 `AlarmRecord.Search(groupId, category, status, start, end, p["Q"], p)`（`AlarmRecordController.cs:28-37`；实体查询 `Stardust.Data/Monitors/报警记录.Biz.cs:99-109`） | `groupId >= 0` 时按告警组过滤（`:103`）；`category` 非空等值（`:104`）；`status` 经 `(AlarmStatuses)p["status"].ToInt(-1)`（控制器 `:32`），实体侧 `status >= 0` 时按状态过滤（`:105`）；`dtStart`/`dtEnd` 经 `ToDateTime()` 后用于雪花 `Id.Between(start, end, ...)`（`:106`）；`Q` 非空时匹配 `Name`、`Category`、`Action`、`Content`、`Creator`（`:107`） |
| A03 | 查看/编辑单条报警记录 | 列表行标准编辑 | GET/POST `/Monitors/AlarmRecord/Edit` | `Id` 及表单字段 | 标准 Cube 更新；控制器无 `OnUpdate`/`Valid` 重写 | 实体 `Valid`：`Name` 为空抛 `ArgumentNullException`（`报警记录.Biz.cs:44`）；`Content` 超长截断（`:46-47`） |
| A04 | 删除单条报警记录 | 列表行标准删除 | POST `/Monitors/AlarmRecord/Delete` | `Id` | 标准 Cube 删除 | 未在源码确认权限与业务禁止删除规则 |
| A05 | 新增单条（若 UI 仍提供） | 标准 Add | GET/POST `/Monitors/AlarmRecord/Add` | 表单字段 | 标准 Cube 插入 | 列表已 `RemoveCreateField`（`AlarmRecordController.cs:15`）仅影响列表列展示，未禁用 Add Action；是否与业务预期一致未在 cshtml 确认 |
| A06 | 导出 Excel / 导出 Json / 分享页数据 | Cube 列表标准导出/分享 | 未在本控制器声明路径，走 Cube 框架约定 | 与 A02 相同查询参数 | WebApi 侧 `Search` 注释写明与列表、导出、分享共用（`Stardust.WebApi/Areas/Monitors/Controllers/AlarmRecordController.cs:26-27`）；MVC `Search` 注释为「高级搜索。按条件分页查询」（MVC `:25-27`）；具体 URL 与按钮文案未在 cshtml 确认 |
| A07 | 跳转同组告警历史 | 列表「告警历史」列 | GET `/Monitors/AlarmHistory` | `groupId` 取自行 `GroupId` | 打开告警历史只读列表（`AlarmHistoryController` 为 `ReadOnlyEntityController`，`Stardust.Web/Areas/Monitors/Controllers/AlarmHistoryController.cs:11`） | 目标页 `groupId` 无效时的表现未在源码确认 |

## 4. 列表

### 搜索控件（以 cshtml 为准）

**无**本控制器专属 `_List_Search.cshtml`（视图目录不存在）。列表页上可见的搜索控件**未在 cshtml 确认**。

`Search` 在服务端读取的 Query/表单参数（**不代表**页面上一定有对应控件）：`groupId`、`category`、`status`、`dtStart`、`dtEnd`、`Q`（`AlarmRecordController.cs:30-37`）。实体提供 `GetCategoryList()` 供魔方前台类别下拉（`报警记录.Biz.cs:86-88`），**是否**出现在本页搜索区未在 cshtml 确认。

### 列与行操作

静态构造：

- `ListFields.RemoveCreateField()`（`AlarmRecordController.cs:15`），按 Cube 定义移除列表中的 `CreateUserID`、`CreateUser`、`CreateUserName`、`CreateTime`、`CreateIP` 等字段名（实现位于 NewLife.Cube `FieldCollection.RemoveCreateField`，本仓库外）。
- 在 `Creator` 列上增加链接字段 `History`：显示名/表头「告警历史」，URL `/Monitors/AlarmHistory?groupId={GroupId}`（`AlarmRecordController.cs:17-22`）。

**未**在控制器 `RemoveField` 的实体字段（默认仍可能在列表展示，顺序与是否含导航属性列未在 cshtml 确认）：编号 `Id`（`Stardust.Data/Monitors/报警记录.cs:27-33`）、名称 `Name`（`:35-41`）、告警组 `GroupId`（`:43-49`）、映射列 `GroupName`（`:197-198`）、类别 `Category`（`:51-57`）、操作 `Action`（`:59-65`）、状态 `Status`（`:67-73`）、开始时间 `StartTime`（`:75-81`）、结束时间 `EndTime`（`:83-89`）、持续时间 `Duration`（`:91-97`，`ItemType = "TimeSpan"`）、通知次数 `Times`（`:99-105`）、内容 `Content`（`:107-113`）、创建者 `Creator`（`:115-122`，列上叠加「告警历史」链接）、更新时间 `UpdateTime`（`:133-140`）。实体另有 `CreateTime`（`:124-131`），若被 `RemoveCreateField` 命中则列表不展示该列。

**行操作**：编辑、删除等由 Cube 默认列表提供，按钮文案未在 cshtml 确认。

### 工具栏

无 `_List_Toolbar_Custom.cshtml`；无本控制器自定义批量或工具栏 Action。

### 图表

无。

## 5. 表单与副作用

无控制器级 `OnInsert` / `OnUpdate` / 表单字段定制；无独立 `_Form_*.cshtml`。

实体侧：`TimeInterceptor`（`报警记录.Biz.cs:31-32`）；`Valid` 见 A03（`:35-53`）。业务写入路径（如告警触发写库）不在本控制器内，未在本页盘点展开。

**无特殊副作用**（无加密、无本控制器配置的保存时自动创建关联对象、无隐藏字段/只读字段定制）。

## 6. 接口一览

| 类型 | 动词 | 路径 | 权限 | 返回 |
|------|------|------|------|------|
| 标准 CRUD / 分页 | GET/POST | `/Monitors/AlarmRecord`、`/Add`、`/Edit`、`/Delete` 及 Cube `GetPage` 等 | Cube 实体默认 | 列表数据经重写 `Search`（`AlarmRecordController.cs:28-37`）；其余走 `EntityController<AlarmRecord>` 默认 |

**无**本控制器内声明的自定义 Action 方法（无 `[HttpGet]`/`ActionResult` 命名 Action，仅 `Search` 重写与静态 `ListFields` 配置）。

## 7. WebApi 差异

| 对比项 | 说明 |
|--------|------|
| 基类 | WebApi 为 `WebEntityController<AlarmRecord>`（`Stardust.WebApi/Areas/Monitors/Controllers/AlarmRecordController.cs:12`），MVC 为 `EntityController<AlarmRecord>`（MVC `:11`） |
| `ListFields` 静态配置 | 与 MVC 相同：`RemoveCreateField`、`History` 列链 `/Monitors/AlarmHistory?groupId={GroupId}`（WebApi `:14-23`，MVC `:13-22`） |
| `Search` 逻辑 | 参数与调用一致：`groupId`、`category`、`status`、`dtStart`、`dtEnd`、`Q` → `AlarmRecord.Search(...)`（WebApi `:32-41`，MVC `:28-37`） |
| 自定义 Action | MVC 与 WebApi 均无自定义 Action 方法 |

**WebApi 相对 MVC 无缺失的自定义 Action 名称**（两边皆无）。`Search` 与列表字段配置行为一致；差异仅为基类类型与注释表述。

### 2026-11-04 WebApi 补齐记录

- **修改**：实体新增 `AckTime`/`AckUser`/`SilenceTime` 字段后，MVC 静态构造裁剪了三处（`ListFields.RemoveField("AckTime","AckUser","SilenceTime")` + Add/Edit 表单 `RemoveField`），WebApi 控制器未同步 → 已补齐同样 3 行（`Stardust.WebApi/Areas/Monitors/Controllers/AlarmRecordController.cs`），列表与新增/编辑表单字段口径与 MVC 一致。
- `Search`（groupId/category/status/dtStart/dtEnd/Q）逻辑本就一致，未改。

## 8. 新前端必须保留

- [ ] 菜单/路由：报警记录列表（对应 `[Menu(15, true, Icon = "fa-bell")]`，区域「监控中心」）
- [ ] 列表查询：`groupId`、`category`、`status`、`dtStart`、`dtEnd`、`Q` 与分页排序，语义对齐 MVC `Search`（`报警记录.Biz.cs:99-109`）
- [ ] 列表列：不展示 `RemoveCreateField` 所隐藏的创建者/创建时间类列；展示 Id、Name、GroupId、GroupName、Category、Action、Status、StartTime、EndTime、Duration、Times、Content、Creator、UpdateTime（顺序可与 Cube GetFields 对齐）
- [ ] 列表「告警历史」列：跳转 `/Monitors/AlarmHistory?groupId={GroupId}`
- [ ] 标准查看/编辑/删除（及若产品仍需则 Add）；无其它列链接
- [ ] 导出 Excel / Json / 分享与列表同条件（WebApi 注释与列表共用 `Search`）
- [ ] 工作台 KPI「报警中」点击仍进入本列表（`AlarmingWidget.cs:24`）
- [ ] 不与 `_App_Nav` / `_Node_Nav` / `_Project_Nav` 假造入口（源码未链本页）；`_Project_Nav`「监控」仍指向 `AppTracer`

## 9. 证据

- `Stardust.Web/Areas/Monitors/Controllers/AlarmRecordController.cs`
- `Stardust.WebApi/Areas/Monitors/Controllers/AlarmRecordController.cs`
- `Stardust.Web/Areas/Monitors/MonitorsArea.cs`
- `Stardust.Web/Areas/Monitors/Controllers/AlarmHistoryController.cs`
- `Stardust.Data/Monitors/报警记录.cs`
- `Stardust.Data/Monitors/报警记录.Biz.cs`
- `Stardust.Web/Widgets/AlarmingWidget.cs`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
