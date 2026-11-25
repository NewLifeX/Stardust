# 流水线运行（Deployment/AppPipelineRun）

> 块：发布部署  
> MVC：`Stardust.Web/Areas/Deployment/Controllers/AppPipelineRunController.cs`  
> WebApi：`Stardust.WebApi/Areas/Deployment/Controllers/AppPipelineRunController.cs`（2026-11-04 对照：Detail 已补（Json+steps），Search/Reprocess 一致）
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

`[Menu(40, false)]`（`Stardust.Web/Areas/Deployment/Controllers/AppPipelineRunController.cs:16`）：不进 Cube 侧栏菜单，主要从「流水线」列表的「流水线历史」列或带 `pipelineId` 的 URL 进入。

每次 webhook、手动或 API 触发流水线都会产生一条运行记录。本页用于按流水线与时间查看运行状态、提交信息、编译/部署时间线，进入单次运行的详情，查看该运行的步骤列表，或对失败/中断的运行执行「重跑」。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Deployment/AppPipelineRun` | Cube 标准 `Index`；视图目录无 `Index.cshtml`，沿用 Cube 默认列表 |
| 按流水线筛选 | `/Deployment/AppPipelineRun?pipelineId={pipelineId}` | `AppPipelineController.cs:40` 链入；`AppPipelineRunController.Search` 使用 `pipelineId`（`AppPipelineRunController.cs:60-63`） |
| 详情 | `/Deployment/AppPipelineRun/Detail?id={id}` | `AppPipelineRunController.cs:72-89` |
| 重跑 | `/Deployment/AppPipelineRun/Reprocess?id={id}` | 列表「重跑」列配置（`AppPipelineRunController.cs:38-43`） |

`Search` 还支持查询参数 `status`、`dtStart`、`dtEnd`（`AppPipelineRunController.cs:61-65`）；`status`/`dtStart`/`dtEnd` 是否出现在搜索区控件：视图目录无 `_List_Search.cshtml`，**未在源码确认**。

### 谁链进来

| 来源 | 文案 | URL | 依据 |
|------|------|-----|------|
| 流水线列表 `AppPipeline` | 流水线历史 | `/Deployment/AppPipelineRun?pipelineId={Id}` | `Stardust.Web/Areas/Deployment/Controllers/AppPipelineController.cs:38-40` |
| `_App_Nav` | — | 无 `AppPipelineRun` 链接 | 已读 `Stardust.Web/Views/Shared/_App_Nav.cshtml`，无匹配 |
| `_Node_Nav` | — | 无 `AppPipelineRun` 链接 | 已读 `Stardust.Web/Views/Shared/_Node_Nav.cshtml`，无匹配 |
| `_Project_Nav` | — | 无 `AppPipelineRun` 链接 | 已读 `Stardust.Web/Views/Shared/_Project_Nav.cshtml`，无匹配 |

本控制器继承 `EntityController<AppPipelineRun>`，**未**继承 `DeploymentEntityController` / `WebEntityController`（`AppPipelineRunController.cs:18`；对比 `Stardust.Web/Areas/Deployment/DeploymentArea.cs:17-19`）。因此即使用户从带 `appId`/`deployId` 的发布上下文进入，**未在源码确认**是否会自动挂载 `_App_Nav`（该逻辑在 `Stardust.Web/Areas/WebEntityController.cs:17-38`，本控制器未走该基类）。

### 本页链出去

| 列/控件 | 目标 | 依据 |
|---------|------|------|
| 步骤 | `/Deployment/AppPipelineStep?runId={Id}` | `AppPipelineRunController.cs:31-34` |
| 重跑 | `/Deployment/AppPipelineRun/Reprocess?id={Id}`（`DataAction = "action"`） | `AppPipelineRunController.cs:38-43` |
| 追踪 | `ListFields.TraceUrl("TraceId")` | `AppPipelineRunController.cs:28`；列表同时 `RemoveField("TraceId")`（`:25`），追踪列是否仍展示及 URL 模板：**未在源码确认**（扩展在 NewLife.Cube，非本仓库 Stardust.Web 内文件） |
| 详情 | `/Deployment/AppPipelineRun/Detail?id={Id}` | 自定义 `Detail` Action（`:72-89`）；列表行「查看」/双击是否进入详情：**未在源码确认**（无 `_List_Data_Action.cshtml`，沿用 Cube 默认） |

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| APR-01 | 从流水线列表打开「流水线历史」 | AppPipeline 列表列 | GET `/Deployment/AppPipelineRun` | `pipelineId` | 列表仅含该流水线的运行记录（`pipelineId >= 0` 时过滤，`AppPipelineRunController.cs:60-63`） | `pipelineId < 0` 不按流水线过滤 |
| APR-02 | 打开列表（无侧栏菜单） | 直接 URL | GET `/Deployment/AppPipelineRun` | 可选 `pipelineId`/`status`/`dtStart`/`dtEnd` 及 Cube 分页参数 | 分页列表 | `[Menu(40, false)]`（`:16`） |
| APR-03 | 按状态筛选（后端） | URL 或搜索提交（若 UI 暴露） | GET `/Deployment/AppPipelineRun` | `status`（整型，`PipelineStatus`） | `status >= 0` 时等值过滤（`:61-64`） | `status < 0` 不加状态条件 |
| APR-04 | 按创建时间范围筛选（后端） | URL 或搜索提交（若 UI 暴露） | GET `/Deployment/AppPipelineRun` | `dtStart`, `dtEnd` | `CreateTime` 落在区间内（`:65`） | 日期无效时的边界行为：**未在源码确认** |
| APR-05 | 点击「步骤」列 | 列表列链接 | GET `/Deployment/AppPipelineStep` | `runId={Id}` | 打开该运行的步骤记录列表 | `:31-34` |
| APR-06 | 点击「重跑」 | 列表「重跑」列（action 按钮） | 请求 `/Deployment/AppPipelineRun/Reprocess` | `id` | 调用 `PipelineService.Reprocess`，返回 `JsonRefresh` 文案「流水线已重新触发，运行编号[{run.Id}]」（`:96-101`） | 需 `[EntityAuthorize(PermissionFlags.Update)]`（`:95`）；异常返回 `Json(500, ex.Message)`（`:103-105`） |
| APR-07 | 打开运行详情 | 详情 URL 或列表进入（若暴露） | GET `/Deployment/AppPipelineRun/Detail` | `id` | `AppPipelineRun.FindById` 后 `return View(entity)`（`:74-89`） | 记录不存在：`Json(500, L.T("Run record does not exist."))`（`:75`） |
| APR-08 | 详情页自动刷新（设计意图，当前未启用） | 详情页加载后 | — | — | 注释脚本：当 `(Int32)entity.Status` 满足 `status >= 1 && status <= 3` 时 `setTimeout(..., 5000)` 执行 `location.reload()`（`:77-86`）；注释内枚举说明为「1=Pending, 2=Building, 3=UploadSucceeded/Deploying」 | 整段 `ViewBag.ClientScript` 已注释（`:78-87`），**运行时无轮询**；与 `Stardust.Models.PipelineStatus`（Pending=0…，`Stardust/Models/PipelineStatus.cs:4-25`）数值不一致，以注释为准记录 |
| APR-09 | 标准 Cube 列表分页 | 列表底部分页 | GET `/Deployment/AppPipelineRun` | Cube `Pager` | `Search` 返回当前页（`:58-66`） | 无 `SearchData` 重写 |
| APR-10 | 标准 Cube CRUD（若 UI 暴露） | 默认工具栏/行按钮 | Insert/Update/Delete/Edit 等 Cube 标准路径 | 实体字段 | 控制器无 `OnInsert`/`OnUpdate`/`Valid` 重写；实体 `Valid` 仅基类与拦截器（`Stardust.Data/Deployment/流水线运行.Biz.cs:51-74`） | 新增/编辑/删除按钮是否展示：**未在源码确认**；运行记录通常由 `PipelineService` 创建，非本页表单 |
| APR-11 | 关键字 `Q`（若默认搜索展示） | Cube 默认搜索区 | GET `/Deployment/AppPipelineRun` | `Q` | 本控制器 `Search` **未**使用 `Q`（`:58-66`） | 即使 UI 有「关键字」控件，对本页 `Search` 无效 |

## 4. 列表

### 视图

`Stardust.Web/Areas/Deployment/Views/AppPipelineRun/` **无独立视图文件**（目录不存在或无 `.cshtml`）。列表、搜索、工具栏、行操作均沿用 Cube 默认模板；除控制器静态 `ListFields` 与 `Search` 外，列顺序与搜索控件 **未在 cshtml 源码确认**。

### 搜索控件（以 cshtml 为准）

无 `_List_Search.cshtml` 或其它本控制器视图。**未在源码确认**页面上是否渲染 `pipelineId`、`status`、`dtStart`/`dtEnd`、`Q` 等控件。

后端 `Search` 实际读取的参数（与 UI 是否一致无关）：`pipelineId`、`status`、`dtStart`、`dtEnd`（`AppPipelineRunController.cs:60-65`）。

### 列

静态配置（`AppPipelineRunController.cs:22-44`）：

- 移除列名：`Id`、`TraceId`、`TriggerSource`（`:25`）
- `RemoveCreateField()`：移除 `CreateUserID`、`CreateUser`、`CreateUserName`、`CreateTime`、`CreateIP`（调用 `:26`；实体字段名为 `CreateUserId`，是否仍显示 **未在源码确认**）
- `RemoveRemarkField()`：移除 `Remark`、`Description`（`:26`）
- `ListFields.TraceUrl("TraceId")`（`:28`）
- 虚拟列「重跑」：`Reprocess`，位于 `Status` 之后，Url `/Deployment/AppPipelineRun/Reprocess?id={Id}`，`DataAction = "action"`，DisplayName「重跑」，Description「基于本次运行重新触发流水线」（`:27-43`）
- 虚拟列「步骤」：`Steps`，位于 `UpdateUserId` 之后，DisplayName「步骤」，Url `/Deployment/AppPipelineStep?runId={Id}`（`:31-34`）

实体字段显示名（Cube 默认列来源，`Stardust.Data/Deployment/流水线运行.cs`），未被 `RemoveField` 的字段均可能出现在列表中：

| 字段 | 显示名 |
|------|--------|
| PipelineId | 流水线 |
| PipelineName | （Map，`流水线运行.cs:291-292`） |
| Status | 状态 |
| CommitId | 提交SHA |
| CommitMessage | 提交信息 |
| CommitAuthor | 提交人 |
| CommitTime | 提交时间 |
| Branch | 分支 |
| BuildNodeId | 编译节点 |
| AppVersionId | 产物版本 |
| BuildStartedTime | 编译开始 |
| BuildFinishedTime | 编译完成 |
| DeployStartedTime | 部署开始 |
| DeployFinishedTime | 部署完成 |
| CreateUserId | 创建者 |
| CreateIP | 创建地址 |
| UpdateUserId | 更新者 |
| UpdateTime | 更新时间 |
| UpdateIP | 更新地址 |
| Reprocess | 重跑（虚拟） |
| Steps | 步骤（虚拟） |

`TriggerSource` 已从列表移除（`:25`），列表不展示触发来源列。

### 行操作

无 `_List_Data_Action.cshtml`、无 `_List_Toolbar_Custom.cshtml`。标准 Cube 行操作（查看/编辑/删除）：**未在源码确认**。

### 工具栏

无独立自定义工具栏视图。**未在源码确认**是否显示「新增」等标准按钮。

### 图表

无。

## 5. 表单与副作用

- 无 `_Form_*.cshtml`；控制器未配置 `AddFormFields`/`EditFormFields`/`DetailFields` 静态段。
- 「重跑」不写当前行：委托 `PipelineService.Reprocess(id, UserHost)` 触发新运行（`:100`），成功提示含新 `run.Id`（`:101`）。
- 实体层：`UserInterceptor`、`TimeInterceptor`、`IPInterceptor`、`TraceInterceptor`（`流水线运行.Biz.cs:39-42`）；无额外业务 `OnInsert`/`OnDelete`。
- 详情页：无表单保存；轮询脚本见 APR-08，当前未注入。

## 6. 接口一览

| Action | HTTP | 路径 | 权限 | 返回 |
|--------|------|------|------|------|
| `Detail` | GET | `/Deployment/AppPipelineRun/Detail` | **未在源码确认**（Action 上无 `[EntityAuthorize]`，`:72`） | 存在：`View(entity)`；不存在：`Json(500, …)`（`:75`） |
| `Reprocess` | **未在源码确认** GET/POST | `/Deployment/AppPipelineRun/Reprocess` | `PermissionFlags.Update`（`:95`） | 成功：`JsonRefresh(…, 1)`（`:101`）；失败：`Json(500, ex.Message)`（`:105`） |
| 列表数据 | GET | `/Deployment/AppPipelineRun`（Index） | Cube 标准 | `Search` → `AppPipelineRun.FindAll(...)`（`:58-66`） |
| Cube 标准 | — | GetPage / Get / Insert / Update / Delete 等 | `EntityController` 默认 | 本控制器无额外重写 |

## 7. WebApi 差异

| 项 | MVC | WebApi |
|----|-----|--------|
| 基类 | `EntityController<AppPipelineRun>` | `DeploymentEntityController<AppPipelineRun>`（`Stardust.WebApi/Areas/Deployment/Controllers/AppPipelineRunController.cs:17`） |
| `Search` | `AppPipelineRunController.cs:58-66` | 同逻辑（WebApi 文件 `57-65`） |
| `ListFields`（步骤/重跑/RemoveField/TraceUrl） | `AppPipelineRunController.cs:22-44` | 相同配置（WebApi 文件 `21-43`） |
| `Reprocess` | 有（`:96-106`） | 有（WebApi 文件 `72-82`） |
| `Detail` | 有（`:72-89`） | **无**对应 Action |

**WebApi 缺失的自定义 Action：`Detail`。**

MVC 详情页注释中的状态轮询脚本在 WebApi 侧亦无对应接口；运行中状态刷新需客户端自行轮询 Get/GetPage 或等价 API。

### 2026-11-04 WebApi 补齐记录

- 对照：`Search`（pipelineId/status/CreateTime 区间）与 `Reprocess` 与 MVC 逐行一致（文案「流水线已重新触发，运行编号[{run.Id}]」一致）。
- 结论：无缺失 Action。`Detail` 已补（BE-1）：返回 Json(run 字段 + steps[] 按 StepIndex 升序)，不存在时 `Json(500, "Run record does not exist.")`，语义对齐 MVC 详情数据；运行中状态轮询由前端对 Detail/GetPage 自行承担（MVC 轮询脚本本就注释未启用）。
- 修改：无。
- 不补（收窄/横切）：MVC `Detail` 无 `[EntityAuthorize]` 且返回 `View(entity)`；WebApi 带 `[EntityAuthorize(PermissionFlags.Detail)]`（已知安全收窄，保留）并按 WebApi 约定返回 Json；`LocalizedTraceUrl("TraceId")` 在 WebApi 为 `TraceUrl` shim。
- 验证：`dotnet build Stardust.WebApi/Stardust.WebApi.csproj -c Release --no-restore` **0 错误**（2026-11-04）。
- 差距矩阵全文：`.temp/gap/deploy.md`

## 8. 新前端必须保留

- [ ] 流水线列表「流水线历史」列：`/Deployment/AppPipelineRun?pipelineId=`
- [ ] 列表后端过滤：`pipelineId`、`status`、`CreateTime` 区间（`dtStart`/`dtEnd`），与 `Search` 一致
- [ ] 列表列：隐藏 `Id`、`TraceId`、`TriggerSource`、`Remark` 及创建者/创建时间/创建 IP（与 `RemoveCreateField`/`RemoveRemarkField` 一致）；保留提交与编译/部署时间线字段；Map 列 `PipelineName`
- [ ] 列「步骤」→ `/Deployment/AppPipelineStep?runId=`
- [ ] 列「重跑」→ `Reprocess?id=`，需 Update 权限，成功提示含新运行编号
- [ ] 详情页 `/Deployment/AppPipelineRun/Detail?id=`，不存在时 500 文案「Run record does not exist.」
- [ ] 运行中状态自动刷新：MVC 注释意图为 status 1–3 每 5 秒整页 reload（当前 MVC 未启用）；新前端应对 `PipelineStatus` Pending(0)～Deploying(3) 或产品约定子集做轮询直至终态
- [ ] 追踪列：与 MVC `TraceUrl("TraceId")` 行为对齐（**未在源码确认** URL）
- [ ] WebApi 补 `Detail` 或等价单条查询，与 MVC 详情字段一致

## 9. 证据

- `Stardust.Web/Areas/Deployment/Controllers/AppPipelineRunController.cs`
- `Stardust.Web/Areas/Deployment/Controllers/AppPipelineController.cs`（链入 `pipelineId`）
- `Stardust.Web/Areas/Deployment/DeploymentArea.cs`（`DeploymentEntityController` 定义；本 MVC 控制器未继承）
- `Stardust.Web/Areas/WebEntityController.cs`（导航挂载逻辑，本控制器未继承）
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Stardust.Data/Deployment/流水线运行.cs`
- `Stardust.Data/Deployment/流水线运行.Biz.cs`
- `Stardust/Models/PipelineStatus.cs`
- `Stardust.WebApi/Areas/Deployment/Controllers/AppPipelineRunController.cs`
- `Cube/NewLife.Cube/ViewModels/FieldCollection.cs`（`RemoveCreateField`/`RemoveRemarkField`，`:344-367`）
