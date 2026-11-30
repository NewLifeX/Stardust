# 应用部署节点（Deployment/AppDeployNode）

> 块：发布部署  
> MVC：`Stardust.Web/Areas/Deployment/Controllers/AppDeployNodeController.cs`  
> WebApi：`Stardust.WebApi/Areas/Deployment/Controllers/AppDeployNodeController.cs`（2026-11-04 对照：Operate/BatchOperate 与钩子一致）
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(88, false)]`（`AppDeployNodeController.cs:15`，第二个参数 `false`，不进 Deployment 区域菜单）。

本页是应用页签「部署发布」与节点页签「应用发布」对应的列表：维护「应用部署集 × 节点」的发布关系，查看各节点上的进程/版本/心跳状态，并对单节点或批量节点远程执行发布（install）、启动、终止、重启、卸载。无独立 `Index.cshtml`，列表由 Cube 默认 Index 加载本目录自定义片段 `_List_Search.cshtml`、`_List_Data.cshtml`、`_List_Toolbar_Batch.cshtml` 及表单片段。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Deployment/AppDeployNode` | Cube 默认 Index |
| 列表（单条） | `/Deployment/AppDeployNode?id={id}` | `AppDeployNodeController.cs:56-60` |
| 列表（按部署集） | `/Deployment/AppDeployNode?deployId={deployId}` | `AppDeployNodeController.cs:63-64` |
| 列表（按应用，同 deployId 语义） | `/Deployment/AppDeployNode?appId={appId}` | `AppDeployNodeController.cs:64` |
| 列表（按节点） | `/Deployment/AppDeployNode?nodeId={nodeId}` | `AppDeployNodeController.cs:65` |
| 列表（仅启用） | `…&enable=1` | 导航链入；`Search` 读 `p["enable"]`（`AppDeployNodeController.cs:66`） |
| 新增 | `/Deployment/AppDeployNode/Add` | Cube 默认；`PageSetting.EnableAdd = appId > 0`（`AppDeployNodeController.cs:68`） |
| 编辑 | `/Deployment/AppDeployNode/Edit?id={id}` | Cube 默认 |
| 详情 | `/Deployment/AppDeployNode/Detail?id={id}` | Cube 默认 |
| 单节点远程操作 | `/Deployment/AppDeployNode/Operate?act={act}&id={id}` | `_List_Data.cshtml:84-96` |
| 批量远程操作 | `/Deployment/AppDeployNode/BatchOperate?act={act}` | `_List_Toolbar_Batch.cshtml:10-23` |

视图目录无 `Index.cshtml`；无 `_List_Toolbar_Custom.cshtml`。

### 谁链进来

| 页签文案 | 条件 | URL | 文件:行号 |
|----------|------|-----|-----------|
| 部署发布 | 应用导航，`deploy != null` | `/Deployment/AppDeployNode?enable=1&appId={appId}&deployId={deploy.Id}` | `Stardust.Web/Views/Shared/_App_Nav.cshtml:71-74` |
| 应用发布 | 节点导航，`node.ProductCode == "StarAgent"` | `/Deployment/AppDeployNode?enable=1&nodeId={nodeId}` | `Stardust.Web/Views/Shared/_Node_Nav.cshtml:26-29` |
| 部署节点 | 发布中心列表列「部署节点」 | `/Deployment/AppDeployNode?deployId={Id}` | `Stardust.Web/Areas/Deployment/Controllers/AppDeployController.cs:48-50` |

`_Project_Nav.cshtml` 中无 `AppDeployNode` 链接（已检索，无匹配）。

`[Menu(88, false)]` 不进菜单；主要入口为上述页签与 `AppDeploy` 列表链出。

### 本页链出去

| 列/按钮文案 | 目标 URL | 打开方式 | 文件:行号 |
|-------------|----------|----------|-----------|
| 应用（列头「应用」，仅 `appId==0` 时显示） | `/Deployment/AppDeploy?Id={DeployId}` | 新窗口 `_blank` | `_List_Data.cshtml:64-66` |
| 节点（列头「节点」，仅 `nodeId==0` 时显示） | `/Nodes/Node?Id={NodeId}` | 新窗口 `_blank` | `_List_Data.cshtml:68-70` |
| 发布名（元数据 `ListFields`） | `/Deployment/AppDeploy?deployId={DeployId}` | 未在 `_List_Data.cshtml` 使用链接；单元格仅文本 `@entity.DeployName`（`_List_Data.cshtml:63`） | 链接配置 `AppDeployNodeController.cs:28-29` |
| 操作列 | Cube `_List_Data_Action`（详情/编辑/删除等） | 未在源码确认各按钮 URL | `_List_Data.cshtml:101` |

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| F01 | 打开部署节点列表 | 直接 URL 或外链 | GET `/Deployment/AppDeployNode` | Cube 分页、`Q` 等 | `Search` 返回分页结果（`AppDeployNodeController.cs:54-71`） | `PageSetting.EnableNavbar = false`（`AppDeployNodeController.cs:69`） |
| F02 | 从应用页签「部署发布」进入 | `_App_Nav.cshtml:74` | GET 带 `enable=1&appId&deployId` | `appId`、`deployId`、`enable` | 按部署集与启用状态过滤 | 页签仅当 `deploy != null`（`_App_Nav.cshtml:71-74`） |
| F03 | 从节点页签「应用发布」进入 | `_Node_Nav.cshtml:29` | GET 带 `enable=1&nodeId` | `nodeId`、`enable` | 按节点与启用过滤 | 页签仅 `ProductCode == "StarAgent"`（`_Node_Nav.cshtml:26-29`） |
| F04 | 从发布中心「部署节点」列进入 | `AppDeployController.cs:50` | GET `?deployId={Id}` | `deployId` | 限定该部署集下节点 | — |
| F05 | 按主键查单条 | URL `id` 或分页参数 `id` | GET 列表 | `p["id"]` | `id>0` 时只返回该实体（`AppDeployNodeController.cs:56-60`） | 不存在则空列表行为：未在源码确认 |
| F06 | 按部署集/应用限定 | 查询串 | GET 列表 | `deployId` 或 `appId`（合并为 `appId` 变量，`AppDeployNodeController.cs:63-64`） | `DeployId == appId`（`应用节点.Biz.cs:140`） | `appId < 0` 时不加部署集条件（`应用节点.Biz.cs:140`） |
| F07 | 按节点限定 | 查询串 `nodeId` | GET 列表 | `nodeId` | `NodeId == nodeId`（`应用节点.Biz.cs:141`） | `nodeId < 0` 时不加节点条件 |
| F08 | 按启用状态筛选 | 搜索区 `@await Html.PartialAsync("_Enable")` | GET 列表 | `enable`（布尔，可空） | 非空时 `Enable == enable`（`AppDeployNodeController.cs:66`、`应用节点.Biz.cs:142`） | `_Enable.cshtml` 不在本仓库，控件 DOM：未在源码确认 |
| F09 | 日期范围片段 | 搜索区 `@await Html.PartialAsync("_DateRange")` | GET 列表 | 未在源码确认 | **`Search` 未读取 `dtStart`/`dtEnd`**，本页控制器无日期过滤 | `_List_Search.cshtml:11` |
| F10 | 关键字搜索 | 未在 `_List_Search.cshtml` 画出 | GET 列表 | `p["Q"]` | 非空时 `CreateIP.Contains(key)`（`应用节点.Biz.cs:143`） | 是否有 Cube 默认关键字框：未在源码确认 |
| F11 | 列表排序 | 表头链接 | GET 列表 | `sort` 等（Cube `page.GetSortUrl`） | 按列排序 | `_List_Data.cshtml:27-44` |
| F12 | 新增部署节点 | 工具栏「添加」（Cube 默认，且 `EnableAdd`） | POST `/Deployment/AppDeployNode/Add` | 表单字段 | `OnInsert` 后 `entity.Deploy?.Fix()`（`AppDeployNodeController.cs:87-91`）；`Deploy.Fix` 刷新部署集 `Nodes` 计数等（`应用部署.Biz.cs:169-177`） | **`EnableAdd` 仅当 URL/分页中 `deployId` 或 `appId` > 0**（`AppDeployNodeController.cs:68`）；`DeployId`/`NodeId` 必填（`应用节点.Biz.cs:41-42`） |
| F13 | 编辑部署节点 | 操作列 / Edit | POST `/Deployment/AppDeployNode/Edit` | 表单字段 | `OnUpdate` → `Deploy?.Fix()`（`AppDeployNodeController.cs:94-98`） | 标准 Cube 校验 + `Valid` 钩子（F17） |
| F14 | 删除部署节点 | 操作列 / Delete | POST `/Deployment/AppDeployNode/Delete` | `id` | `OnDelete` → `Deploy?.Fix()`（`AppDeployNodeController.cs:101-105`） | 标准 Cube 权限：未在源码确认 |
| F15 | 查看详情 | 操作列 / Detail | GET `/Deployment/AppDeployNode/Detail` | `id` | Cube 详情 | `NodeName` 使用 `_Form_SelectNode`（`AppDeployNodeController.cs:40-41`） |
| F16 | 勾选多行 | 复选框 `keys` | — | `keys` | 供批量远程操作 | 依赖 `PageSetting.EnableSelect`（`_List_Data.cshtml:23-25`、`_List_Toolbar_Batch.cshtml:8`）；本控制器未赋值，默认是否开启：未在源码确认 |
| F17 | 保存前校验与连带写 | 新增/编辑提交 | POST Add/Edit | 表单 POST | POST 时：从 `entity.Node` 写 `entity.IP`（`AppDeployNodeController.cs:78-79`）；`FixOldUserName()`（`AppDeployNodeController.cs:81`）；`Deploy?.Fix()`（`AppDeployNodeController.cs:82`） | 非 POST 走基类 `Valid` |
| F18 | 单节点「发布」 | 远程操作列 | 未在源码确认 HTTP 动词；路径 `Operate` | `act=install`、`id` | `DeployService.Control`：`Enable=true` 写库 → 节点命令 `deploy/install`（`DeployService.cs:144-146、200-205`）；**2026-11-12 起回填节点版本（方案C）**：`Install(deployNode)` 经共享 `AppDeploy.GetDeployVersion(node)` 取匹配版本（多版本）或 `app.Version` 兜底写入 `AppDeployNode.Version`（`DeployService.cs:223-244`）；`AppDeployHistory` 记录（`DeployService.cs:189-192`）；`JsonRefresh` 提示（`AppDeployNodeController.cs:122`） | `[EntityAuthorize(PermissionFlags.Update)]`（`AppDeployNodeController.cs:112`）；记录或 Node/Deploy 缺失 → `Json(500, "[id]不存在")`（`AppDeployNodeController.cs:116`）；部署集未启用 → `DeployService` 抛异常（`DeployService.cs:131`）；需确认 `data-confirm`（`_List_Data.cshtml:85`） |
| F19 | 单节点「启动」 | 远程操作列 | `Operate` | `act=start`、`id` | `Enable=true` → `deploy/start`（`DeployService.cs:148-150、208-211`） | 同 F18 |
| F20 | 单节点「终止」 | 远程操作列 | `Operate` | `act=stop`、`id` | `Enable=false` → `deploy/stop`（`DeployService.cs:152-154、214-217`） | 同 F18 |
| F21 | 单节点「重启」 | 远程操作列 | `Operate` | `act=restart`、`id` | `Enable=true` → `deploy/restart`（`DeployService.cs:156-158、220-223`） | 同 F18 |
| F22 | 单节点「卸载」 | 远程操作列 | `Operate` | `act=uninstall`、`id` | `Enable=false` → `deploy/uninstall`（`DeployService.cs:160-162、226-229`） | 同 F18 |
| F23 | 批量「发布」 | 批量工具栏 | `BatchOperate` | `act=install`、`keys`（`data-fields="keys"`） | 并行 `Control(..., startTime: dn.Delay, ...)`（`AppDeployNodeController.cs:138`）；`JsonRefresh`（`AppDeployNodeController.cs:144`） | `[EntityAuthorize(PermissionFlags.Update)]`（`AppDeployNodeController.cs:128`）；无效 id 或缺 Node/Deploy 的行跳过（`AppDeployNodeController.cs:136-137`）；按钮默认 `disabled`（`_List_Toolbar_Batch.cshtml:10`） |
| F24 | 批量「启动」 | 批量工具栏 | `BatchOperate` | `act=start`、`keys` | 同 F23 | 同 F23 |
| F25 | 批量「终止」 | 批量工具栏 | `BatchOperate` | `act=stop`、`keys` | 同 F23 | 同 F23 |
| F26 | 批量「重启」 | 批量工具栏 | `BatchOperate` | `act=restart`、`keys` | 同 F23 | 同 F23 |
| F27 | 批量「卸载」 | 批量工具栏 | `BatchOperate` | `act=uninstall`、`keys` | 同 F23 | 同 F23 |
| F28 | 变更审计 | 增删改 | 标准 Cube | — | `LogOnChange = true`（`AppDeployNodeController.cs:25`） | 具体审计表：未在源码确认 |

**远程命令共性（`DeployService.Control`，`DeployService.cs:126-197`）**：向 `deployNode.Node.Code` 发送 `SendNodeCommandAsync`（fire-and-forget，`timeout=0` 语义见注释 `DeployService.cs:175`）；参数 JSON 含 `deployNode.Id`、`DeployName`、`AppName`（`DeployService.cs:172`）；单节点 `Operate` 的 `startTime=0`（`AppDeployNodeController.cs:120`），批量使用各行 `Delay` 作为 `startTime`（`AppDeployNodeController.cs:138`）。

## 4. 列表

### 搜索控件（以 cshtml 为准）

| 控件 | 字段名 | 说明 | 文件:行号 |
|------|--------|------|-----------|
| 启用筛选片段 | `enable`（由控制器 `Search` 使用） | `@await Html.PartialAsync("_Enable")` | `_List_Search.cshtml:10` |
| 日期范围片段 | 未在源码确认 | `@await Html.PartialAsync("_DateRange")`；**本页 `Search` 未消费日期参数** | `_List_Search.cshtml:11` |

URL 带入（非搜索区）：`id`、`deployId`、`appId`、`nodeId`、`enable`（`AppDeployNodeController.cs:56-66`）。

### 列（`_List_Data.cshtml` 自定义表，非 Cube 默认元数据列）

| 列头 | 字段/说明 | 条件 | 文件:行号 |
|------|-----------|------|-----------|
| 全选 | 复选框 `keys` | `EnableSelect && ukey != null` | `_List_Data.cshtml:23-25、58-60` |
| 编号 | Id | 始终 | `_List_Data.cshtml:27、62` |
| 发布名 | DeployName | 始终；无链接 | `_List_Data.cshtml:28、63` |
| 应用 | DeployId，显示名 `name`（DeployName 或 Deploy.Name） | **`appId == 0`**（查询串 `appId`，`_List_Data.cshtml:18`） | `_List_Data.cshtml:29-31、64-66` |
| 节点 | NodeId / NodeName | **`nodeId == 0`** | `_List_Data.cshtml:33-35、68-70` |
| IP | IP | 始终 | `_List_Data.cshtml:37、72` |
| 延迟 | Delay | 始终 | `_List_Data.cshtml:38、73` |
| 启用 | Enable（图标 ok/remove） | 始终 | `_List_Data.cshtml:39、74-76` |
| 进程 | ProcessId | 始终 | `_List_Data.cshtml:40、77` |
| 进程时间 | StartTime | 始终 | `_List_Data.cshtml:41、78` |
| 版本 | Version。tooltip「版本。当前使用的部署版本，点击发布后记录本次下发的版本，开启MultiVersion时可能不同节点使用不同版本」（2026-11-12 文案统一：旧「版本。客户端」改新语义；install 下发回填，见 §5 F18 注记） | 始终 | `_List_Data.cshtml:42、79` |
| 应用程序版本 | AppVersion。tooltip「应用程序版本。该节点上应用在线实例上报的文件版本（应用入口程序集FileVersion），随心跳自动更新」（2026-11-12 新增列：`Fill(AppOnline)/Fill(AppInfo)` 回填，表单不开放手工编辑） | 始终 | `_List_Data.cshtml:43、80` |
| 编译时间 | Compile | 始终 | `_List_Data.cshtml:44、81` |
| 最后活跃 | LastActive | 始终 | `_List_Data.cshtml:45、82` |
| 远程操作 | 发布/启动/终止/重启/卸载链接 | 始终 | `_List_Data.cshtml:46、83-98` |
| 操作 | Cube `_List_Data_Action` | 需 Detail/Update/Delete 权限之一 | `_List_Data.cshtml:47-49、99-103` |

控制器静态配置：`ListFields.RemoveCreateField()`（`AppDeployNodeController.cs:21`）；`DeployName` 列表 URL（`AppDeployNodeController.cs:28-29`）；`ListFields.TraceUrl()`（`AppDeployNodeController.cs:23`）——**自定义 `_List_Data` 未展示 TraceId 列**，追踪链接是否仍出现：未在源码确认。

### 行操作

| 文案 | 行为 | 文件:行号 |
|------|------|-----------|
| 发布 | `Operate?act=install&id=` | `_List_Data.cshtml:84` |
| 启动 | `act=start` | `_List_Data.cshtml:87` |
| 终止 | `act=stop` | `_List_Data.cshtml:90` |
| 重启 | `act=restart` | `_List_Data.cshtml:93` |
| 卸载 | `act=uninstall` | `_List_Data.cshtml:96` |
| 详情/编辑/删除等 | `_List_Data_Action` | `_List_Data.cshtml:101` |

远程操作链接无 `Has(PermissionFlags…)` 包裹；服务端 `Operate`/`BatchOperate` 需 Update 权限。

### 工具栏

| 控件 | 说明 | 文件:行号 |
|------|------|-----------|
| 发布 | `BatchOperate?act=install`，`data-fields="keys"`，默认 disabled | `_List_Toolbar_Batch.cshtml:10-11` |
| 启动 | `act=start` | `_List_Toolbar_Batch.cshtml:13-14` |
| 终止 | `act=stop` | `_List_Toolbar_Batch.cshtml:16-17` |
| 重启 | `act=restart` | `_List_Toolbar_Batch.cshtml:19-20` |
| 卸载 | `act=uninstall` | `_List_Toolbar_Batch.cshtml:22-23` |

整块包在 `@if (set.EnableSelect)`（`_List_Toolbar_Batch.cshtml:8-25`）。无 `_List_Toolbar_Custom.cshtml`。

### 图表

无。

## 5. 表单与副作用

表单片段：`_Form_Body.cshtml`、`_Form_SelectNode.cshtml`（Add/Edit/Detail 的 `NodeName` 字段 `GroupView`，`AppDeployNodeController.cs:32-41`）。

| 项 | 说明 | 文件:行号 |
|----|------|-----------|
| 节点选择 | `_SelectNode`，`Product = "StarAgent"`，`ProjectId = entity.Deploy?.ProjectId` | `_Form_Body.cshtml:31`、`_Form_SelectNode.cshtml:20` |
| 隐藏创建字段 | `AddFormFields.RemoveCreateField()`、`ListFields.RemoveCreateField()` | `AppDeployNodeController.cs:21-22` |
| POST 保存 | 同步节点 IP；`FixOldUserName()`；`Deploy?.Fix()` | `AppDeployNodeController.cs:74-84` |
| 增删改后 | `entity.Deploy?.Fix()` 刷新部署集统计 | `AppDeployNodeController.cs:87-105`、`应用部署.Biz.cs:169-184` |
| 加密字段 | 未在控制器或本目录视图中确认 | — |
| 远程操作 | 不经过表单；改 `AppDeployNode.Enable` 并下发节点命令 + 写 `AppDeployHistory` | `DeployService.cs:142-193` |

`_Form_Body.cshtml` 末尾 `_Form_Footer` / `_Form_Action` 被注释（`_Form_Body.cshtml:41-42`），页脚是否由 Cube 外层模板提供：未在源码确认。

## 6. 接口一览

| 接口 | 说明 | 权限 | 返回 |
|------|------|------|------|
| 标准 Cube | Index / GetPage / Add / Edit / Delete / Detail 等 | 未在源码确认 | 列表 HTML 或 JSON |
| `Operate` | 单节点 install/start/stop/restart/uninstall | `[EntityAuthorize(PermissionFlags.Update)]`（`AppDeployNodeController.cs:112`） | 成功 `JsonRefresh(…, 1)`（`AppDeployNodeController.cs:122`）；失败 `Json(500, …)`（`AppDeployNodeController.cs:116`） |
| `BatchOperate` | 批量同上 | `[EntityAuthorize(PermissionFlags.Update)]`（`AppDeployNodeController.cs:128`） | `JsonRefresh($"批量执行[{act}]操作", 1)`（`AppDeployNodeController.cs:144`） |

`Search` 重写（`AppDeployNodeController.cs:54-71`）；`Valid` / `OnInsert` / `OnUpdate` / `OnDelete` 见 §3 F12–F17、F28。

## 7. WebApi 差异

| 项 | MVC | WebApi |
|----|-----|--------|
| `Operate` | 有（`Stardust.Web/.../AppDeployNodeController.cs:112-123`） | 有（`Stardust.WebApi/.../AppDeployNodeController.cs:100-111`） |
| `BatchOperate` | 有（`AppDeployNodeController.cs:128-145`） | 有（`Stardust.WebApi/.../AppDeployNodeController.cs:116-133`） |
| `Search` / `Valid` / `OnInsert` / `OnUpdate` / `OnDelete` | 有 | 逻辑一致（WebApi 文件 `39-94` 行） |
| `NodeName` 表单 `GroupView = "_Form_SelectNode"` | Add/Edit/Detail 均配置（`AppDeployNodeController.cs:31-42`） | **静态 ctor 未配置**（WebApi 仅 `DeployName` URL，`AppDeployNodeController.cs:28-31`） |

**自定义 Action 在 WebApi 均有对应**；差异为 MVC 独有表单元数据（节点选择 GroupView）。WebApi 控制器文件物理路径在 `Stardust.WebApi`，命名空间仍为 `Stardust.Web.Areas.Deployment.Controllers`（`Stardust.WebApi/.../AppDeployNodeController.cs:13`）。

### 2026-11-04 WebApi 补齐记录

- 对照：`Search`/`Valid`（POST 同步节点 IP、FixOldUserName、Deploy.Fix）/OnInsert/OnUpdate/OnDelete（Deploy.Fix）/`Operate`/`BatchOperate` 与 MVC 逐行一致；批量以各行 `Delay` 作命令 startTime、单节点 startTime=0 语义一致；走同一 `DeployService.Control`。
- 结论：无 Action，无需。
 不补（切）：VC `LocalizedUrl()` WebApi 为TraceUrl shim；NodeName 表单 `GroupView="_Form_SelectNode"`（SPA 自建选择器）。
- 验证：`dotnet build Stardust.WebApi/Stardust.WebApi.csproj -c Release --no-restore` **0 错误**（2026-11-04）。
- 差距矩阵全文：`.temp/gap/deploy.md`

### 2026-11-13 实体加列与 WebApi 安装回填镜像记录（SPA 应用日志功能）

- 实体 `应用节点.cs` + `Model.xml` 新增两列（对齐 212 构建契约列序 HealthCheck→LogDirectory→LogFilePattern→ProcessId，Category「发布参数」）：`LogDirectory`（String 200，日志目录）、`LogFilePattern`（String 50，日志文件通配）。MVC `_Form_Body.cshtml`/`_List_Data.cshtml` 未加列——此二列为 SPA（StardustLayout2 部署页/查看日志抽屉）专用，PUT 走两宿主 REST `PUT /api/Deployment/AppDeployNode/{id}` camelCase `logDirectory`/`logFilePattern`。
- WebApi 宿主 `Stardust.WebApi/Services/DeployService.cs` Install 补齐方案C 版本回填镜像（与 MVC 宿主 `Stardust.Web/Services/DeployService.cs:223-240` 同逻辑：`GetDeployVersion`→兜底 `app.Version`→皆空不写）；两宿主 `DeployService` 同名同类不同程序集（命名空间均 `Stardust.Web.Services`）。
- 验证：`dotnet build Stardust.ServerTests/ServerTest.csproj -c Release` 0 错；InstallVersionBackfillTests 8/8（含 3 个 WebApi 镜像用例）；本地 6681 L0 探针 PUT camelCase 后 re-GET 落库成功（XCode 随启动自动迁移）。
- 既有缺口注记（未修）：两宿主均无 `AppDeployNode/LogFiles`、`/LogTail` 动作（SPA 查看日志抽屉读取端），212 旧构建疑有宿主内实现；重部署本地新构建前必须先补，否则日志读取 404。

## 8. 新前端必须保留

- [ ] 应用导航「部署发布」→ `?enable=1&appId=&deployId=`（`_App_Nav.cshtml:74`）
- [ ] 节点导航（StarAgent）「应用发布」→ `?enable=1&nodeId=`（`_Node_Nav.cshtml:29`）
- [ ] 发布中心链入 `?deployId=`（`AppDeployController.cs:50`）
- [ ] 列表：无 `appId` 查询时显示「应用」列并链 `/Deployment/AppDeploy?Id=`（`_List_Data.cshtml:64-66`）
- [ ] 列表：无 `nodeId` 查询时显示「节点」列并链 `/Nodes/Node?Id=`（`_List_Data.cshtml:68-70`）
- [ ] 搜索：启用筛选（参数 `enable`，片段 `_Enable`）
- [ ] 仅当带有效 `deployId`/`appId` 时允许新增（`EnableAdd`）
- [ ] 表单：节点选择（StarAgent + 项目上下文，等价 `_SelectNode`）
- [ ] 保存：同步 IP、`FixOldUserName`、`Deploy.Fix`
- [ ] 增删改后刷新部署集 `Fix()`
- [ ] 行内远程：发布/启动/终止/重启/卸载 + 确认文案「危险操作！确认执行？」
- [ ] 批量远程：发布/启动/终止/重启/卸载 + 多选 `keys`；批量使用各行 `Delay` 作命令 `startTime`
- [ ] 单节点远程命令 `startTime=0`；权限 Update
- [ ] 远程失败提示与 `Json(500)` 语义
- [ ] 变更审计（`LogOnChange`）
- [ ] 列表列：编号、发布名、IP、延迟、启用、进程、进程时间、版本、应用程序版本（2026-11-12 新增）、编译时间、最后活跃、远程操作、标准 CRUD 操作列

## 9. 证据

- `Stardust.Web/Areas/Deployment/Controllers/AppDeployNodeController.cs`
- `Stardust.WebApi/Areas/Deployment/Controllers/AppDeployNodeController.cs`
- `Stardust.Web/Areas/Deployment/Controllers/AppDeployController.cs`
- `Stardust.Web/Areas/Deployment/Views/AppDeployNode/_List_Search.cshtml`
- `Stardust.Web/Areas/Deployment/Views/AppDeployNode/_List_Data.cshtml`
- `Stardust.Web/Areas/Deployment/Views/AppDeployNode/_List_Toolbar_Batch.cshtml`
- `Stardust.Web/Areas/Deployment/Views/AppDeployNode/_Form_Body.cshtml`
- `Stardust.Web/Areas/Deployment/Views/AppDeployNode/_Form_SelectNode.cshtml`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Stardust.Web/Services/DeployService.cs`
- `Stardust.WebApi/Services/DeployService.cs`
- `Stardust.Data/Deployment/应用节点.cs`
- `Stardust.Data/Deployment/Model.xml`
- `Stardust.Data/Deployment/应用节点.Biz.cs`
- `Stardust.Data/Deployment/应用部署.Biz.cs`
