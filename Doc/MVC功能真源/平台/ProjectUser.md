# 项目用户关系（Platform/ProjectUser）

> 块：平台  
> MVC：`Stardust.Web/Areas/Platform/Controllers/ProjectUserController.cs`  
> WebApi：`Stardust.WebApi/Areas/Platform/Controllers/ProjectUserController.cs`（2026-11-04 复核：Search/OnInsert/Valid 与 MVC 一致（PLT-2））  
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(10, false, Icon = "fa-table")]`（`Stardust.Web/Areas/Platform/Controllers/ProjectUserController.cs:10`，第二参数 `false` 表示**不进**平台侧栏菜单）。

控制器说明：「项目用户关系。每个项目拥有哪些用户」（`ProjectUserController.cs:9`）。实体 `[Description("项目用户关系。项目与用户之间的多对多关系")]`（`Stardust.Data/Platform/项目用户关系.cs:19`）。

本页维护项目与用户的多对多成员关系（字段 `ProjectId`、`UserId`、`Enable` 等），供平台侧配置「某项目包含哪些用户、是否启用」；运行时 MCP 授权等会消费 `ProjectUser` 成员数据（消费逻辑不在本控制器内）。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Platform/ProjectUser` | Area 名 `Platform`（`Stardust.Web/Areas/Platform/PlatformArea.cs:11`）+ 控制器名 `ProjectUser` |
| 新增 | `/Platform/ProjectUser/Add` | Cube 标准 `EntityController` 路由；控制器无自定义 Action |
| 编辑 | `/Platform/ProjectUser/Edit?Id={Id}` | 同上 |
| 删除 | `/Platform/ProjectUser/Delete` | 同上（POST；具体表单字段未在 ProjectUser 视图 cshtml 确认） |

列表筛选 Query（由 `Search` 读取，**非**本控制器视图画出控件）：`projectId`、`userId`、`enable`、`dtStart`、`dtEnd`、`Q`（`ProjectUserController.cs:50-57`）。

### 谁链进来

- **平台菜单**：`[Menu(10, false)]` → **未注册侧栏入口**（`ProjectUserController.cs:10`）。
- **`_App_Nav.cshtml`**：通读无 `/Platform/ProjectUser` 或 `ProjectUser` 字符串（`Stardust.Web/Views/Shared/_App_Nav.cshtml:1-122`）。
- **`_Node_Nav.cshtml`**：通读无本页链接（`Stardust.Web/Views/Shared/_Node_Nav.cshtml:1-69`）。
- **`_Project_Nav.cshtml`**：通读无本页链接；页签含「节点」「应用」等，**不含**项目成员（`Stardust.Web/Views/Shared/_Project_Nav.cshtml:15-24`）。
- **仓库内其它 cshtml**：检索 `Stardust.Web` 下 `ProjectUser` / `/Platform/ProjectUser`，**无**链入本页的 cshtml（视图目录亦不存在，见 §4）。

MVC 控制器继承 `EntityController<ProjectUser>`（`ProjectUserController.cs:12`），**非** `WebEntityController<ProjectUser>`，故即使 URL 带 `projectId` / `appId` / `nodeId`，也**不会**自动挂载三条导航 Partial（对比 `Stardust.Web/Areas/WebEntityController.cs:13-39`）。

### 本页链出去

静态块中链接列配置均为注释，未生效（`ProjectUserController.cs:21-35`）→ **无控制器级列表外链**。

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| PU-1 | 打开项目用户关系列表 | 直接 URL（无 `[Menu]` 侧栏、无导航链入） | GET `/Platform/ProjectUser` | Cube 默认分页参数 | 渲染 Cube 默认列表（无本控制器视图目录） | 权限与错误页：**未在 ProjectUser 控制器源码确认** |
| PU-2 | 新增、编辑、删除成员关系 | Cube 默认列表/表单工具栏与行操作（**具体按钮文案未在 cshtml 确认**） | GET/POST `/Platform/ProjectUser/Add`、`/Edit`、`/Delete` 等标准 CRUD | 表单字段见实体：`ProjectId`、`UserId`、`Enable` 及扩展审计字段（`项目用户关系.cs:26-119`）；`Id` 为主键（`:26-32`） | 持久化到 `ProjectUser` 表；拦截器维护创建/更新人、时间、IP（`项目用户关系.Biz.cs:38-41`） | 校验失败、无权限：**未在 ProjectUser 控制器源码确认**（无 `OnUpdate` / `OnDelete` 重写） |
| PU-3 | 列表按项目过滤 | URL Query（**无 cshtml 搜索控件**） | GET `/Platform/ProjectUser` | `projectId`（未传时控制器默认 `-1`，`ProjectUserController.cs:50`） | `projectId >= 0` 时 `ProjectId == projectId`（`项目用户关系.cs:212`） | `projectId == -1` 时不加项目条件 |
| PU-4 | 列表按用户过滤 | URL Query | GET `/Platform/ProjectUser` | `userId`（默认 `-1`，`ProjectUserController.cs:51`） | `userId >= 0` 时 `UserId == userId`（`项目用户关系.cs:213`） | `userId == -1` 时不加用户条件 |
| PU-5 | 列表按启用状态过滤 | URL Query | GET `/Platform/ProjectUser` | `enable`（可空布尔，`ProjectUserController.cs:52`） | `enable != null` 时 `Enable == enable`（`项目用户关系.cs:214`） | 未传 `enable` 时不按启用过滤 |
| PU-6 | 列表按更新时间范围过滤 | URL Query | GET `/Platform/ProjectUser` | `dtStart`、`dtEnd`（`ProjectUserController.cs:54-55`） | `UpdateTime` 落在 `Between(start, end)`（`项目用户关系.cs:215`） | 日期无效时的区间语义：**未在 ProjectUser 控制器源码确认**（由 `ToDateTime()` 与实体 `Between` 决定） |
| PU-7 | 关键字搜索 | URL Query `Q` 或 Cube 默认关键字框（**后者未在 cshtml 确认**） | GET `/Platform/ProjectUser` | `Q`（`ProjectUserController.cs:57`） | 非空时 `SearchWhereByKeys(key)`（`项目用户关系.cs:216`） | 匹配字段集合：`SearchWhereByKeys` 实现在 Cube/XCode 基类，**本仓库 ProjectUser 文件内未展开** |
| PU-8 | 新增前校验项目与用户存在 | 保存新增（Cube Insert 链） | POST 等标准 Insert 路径 | 表单 `ProjectId`、`UserId` | `OnInsert` 调用 `entity.EnsureLink()` 后 `base.OnInsert`（`ProjectUserController.cs:61-64`）；`EnsureLink` 校验编号、项目、用户存在（`项目用户关系.Biz.cs:73-80`） | `ProjectId <= 0` → `ArgumentException("请选择项目")`；`UserId <= 0` → `ArgumentException("请选择用户")`；项目或用户不存在 → 带编号的 `ArgumentException`（`:77-80`） |
| PU-9 | 保存时禁止同一项目重复同一用户 | 新增或修改 `ProjectId`/`UserId` | 标准 Insert/Update | `ProjectId`、`UserId` | `Valid` 调用 `CheckExist` 唯一索引 `IU_ProjectUser_ProjectId_UserId`（`项目用户关系.Biz.cs:67-69`） | 重复时由 `CheckExist` 抛错（具体文案：**未在 ProjectUser 实体文件内展开**） |

**未启用的设计（注释，不计入上表行为）**：`LogOnChange`、自定义链接列「查看设备」、`Kind` 十六进制展示、`TraceUrl`（`ProjectUserController.cs:16-35`）。

## 4. 列表

**视图**：`Stardust.Web/Areas/Platform/Views/ProjectUser` **目录不存在**（工作区无该路径下任何 `.cshtml`；列表 UI 为 Cube 默认列表）。

**搜索控件**：无 `_List_Search.cshtml` 等自定义片段 → **以 cshtml 为准：本页未在源码中画出任何搜索控件**。服务端 `Search` 仍读取 `projectId`、`userId`、`enable`、`dtStart`、`dtEnd`、`Q`（`ProjectUserController.cs:48-57`），仅能通过 URL Query（或 Cube 框架默认关键字框，若存在）生效。是否显示 Cube 默认日期/关键字框：**未在源码确认**。

**列**

| 列名（用户可见） | 说明 | 依据 |
|------------------|------|------|
| 编号 | 实体 `Id` | `项目用户关系.cs:26-32` |
| 项目 | 实体 `ProjectId`；映射列 `ProjectName` | `项目用户关系.cs:34-40`、`169-171` |
| 用户 | 实体 `UserId`；映射列 `UserName` | `项目用户关系.cs:42-48`、`177-179` |
| 启用 | 实体 `Enable` | `项目用户关系.cs:50-56` |
| 更新者 | 实体 `UpdateUserId` | `项目用户关系.cs:85-92` |
| 更新时间 | 实体 `UpdateTime` | `项目用户关系.cs:94-101` |
| 更新地址 | 实体 `UpdateIP` | `项目用户关系.cs:103-110` |

**列表字段裁剪**：`ListFields.RemoveCreateField().RemoveRemarkField()`（`ProjectUserController.cs:19`）。具体移除的创建者/创建时间/创建地址/描述列名：Cube 扩展方法不在本仓库，**未在源码确认**。

**列顺序、是否默认隐藏 `ProjectId`/`UserId`、是否显示行内编辑**：控制器未调用 `AddListField` / `RemoveField`（除上述 Remove 扩展外）→ **未在源码确认**。

**行操作**：无 `_List_Toolbar_Custom.cshtml`、无自定义 Action → 行级「编辑 / 删除」等 **未在 cshtml 确认**，推断为 Cube 默认。

**工具栏**：无 `_List_Toolbar_Batch.cshtml`、无 `_List_Toolbar_Custom.cshtml` → 批量操作 **无**；「添加 / 刷新」等默认工具栏 **未在 cshtml 确认**。

**图表**：无。

## 5. 表单与副作用

**表单字段（实体层，无 `_Form_*.cshtml`）**：`ProjectId`、`UserId`、`Enable`、`Remark` 及标准主键 `Id`、扩展审计字段（`项目用户关系.cs:26-119`）。加密、只读、隐藏字段：**ProjectUser 控制器与视图均未定制**，**未在源码确认** Cube 默认表单布局。

**保存副作用**

- `UserInterceptor`、`TimeInterceptor`、`IPInterceptor` 自动维护创建/更新人与时间、IP（`项目用户关系.Biz.cs:38-41`）。
- 新增：`OnInsert` → `EnsureLink()`（`ProjectUserController.cs:61-64`、`项目用户关系.Biz.cs:73-80`）。
- 保存：`Valid` 内同一项目+用户唯一（`项目用户关系.Biz.cs:44-69`）；创建者/时间/IP 自动填充块在 `Valid` 内为注释，实际走拦截器（`:54-65`）。
- `LogOnChange` 在静态块中为注释 → Admin 变更日志 **未在 ProjectUser 控制器启用**（`ProjectUserController.cs:16`）。

**与运行时授权**：`McpGuard` 等读取 `ProjectUser` 成员（`Stardust.Mcp/McpGuard.cs:21` 等），**不在本 MVC 页触发**。

## 6. 接口一览

**自定义 Action**：`ProjectUserController`（MVC 与 WebApi）内 **无** 公开实例方法；类体仅静态构造函数与 `Search`、`OnInsert` 重写（`Stardust.Web/Areas/Platform/Controllers/ProjectUserController.cs:12-65`，WebApi 同文 `Stardust.WebApi/Areas/Platform/Controllers/ProjectUserController.cs:12-65`）。

**标准 Cube CRUD / 元数据**

- MVC：`EntityController<ProjectUser>` 提供 `Index`、`Add`、`Edit`、`Delete`、`GetFields`、`meta` 等（`ProjectUserController.cs:12`）。
- WebApi：`WebEntityController<ProjectUser>` 提供同等 REST 风格接口（`Stardust.WebApi/Areas/Platform/Controllers/ProjectUserController.cs:12`）；测试覆盖 `Platform/ProjectUser/meta`（`Stardust.WebApiTests/Areas/PlatformTests.cs:21`）。

**Search / OnInsert**：两侧实现一致（`Search` 读 `projectId`/`userId`/`enable`/`dtStart`/`dtEnd`/`Q`；`OnInsert` 调 `EnsureLink`）。

## 7. WebApi 差异

MVC 与 WebApi 的 `ProjectUserController.cs` 静态块及 `Search`、`OnInsert` **一致**（`ListFields.RemoveCreateField().RemoveRemarkField()`，注释块相同）。

**WebApi 缺失的自定义 Action**：无（两侧均无自定义 Action）。

**行为差异（非缺失 Action）**

| 项 | MVC | WebApi |
|----|-----|--------|
| 基类 | `EntityController<ProjectUser>`（`ProjectUserController.cs:12`） | `WebEntityController<ProjectUser>`（`Stardust.WebApi/Areas/Platform/Controllers/ProjectUserController.cs:12`） |
| Query 上下文导航条 | 不挂载 `_App_Nav` / `_Project_Nav` / `_Node_Nav` | 带 `appId` / `projectId` / `nodeId` 时会设置 `PageSetting.NavView`（`WebEntityController.cs:17-38`） |
| 列表字段动态隐藏 | 无 `OnGetFields` 重写 | `projectId > 0` 时列表移除 `ProjectName` 列（`WebEntityController.cs:51-52`） |

WebApi 文件物理路径在 `Stardust.WebApi`，`namespace` 仍为 `Stardust.Web.Areas.Platform.Controllers`（WebApi 文件 `:7`）。

### 2026-11-04 WebApi 补齐记录

- 核验：MVC 与 WebApi 的 ProjectUserController.cs 逐行 diff（忽略行尾），基线 HEAD 89c6a95f；对照本文 §3/§5/§6。
- 结论：Search（7 参）、OnInsert→EnsureLink、Valid→CheckExist 逐行一致（PLT-2 已对齐）；差异仅基类与注释措辞。
- 处理：新增 Action 0 个、修改 0 处；不补项：无。
- 差距矩阵：.temp/gap/platform.md；构建 0 错误。

## 8. 新前端必须保留

- [ ] 可打开项目用户关系列表（路由 `/Platform/ProjectUser`；旧 MVC **无侧栏菜单**，`ProjectUserController.cs:10`）
- [ ] 列表展示项目、用户、启用及审计相关列；列表隐藏创建字段与备注（`ProjectUserController.cs:19`；具体列名见 §4）
- [ ] 支持标准新增、编辑、删除（实体字段 `项目用户关系.cs:34-56`；CRUD 路由见 §2）
- [ ] 列表支持按 `projectId`、`userId`、`enable`、`dtStart`/`dtEnd`、`Q` 过滤（`ProjectUserController.cs:48-57`、`项目用户关系.cs:208-218`）
- [ ] 新增保存前校验项目与用户存在（`EnsureLink`，`项目用户关系.Biz.cs:73-80`；控制器 `OnInsert`，`ProjectUserController.cs:61-64`）
- [ ] 保存时同一项目不能重复绑定同一用户（`Valid` + `CheckExist`，`项目用户关系.Biz.cs:67-69`）
- [ ] 保存时保留创建/更新人、时间、IP 自动填充（拦截器，`项目用户关系.Biz.cs:38-41`）
- [ ] 旧 MVC 不带项目/应用/节点导航条；新前端若带 `projectId` 上下文展示导航，属产品增强，**非**旧页必现行为（MVC 未继承 `WebEntityController`）

## 9. 证据

- `Stardust.Web/Areas/Platform/Controllers/ProjectUserController.cs`
- `Stardust.WebApi/Areas/Platform/Controllers/ProjectUserController.cs`
- `Stardust.Web/Areas/Platform/PlatformArea.cs`
- `Stardust.Web/Areas/WebEntityController.cs`
- `Stardust.Data/Platform/项目用户关系.cs`
- `Stardust.Data/Platform/项目用户关系.Biz.cs`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Stardust.WebApiTests/Areas/PlatformTests.cs`
