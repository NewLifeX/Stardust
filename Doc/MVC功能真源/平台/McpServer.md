# MCP服务器（Platform/McpServer）

> 块：平台  
> MVC：`Stardust.Web/Areas/Platform/Controllers/McpServerController.cs`  
> WebApi：`Stardust.WebApi/Areas/Platform/Controllers/McpServerController.cs`（2026-11-04 复核：与 MVC 一致，差异仅基类）  
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(25, true, Icon = "fa-server")]`（`Stardust.Web/Areas/Platform/Controllers/McpServerController.cs:15`），第二参数为 `true`，进平台侧栏；所属区域显示名「平台管理」（`Stardust.Web/Areas/Platform/PlatformArea.cs:7-8`）。控制器与实体描述均为「MCP服务器。远端MCP服务端点注册表」（`McpServerController.cs:14`、`Stardust.Data/Platform/MCP服务器.cs:16-19`）；实体表说明补充「供平台展示与选择」（`MCP服务器.cs:22`）。

管理员在此维护远端 MCP 服务端点注册信息：名称、远端 URL、启用状态、工具数快照、所属项目编号与备注，供平台其它能力展示与选择 MCP 服务。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Platform/McpServer` | Cube 默认 Index；控制器无自定义 Index（`McpServerController.cs:17` 仅继承 `EntityController<McpServer>`） |
| 新增 | GET `/Platform/McpServer/Add`；POST `/Platform/McpServer/Add` | Cube 默认 |
| 编辑 | GET `/Platform/McpServer/Edit?Id={id}`；POST `/Platform/McpServer/Edit?Id={id}` | Cube 默认 |
| 详情 | GET `/Platform/McpServer/Detail?id={id}` | Cube 默认 |
| 删除 | POST `/Platform/McpServer/Delete` | Cube 默认 |

视图路径 `Stardust.Web/Areas/Platform/Views/McpServer/` **不存在**（盘点时 Test-Path 为否）；该路径下**无任何** `.cshtml`。列表与表单沿用 Cube 默认视图，无 `Index.cshtml`、无 `_List_Search.cshtml`、无 `_List_Toolbar_Custom.cshtml`、无 `_Form_*.cshtml`。

### 谁链进来

| 页签/入口文案 | URL | 文件:行号 |
|---------------|-----|-----------|
| 平台侧栏 MCP 服务器 | `/Platform/McpServer` | `McpServerController.cs:15`（`[Menu(25, true, Icon = "fa-server")]`） |

`Stardust.Web/Views/Shared/_App_Nav.cshtml`、`Stardust.Web/Views/Shared/_Node_Nav.cshtml`、`Stardust.Web/Views/Shared/_Project_Nav.cshtml` 全文未出现 `/Platform/McpServer` 或 `McpServer`（已检索 `Stardust.Web/Views/Shared`，无匹配）。

全仓库 `Stardust.Web` 内除本控制器外，**未在源码确认**其它页面链向 `/Platform/McpServer` 的列表或编辑 URL。

### 本页链出去

本控制器 `ListFields` 静态块**未**配置链接列或自定义行按钮（`McpServerController.cs:19-24`）。

Cube 默认行操作（编辑、删除、详情）按钮文案：**未在源码确认**；本 Area 下无 `Views/McpServer/_List_Data` 定制。

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| S01 | 打开 MCP 服务器列表 | 侧栏 `[Menu(25, true)]` | GET `/Platform/McpServer` | Cube 分页参数 | 渲染 Cube 默认列表 + 静态 `ListFields` 配置（`McpServerController.cs:19-24`） | 未在源码确认鉴权失败表现 |
| S02 | 列表高级查询 / 导出 Excel / 导出 Json / 分享页 | Cube 列表查询与标准导出（`Search` 注释，`McpServerController.cs:26`） | GET `/Platform/McpServer` 及 Cube 导出等价路径 | `enable`、`projectId`、`dtStart`、`dtEnd`、`Q`（`McpServerController.cs:31-37`） | 调用 `McpServer.Search(enable, projectId, start, end, Q, p)`（`McpServerController.cs:37`）；`enable != null` 时按启用过滤（`MCP服务器.Biz.cs:80`）；`projectId > 0` 时按项目过滤（`MCP服务器.Biz.cs:81`）；`UpdateTime` 落在 `dtStart`～`dtEnd`（`MCP服务器.Biz.cs:82`）；`Q` 非空时 `SearchWhereByKeys`（`MCP服务器.Biz.cs:83`） | `enable` 为 null 时不过滤启用（`MCP服务器.Biz.cs:80`）；`projectId` 为 0 时不过滤项目（`MCP服务器.Biz.cs:81`）；`Q` 为空时不追加关键字条件（`MCP服务器.Biz.cs:83`）；`SearchWhereByKeys` 命中哪些字段：**未在源码确认**（本实体无本地重写，实现位于 XCode 基类） |
| S03 | 标准新增 / 编辑 / 详情 / 删除 | Cube 默认工具栏与行操作 | GET+POST `/Platform/McpServer/Add`；GET+POST `/Platform/McpServer/Edit?Id=`；GET `/Platform/McpServer/Detail?id=`；POST `/Platform/McpServer/Delete` | 实体表单字段（见 §5） | 标准 Cube 持久化；保存时实体 `Valid`：有脏数据且 `Name` 非空（`MCP服务器.Biz.cs:48-57`）；元数据拦截器 `TimeInterceptor`、`IPInterceptor`（`AllowEmpty = false`，`MCP服务器.Biz.cs:37-39`） | `Name` 为空抛 `ArgumentNullException`，消息键 `Name cannot be empty.`（`MCP服务器.Biz.cs:54`）；无脏数据时 `Valid` 直接返回 true（`MCP服务器.Biz.cs:50-51`）；各操作权限文案：**未在源码确认** |

## 4. 列表

### 搜索控件（以 cshtml 为准）

本控制器视图目录**不存在**，**未在 cshtml 画出**任何搜索控件。

以下参数仅在 `Search(Pager p)` 中读取，是否由 Cube 默认 UI、URL 或导出请求携带：**未在源码确认**：

| 参数名 | 含义 | 证据 |
|--------|------|------|
| `enable` | 启用布尔 | `McpServerController.cs:31`、`MCP服务器.Biz.cs:80` |
| `projectId` | 项目编号（`GalaxyProject.Id`，0 表示不过滤） | `McpServerController.cs:32`、`MCP服务器.Biz.cs:81` |
| `dtStart` | 更新时间区间起点 | `McpServerController.cs:34`、`MCP服务器.Biz.cs:82` |
| `dtEnd` | 更新时间区间终点 | `McpServerController.cs:35`、`MCP服务器.Biz.cs:82` |
| `Q` | 关键字 | `McpServerController.cs:37`、`MCP服务器.Biz.cs:83` |

是否存在 Cube 默认关键字框：**未在源码确认**。

### 列

静态构造（`McpServerController.cs:19-24`）：

- **移除列表字段**：`CreateIP`、`UpdateIP`（`McpServerController.cs:22`）
- **移除创建元数据列**：`RemoveCreateField()`（`McpServerController.cs:23`）
- **移除备注列**：`RemoveRemarkField()`（`McpServerController.cs:23`）

按同仓库其它盘点对 Cube 扩展的引用，`RemoveCreateField()` 移除列表列：`CreateUserID`、`CreateUser`、`CreateUserName`、`CreateTime`、`CreateIP`；`RemoveRemarkField()` 移除：`Remark`、`Description`（扩展方法实现位于 NewLife.Cube `FieldCollection`，本仓库未包含源码）。本实体无 `CreateUser`/`UpdateUser` 字段，但含 `CreateTime`、`CreateIP`、`Remark`（`MCP服务器.cs:74-112`）。

| 列/显示名 | 字段 | 列表是否展示 |
|-----------|------|--------------|
| 编号 | Id | 是（`MCP服务器.cs:26-32`） |
| 名称 | Name | 是（`MCP服务器.cs:34-40`，`Master = true`） |
| 远端地址 | Url | 是（`MCP服务器.cs:42-48`） |
| 启用 | Enable | 是（`MCP服务器.cs:50-56`） |
| 工具数 | ToolCount | 是（`MCP服务器.cs:58-64`） |
| 项目编号 | ProjectId | 是（`MCP服务器.cs:66-72`） |
| 创建时间 | CreateTime | **否**（`RemoveCreateField` 语义，见上） |
| 更新时间 | UpdateTime | 是（`MCP服务器.cs:90-96`） |
| 创建地址 | CreateIP | **否**（`RemoveField` + `RemoveCreateField`，`McpServerController.cs:22-23`） |
| 更新地址 | UpdateIP | **否**（`RemoveField`，`McpServerController.cs:22`） |
| 备注 | Remark | **否**（`RemoveRemarkField`，`McpServerController.cs:23`） |

**未**配置自定义链接列、Trace 列、操作列。

### 行操作

Cube 默认行操作（编辑、删除、详情）按钮文案：**未在源码确认**；无 `Views/McpServer/_List_Data`、无 `Views/McpServer/_List_Toolbar_Custom.cshtml`。

### 工具栏

无自定义 `Views/McpServer/_List_Toolbar_*.cshtml`。Cube 默认「添加」、导出 Excel、导出 Json、批量删除：**未在源码确认**文案与可见性；`RemoveCreateField` 是否隐藏「添加」：**未在源码确认**。

### 图表

无。

## 5. 表单与副作用

无 `Views/McpServer/_Form_*.cshtml` 定制；新增/编辑为 Cube 默认表单（字段集为实体元数据；列表隐藏的 `Remark`、`CreateIP`、`UpdateIP` 在表单是否展示：**未在源码确认** Cube 是否按 `ListFields` 同步隐藏表单项）。

实体可编辑属性（元数据，供默认表单渲染参考）：

| 显示名 | 字段 | 证据 |
|--------|------|------|
| 名称 | Name | `MCP服务器.cs:34-40` |
| 远端地址 | Url | `MCP服务器.cs:42-48`（库列可空） |
| 启用 | Enable | `MCP服务器.cs:50-56` |
| 工具数 | ToolCount | `MCP服务器.cs:58-64` |
| 项目编号 | ProjectId | `MCP服务器.cs:66-72` |
| 备注 | Remark | `MCP服务器.cs:74-80` |
| 创建时间 | CreateTime | `MCP服务器.cs:82-88` |
| 更新时间 | UpdateTime | `MCP服务器.cs:90-96` |
| 创建地址 | CreateIP | `MCP服务器.cs:98-104` |
| 更新地址 | UpdateIP | `MCP服务器.cs:106-112` |

| 副作用 | 说明 | 证据 |
|--------|------|------|
| 验证 | 有脏数据且 `Name` 为空时抛参数异常；否则 `base.Valid` | `MCP服务器.Biz.cs:48-57` |
| 时间 / IP 拦截 | `TimeInterceptor`；`IPInterceptor` 且 `AllowEmpty = false` | `MCP服务器.Biz.cs:37-39` |
| 变更日志 | 控制器**未**设置 `LogOnChange` | `McpServerController.cs:1-39` 全文无 `LogOnChange` |
| 自动创建关联 / 连带写表 | **无** | 控制器无 `OnInsert`/`OnUpdate`/`Valid` 重写；`MCP服务器.Biz.cs:89-90` 业务操作区为空 |

无加密字段、无只读 Token 类逻辑、无控制器级 `EditFormFields.RemoveField` 配置。

## 6. 接口一览

| 类型 | 动词 | 路径 | 权限 | 返回 |
|------|------|------|------|------|
| 列表 / 分页 | GET | `/Platform/McpServer` | Cube `[EntityAuthorize]` 默认 | 页面或 JSON |
| 新增 | GET / POST | `/Platform/McpServer/Add` | 默认 | 页面或 JSON |
| 编辑 | GET / POST | `/Platform/McpServer/Edit?Id={id}` | 默认 | 页面或 JSON |
| 详情 | GET | `/Platform/McpServer/Detail?id={id}` | 默认 | 页面或 JSON |
| 删除 | POST | `/Platform/McpServer/Delete` | 默认 | 页面或 JSON |
| Search 重写 | GET（列表 / GetPage / 导出 Excel / 导出 Json / 分享页） | 与列表相同查询参数 | 默认 | 走 `Search(Pager)`（`McpServerController.cs:29-38`） |

WebApi 侧为标准 `WebEntityController<McpServer>` 路由（如 `/api/Platform/McpServer` 及 REST 动词），**未在源码确认**各动词精确路径模板（Cube 基类定义不在本仓库）。

**无**控制器内声明的自定义 Action（无额外 public Action、无带路由的业务 `[HttpGet]`/`[HttpPost]` 方法；`McpServerController.cs:1-39` 仅含静态构造与 `Search` 重写）。

## 7. WebApi 差异

| 项 | MVC（`Stardust.Web/Areas/Platform/Controllers/McpServerController.cs`） | WebApi（`Stardust.WebApi/Areas/Platform/Controllers/McpServerController.cs`） |
|----|---------------------------------------------------------------------------|-------------------------------------------------------------------------------|
| 基类 | `EntityController<McpServer>`（`:17`） | `WebEntityController<McpServer>`（`:16`） |
| `[Menu]` / 区域 | `[Menu(25, true, Icon = "fa-server")]`、`[PlatformArea]`（`:15-16`） | 相同（`:14-15`） |
| 静态 `ListFields` | `RemoveField("CreateIP","UpdateIP")`、`RemoveCreateField()`、`RemoveRemarkField()`（`:21-23`） | 相同（`:20-22`） |
| `Search(Pager)` | `enable`、`projectId`、`dtStart`、`dtEnd`、`Q` → `McpServer.Search`（`:29-37`） | 相同（`:28-36`） |

**自定义 Action**：MVC 与 WebApi **均无**。

**WebApi 缺失的 HTTP Action：无。**

**行为差异（非 Action）**：WebApi 不提供 MVC 6680 端 Razor 列表/表单页；查询与列表列配置语义与 MVC 一致。

### 2026-11-04 WebApi 补齐记录

- 核验：MVC 与 WebApi 的 McpServerController.cs 逐行 diff（忽略行尾），基线 HEAD 89c6a95f；对照本文 §3/§5/§6。
- 结论：除基类 EntityController→WebEntityController 外逐行一致（Search：enable、projectId>0、dtStart/dtEnd 过滤 UpdateTime、Q）。
- 处理：新增 Action 0 个、修改 0 处；不补项：无。
- 差距矩阵：.temp/gap/platform.md；构建 0 错误。

## 8. 新前端必须保留

- [ ] 侧栏 MCP 服务器入口（`[Menu(25, true, Icon = "fa-server")]`，`McpServerController.cs:15`）
- [ ] 列表列：展示 Id、Name、Url、Enable、ToolCount、ProjectId、UpdateTime；不展示 CreateTime、CreateIP、UpdateIP、Remark（与 `McpServerController.cs:21-23` 一致）
- [ ] 列表查询语义：`enable`、`projectId`（>0 才过滤）、`UpdateTime` 区间（`dtStart`/`dtEnd`）、关键字 `Q`（无 cshtml 搜索控件时的 API/URL 契约）
- [ ] 列表查询与导出 Excel、导出 Json、分享页共用同一 `Search` 逻辑（`McpServerController.cs:26` 注释）
- [ ] 标准新增 / 编辑 / 详情 / 删除（路径见 §2）
- [ ] 保存：`Name` 必填（`MCP服务器.Biz.cs:54`）；时间 / IP 拦截器行为（`MCP服务器.Biz.cs:37-39`）
- [ ] 表单字段：名称、远端地址、启用、工具数、项目编号、备注及审计字段（默认 Cube 全集；列表隐藏项在表单是否展示实现时与 Cube 对齐）

## 9. 证据

- `Stardust.Web/Areas/Platform/Controllers/McpServerController.cs`
- `Stardust.WebApi/Areas/Platform/Controllers/McpServerController.cs`
- `Stardust.Web/Areas/Platform/PlatformArea.cs`
- `Stardust.Data/Platform/MCP服务器.cs`
- `Stardust.Data/Platform/MCP服务器.Biz.cs`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`（无 McpServer 链，检索）
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`（无 McpServer 链，检索）
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`（无 McpServer 链，检索）

视图目录 `Stardust.Web/Areas/Platform/Views/McpServer/`：不存在，无 `.cshtml` 可读文件。
