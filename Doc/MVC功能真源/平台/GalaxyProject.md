# 星系项目（Platform/GalaxyProject）

> 块：平台  
> MVC：`Stardust.Web/Areas/Platform/Controllers/GalaxyProjectController.cs`  
> WebApi：`Stardust.WebApi/Areas/Platform/Controllers/GalaxyProjectController.cs`（2026-11-04 复核：Search/链接列一致；_Project_Nav 属视图横切不补）  
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(100, true, Icon = "fa-table")]`（`GalaxyProjectController.cs:12`），第二参数为 `true`，进侧栏；所属区域显示名「平台管理」`PlatformArea`（`PlatformArea.cs:7-8`）。实体描述为「星系项目。一个星系包含多个星星节点，以及多个尘埃应用，完成产品线的项目管理」（`Stardust.Data/Platform/星系项目.cs:16-19`）。

在平台侧维护产品线级「星系项目」：查看各项目的节点数、应用数，进入项目下节点与应用列表，编辑项目启用状态、租户、管理者、全局节点共享、IP 黑白名单与新服务器迁移地址等。请求编辑页且带有效 `Id` 时挂载项目页签导航；页签第一项为当前项目名称，链到本控制器编辑页。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Platform/GalaxyProject` | Cube 默认 Index；控制器无自定义 Index |
| 列表（外链常带项目，控制器 Search 未按 projectId 过滤） | `/Platform/GalaxyProject?projectId={projectId}` | 外链见下表；`GalaxyProjectController.cs:63-77` 未读 `projectId` |
| 列表（外链带 Id，控制器 Search 未按 Id 过滤） | `/Platform/GalaxyProject?Id={id}` | 外链见下表；`OnActionExecuting` 在 `Id>0` 时挂 `_Project_Nav`（`GalaxyProjectController.cs:49-54`） |
| 新增 | `/Platform/GalaxyProject/Add` | Cube 默认 |
| 编辑 | `/Platform/GalaxyProject/Edit?id={id}` 或 `Edit?Id={id}` | 列表「名称」列（`GalaxyProjectController.cs:26-27`）；项目导航项目名（`_Project_Nav.cshtml:16`） |
| 详情 | `/Platform/GalaxyProject/Detail?id={id}` | Cube 默认；本控制器未定制 Detail |
| 删除 | POST `/Platform/GalaxyProject/Delete` | Cube 默认 |

视图目录 `Stardust.Web/Areas/Platform/Views/GalaxyProject/` 下**无任何** `.cshtml`（盘点时目录为空）；列表与表单沿用 Cube 默认视图，无 `_List_Search.cshtml`、无 `_List_Toolbar_Custom.cshtml`、无 `_Form_*.cshtml`。

### 谁链进来

| 页签/入口文案 | 条件 | URL | 文件:行号 |
|---------------|------|-----|-----------|
| 平台管理侧栏菜单 | `[Menu(100, true)]` | `/Platform/GalaxyProject` | `GalaxyProjectController.cs:12` |
| 登录后默认首页（配置为星系项目时） | `StartPage` 等于 `/Platform/GalaxyProject` | `/Platform/GalaxyProject` | `Stardust.Web/Startup.cs:236` |
| 节点列表「项目」列 | 列表字段 `ProjectName` | `/Platform/GalaxyProject?projectId={ProjectId}`，`_frame` | `Stardust.Web/Areas/Nodes/Controllers/NodeController.cs:47` |
| 应用列表「项目」列 | 列表字段 `ProjectName` | `/Platform/GalaxyProject?projectId={ProjectId}`，`_frame` | `Stardust.Web/Areas/Registry/Controllers/AppController.cs:28` |
| Redis 节点列表「项目」列 | 列表字段 `ProjectName` | `/Platform/GalaxyProject?projectId={ProjectId}`，`_frame` | `Stardust.Web/Areas/Redis/Controllers/RedisNodeController.cs:32` |
| MySql 节点列表「项目」列 | 列表字段 `ProjectName` | `/Platform/GalaxyProject?projectId={ProjectId}`，`_frame` | `Stardust.Web/Areas/MySql/Controllers/MySqlNodeController.cs:32` |
| 应用配置列表「项目」列 | 列表字段 `ProjectName` | `/Platform/GalaxyProject?Id={ProjectId}`，`_frame` | `Stardust.Web/Areas/Configs/Controllers/AppConfigController.cs:30` |
| 应用监控列表「项目」列 | 列表字段 `ProjectName` | `/Platform/GalaxyProject?Id={ProjectId}`，`_frame` | `Stardust.Web/Areas/Monitors/Controllers/AppTracerController.cs:32` |
| 应用发布列表「项目」列 | 列表字段 `ProjectName` | `/Platform/GalaxyProject?Id={ProjectId}`，`_frame` | `Stardust.Web/Areas/Deployment/Controllers/AppDeployController.cs:34` |

`_App_Nav.cshtml`、`_Node_Nav.cshtml` 全文未出现指向 `/Platform/GalaxyProject` 的链接（已读 `Stardust.Web/Views/Shared/_App_Nav.cshtml`、`_Node_Nav.cshtml`，无匹配）。

### 本页链出去

| 列/按钮/页签文案 | 目标 URL | 打开方式 | 文件:行号 |
|------------------|----------|----------|-----------|
| `{Name}`（名称列，显示名「名称」） | `/Platform/GalaxyProject/Edit?id={Id}` | 新窗口 `_blank` | `GalaxyProjectController.cs:25-27` |
| `{Nodes}`（节点数列，显示名为字段值 `{Nodes}`） | `/Nodes/Node?projectId={Id}` | 新窗口 `_blank`；`title="{Name}（节点）"` | `GalaxyProjectController.cs:30-34` |
| `{Apps}`（应用数列，显示名为字段值 `{Apps}`） | `/Registry/App?projectId={Id}` | 新窗口 `_blank`；`title="{Name}（应用）"` | `GalaxyProjectController.cs:37-41` |
| 项目页签 `{prj.Name}`（当前项目名称） | `/Platform/GalaxyProject/Edit?Id={projectId}` | 当前页导航链接 | `_Project_Nav.cshtml:16` |
| 项目页签「节点」 | `/Nodes/Node?projectId={projectId}` | 当前页导航链接 | `_Project_Nav.cshtml:17` |
| 项目页签「节点在线」 | `/Nodes/NodeOnline?projectId={projectId}` | 当前页导航链接 | `_Project_Nav.cshtml:18` |
| 项目页签「Redis节点」 | `/Redis/RedisNode?projectId={projectId}` | 当前页导航链接 | `_Project_Nav.cshtml:19` |
| 项目页签「应用」 | `/Registry/App?projectId={projectId}` | 当前页导航链接 | `_Project_Nav.cshtml:20` |
| 项目页签「应用在线」 | `/Registry/AppOnline?projectId={projectId}` | 当前页导航链接 | `_Project_Nav.cshtml:21` |
| 项目页签「监控」 | `/Monitors/AppTracer?projectId={projectId}` | 当前页导航链接 | `_Project_Nav.cshtml:22` |
| 项目页签「配置」 | `/Configs/AppConfig?projectId={projectId}` | 当前页导航链接 | `_Project_Nav.cshtml:23` |
| 项目页签「发布」 | `/Deployment/AppDeploy?projectId={projectId}` | 当前页导航链接 | `_Project_Nav.cshtml:24` |

项目页签仅在 `projectId > 0` 时渲染（`_Project_Nav.cshtml:26-27`）。`projectId` 取自 query `projectId`；若路径以 `/Platform/GalaxyProject` 开头且 `projectId` 为 0，则用 query `Id`（`_Project_Nav.cshtml:7-11`）。

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| G01 | 打开星系项目列表 | 侧栏 `[Menu(100, true)]` 或默认首页 | GET `/Platform/GalaxyProject` | Cube 分页参数 | 渲染 Cube 默认列表 | 未在源码确认鉴权失败表现 |
| G02 | 条件查询列表 | Cube 默认列表搜索区（本目录无 cshtml 定制） | GET `/Platform/GalaxyProject` | `dtStart`、`dtEnd`、`Q`（`GalaxyProjectController.cs:67-68、77`）；默认排序空时 `Sort` 降序（`70-74`） | 调用 `GalaxyProject.Search(start, end, p["Q"], p)` 分页 | 搜索控件 DOM：**未在源码确认**（无 `_List_Search.cshtml`）；`Search` 未读 `projectId`/`Id` 过滤单项目 |
| G03 | 点击名称进入编辑 | 列表「名称」列 | GET `/Platform/GalaxyProject/Edit?id={Id}` | `id` | 新窗口打开编辑表单 | `GalaxyProjectController.cs:25-27` |
| G04 | 点击节点数进入项目节点列表 | 列表「节点数」列（显示 `{Nodes}`） | GET `/Nodes/Node?projectId={Id}` | `projectId` | 新窗口打开节点列表 | `GalaxyProjectController.cs:30-34` |
| G05 | 点击应用数进入项目应用列表 | 列表「应用数」列（显示 `{Apps}`） | GET `/Registry/App?projectId={Id}` | `projectId` | 新窗口打开应用列表 | `GalaxyProjectController.cs:37-41` |
| G06 | 从其它业务列表钻取到项目 | 节点/应用/Redis/MySql/配置/监控/发布列表「项目」列 | GET `/Platform/GalaxyProject?projectId=` 或 `?Id=` | 见 §2「谁链进来」 | 打开星系项目列表页；**不因** query 自动过滤为单条项目（`Search` 无 `projectId`/`Id`） | 外链 `projectId`/`Id` 无效时仍展示全量列表语义：**未在源码确认**空项目导航表现 |
| G07 | 标准新增/编辑/详情/删除 | Cube 默认工具栏与行操作 | GET/POST `/Platform/GalaxyProject/Add`、`/Edit`、`/Detail`、`/Delete` 等 | 表单字段 | `GalaxyProject.Valid` 仅脏数据时 `base.Valid`（`星系项目.Biz.cs:33-39`）；实体拦截器 `UserInterceptor`、`TimeInterceptor`、`IPInterceptor`（`星系项目.Biz.cs:21-23`）；`LogOnChange` 在控制器静态块中注释未启用（`GalaxyProjectController.cs:18`） | 未在源码确认各操作权限文案 |
| G08 | 编辑页挂载项目页签 | 请求带 `Id>0`（如 Edit） | MVC 过滤器 | `Id`（`GetRequest("Id")`，`GalaxyProjectController.cs:49`） | `PageSetting.NavView=_Project_Nav`、`EnableNavbar=false`（`52-53`） | `Id<=0` 时不挂载 |
| G09 | 在项目页签切换子模块 | `_Project_Nav` 各 pill | GET 各 Area 列表 URL + `projectId` | `projectId` | 跳转节点/应用/监控/配置/发布等列表 | 仅 `projectId>0` 显示页签（`_Project_Nav.cshtml:26-27`） |
| G10 | 在项目页签点击项目名回编辑 | 页签第一项 `{prj.Name}` | GET `/Platform/GalaxyProject/Edit?Id={projectId}` | `Id` | 进入本页编辑 | `_Project_Nav.cshtml:16` |

## 4. 列表

### 搜索控件（以 cshtml 为准）

本控制器视图目录**无**任何 `.cshtml`，**未在源码确认**页面上是否渲染 Cube 默认关键字框、日期范围等。

控制器 `Search` **读取**的参数（不代表页面上一定有对应控件）：

| 参数名 | 用途 | 证据 |
|--------|------|------|
| `dtStart` | 更新时间区间起点 | `GalaxyProjectController.cs:67` |
| `dtEnd` | 更新时间区间终点 | `GalaxyProjectController.cs:68` |
| `Q` | 关键字 | `GalaxyProjectController.cs:77` |

实体层与关键字、时间相关的查询逻辑（供对照 G02）：`Stardust.Data/Platform/星系项目.Biz.cs:145-154` 中 `Search(String name, DateTime start, DateTime end, String key, PageParameter page)` — `name` 非空时 `Name` 精确匹配；`UpdateTime` 在 `start`～`end` 之间；`key` 非空时在 `Name`、`CreateIP`、`UpdateIP`、`Remark` 上 `Contains`。控制器调用为 `GalaxyProject.Search(start, end, p["Q"], p)`（`GalaxyProjectController.cs:77`），与 Biz 五参签名首参 `name` 的对应绑定：**未在本仓库 Stardust.Data 内找到四参 `(DateTime, DateTime, String, PageParameter)` 重载**。

### 列

静态构造：`ListFields.RemoveCreateField()`（`GalaxyProjectController.cs:21`）、`ListFields.RemoveRemarkField()`（`22`）；未调用 `RemoveField` 移除其它字段。`RemoveCreateField` / `RemoveRemarkField` 从列表去掉的具体字段名：**未在源码确认**（Cube 实现不在本仓库）。

| 列/显示名 | 字段或虚拟列 | 行为 |
|-----------|--------------|------|
| 编号 | Id | 默认 |
| 名称 | Name | 链 `/Platform/GalaxyProject/Edit?id={Id}`，新窗口（`GalaxyProjectController.cs:25-27`） |
| 启用 | Enable | 默认 |
| 租户 | TenantName（`Map` 自 `TenantId`） | 默认（`星系项目.cs:249-251`） |
| 管理者 | ManagerName（`Map` 自 `ManagerId`） | 默认（`星系项目.cs:257-259`） |
| `{Nodes}` 数值 | Nodes | 链 `/Nodes/Node?projectId={Id}`，新窗口，`title="{Name}（节点）"`（`GalaxyProjectController.cs:30-34`） |
| `{Apps}` 数值 | Apps | 链 `/Registry/App?projectId={Id}`，新窗口，`title="{Name}（应用）"`（`GalaxyProjectController.cs:37-41`） |
| 排序 | Sort | 默认；列表默认排序字段（`GalaxyProjectController.cs:72-73`） |
| 全局 | IsGlobal | 默认 |
| IP白名单 | WhiteIPs | 默认 |
| IP黑名单 | BlackIPs | 默认 |
| 新服务器 | NewServer | 默认 |

列表中**不展示**（由上述 Remove 调用推断，具体字段名未在源码确认）：创建/更新审计列、`Remark`（备注）。

### 行操作

Cube 默认行操作（编辑、删除等）按钮文案：**未在源码确认**；本目录无 `_List_Data` 定制。

### 工具栏

本目录无 `_List_Toolbar_Custom.cshtml`、无 `_List_Toolbar_Batch.cshtml`。Cube 默认「添加」等工具栏：**未在源码确认**；`RemoveCreateField` 是否隐藏「添加」：**未在源码确认**。

### 图表

无。

## 5. 表单与副作用

无 `_Form_*.cshtml` 定制，新增/编辑为 Cube 默认表单（实体字段；列表隐藏的 `Remark` 等仍可在表单中出现，**未在源码确认** Cube 是否按类型隐藏）。

| 副作用 | 说明 | 证据 |
|--------|------|------|
| 验证 | 有脏数据时调用 `base.Valid(isNew)`；无额外业务校验 | `星系项目.Biz.cs:33-39` |
| 审计拦截 | 用户/时间/IP 拦截器注册在实体元数据 | `星系项目.Biz.cs:21-23` |
| 变更日志 | 控制器 `LogOnChange = true` 被注释 | `GalaxyProjectController.cs:18` |
| IP 匹配 | `MatchIp` 为实体方法，非本 MVC Action | `星系项目.Biz.cs:169-190` |

无自动创建关联对象、无保存时连带写其它表的逻辑在本控制器或 `Valid` 中。

## 6. 接口一览

| 类型 | 动词 | 路径 | 权限 | 返回 |
|------|------|------|------|------|
| 标准 CRUD / 分页 | GET/POST | `/Platform/GalaxyProject`、`/Add`、`/Edit`、`/Detail`、`/Delete`、`GetPage` 等 | Cube `[EntityAuthorize]` 默认 | 页面或 JSON |
| Search 重写 | GET（列表/GetPage） | 同上 | 默认 | 使用 `Search(Pager)`（`GalaxyProjectController.cs:63-77`） |

**无**控制器内声明的自定义 Action（无 `[ActionName]`、无额外 public Action 方法）。

## 7. WebApi 差异

| 项 | MVC | WebApi |
|----|-----|--------|
| 基类 | `EntityController<GalaxyProject>`（`GalaxyProjectController.cs:14`） | `WebEntityController<GalaxyProject>`（`Stardust.WebApi/Areas/Platform/Controllers/GalaxyProjectController.cs:13`） |
| `ListFields` 名称/节点/应用链接 | 有（`25-41`） | 有（`24-40`），URL 与 MVC 一致 |
| `Search` 重写 | 有（`63-77`） | 有（`47-61`），逻辑一致 |
| `OnActionExecuting` / `_Project_Nav` | `Id>0` 时挂载（`45-55`） | **无**对应代码 |
| `LogOnChange` 注释 | 有（`18`） | 有（`17`） |

**自定义 Action**：MVC 与 WebApi 均无；**缺失的 HTTP Action：无**。

**行为差异（非 Action）**：WebApi 不提供 MVC 编辑页的项目页签（`_Project_Nav`）与 `EnableNavbar=false` 设置。

### 2026-11-04 WebApi 补齐记录

- 核验：MVC 与 WebApi 的 GalaxyProjectController.cs 逐行 diff（忽略行尾），基线 HEAD 89c6a95f；对照本文 §3/§5/§6。
- 结论：Search、名称/节点数/应用数链接列逐行一致。
- 不补项（视图横切）：OnActionExecuting（Id>0）挂 _Project_Nav 与 EnableNavbar=false——Razor 编辑页导航，由新前端路由与项目上下文承担。
- 处理：新增 Action 0 个、修改 0 处。差距矩阵：.temp/gap/platform.md；构建 0 错误。

## 8. 新前端必须保留

- [ ] 侧栏「星系项目」入口（`[Menu(100, true)]`，图标 `fa-table`）
- [ ] 列表：查询参数 `dtStart`、`dtEnd`、`Q` 与默认排序 `Sort` 降序
- [ ] 列表列：名称 → 编辑（新窗口）；节点数 → `/Nodes/Node?projectId=`；应用数 → `/Registry/App?projectId=`（含 title 文案）
- [ ] 列表列全集（§4）及隐藏备注/审计列语义
- [ ] 标准新增/编辑/详情/删除
- [ ] 保存：`Valid` 与实体拦截器行为
- [ ] 编辑上下文：等价 `_Project_Nav`，且**项目名页签**指向 `/Platform/GalaxyProject/Edit?Id={projectId}`（非列表）
- [ ] 项目页签全集：节点、节点在线、Redis节点、应用、应用在线、监控、配置、发布（URL 与 `_Project_Nav.cshtml` 一致）
- [ ] 外链进入：`/Platform/GalaxyProject?projectId=` 与 `?Id=`（来自节点/应用/配置/监控/发布等列表项目列）
- [ ] 默认首页可配置为 `/Platform/GalaxyProject`（`Startup.cs:236`）

## 9. 证据

- `Stardust.Web/Areas/Platform/Controllers/GalaxyProjectController.cs`
- `Stardust.WebApi/Areas/Platform/Controllers/GalaxyProjectController.cs`
- `Stardust.Web/Areas/Platform/PlatformArea.cs`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`（确认无链入）
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`（确认无链入）
- `Stardust.Web/Startup.cs`（默认首页）
- `Stardust.Web/Areas/Nodes/Controllers/NodeController.cs`（链入）
- `Stardust.Web/Areas/Registry/Controllers/AppController.cs`（链入）
- `Stardust.Web/Areas/Redis/Controllers/RedisNodeController.cs`（链入）
- `Stardust.Web/Areas/MySql/Controllers/MySqlNodeController.cs`（链入）
- `Stardust.Web/Areas/Configs/Controllers/AppConfigController.cs`（链入）
- `Stardust.Web/Areas/Monitors/Controllers/AppTracerController.cs`（链入）
- `Stardust.Web/Areas/Deployment/Controllers/AppDeployController.cs`（链入）
- `Stardust.Data/Platform/星系项目.cs`
- `Stardust.Data/Platform/星系项目.Biz.cs`
- `Stardust.Web/Areas/Platform/Views/GalaxyProject/`（盘点时无 `.cshtml`）
