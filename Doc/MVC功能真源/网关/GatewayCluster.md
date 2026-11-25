# 网关集群（Gateway/GatewayCluster）

> 块：网关  
> MVC：`Stardust.Web/Areas/Gateway/Controllers/GatewayClusterController.cs`  
> WebApi：`Stardust.WebApi/Areas/Gateway/Controllers/GatewayClusterController.cs`（2026-11-04 复核：与 MVC 逐字节一致，无缺失 Action）  
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(40, true, Icon = "fa-cubes")]`（`Stardust.Web/Areas/Gateway/Controllers/GatewayClusterController.cs:13`），进入 **网关管理** 区域侧栏菜单（区域显示名「网关管理」，`Stardust.Web/Areas/Gateway/GatewayArea.cs:7-8`）。实体描述为「网关集群。后端服务器集群，定义了负载均衡策略和健康检查配置」（`Stardust.Data/Gateway/网关集群.cs:17-20`）。

在控制台维护**后端服务器集群**：配置负载均衡算法、健康检查路径/间隔/超时与连续成功/失败阈值、会话保持及启用状态；列表展示当前集群下**健康且启用**的节点数量（`ActiveNodes`）。删除集群时会先删除其下全部网关节点记录（`Stardust.Data/Gateway/网关集群.Biz.cs:47-50`），不会在本实体 Biz 中自动删除网关路由。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Gateway/GatewayCluster`、`/Gateway/GatewayCluster/Index` | Cube 标准实体路由；控制器无自定义 Action |
| 新增 | `/Gateway/GatewayCluster/Add` | 标准 Cube CRUD |
| 编辑 | `/Gateway/GatewayCluster/Edit?Id={Id}` | 标准 Cube CRUD |
| 删除 | `/Gateway/GatewayCluster/Delete` | 标准 Cube CRUD（具体 HTTP 动词由框架表单/链接决定，未在视图目录确认） |

视图目录 **`Stardust.Web/Areas/Gateway/Views/GatewayCluster` 不存在**（仓库内无该路径下任何 `.cshtml`）；列表、搜索、表单均沿用 Cube 默认模板。

### 谁链进来

| 来源 | 页签/文案 | URL | 文件:行号 |
|------|-----------|-----|-----------|
| 网关管理侧栏菜单 | 网关集群（菜单序 40，`Icon = "fa-cubes"`） | `/Gateway/GatewayCluster` | `GatewayClusterController.cs:13` |
| 应用顶栏 `_App_Nav.cshtml` | **无**指向本页 | — | 通读 `Stardust.Web/Views/Shared/_App_Nav.cshtml`，无 `Gateway` / `GatewayCluster` 字符串 |
| 节点顶栏 `_Node_Nav.cshtml` | **无** | — | 通读 `Stardust.Web/Views/Shared/_Node_Nav.cshtml:18-30`，无本页链接 |
| 项目顶栏 `_Project_Nav.cshtml` | **无** | — | 通读 `Stardust.Web/Views/Shared/_Project_Nav.cshtml:15-24`，无本页链接 |
| 其它 MVC 控制器 / cshtml | **无** | — | 全仓库 `Stardust.Web` 内除本控制器外无 `/Gateway/GatewayCluster` 链接 |

说明：`Search` 读取 `projectId`（`GatewayClusterController.cs:36`），但三条导航均未链入本页；若 URL 手动携带 `projectId`，会参与过滤（`Stardust.Data/Gateway/网关集群.cs:290`）。

### 本页链出去

控制器未配置 `ListFields` 链接列或自定义工具栏 URL。行级 **编辑**、**删除** 及工具栏 **新增** 为 Cube 默认（具体按钮文案未在视图目录确认）。无本页定制的列跳转目标。

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| GC-01 | 从菜单打开网关集群列表 | Gateway 侧栏 `[Menu(40, true)]` | GET `/Gateway/GatewayCluster`（Index） | 分页/排序 query | 渲染 Cube 默认列表页 | 登录与权限粒度未在源码确认 |
| GC-02 | 条件查询、分页、排序 | 列表页（搜索区控件见 §4；无自定义 cshtml） | GET `/Gateway/GatewayCluster` / Index | `Search` 读取：`projectId`、`sessionSticky`、`enable`、`dtStart`、`dtEnd`、`Q` 及分页参数（`GatewayClusterController.cs:36-43`） | 调用 `GatewayCluster.Search(projectId, sessionSticky, enable, start, end, p["Q"], p)`（`:43`）；`projectId` ≥0 时精确匹配 ProjectId（`网关集群.cs:290`）；`sessionSticky`/`enable` 非 null 时布尔匹配（`:291-292`）；`dtStart`–`dtEnd` 过滤 **UpdateTime**（`:293`，注释 `:281-282`）；`Q` 走 `SearchWhereByKeys`（`:294`，本实体未重写，匹配字段未在源码确认） | 日期解析失败等行为未在源码确认 |
| GC-03 | 新增、编辑、删除集群 | Cube 默认工具栏与行操作 | 标准 Add / Edit / Delete | 表单字段见 §5 | 标准 Insert/Update/Delete；保存前实体 `Valid`：`Name` 非空（`Stardust.Data/Gateway/网关集群.Biz.cs:24-25`）；`UserInterceptor` / `TimeInterceptor` 维护创建者/时间（`:17-18`）；**删除**时先 `GatewayNode.DeleteByClusterId(Id)` 再删本行（`:47-50`） | 校验失败抛 `ArgumentNullException`（`:25`）；删除对路由/证书等关联数据的处理未在本 Biz 中实现 |

## 4. 列表

**独立视图**：`Stardust.Web/Areas/Gateway/Views/GatewayCluster` **目录不存在**，0 个 `.cshtml`，列表与搜索沿用 Cube 默认模板。

### 搜索控件

**未在 cshtml 中确认**（视图目录不存在，无法以 cshtml 控件为准）。

控制器静态注册的 `SearchFields`（供 Cube 默认搜索元数据，**不得据此断言页面上一定存在对应控件**）：`LoadBalance`、`SessionSticky`、`Enable`、`CreateTime`（`GatewayClusterController.cs:25-28`）。

`Search` 实际读取的参数：`projectId`、`sessionSticky`、`enable`、`dtStart`、`dtEnd`、`Q`（`GatewayClusterController.cs:36-43`）。**`LoadBalance` 在 SearchFields 中注册但 `Search` 未读取、实体 `Search` 亦无该条件**（`:25`、`:36-43`、`网关集群.cs:286-297`）。日期参数 `dtStart`、`dtEnd` 在实体查询中作用于 **UpdateTime**，与 `SearchFields` 中的 `CreateTime` 字段名不一致（`GatewayClusterController.cs:40-43`、`网关集群.cs:293`）。

### 列

静态配置（`GatewayClusterController.cs:19-20`）：

- `RemoveCreateField`：`CreateUserID`、`CreateUser`、`CreateUserName`、`CreateTime`、`CreateIP`（与 `GatewayRoute.md` 引用的 `FieldCollection.RemoveCreateField` 语义一致，本仓库未 vend Cube 源码路径）
- `RemoveUpdateField`：`UpdateUserID`、`UpdateUser`、`UpdateUserName`、`UpdateTime`、`UpdateIP`
- `RemoveRemarkField`：`Remark`、`Description`
- 追加列：`ActiveNodes`（扩展属性，启用且健康节点计数，`Stardust.Data/Gateway/网关集群.Biz.cs:32`）

无链接列、无虚拟导航列。其余列表列来自实体字段（定义 `Stardust.Data/Gateway/网关集群.cs:27-161`），典型包括：

| 列（DisplayName / 表头） | 字段名 |
|--------------------------|--------|
| 编号 | Id |
| 项目 | ProjectId |
| 项目（映射名） | ProjectName |
| 名称 | Name |
| 负载均衡算法 | LoadBalance |
| 健康检查路径 | HealthPath |
| 健康检查间隔 | HealthInterval |
| 健康检查超时 | HealthTimeout |
| 不健康阈值 | UnhealthyThreshold |
| 健康阈值 | HealthyThreshold |
| 会话保持 | SessionSticky |
| 会话保持标识 | SessionStickyName |
| 启用 | Enable |
| ActiveNodes | ActiveNodes |

**列顺序**未在控制器中逐字段写死，完整顺序未在源码确认。

### 行操作

未在视图目录定制。沿用 Cube 实体列表默认 **编辑**、**删除**（是否含 **详情**：未在源码确认）。

### 工具栏

未在视图目录定制。沿用 Cube 默认 **新增** 及框架自带刷新/导出等（本控制器 `Search` 注释未提及导出 Excel/Json，未在源码确认是否展示导出按钮）。

### 图表

无。

## 5. 表单与副作用

### 新增表单（`AddFormFields`）

仅移除：`Id`（`GatewayClusterController.cs:22`）。其余实体字段可在新增时编辑，包括：`ProjectId`、`Name`、`LoadBalance`、`HealthPath`、`HealthInterval`、`HealthTimeout`、`UnhealthyThreshold`、`HealthyThreshold`、`SessionSticky`、`SessionStickyName`、`Enable`、`Remark`（字段定义见 `网关集群.cs:35-129`；列默认值见 BindColumn `DefaultValue`：`LoadBalance`=`RoundRobin`、`HealthInterval`=`10`、`HealthTimeout`=`3000`、`UnhealthyThreshold`=`3`、`HealthyThreshold`=`2`、`Enable`=`True`，`:56-120`）。

### 编辑表单（`EditFormFields`）

仅移除：`Id`（`GatewayClusterController.cs:23`）。字段集合与新增相同（`Remark` 未从编辑表单移除，与列表隐藏 Remark 列不同）。

### 校验（实体 `Valid`）

- `Name` 为空 → `ArgumentNullException`（`网关集群.Biz.cs:25`）

### 连带写入

- `UserInterceptor`、`TimeInterceptor` 在 Insert/Update 时维护创建者/更新者与时间戳（`网关集群.Biz.cs:17-18`）。
- **删除**：`OnDelete` 调用 `GatewayNode.DeleteByClusterId(Id)` 后 `base.OnDelete()`（`:47-50`）。
- 无控制器层 `OnInsert` / `OnUpdate` 重写；无自动创建关联项目、无加密字段。

### 加密

无（本控制器与实体 Biz 未涉及）。

## 6. 接口一览

| 类型 | 说明 |
|------|------|
| 自定义 Action | **无**（控制器内无 public 自定义方法） |
| 标准 API | Cube 实体接口：`Index`、`GetPage`、`Get`、`Add`、`Edit`、`Delete` 等；列表数据走重写 `Search`（`GatewayClusterController.cs:34-44`） |

## 7. WebApi 差异

`Stardust.WebApi/Areas/Gateway/Controllers/GatewayClusterController.cs` 与 MVC 同名文件**逐行一致**（含 `[Menu]`、`ListFields`、`SearchFields`、`Search` 实现；两文件命名空间均为 `Stardust.Web.Areas.Gateway.Controllers`，WebApi 工程内亦同）。

**自定义 Action：无**；**WebApi 相对 MVC 缺失 Action：无**。

### 2026-11-04 WebApi 补齐记录

- 核验：MVC 与 WebApi 的 GatewayClusterController.cs 逐行 diff（忽略行尾），基线 HEAD 89c6a95f；对照本文 §3/§5/§6。
- 结论：两文件逐字节一致（含 projectId/sessionSticky/enable、dtStart/dtEnd 过滤 UpdateTime、Q；删除级联删 GatewayNode 在实体 Biz 层，双宿主共用 Stardust.Data）。
- 处理：新增 Action 0 个、修改 0 处；不补项：无。
- 差距矩阵：.temp/gap/platform.md；构建 0 错误。

## 8. 新前端必须保留

- [ ] Gateway 菜单项进入网关集群列表（菜单序 40，`fa-cubes`）
- [ ] 列表查询语义与 `GatewayCluster.Search` 一致：`projectId`、`sessionSticky`、`enable`、`dtStart`/`dtEnd`（过滤 UpdateTime）、`Q`、分页排序
- [ ] 标准新增、编辑、删除；保存时 `Name` 必填
- [ ] 删除集群时先删除其下全部 `GatewayNode` 记录（与 `OnDelete` 一致）
- [ ] 列表列：隐藏创建/更新/备注元数据列；展示实体业务字段、`ProjectName` 映射列、`ActiveNodes` 列
- [ ] 表单：新增/编辑含除主键外的全部业务字段（含 `Remark`）
- [ ] 无应用/节点/项目顶栏入口时，仍可通过 Gateway 侧栏直达；支持 URL 携带 `projectId` 过滤

## 9. 证据

- `Stardust.Web/Areas/Gateway/Controllers/GatewayClusterController.cs`
- `Stardust.WebApi/Areas/Gateway/Controllers/GatewayClusterController.cs`
- `Stardust.Web/Areas/Gateway/GatewayArea.cs`
- `Stardust.Data/Gateway/网关集群.cs`
- `Stardust.Data/Gateway/网关集群.Biz.cs`
- `Stardust.Data/Gateway/网关节点.Biz.cs`（`DeleteByClusterId`）
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Stardust.Web/Areas/Gateway/Views/GatewayCluster/`（**不存在**）
