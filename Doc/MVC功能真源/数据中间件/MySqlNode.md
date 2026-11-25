# MySQL 节点（MySql/MySqlNode）

> 块：数据中间件  
> MVC：`Stardust.Web/Areas/MySql/Controllers/MySqlNodeController.cs`  
> WebApi：`Stardust.WebApi/Areas/MySql/Controllers/MySqlNodeController.cs`（2026-11-04 复核：Refresh/Search 与 MVC 一致，差异仅基类与 UrlEncode 等价改写）  
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(50)]`（`Stardust.Web/Areas/MySql/Controllers/MySqlNodeController.cs:16`，未写 `false`，按 Cube 惯例进入 MySql 区域菜单；区域显示名 `MySql监控`，见 `Stardust.Web/Areas/MySql/MySqlArea.cs:7`；菜单/实体标题取自 `[Description("MySql节点。MySql管理")]`，见 `Stardust.Data/MySqlNodes/MySql节点.cs:19`）。

MySQL 节点页用于登记并维护受监控的 MySQL 实例（地址、端口、认证、所属项目、启用与告警阈值等），从列表进入该节点的监控数据页，或手动触发一次节点指标追踪刷新。实体变更写审计（`LogOnChange = true`，`MySqlNodeController.cs:24`）。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/MySql/MySqlNode` | Cube 默认 Index；控制器无自定义 Index |
| 列表（单节点） | `/MySql/MySqlNode?Id={id}` | `MySqlNodeController.cs:64-68` |
| 编辑 | `/MySql/MySqlNode/Edit?Id={id}` | Cube 默认 |
| 详情 | `/MySql/MySqlNode/Detail?id={id}` | Cube 默认 |
| 行内刷新 | `/MySql/MySqlNode/Refresh?Id={id}` | `MySqlNodeController.cs:42-46`、`83-105` |

**视图目录：** `Stardust.Web/Areas/MySql/Views/MySqlNode` 下无任何 `.cshtml` 文件（MySql 区域整体无 Views 目录文件）。无 `Index.cshtml`、无 `_List_Search.cshtml`、无 `_Form_*.cshtml`、无 `_List_Toolbar_Custom.cshtml`；列表与表单依赖 Cube 默认视图与实体元数据。

### 谁链进来

| 页签/入口文案 | 条件 | URL | 文件:行号 |
|---------------|------|-----|-----------|
| MySql 区域菜单 | `[Menu(50)]` | `/MySql/MySqlNode` | `MySqlNodeController.cs:16` |

`_App_Nav.cshtml`、`_Node_Nav.cshtml`、`_Project_Nav.cshtml` 全文未出现 `/MySql/MySqlNode`（已检索 `Stardust.Web/Views/Shared/` 下上述三个文件，无 `MySql` 匹配）。

### 本页链出去

| 列/按钮文案 | 目标 URL | 打开方式 | 行为说明 | 文件:行号 |
|-------------|----------|----------|----------|-----------|
| `{ProjectName}`（项目列） | `/Platform/GalaxyProject?projectId={ProjectId}` | `_frame` | 打开所属星系项目 | `MySqlNodeController.cs:31-33` |
| 监控 | `/MySql/MySqlData?mysqlId={Id}` | 未设置 `Target`（Cube 默认） | 按节点 Id 进入 MySQL 监控数据列表 | `MySqlNodeController.cs:36-39` |
| 刷新 | `/MySql/MySqlNode/Refresh?Id={Id}` | `DataAction = "action"` | Ajax 调自定义 `Refresh`；成功 `JsonRefresh` | `MySqlNodeController.cs:42-46`、`83-105` |
| 审计日志 | `/Admin/Log?category=MySql节点&linkId={Id}`（`category` 经 UrlEncode） | `_frame` | 查看该节点关联管理日志 | `MySqlNodeController.cs:49-53` |

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| F01 | 打开 MySQL 节点列表 | MySql 菜单 `[Menu(50)]` | GET `/MySql/MySqlNode` | Cube 分页参数 | 展示节点列表 | 未在源码确认鉴权失败表现 |
| F02 | 只查看单个节点 | URL `Id` | GET `/MySql/MySqlNode?Id={id}` | `Id` | `nodeId > 0` 时 `FindById` 后仅返回该节点数组（`MySqlNodeController.cs:64-68`） | 节点不存在时返回空列表：**未在源码确认** |
| F03 | 按地址/端口/项目/启用/更新时间/关键字筛选 | 无自定义搜索 cshtml；URL 或它页带参 | GET `/MySql/MySqlNode` | `server`、`port`、`projectId`、`enable`、`dtStart`、`dtEnd`、`Q` | 传入 `MySqlNode.Search(...)`（`MySqlNodeController.cs:71-79`） | 列表页搜索区具体控件：**未在源码确认**（依赖 Cube 默认） |
| F04 | 浏览分页列表 | Cube 默认 | GET `/MySql/MySqlNode` | 分页 | 当前页 `Search(p)` 结果 | 标准 Cube 行为 |
| F05 | 点击项目名打开星系项目 | 列表项目列 | GET `/Platform/GalaxyProject?projectId={ProjectId}` | `ProjectId` | `_frame` 内打开 | `MySqlNodeController.cs:31-33` |
| F06 | 打开该节点监控数据 | 列表「监控」列 | GET `/MySql/MySqlData?mysqlId={Id}` | `mysqlId` | 进入 MySQL 数据列表（`MySqlDataController.Search` 读 `mysqlId`，见 `Stardust.Web/Areas/MySql/Controllers/MySqlDataController.cs:25-30`） | `MySqlNodeController.cs:36-39` |
| F07 | 手动刷新节点指标 | 列表「刷新」列 | Cube `DataAction="action"` → `/MySql/MySqlNode/Refresh?Id={Id}` | `Id`（Action 形参 `id`） | `_mySqlService.TraceNode(node)`（`MySqlNodeController.cs:92`）；写成功审计日志（`94`）；`JsonRefresh($"刷新[{node}]成功！")`（`104`） | 需 `[EntityAuthorize(PermissionFlags.Update)]`（`82`）；异常写失败日志并 `throw`（`97-100`）；`node == null` 仍返回 `JsonRefresh`（`85-104`） |
| F08 | 打开节点审计日志 | 列表「审计日志」列 | GET `/Admin/Log?category=...&linkId={Id}` | `linkId` | `_frame` 内打开 | `MySqlNodeController.cs:49-53` |
| F09 | 标准 Cube 增删改查 | Cube 默认工具栏/表单 | GetPage / Get / Insert / Update / Delete / Detail | — | `Search` 重写（`62-80`）；`LogOnChange = true`（`24`）；无 `OnInsert`/`OnUpdate`/`Valid` 重写 | 列表已 `RemoveCreateField()`（`27`）；无 `_Form_*.cshtml` |

## 4. 列表

### 搜索控件（以 cshtml 为准）

无 `Stardust.Web/Areas/MySql/Views/MySqlNode/_List_Search.cshtml` 或同目录其它 cshtml。页面上实际展示的搜索控件：**未在源码确认**（Cube 默认高级搜索是否暴露 `Search` 所用参数：**未在源码确认**）。

`Search` 实际读取的 URL/分页键（供对账）：`Id`、`server`、`port`、`projectId`、`enable`、`dtStart`、`dtEnd`、`Q`（`MySqlNodeController.cs:64-79`）。

### 列

**从列表移除的字段（不在列表展示）**

| 字段 | 文件:行号 |
|------|-----------|
| WebHook | `MySqlNodeController.cs:26` |
| AlarmConnections | `MySqlNodeController.cs:26` |
| AlarmQPS | `MySqlNodeController.cs:26` |
| AlarmSlowQuery | `MySqlNodeController.cs:26` |
| UpdateUser | `MySqlNodeController.cs:28` |
| UpdateUserID | `MySqlNodeController.cs:28` |
| UpdateIP | `MySqlNodeController.cs:28` |
| Remark | `MySqlNodeController.cs:28` |
| 创建相关列（`RemoveCreateField()`） | `MySqlNodeController.cs:27` |

**仍可能在列表展示的实体字段（未在 `RemoveField` 中删除）**

| 列名（DisplayName） | 字段 | 链接 | 文件:行号 |
|---------------------|------|------|-----------|
| 编号 | Id | 无 | `Stardust.Data/MySqlNodes/MySql节点.cs:25-31` |
| 项目 | ProjectId | 无 | `Stardust.Data/MySqlNodes/MySql节点.cs:33-39` |
| 项目（名称） | ProjectName | `/Platform/GalaxyProject?projectId={ProjectId}`，`_frame` | `MySqlNodeController.cs:31-33`；映射 `Stardust.Data/MySqlNodes/MySql节点.cs:304-306` |
| 名称 | Name | 无 | `Stardust.Data/MySqlNodes/MySql节点.cs:41-47` |
| 分类 | Category | 无 | `Stardust.Data/MySqlNodes/MySql节点.cs:49-55` |
| 地址 | Server | 无 | `Stardust.Data/MySqlNodes/MySql节点.cs:57-63` |
| 端口 | Port | 无 | `Stardust.Data/MySqlNodes/MySql节点.cs:65-71` |
| 用户名 | UserName | 无 | `Stardust.Data/MySqlNodes/MySql节点.cs:73-79` |
| 密码 | Password | 无 | `Stardust.Data/MySqlNodes/MySql节点.cs:81-87` |
| 数据库 | DatabaseName | 无 | `Stardust.Data/MySqlNodes/MySql节点.cs:89-95` |
| 版本 | Version | 无 | `Stardust.Data/MySqlNodes/MySql节点.cs:97-103` |
| 启用 | Enable | 无 | `Stardust.Data/MySqlNodes/MySql节点.cs:105-111` |
| 更新时间 | UpdateTime | 无 | `Stardust.Data/MySqlNodes/MySql节点.cs:203-210` |

**虚拟链接列（源字段均为 UpdateTime）**

| 表头 | 字段名 | 目标 | 交互 | 文件:行号 |
|------|--------|------|------|-----------|
| 监控 | Monitor | `/MySql/MySqlData?mysqlId={Id}` | 导航 | `MySqlNodeController.cs:36-39` |
| 刷新 | Refresh | `/MySql/MySqlNode/Refresh?Id={Id}` | `DataAction = "action"`，Ajax 刷新 | `MySqlNodeController.cs:42-46` |
| 审计日志 | Log | `/Admin/Log?category=MySql节点&linkId={Id}` | `_frame` | `MySqlNodeController.cs:49-53` |

列在页面上的**完整顺序**是否等于上表顺序：依赖 Cube GetPage 元数据，**未在源码确认**。

### 行操作

本视图目录无自定义行内按钮 cshtml。

### 工具栏

无 `_List_Toolbar_*.cshtml`。标准 Cube 工具栏是否展示新增/编辑/删除及与 `RemoveCreateField()` 的关系：**未在源码确认**。

### 图表

无。

## 5. 表单与副作用

无 `_Form_*.cshtml`。编辑/新增表单字段来自实体元数据；告警类字段带 `[Category("告警")]`（`Stardust.Data/MySqlNodes/MySql节点.cs:115-147`），列表中已隐藏告警列但表单仍可能存在。

**实体层（非本控制器重写）**

- 拦截器：`UserInterceptor`、`TimeInterceptor`、`IPInterceptor`（`Stardust.Data/MySqlNodes/MySql节点.Biz.cs:42-44`）。
- `Valid`：仅调用 `base.Valid`，无额外业务（`Stardust.Data/MySqlNodes/MySql节点.Biz.cs:53-79`）。
- `GetCategoryList()`：供 Cube 前台类别下拉缓存（`Stardust.Data/MySqlNodes/MySql节点.Biz.cs:136-138`）；本控制器 `Search` 未读 `category` 参数。

**保存副作用**

- `LogOnChange = true`：实体变更写审计（`MySqlNodeController.cs:24`）。
- 本控制器无 `OnInsert` / `OnUpdate` 重写。

密码字段在实体为明文列（`Stardust.Data/MySqlNodes/MySql节点.cs:81-87`）；编辑页是否掩码显示：**未在源码确认**。

## 6. 接口一览

| 接口 | 说明 | 权限 | 返回 |
|------|------|------|------|
| 标准 Cube 列表/CRUD | Index / GetPage / Get / Insert / Update / Delete / Detail | 未在源码确认 | 分页 JSON + 元数据；`Search` 见 `62-80` |
| `Refresh` | 追踪 MySQL 节点指标 | `[EntityAuthorize(PermissionFlags.Update)]`（`82`） | `JsonRefresh("刷新[{node}]成功！")`（`104`） |

## 7. WebApi 差异

| 项 | MVC | WebApi |
|----|-----|--------|
| 基类 | `EntityController<MySqlNode>`（`Stardust.Web/Areas/MySql/Controllers/MySqlNodeController.cs:18`） | `WebEntityController<MySqlNode>`（`Stardust.WebApi/Areas/MySql/Controllers/MySqlNodeController.cs:18`） |
| 命名空间 | `Stardust.Web.Areas.MySql.Controllers`（`Stardust.Web/Areas/MySql/Controllers/MySqlNodeController.cs:13`） | 同为 `Stardust.Web.Areas.MySql.Controllers`（`Stardust.WebApi/Areas/MySql/Controllers/MySqlNodeController.cs:13`） |
| `Search` / `Refresh` / 列表链接列静态配置 | 有 | 有（逻辑与 MVC 一致，`Stardust.WebApi/Areas/MySql/Controllers/MySqlNodeController.cs:22-105`） |

**WebApi 缺失自定义 Action：无（`Refresh` 均有对应）。**

### 2026-11-04 WebApi 补齐记录

- 核验：MVC 与 WebApi 的 MySqlNodeController.cs 逐行 diff（忽略行尾），基线 HEAD 89c6a95f；对照本文 §3/§5/§6。
- 结论：Refresh、Search 与列表配置逐行一致（Refresh 在 WebApi 已有：GET /api/MySql/MySqlNode/Refresh?Id=，EntityAuthorize(Update)，TraceNode+审计日志+JsonRefresh）。差异仅两处：基类 EntityController→WebEntityController（宿主适配）；审计日志列 HttpUtility→WebUtility UrlEncode（等价）。
- 处理：新增 Action 0 个、修改 0 处；不补项：无。
- 差距矩阵：.temp/gap/platform.md；构建 0 错误。

## 8. 新前端必须保留

- [ ] MySql 菜单 `[Menu(50)]` → `/MySql/MySqlNode`
- [ ] URL 筛选：`Id` 单节点、`server`、`port`、`projectId`、`enable`、`dtStart`、`dtEnd`、`Q`（与 `Search` 一致）
- [ ] 列表列：实体字段（含密码列是否展示需与 MVC 一致）+ 项目名链接 + 监控/刷新/审计日志三列
- [ ] 监控列 → `/MySql/MySqlData?mysqlId={Id}`
- [ ] 刷新列 → `/MySql/MySqlNode/Refresh?Id={Id}`（Ajax，`DataAction="action"` 语义）
- [ ] 审计日志列 → `/Admin/Log?category=MySql节点&linkId={Id}`，`target=_frame`
- [ ] 项目列 → `/Platform/GalaxyProject?projectId={ProjectId}`，`target=_frame`
- [ ] `Refresh`：Update 权限；`TraceNode`；成功/失败审计日志
- [ ] 变更审计（`LogOnChange`）
- [ ] 标准 CRUD（无控制器级 `OnInsert`/`OnUpdate` 额外逻辑）

## 9. 证据

- `Stardust.Web/Areas/MySql/Controllers/MySqlNodeController.cs`
- `Stardust.WebApi/Areas/MySql/Controllers/MySqlNodeController.cs`
- `Stardust.Web/Areas/MySql/MySqlArea.cs`
- `Stardust.Web/Areas/MySql/Controllers/MySqlDataController.cs`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Stardust.Data/MySqlNodes/MySql节点.cs`
- `Stardust.Data/MySqlNodes/MySql节点.Biz.cs`

（已确认 `Stardust.Web/Areas/MySql/Views/MySqlNode/` 无 `.cshtml`；功能清单 §3 共 9 条。）
