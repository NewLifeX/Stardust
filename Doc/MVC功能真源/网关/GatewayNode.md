# 网关节点（Gateway/GatewayNode）

> 块：网关  
> MVC：`Stardust.Web/Areas/Gateway/Controllers/GatewayNodeController.cs`  
> WebApi：`Stardust.WebApi/Areas/Gateway/Controllers/GatewayNodeController.cs`（2026-11-04 复核：与 MVC 逐字节一致，无缺失 Action）  
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(30, true, Icon = "fa-server")]`（`Stardust.Web/Areas/Gateway/Controllers/GatewayNodeController.cs:13`），进入 **网关管理** 区域侧栏菜单（区域显示名「网关管理」，`Stardust.Web/Areas/Gateway/GatewayArea.cs:7-8`）。实体描述为「网关节点。集群中的后端服务器节点」（`Stardust.Data/Gateway/网关节点.cs:17-23`）。

在控制台维护网关**后端节点**：为某个**网关集群**登记可转发的服务地址、负载权重、启用状态与健康检查相关参数（最大失败次数、失败超时）。`IsHealthy` 为运行时健康状态，列表列头显示为「健康状态」。保存时实体层校验地址必填，并补全权重与失败参数的默认值。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Gateway/GatewayNode`、`/Gateway/GatewayNode/Index` | Cube 标准实体路由；控制器无自定义 Action |
| 新增 | `/Gateway/GatewayNode/Add` | 标准 Cube CRUD |
| 编辑 | `/Gateway/GatewayNode/Edit?Id={Id}` | 标准 Cube CRUD |
| 删除 | `/Gateway/GatewayNode/Delete` | 标准 Cube CRUD（具体 HTTP 动词由框架表单/链接决定，未在视图目录确认） |

视图目录 **`Stardust.Web/Areas/Gateway/Views/GatewayNode` 不存在**（仓库内无该路径下任何 `.cshtml`）；列表、搜索、表单均沿用 Cube 默认模板。

### 谁链进来

| 来源 | 页签/文案 | URL | 文件:行号 |
|------|-----------|-----|-----------|
| 网关管理侧栏菜单 | 网关节点（菜单序 30，`Icon = "fa-server"`） | `/Gateway/GatewayNode` | `GatewayNodeController.cs:13` |
| 应用顶栏 `_App_Nav.cshtml` | **无**指向本页 | — | 通读 `Stardust.Web/Views/Shared/_App_Nav.cshtml:43-87`，无 `Gateway` / `GatewayNode` 字符串 |
| 节点顶栏 `_Node_Nav.cshtml` | **无** | — | 通读 `Stardust.Web/Views/Shared/_Node_Nav.cshtml:18-30`，无本页链接 |
| 项目顶栏 `_Project_Nav.cshtml` | **无** | — | 通读 `Stardust.Web/Views/Shared/_Project_Nav.cshtml:15-24`，无本页链接 |
| 其它 MVC 控制器 / cshtml | **无** | — | 全仓库 `Stardust.Web` 内 `.cshtml` 无 `GatewayNode` 字符串 |

说明：`Search` 读取 `clusterId`（`GatewayNodeController.cs:35`），但三条导航均未链入本页；若 URL 手动携带 `clusterId`，会参与过滤（`Stardust.Data/Gateway/网关节点.cs:258`）。

### 本页链出去

控制器未配置 `ListFields` 链接列或自定义工具栏 URL。行级 **编辑**、**删除** 及工具栏 **新增** 为 Cube 默认（具体按钮文案未在视图目录确认）。无本页定制的列跳转目标。

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| GN-01 | 从菜单打开网关节点列表 | Gateway 侧栏 `[Menu(30, true)]` | GET `/Gateway/GatewayNode`（Index） | 分页/排序 query | 渲染 Cube 默认列表页 | 登录与权限粒度未在源码确认 |
| GN-02 | 条件查询、分页、排序 | 列表页（搜索区控件见 §4；无自定义 cshtml） | GET `/Gateway/GatewayNode` / Index | `Search` 读取：`clusterId`、`address`、`isHealthy`、`enable`、`dtStart`、`dtEnd`、`Q` 及分页参数（`GatewayNodeController.cs:35-43`） | 调用 `GatewayNode.Search(clusterId, address, isHealthy, enable, start, end, p["Q"], p)`（`:43`）；`clusterId` ≥0 时精确匹配 ClusterId（`网关节点.cs:258`）；`address` 非空时精确匹配 Address（`:259`）；`isHealthy`/`enable` 非 null 时布尔匹配（`:260-261`）；`dtStart`–`dtEnd` 过滤 **UpdateTime**（`:262`）；`Q` 走 `SearchWhereByKeys`（`:263`，本实体未重写，匹配字段未在源码确认） | 日期解析失败等行为未在源码确认 |
| GN-03 | 新增、编辑、删除节点 | Cube 默认工具栏与行操作 | 标准 Add / Edit / Delete | 表单字段见 §5 | 标准 Insert/Update/Delete；保存前实体 `Valid`：`Address` 非空（`Stardust.Data/Gateway/网关节点.Biz.cs:33`）；`Weight` ≤0 置为 1（`:35`）；`MaxFails` ≤0 置为 3（`:36`）；`FailTimeout` ≤0 置为 60（`:37`）；`UserInterceptor` / `TimeInterceptor` 维护创建者/时间（`:21-22`） | 地址为空抛 `ArgumentNullException`（`:33`） |

## 4. 列表

**独立视图**：`Stardust.Web/Areas/Gateway/Views/GatewayNode` **目录不存在**，0 个 `.cshtml`，列表与搜索沿用 Cube 默认模板。

### 搜索控件

**未在 cshtml 中确认**（视图目录不存在，无法以 cshtml 控件为准）。

控制器静态注册的 `SearchFields`（供 Cube 默认搜索元数据，**不得据此断言页面上一定存在对应控件**）：`ClusterId`、`IsHealthy`、`Enable`（`GatewayNodeController.cs:25-27`）。

`Search` 另读取但 **SearchFields 未注册** 的参数：`address`、`Q`；日期参数 `dtStart`、`dtEnd` 在实体查询中作用于 **UpdateTime**（`GatewayNodeController.cs:40-43`、`网关节点.cs:262`）。

### 列

静态配置（`GatewayNodeController.cs:19-20`）：

- `RemoveCreateField`：`CreateUserID`、`CreateUser`、`CreateUserName`、`CreateTime`、`CreateIP`（`Cube/NewLife.Cube/ViewModels/FieldCollection.cs:344-347`）
- `RemoveUpdateField`：`UpdateUserID`、`UpdateUser`、`UpdateUserName`、`UpdateTime`、`UpdateIP`（`FieldCollection.cs:353-356`）
- `RemoveRemarkField`：`Remark`、`Description`（`FieldCollection.cs:362-365`）
- 列头改写：`IsHealthy` →「健康状态」（`GatewayNodeController.cs:20`）

无链接列、无虚拟统计列。其余列表列来自实体字段（定义 `Stardust.Data/Gateway/网关节点.cs:27-137`），典型包括：

| 列（DisplayName / 表头） | 字段名 |
|--------------------------|--------|
| 编号 | Id |
| 集群 | ClusterId |
| 集群（映射名） | ClusterName |
| 名称 | Name |
| 地址 | Address |
| 权重 | Weight |
| 启用 | Enable |
| 健康状态 | IsHealthy |
| 最大失败次数 | MaxFails |
| 失败超时 | FailTimeout |

**列顺序**未在控制器中逐字段写死，完整顺序未在源码确认。

### 行操作

未在视图目录定制。沿用 Cube 实体列表默认 **编辑**、**删除**（是否含 **详情**：未在源码确认）。

### 工具栏

未在视图目录定制。沿用 Cube 默认 **新增** 及框架自带刷新/导出等（本控制器 `Search` 注释未提及导出 Excel/Json，与 `ServiceController` 等不同，未在源码确认是否展示导出按钮）。

### 图表

无。

## 5. 表单与副作用

### 新增表单（`AddFormFields`）

仅移除：`Id`（`GatewayNodeController.cs:22`）。其余实体字段可在新增时编辑，包括：`ClusterId`、`Name`、`Address`、`Weight`、`Enable`、`IsHealthy`、`MaxFails`、`FailTimeout`、`Remark`（字段定义见 `网关节点.cs:35-105`）。

### 编辑表单（`EditFormFields`）

仅移除：`Id`（`GatewayNodeController.cs:23`）。字段集合与新增相同（`Remark` 未从编辑表单移除，与列表隐藏 Remark 列不同）。

### 校验（实体 `Valid`）

- `Address` 为空 → `ArgumentNullException`（`网关节点.Biz.cs:33`）
- `Weight` ≤0 → 置为 1（`:35`）
- `MaxFails` ≤0 → 置为 3（`:36`）
- `FailTimeout` ≤0 → 置为 60（`:37`）

### 连带写入

`UserInterceptor`、`TimeInterceptor` 在 Insert/Update 时维护创建者/更新者与时间戳（`网关节点.Biz.cs:21-22`）。无自动创建关联集群、无加密字段、无控制器层 `OnInsert` / `OnUpdate` 重写。

删除集群时，数据层会按 `ClusterId` 级联删除节点（`Stardust.Data/Gateway/网关集群.Biz.cs:49`），非本页用户操作。

### 加密

无（本控制器与实体 Biz 未涉及）。

## 6. 接口一览

| 类型 | 说明 |
|------|------|
| 自定义 Action | **无**（控制器内无 public 自定义方法） |
| 标准 API | Cube 实体接口：`Index`、`GetPage`、`Get`、`Add`、`Edit`、`Delete` 等；列表数据走重写 `Search`（`GatewayNodeController.cs:33-44`） |

## 7. WebApi 差异

`Stardust.WebApi/Areas/Gateway/Controllers/GatewayNodeController.cs` 与 MVC 同名文件**逐行一致**（含 `[Menu]`、`ListFields`、`SearchFields`、`Search` 实现；两文件命名空间均为 `Stardust.Web.Areas.Gateway.Controllers`，WebApi 工程内亦同）。

**自定义 Action：无**；**WebApi 相对 MVC 缺失 Action：无**。

### 2026-11-04 WebApi 补齐记录

- 核验：MVC 与 WebApi 的 GatewayNodeController.cs 逐行 diff（忽略行尾），基线 HEAD 89c6a95f；对照本文 §3/§5/§6。
- 结论：两文件逐字节一致（含 clusterId/address/isHealthy/enable、dtStart/dtEnd 过滤 UpdateTime、Q；Weight/MaxFails/FailTimeout 默认值在实体 Valid，双宿主共用）。
- 处理：新增 Action 0 个、修改 0 处；不补项：无。
- 差距矩阵：.temp/gap/platform.md；构建 0 错误。

## 8. 新前端必须保留

- [ ] Gateway 菜单项进入网关节点列表（菜单序 30，`fa-server`）
- [ ] 列表查询语义与 `GatewayNode.Search` 一致：`clusterId`、`address`、`isHealthy`、`enable`、`dtStart`/`dtEnd`（过滤 UpdateTime）、`Q`、分页排序
- [ ] 标准新增、编辑、删除；保存时 `Address` 必填；`Weight`/`MaxFails`/`FailTimeout` 非正数时按实体 `Valid` 补默认值
- [ ] 列表列：隐藏创建/更新/备注元数据列；`IsHealthy` 列头为「健康状态」；展示实体业务字段与 `ClusterName` 映射列
- [ ] 表单：新增/编辑含除主键外的全部业务字段（含 `Remark`、`IsHealthy`）
- [ ] 无应用/节点/项目顶栏入口时，仍可通过 Gateway 侧栏直达；支持 URL 携带 `clusterId` 过滤

## 9. 证据

- `Stardust.Web/Areas/Gateway/Controllers/GatewayNodeController.cs`
- `Stardust.WebApi/Areas/Gateway/Controllers/GatewayNodeController.cs`
- `Stardust.Web/Areas/Gateway/GatewayArea.cs`
- `Stardust.Data/Gateway/网关节点.cs`
- `Stardust.Data/Gateway/网关节点.Biz.cs`
- `Stardust.Data/Gateway/网关集群.Biz.cs`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Cube/NewLife.Cube/ViewModels/FieldCollection.cs`（RemoveCreateField / RemoveUpdateField / RemoveRemarkField）
- `Stardust.Web/Areas/Gateway/Views/GatewayNode/`（**不存在**）
