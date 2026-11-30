# 应用命令（Registry/AppCommand）

> 块：应用注册  
> MVC：`Stardust.Web/Areas/Registry/Controllers/AppCommandController.cs`  
> WebApi：`Stardust.WebApi/Areas/Registry/Controllers/AppCommandController.cs`  
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

`[Menu(58, false)]`（`Stardust.Web/Areas/Registry/Controllers/AppCommandController.cs:10`）：菜单序 58，**不进**侧栏菜单（第二参数 `false`）。

在选定应用（`appId`）的上下文里查看该应用下发过的远程命令记录：命令名、参数、状态、执行次数、结果、过期时间、追踪号与审计字段。数据由节点/注册服务写入 `AppCommand` 表，本页以**只读审计列表**为主（列表去掉创建列扩展，无本控制器专属表单视图）。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL |
|------|-----|
| 列表 | `/Registry/AppCommand`（`Index`；查询串常见 `appId`、`command`、`dtStart`、`dtEnd`、`q`/`Q`） |
| 编辑 | `/Registry/AppCommand/Edit?Id={Id}`（标准 Cube；**未在 AppCommand 视图目录确认**是否禁用） |
| 新增 | `/Registry/AppCommand/Add`（标准 Cube；列表已 `RemoveCreateField`，工具栏是否仍显示「添加」**未在 AppCommand 控制器确认**） |

### 谁链进来

| 来源 | 文案 | URL 模板 | 证据 |
|------|------|----------|------|
| 应用顶栏 `_App_Nav` | 命令 | `/Registry/AppCommand?appId={appId}` | `Stardust.Web/Views/Shared/_App_Nav.cshtml:47` |
| 节点顶栏 `_Node_Nav` | — | 无 `AppCommand` 链接 | 已检索 `Stardust.Web/Views/Shared/_Node_Nav.cshtml` |
| 项目顶栏 `_Project_Nav` | — | 无 `AppCommand` 链接 | 已检索 `Stardust.Web/Views/Shared/_Project_Nav.cshtml` |

请求带 `appId > 0` 时，`WebEntityController` 注入应用顶栏：`PageSetting.NavView = "_App_Nav"`（`Stardust.Web/Areas/WebEntityController.cs:19-22`）。

### 本页链出去

| 入口 | 目标 |
|------|------|
| 列表列「命令」 | `/Registry/AppCommand?appId={AppId}&command={Command}` | `Stardust.Web/Areas/Registry/Controllers/AppCommandController.cs:22-24` |
| 列表列「追踪」（TraceId，经 `TraceUrl`） | 星尘 Web 追踪页（`StarHelper.BuildUrl` / `StarUrlExtend`；具体地址取 `CubeSetting.Current.StarWeb`） | `Stardust.Web/Areas/Registry/Controllers/AppCommandController.cs:26`；`Cube/NewLife.CubeNC/Extensions/StarHelper.cs:18-30,44-58` |
| 标准主键/编辑链 | `/Registry/AppCommand/Edit?Id={Id}` | Cube 默认列表行为；**本控制器无视图覆盖** |

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| AC-01 | 从应用顶栏打开命令列表 | 页签「命令」 | GET `/Registry/AppCommand` | `appId` | 渲染默认 Cube 列表 + 应用顶栏 | `appId` 无效时顶栏不显示（`_App_Nav.cshtml:89-122`） |
| AC-02 | 浏览/翻页列表 | 列表页 | GET/POST `Index`（Cube 标准） | 分页 `PageIndex`、`PageSize` 等 | 调用 `Search`，返回当前页 `AppCommand` 行 | 权限不足时 Cube 标准拒绝（**未在 AppCommand 控制器覆写**） |
| AC-03 | 关键字搜索 | 工具栏搜索框 +「Search」 | 同 `Index` 表单提交 | `q`（映射 `Search` 中 `p["Q"]`） | `AppCommand.Search` 对 Command/Argument/CreateUser/CreateIP/UpdateIP 做 Contains | 无关键字时不加关键字条件（`Stardust.Data/Entity/应用命令.Biz.cs:104`） |
| AC-04 | 按更新时间范围筛选 | 搜索区日期控件 | 同 `Index` | `dtStart`、`dtEnd` | `UpdateTime` Between（`应用命令.Biz.cs:103`） | 日期未填时 Between 行为依赖 XCode 默认（**未在 AppCommand 控制器单独处理**） |
| AC-05 | 按应用筛选 | URL 或顶栏带入 | 同 `Index` | `appId` | `appId >= 0` 时 `AppId == appId`（`应用命令.Biz.cs:101`） | — |
| AC-06 | 按命令名筛选 | 点击「命令」列或 URL | 同 `Index` | `command` | 非空时 `Command == command`（`应用命令.Biz.cs:102`） | — |
| AC-07 | 打开分布式追踪 | 点击 TraceId 列（显示名「追踪」） | GET 外链 | `traceId` 在 StarWeb 模板中 | 新窗口打开追踪详情 | TraceId 为空时单元格隐藏（`StarHelper.cs:56-57`）；StarWeb 未配置时 Url **未在源码确认** |
| AC-08 | 查看/编辑单条 | 列表行 Id/编辑（Cube 标准） | GET `Edit`；POST `Edit` | `Id` | 加载实体表单并保存 | 控制器无 `OnUpdate`/`Valid` 覆写；实体 `Valid` 截断 Result、补 TraceId（`应用命令.Biz.cs:32-43`） |
| AC-09 | 删除单条 | 列表删除（Cube 标准） | POST `Delete` | `Id` | 删除记录 | 控制器无 `OnDelete` 覆写 |

**说明**：无本控制器内命名的自定义 Action 方法；上表 AC-02、AC-08、AC-09 为继承 `RegistryEntityController` → `WebEntityController` → Cube `EntityController` 的标准 CRUD。

## 4. 列表

### 独立视图

`Stardust.Web/Areas/Registry/Views/AppCommand/` **无**任何 `.cshtml`（目录下 0 文件）。列表与搜索区沿用 Cube 默认 `NewLife.CubeNC` 列表模板（`_List_Toolbar` → `_List_Search` / `_List_Toolbar_Search`）。

### 搜索控件（以 cshtml 为准）

| 控件 | name | 说明 | 证据 |
|------|------|------|------|
| 关键字 | `q` | `PageSetting.EnableKey` 为真时显示 | `Cube/NewLife.CubeNC/Views/Shared/_List_Toolbar_Search.cshtml:6-8` |
| 开始日期 | `dtStart` | 实体存在 `MasterTime` 时渲染 `_DateRange` | `Cube/NewLife.CubeNC/Views/Shared/_Common_List_Search.cshtml:89-92`；`Cube/NewLife.CubeNC/Views/Shared/_DateRange.cshtml:28` |
| 结束日期 | `dtEnd` | 同上 | `_DateRange.cshtml:43` |
| 动态 SearchFields | 各字段名 | `ViewBag.SearchFields` 循环；AppCommand 控制器**未** `AddSearchField` | `_Common_List_Search.cshtml:21-87`；`AppCommandController.cs` 全文无 SearchFields 配置 |

**不在搜索区 cshtml 中绘制、但由 URL/`Search` 使用的参数**：`appId`、`command`（见 AC-05、AC-06）。

AppCommand **无** `_List_Search.cshtml`（对比同区域 `AppHistory` 的 `AppHistory/_List_Search.cshtml`）。

### 列（ListFields 静态配置 + 实体字段）

静态构造（`AppCommandController.cs:16-26`）：

- `RemoveField("StartTime", "Expire", "UpdateUserId")`：列表默认不显示开始执行时间、过期时间、更新者 Id。
- `RemoveCreateField()`：移除 CreateUserID、CreateUser、CreateUserName、CreateTime、CreateIP（`Cube/NewLife.Cube/ViewModels/FieldCollection.cs:344-348`）。
- `AddListField("Expire", null, "Result")`：在「结果」前插回 **过期时间**。
- `AddListField("CreateUser", "UpdateTime")`：在 **更新时间** 前插回 **创建者**。
- **命令**列 Url：`/Registry/AppCommand?appId={AppId}&command={Command}`。
- `TraceUrl()`：配置 **TraceId** 列为追踪外链（默认显示名「追踪」）。

带 `appId > 0` 时列表字段再移除 `ProjectName`、`AppName`、`Category`（`WebEntityController.cs:46-47`）。

实体上仍存在的属性（供对照；**精确列顺序以运行时 ListFields 为准，本盘点未执行 GetPage**）：Id、AppId、Command、Argument、Expire、Status、Times、Result、TraceId、CreateUser、UpdateTime、UpdateIP 等（`Stardust.Data/Entity/应用命令.cs:26-168`）。**不显示**：StartTime、UpdateUserID、CreateUserID、CreateTime、CreateIP（由上述 Remove/RemoveCreateField 与 AddListField 组合决定）。

### 行操作

Cube 标准：主键/编辑、删除（**无**本目录 `_List_Toolbar_Batch.cshtml`）。

### 工具栏

- 无 `Areas/Registry/Views/AppCommand/_List_Toolbar_Custom.cshtml`。
- 无 `Areas/Registry/Views/AppCommand/_List_Toolbar_Batch.cshtml`。
- 标准「添加」按钮取决于 `PageSetting.EnableAdd` 与 Insert 权限（`Cube/NewLife.CubeNC/Views/Shared/_List_Toolbar.cshtml:17-20`）；本控制器未像 `AppMeter` 那样设 `EnableAdd = false`。

### 图表

无。

## 5. 表单与副作用

无本控制器 `_Form_*.cshtml`。若通过 Cube 标准 `Edit`/`Add` 保存：

- 实体 `Valid`：`Result` 超长截断；`TraceId` 为空时取 `DefaultSpan.Current?.TraceId`（`Stardust.Data/Entity/应用命令.Biz.cs:37-42`）。
- 拦截器：UserInterceptor、TimeInterceptor、IPInterceptor（`应用命令.Biz.cs:25-27`）。

无控制器级 `OnInsert` / `OnUpdate` / 字段加密配置。

## 6. 接口一览

| 类型 | 说明 |
|------|------|
| 标准 CRUD | `Index`、`Add`、`Edit`、`Delete`、`GetPage`、`GetList` 等由 Cube 基类提供；本控制器仅覆写 `Search(Pager p)`（`AppCommandController.cs:32-41`）。 |
| 自定义 Action | **无**（控制器内无额外 public Action）。 |

`Search` 后端数据：`AppCommand.Search(appId, command, start, end, p["Q"], p)`（`应用命令.Biz.cs:97-106`）。

## 7. WebApi 差异

| 项 | MVC | WebApi |
|----|-----|--------|
| 控制器代码 | `Search`、`ListFields` 静态块 | 与 MVC **相同**（`Stardust.WebApi/Areas/Registry/Controllers/AppCommandController.cs:13-40`） |
| `TraceUrl()` | `NewLife.CubeNC` 的 `StarHelper.TraceUrl` 注册 `StarUrlExtend`、追踪外链 | 兼容桩仅 `GetField("TraceId")`，**不**设置跳转 Url（`Stardust.WebApi/Compatibility/WebApiCompatExtensions.cs:15-18`） |

**自定义 Action**：两侧均无；**无**「WebApi 缺失某 Action 方法」项。  
**行为差异**：列表元数据中 TraceId 列的追踪链接 Url（MVC 有 / WebApi 桩无）。

### 2026-11-04 WebApi 补齐记录

- 对照结论：`Search`、ListFields 静态块与 MVC 逐行一致，本轮无代码改动。
- `ListFields.LocalizedTraceUrl()`（MVC `AppCommandController.cs:27`）vs WebApi `ListFields.TraceUrl()` shim（仅 `GetField`，不写跳转 Url）：**不补**——TraceId 追踪链接属视图辅助，前端自建 `/trace/:traceId` 页。
- 本轮新增/修改 Action 路由：无。

## 8. 新前端必须保留

- [ ] 应用顶栏「命令」→ `/Registry/AppCommand?appId=`（`_App_Nav.cshtml:47`）
- [ ] 列表：隐藏 StartTime、UpdateUserId；Expire 在 Result 前；CreateUser 在 UpdateTime 前；RemoveCreateField 后再插回 CreateUser（`AppCommandController.cs:16-20`）
- [ ] 命令列链接：`/Registry/AppCommand?appId={AppId}&command={Command}`（`:22-24`）
- [ ] TraceId 追踪列（MVC TraceUrl 行为）（`:26` + `StarHelper.cs:44-58`）
- [ ] 搜索：关键字 `q` + 日期 `dtStart`/`dtEnd`（默认 Cube cshtml）；`appId`/`command` 查询串过滤（`Search` + `应用命令.Biz.cs:97-106`）
- [ ] `appId > 0` 时列表不显示 AppName 等（`WebEntityController.cs:46-47`）
- [ ] 标准分页列表与（若保留）Edit/Delete 权限行为

## 9. 证据

- `Stardust.Web/Areas/Registry/Controllers/AppCommandController.cs`
- `Stardust.WebApi/Areas/Registry/Controllers/AppCommandController.cs`
- `Stardust.Web/Areas/Registry/RegistryArea.cs`
- `Stardust.Web/Areas/WebEntityController.cs`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`（无 AppCommand 链接）
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`（无 AppCommand 链接）
- `Stardust.Data/Entity/应用命令.cs`
- `Stardust.Data/Entity/应用命令.Biz.cs`
- `Cube/NewLife.Cube/ViewModels/FieldCollection.cs`（RemoveCreateField）
- `Cube/NewLife.CubeNC/Views/Shared/_List_Toolbar.cshtml`
- `Cube/NewLife.CubeNC/Views/Shared/_List_Toolbar_Search.cshtml`
- `Cube/NewLife.CubeNC/Views/Shared/_List_Search.cshtml`
- `Cube/NewLife.CubeNC/Views/Shared/_Common_List_Search.cshtml`
- `Cube/NewLife.CubeNC/Views/Shared/_DateRange.cshtml`
- `Cube/NewLife.CubeNC/Extensions/StarHelper.cs`
- `Stardust.WebApi/Compatibility/WebApiCompatExtensions.cs`
