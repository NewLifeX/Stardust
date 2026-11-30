# 网关路由（Gateway/GatewayRoute）

> 块：网关  
> MVC：`Stardust.Web/Areas/Gateway/Controllers/GatewayRouteController.cs`  
> WebApi：`Stardust.WebApi/Areas/Gateway/Controllers/GatewayRouteController.cs`（2026-11-04 复核：与 MVC 除 UTF-8 BOM 外逐字节一致、内容 0 差异，无缺失 Action）  
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(20, true, Icon = "fa-route")]`（`Stardust.Web/Areas/Gateway/Controllers/GatewayRouteController.cs:13`），进入 **网关管理** 区域侧栏菜单（区域显示名「网关管理」，`Stardust.Web/Areas/Gateway/GatewayArea.cs:7-8`）。实体描述为「网关路由。请求匹配规则，定义如何将请求转发到目标集群」（`Stardust.Data/Gateway/网关路由.cs:17-20`）。

在控制台维护反向代理的**路由规则**：按域名、路径、HTTP 方法、请求头等匹配条件，将流量转发到目标**网关集群**；可配置优先级、启用状态、去前缀、WebSocket、静态文件托管与 SPA 回退等。保存时实体层校验名称必填，开启静态文件路由时静态根目录必填。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Gateway/GatewayRoute`、`/Gateway/GatewayRoute/Index` | Cube 标准实体路由；控制器无自定义 Action |
| 新增 | `/Gateway/GatewayRoute/Add` | 标准 Cube CRUD |
| 编辑 | `/Gateway/GatewayRoute/Edit?Id={Id}` | 标准 Cube CRUD |
| 删除 | `/Gateway/GatewayRoute/Delete` | 标准 Cube CRUD（具体 HTTP 动词由框架表单/链接决定，未在视图目录确认） |

视图目录 **`Stardust.Web/Areas/Gateway/Views/GatewayRoute` 不存在**（仓库内无该路径下任何 `.cshtml`）；列表、搜索、表单均沿用 Cube 默认模板。

### 谁链进来

| 来源 | 页签/文案 | URL | 文件:行号 |
|------|-----------|-----|-----------|
| 网关管理侧栏菜单 | 网关路由（菜单序 20，`Icon = "fa-route"`） | `/Gateway/GatewayRoute` | `GatewayRouteController.cs:13` |
| 应用顶栏 `_App_Nav.cshtml` | **无**指向本页 | — | 通读 `_App_Nav.cshtml`，无 `Gateway` / `GatewayRoute` 字符串 |
| 节点顶栏 `_Node_Nav.cshtml` | **无** | — | 通读 `_Node_Nav.cshtml:18-30`，无本页链接 |
| 项目顶栏 `_Project_Nav.cshtml` | **无** | — | 通读 `_Project_Nav.cshtml:15-24`，无本页链接 |
| 其它 MVC 控制器 / cshtml | **无** | — | 全仓库 `Stardust.Web` 内除本控制器外无 `/Gateway/GatewayRoute` 链接 |

说明：`Search` 读取 `projectId`（`GatewayRouteController.cs:38`），但三条导航均未链入本页；若 URL 手动携带 `projectId`，会参与过滤（`Stardust.Data/Gateway/网关路由.cs:407`）。

### 本页链出去

控制器未配置 `ListFields` 链接列或自定义工具栏 URL。行级 **编辑**、**删除** 及工具栏 **新增** 为 Cube 默认（具体按钮文案未在视图目录确认）。无本页定制的列跳转目标。

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| GR-01 | 从菜单打开网关路由列表 | Gateway 侧栏 `[Menu(20, true)]` | GET `/Gateway/GatewayRoute`（Index） | 分页/排序 query | 渲染 Cube 默认列表页 | 登录与权限粒度未在源码确认 |
| GR-02 | 条件查询、分页、排序 | 列表页（搜索区控件见 §4；无自定义 cshtml） | GET `/Gateway/GatewayRoute` / Index | `Search` 读取：`projectId`、`priority`、`clusterId`、`domain`、`stripPrefix`、`enable`、`dtStart`、`dtEnd`、`Q` 及分页参数（`GatewayRouteController.cs:38-48`） | 调用 `GatewayRoute.Search(projectId, priority, clusterId, domain, stripPrefix, null, null, null, null, enable, start, end, p["Q"], p)`（`:48`）；`projectId`/`priority`/`clusterId` ≥0 时精确匹配（`网关路由.cs:407-409`）；`domain` 非空时精确匹配 Domain（`:410`）；`stripPrefix`/`enable` 非 null 时布尔匹配（`:411-416`）；`dtStart`–`dtEnd` 过滤 **UpdateTime**（`:417`，注释 `:398-399`）；`Q` 走 `SearchWhereByKeys`（`:418`，本实体未重写，匹配字段未在源码确认） | 日期解析失败等行为未在源码确认 |
| GR-03 | 新增、编辑、删除路由 | Cube 默认工具栏与行操作 | 标准 Add / Edit / Delete | 表单字段见 §5 | 标准 Insert/Update/Delete；保存前实体 `Valid`：`Name` 非空（`Stardust.Data/Gateway/网关路由.Biz.cs:34`）；`IsStaticRoute==true` 时 `StaticRoot` 非空（`:37-38`）；`UserInterceptor` / `TimeInterceptor` 维护创建者/时间（`:22-23`） | 校验失败抛 `ArgumentNullException` 或 `InvalidOperationException`（`:34-38`） |

## 4. 列表

**独立视图**：`Stardust.Web/Areas/Gateway/Views/GatewayRoute` **目录不存在**，0 个 `.cshtml`，列表与搜索沿用 Cube 默认模板。

### 搜索控件

**未在 cshtml 中确认**（视图目录不存在，无法以 cshtml 控件为准）。

控制器静态注册的 `SearchFields`（供 Cube 默认搜索元数据，**不得据此断言页面上一定存在对应控件**）：`Domain`、`ClusterId`、`Enable`、`Priority`、`CreateTime`（`GatewayRouteController.cs:26-30`）。

`Search` 另读取但 **SearchFields 未注册** 的参数：`projectId`、`stripPrefix`、`Q`；日期参数 `dtStart`、`dtEnd` 在实体查询中作用于 **UpdateTime**，与 `SearchFields` 中的 `CreateTime` 字段名不一致（`GatewayRouteController.cs:45-48`、`网关路由.cs:417`）。

### 列

静态配置（`GatewayRouteController.cs:19-21`）：

- `RemoveCreateField`：`CreateUserID`、`CreateUser`、`CreateUserName`、`CreateTime`、`CreateIP`（`Cube/NewLife.Cube/ViewModels/FieldCollection.cs:344-347`）
- `RemoveUpdateField`：`UpdateUserID`、`UpdateUser`、`UpdateUserName`、`UpdateTime`、`UpdateIP`（`FieldCollection.cs:353-356`）
- `RemoveRemarkField`：`Remark`、`Description`（`FieldCollection.cs:362-365`）
- 列头改写：`Domain` →「域名」；`Path` →「路径」（`GatewayRouteController.cs:20-21`）

无链接列、无虚拟统计列。其余列表列来自实体字段（定义 `Stardust.Data/Gateway/网关路由.cs:30-212`），典型包括：

| 列（DisplayName / 表头） | 字段名 |
|--------------------------|--------|
| 编号 | Id |
| 项目 | ProjectId |
| 项目（映射名） | ProjectName |
| 名称 | Name |
| 启用 | Enable |
| 优先级 | Priority |
| 集群 | ClusterId |
| 集群（映射名） | ClusterName |
| 域名 | Domain |
| 路径 | Path |
| HTTP方法 | Methods |
| 请求头匹配 | Headers |
| 去除前缀 | StripPrefix |
| 添加请求头 | AddHeaders |
| WebSocket | WebSocket |
| 静态文件根目录 | StaticRoot |
| 默认首页 | IndexFile |
| 目录浏览 | DirectoryBrowse |
| 静态文件路由 | IsStaticRoute |
| SPA回退 | SPAFallback |

**列顺序**未在控制器中逐字段写死，完整顺序未在源码确认。

### 行操作

未在视图目录定制。沿用 Cube 实体列表默认 **编辑**、**删除**（是否含 **详情**：未在源码确认）。

### 工具栏

未在视图目录定制。沿用 Cube 默认 **新增** 及框架自带刷新/导出等（本控制器 `Search` 注释未提及导出 Excel/Json，与 `ServiceController` 等不同，未在源码确认是否展示导出按钮）。

### 图表

无。

## 5. 表单与副作用

### 新增表单（`AddFormFields`）

仅移除：`Id`（`GatewayRouteController.cs:23`）。其余实体字段可在新增时编辑，包括：`ProjectId`、`Name`、`Enable`、`Priority`、`ClusterId`、`Domain`、`Path`、`Methods`、`Headers`、`StripPrefix`、`AddHeaders`、`WebSocket`、`StaticRoot`、`IndexFile`、`DirectoryBrowse`、`IsStaticRoute`、`SPAFallback`、`Remark`（字段定义见 `网关路由.cs:38-180`）。

### 编辑表单（`EditFormFields`）

仅移除：`Id`（`GatewayRouteController.cs:24`）。字段集合与新增相同（`Remark` 未从编辑表单移除，与列表隐藏 Remark 列不同）。

### 校验（实体 `Valid`）

- `Name` 为空 → `ArgumentNullException`（`网关路由.Biz.cs:34`）
- `IsStaticRoute==true` 且 `StaticRoot` 为空 → `InvalidOperationException`（`:37-38`）

### 连带写入

`UserInterceptor`、`TimeInterceptor` 在 Insert/Update 时维护创建者/更新者与时间戳（`网关路由.Biz.cs:22-23`）。无自动创建关联集群、无加密字段、无控制器层 `OnInsert` / `OnUpdate` 重写。

### 加密

无（本控制器与实体 Biz 未涉及）。

## 6. 接口一览

| 类型 | 说明 |
|------|------|
| 自定义 Action | **无**（控制器内无 public 自定义方法） |
| 标准 API | Cube 实体接口：`Index`、`GetPage`、`Get`、`Add`、`Edit`、`Delete` 等；列表数据走重写 `Search`（`GatewayRouteController.cs:36-49`） |

## 7. WebApi 差异

`Stardust.WebApi/Areas/Gateway/Controllers/GatewayRouteController.cs` 与 MVC 同名文件**逐行一致**（含 `[Menu]`、`ListFields`、`SearchFields`、`Search` 实现；两文件命名空间均为 `Stardust.Web.Areas.Gateway.Controllers`，WebApi 工程内亦同）。

**自定义 Action：无**；**WebApi 相对 MVC 缺失 Action：无**。

### 2026-11-04 WebApi 补齐记录

- 核验：MVC 与 WebApi 的 GatewayRouteController.cs 逐行 diff（忽略行尾），基线 HEAD 89c6a95f；对照本文 §3/§5/§6。
- 结论：两文件除 MVC 侧 UTF-8 BOM 外逐字节一致（内容 0 差异；含 projectId/priority/clusterId/domain/stripPrefix/enable、dtStart/dtEnd 过滤 UpdateTime、Q）。
- 处理：新增 Action 0 个、修改 0 处；不补项：无。
- 差距矩阵：.temp/gap/platform.md；构建 0 错误。

## 8. 新前端必须保留

- [ ] Gateway 菜单项进入网关路由列表（菜单序 20，`fa-route`）
- [ ] 列表查询语义与 `GatewayRoute.Search` 一致：`projectId`、`priority`、`clusterId`、`domain`、`stripPrefix`、`enable`、`dtStart`/`dtEnd`（过滤 UpdateTime）、`Q`、分页排序
- [ ] 标准新增、编辑、删除；保存时 `Name` 必填；`IsStaticRoute` 为 true 时 `StaticRoot` 必填
- [ ] 列表列：隐藏创建/更新/备注元数据列；`Domain`/`Path` 列头为「域名」「路径」；展示实体业务字段与 `ProjectName`、`ClusterName` 映射列
- [ ] 表单：新增/编辑含除主键外的全部业务字段（含 `Remark`）
- [ ] 无应用/节点/项目顶栏入口时，仍可通过 Gateway 侧栏直达；支持 URL 携带 `projectId` 过滤

## 9. 证据

- `Stardust.Web/Areas/Gateway/Controllers/GatewayRouteController.cs`
- `Stardust.WebApi/Areas/Gateway/Controllers/GatewayRouteController.cs`
- `Stardust.Web/Areas/Gateway/GatewayArea.cs`
- `Stardust.Data/Gateway/网关路由.cs`
- `Stardust.Data/Gateway/网关路由.Biz.cs`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Cube/NewLife.Cube/ViewModels/FieldCollection.cs`（RemoveCreateField / RemoveUpdateField / RemoveRemarkField）
- `Stardust.Web/Areas/Gateway/Views/GatewayRoute/`（**不存在**）
