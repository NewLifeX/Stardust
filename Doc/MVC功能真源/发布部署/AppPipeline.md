# 流水线（Deployment/AppPipeline）

> 块：发布部署
> MVC：`Stardust.Web/Areas/Deployment/Controllers/AppPipelineController.cs`
> WebApi：`Stardust.WebApi/Areas/Deployment/Controllers/AppPipelineController.cs`（2026-11-04 对照：四套自定义 Action 与 MVC 一致）
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(30, true, Icon = "fa-code-fork")]`（`AppPipelineController.cs:18`），第二参数 `true` 表示进侧栏；所属区域为「发布中心」`DeploymentArea`（`DeploymentArea.cs:8-9`）。实体描述为「流水线。流水线配置，关联一个应用部署集与一个编译节点，监听指定分支的 webhook 触发，自动完成代码拉取、编译、上传、部署的全流程」（`流水线.cs:16-19`）。

维护 CI/CD 流水线配置：绑定应用部署集与编译节点、指定监听分支与部署节点，通过 webhook 或手动触发完成拉代码、编译、上传与部署。列表可复制 webhook 地址、手动启动运行，并跳转到该流水线的运行历史。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL |
|------|-----|
| 列表 | `/Deployment/AppPipeline` |
| 新增 | `/Deployment/AppPipeline/Add` |
| 编辑 | `/Deployment/AppPipeline/Edit?Id={id}` |
| 详情 | `/Deployment/AppPipeline/Detail?id={id}` |
| 复制 Webhook | `/Deployment/AppPipeline/CopyWebhook?id={id}` |
| 手动触发 | `/Deployment/AppPipeline/Trigger?id={id}` |
| 级联：部署集→部署节点 | `/Deployment/AppPipeline/GetDeployNodes?deployId={deployId}` |
| 级联：部署集→项目 | `/Deployment/AppPipeline/GetDeployProject?deployId={deployId}` |

视图目录无 `Index.cshtml`、`Edit.cshtml`、`_List_Search.cshtml`；列表与表单沿用 Cube 默认视图。自定义片段：`_List_Data_Action.cshtml`、`_Form_SelectBuildNode.cshtml`、`_Form_SelectDeployNodes.cshtml`（`Stardust.Web/Areas/Deployment/Views/AppPipeline/`）。

### 谁链进来

| 来源 | 结论 | 证据 |
|------|------|------|
| `_App_Nav.cshtml` | **无**指向 `/Deployment/AppPipeline` 的页签 | 字典仅有发布中心、上传新版本、部署发布等（`_App_Nav.cshtml:70-75`） |
| `_Node_Nav.cshtml` | **无** | 仅有「应用发布」链 `/Deployment/AppDeployNode`（`_Node_Nav.cshtml:28-29`） |
| `_Project_Nav.cshtml` | **无** | 「发布」链 `/Deployment/AppDeploy`（`_Project_Nav.cshtml:24`） |
| 侧栏菜单 | 有 | `[Menu(30, true, ...)]`（`AppPipelineController.cs:18`） |

`Stardust.Web/Areas/Deployment` 内其它控制器 cshtml **未在源码确认**是否链入本列表。

### 本页链出去

| 入口 | 目标 |
|------|------|
| 列「流水线历史」 | `/Deployment/AppPipelineRun?pipelineId={Id}`（`AppPipelineController.cs:38-40`） |
| 行「编辑」 | `/Deployment/AppPipeline/Edit?Id={id}`（`_List_Data_Action.cshtml:37`） |
| 行「查看」 | `/Deployment/AppPipeline/Detail?id={id}`（`_List_Data_Action.cshtml:31`、`41`） |
| 表单编译节点搜索 | GET `/Nodes/Node/NodeSearch?projectId={projectId}&product=StarDeploy&key=`（`_Form_SelectBuildNode.cshtml:42`） |

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| P01 | 打开流水线列表 | 侧栏 `[Menu(30, true)]` | GET `/Deployment/AppPipeline` | 分页 `PageSetting` | Cube 默认列表 + `_List_Data_Action` 行操作 | 未在源码确认权限粒度 |
| P02 | 按部署集过滤列表 | URL 或 Cube 默认搜索（无本目录搜索 cshtml） | GET `/Deployment/AppPipeline` | `deployId`（`deployId < 0` 不过滤） | `Search` 过滤 `DeployId`（`AppPipelineController.cs:76-79`） | 无效 `deployId` 等价不过滤 |
| P03 | 按启用状态过滤 | 同上 | GET `/Deployment/AppPipeline` | `enable`（可空布尔） | `Enable == enable`（`AppPipelineController.cs:77-80`） | 未传则不按启用过滤 |
| P04 | 按更新时间区间过滤 | 同上 | GET `/Deployment/AppPipeline` | `dtStart`、`dtEnd` | `UpdateTime.Between(dtStart, dtEnd)`（`AppPipelineController.cs:81`） | 本目录 cshtml **未画出**日期控件；控件名是否即 `dtStart`/`dtEnd` **未在源码确认** |
| P05 | 新增流水线 | Cube 默认「添加」 | GET+POST `/Deployment/AppPipeline/Add` | 表单字段 | 插入 `AppPipeline`；`Valid`：名称必填、插入时空 `Token` 自动生成 32 位（`流水线.Biz.cs:68-74`） | 名称为空抛错（`流水线.Biz.cs:68`） |
| P06 | 编辑流水线 | 行「编辑」 | GET+POST `/Deployment/AppPipeline/Edit?Id=` | `Id` + 表单 | 标准 Cube 更新 + `Valid` | 需 Update 权限（`_List_Data_Action.cshtml:34-37`）；只读列表时无编辑链（`26-32`） |
| P07 | 查看详情 | 行「查看」 | GET `/Deployment/AppPipeline/Detail?id=` | `id` | Cube 默认详情；`DetailFields` 不含 `TraceId`（`AppPipelineController.cs:34`） | 需 Detail 权限（`_List_Data_Action.cshtml:28-32`、`39-42`） |
| P08 | 删除流水线 | 行「删除」 | POST `/Deployment/AppPipeline/Delete` | `keys` / 路由键 | Cube 标准删除；确认文案「确认删除？」（`_List_Data_Action.cshtml:57`） | 需 Delete 权限（`44-58`）；实体无软删字段名于 `流水线.cs`，「恢复」分支是否出现 **未在源码确认**（`47-53` 为通用模板） |
| P09 | 复制 Webhook 地址 | 行「复制WebHook」 | GET `/Deployment/AppPipeline/CopyWebhook?id=` | `id` | JSON `code=0`，`data` 为 `{ServiceAddress}/Pipeline/Webhook?token={Token}`（`AppPipelineController.cs:91-97`）；前端写入剪贴板，链接文案短暂变为「已复制」（`_List_Data_Action.cshtml:21`） | 流水线不存在返回 500（`92`）；需 Detail 权限（`88-89`、`19-21`） |
| P10 | 手动启动流水线 | 行「启动」 | GET `/Deployment/AppPipeline/Trigger?id=` | `id` | 调用 `PipelineService.Trigger`；`JsonRefresh` 提示「流水线已触发，运行编号[{run.Id}]」（`AppPipelineController.cs:104-109`） | 异常返回 500 + 消息（`111-114`）；Action 需 Update（`103`），链接在 Detail 权限块内渲染（`_List_Data_Action.cshtml:19-22`） |
| P11 | 查看流水线运行历史 | 列「流水线历史」 | GET `/Deployment/AppPipelineRun?pipelineId={Id}` | `pipelineId` | 进入运行记录列表 | 未在源码确认权限 |
| P12 | 表单：选部署集刷新编译节点候选 | 新增/编辑表单 | GET `/Deployment/AppPipeline/GetDeployProject`；GET `/Nodes/Node/NodeSearch` | `deployId`；`projectId`、`product=StarDeploy`、`key` | 变更 `DeployId` 时拉项目 Id 写入隐藏域 `ProjectId`，重建 bootstrap-suggest（`_Form_SelectBuildNode.cshtml:73-88`、`41-67`） | `deployId` 无效时 projectId 清空、suggest 用 0（`84-87`） |
| P13 | 表单：选部署集刷新部署节点多选 | 新增/编辑表单 | GET `/Deployment/AppPipeline/GetDeployNodes` | `deployId` | 返回启用节点 `{ id, name }` 列表（`AppPipelineController.cs:121-125`）；前端重填 `<select name="DeployNodeIds">`（`_Form_SelectDeployNodes.cshtml:55-71`） | 无节点时下拉为空 |
| P14 | 表单：提交前同步部署节点 Id | 表单提交 | POST Add/Edit | 隐藏域 `DeployNodeIds` | 多选 ListBox 选中值逗号写入 hidden（`_Form_SelectDeployNodes.cshtml:46-52`、`81-82`） | 未选则 hidden 可能为空串 |

## 4. 列表

### 搜索控件（以本控制器视图目录 cshtml 为准）

本目录**无** `_List_Search.cshtml` 或其它搜索 partial，**未在 cshtml 画出任何搜索控件**。

以下参数在 `Search` 中使用，入口通常为 URL 或 Cube 框架默认搜索区（**未在本目录 cshtml 确认**）：`deployId`、`enable`、`dtStart`、`dtEnd`（`AppPipelineController.cs:76-81`）。

### 列

静态构造移除列表字段：`Id`、`Token`、`Secret`、`DeployNodeIds`、`TraceId`（`AppPipelineController.cs:27`）；`RemoveCreateField()` 移除 `CreateUserID`、`CreateUser`、`CreateUserName`、`CreateTime`、`CreateIP`（`AppPipelineController.cs:28`；`Cube/NewLife.Cube/ViewModels/FieldCollection.cs:344-347`）；`RemoveRemarkField()` 移除 `Remark`、`Description`（`AppPipelineController.cs:28`；`FieldCollection.cs:362-365`）。`ListFields.TraceUrl("TraceId")`（`AppPipelineController.cs:29`）因 `TraceId` 已移除，追踪列**未在源码确认**是否仍展示。

| 列/显示名 | 字段或虚拟列 | 行为 |
|-----------|--------------|------|
| 名称 | Name | 默认 |
| 应用部署集 | DeployName（映射 `DeployId`） | 默认（`流水线.cs:251-252`） |
| 项目 | ProjectName（映射 `ProjectId`） | 默认（`流水线.cs:259-260`） |
| 分支 | Branch | 默认 |
| 编译节点 | BuildNodeId | 默认（实体无 BuildNode 名称映射列，`流水线.cs`） |
| 自动部署 | AutoDeploy | 默认 |
| 启用 | Enable | 默认 |
| 更新者 | UpdateUserId | 默认 |
| 流水线历史 | History（虚拟，锚在 UpdateUserId 后） | 链 `/Deployment/AppPipelineRun?pipelineId={Id}`（`AppPipelineController.cs:38-40`） |
| 更新时间 | UpdateTime | 默认 |
| 更新地址 | UpdateIP | 默认 |

列顺序为 Cube 默认字段序减去上述移除项后再插入虚拟列；精确顺序 **未在源码确认**。

### 行操作

| 文案 | 条件 | 证据 |
|------|------|------|
| 复制WebHook | `PermissionFlags.Detail` | `_List_Data_Action.cshtml:19-21` |
| 启动 | 同上 | `_List_Data_Action.cshtml:22` |
| 查看 | 只读列表 + Detail，或无 Update 有 Detail | `_List_Data_Action.cshtml:26-32`、`39-42` |
| 编辑 | 非只读 + Update | `_List_Data_Action.cshtml:34-37` |
| 删除 | Delete；确认「确认删除？」 | `_List_Data_Action.cshtml:44-57` |
| 恢复 | Delete + 软删字段为 true；确认「确认恢复？」 | `_List_Data_Action.cshtml:48-52` |

### 工具栏

本目录无 `_List_Toolbar_*` 定制。Cube 默认「添加」等 **未在源码确认**。

### 图表

无。

## 5. 表单与副作用

| 项 | 说明 | 证据 |
|----|------|------|
| 隐藏字段 | 新增/编辑表单不展示 `Token`、`Secret`、`TraceId`（`AppPipelineController.cs:32-33`） | 同上 |
| Token 生成 | 插入且 `Token` 为空时自动生成 32 位 | `流水线.Biz.cs:73-74` |
| 名称 | 必填 | `流水线.Biz.cs:68` |
| 编译节点 | `BuildNodeId` 使用 `_Form_SelectBuildNode`：hidden + 搜索框 + `NodeSearch` | `_Form_SelectBuildNode.cshtml:23-67` |
| 项目 Id | 隐藏域 `ProjectId`，随 `DeployId` 变更由 `GetDeployProject` 更新 | `_Form_SelectBuildNode.cshtml:30`、`73-82` |
| 部署节点 | `DeployNodeIds` 使用 `_Form_SelectDeployNodes`：ListBox + hidden，随 `DeployId` 拉 `GetDeployNodes` | `_Form_SelectDeployNodes.cshtml:22-37`、`55-78` |
| Secret | 表单字段已移除，界面不可编辑 | `AppPipelineController.cs:32-33` |

控制器无 `OnInsert` / `OnUpdate` 重写；无 `LogOnChange` 等额外标记 **未在源码确认**。

## 6. 接口一览

| 类型 | 动词 | 路径 | 权限 | 返回 |
|------|------|------|------|------|
| 标准 CRUD | GET/POST | `/Deployment/AppPipeline`、`/Add`、`/Edit`、`/Detail`、`/Delete` 等 | Cube `[EntityAuthorize]` 默认 | 页面或 JSON |
| CopyWebhook | GET | `/Deployment/AppPipeline/CopyWebhook` | `[EntityAuthorize(PermissionFlags.Detail)]`（`88`） | JSON：`0` + webhook URL；不存在 `500` |
| Trigger | GET | `/Deployment/AppPipeline/Trigger` | `[EntityAuthorize(PermissionFlags.Update)]`（`103`） | 成功 `JsonRefresh`；失败 `Json(500, message)` |
| GetDeployNodes | GET | `/Deployment/AppPipeline/GetDeployNodes` | Detail（`120`） | JSON：`{ id, name }[]`，仅 `Enable` 节点（`123-125`） |
| GetDeployProject | GET | `/Deployment/AppPipeline/GetDeployProject` | Detail（`131`） | JSON：项目 Id，无部署集则 `0`（`134-135`） |

## 7. WebApi 差异

| 项 | MVC | WebApi |
|----|-----|--------|
| 基类 | `EntityController<AppPipeline>`（`AppPipelineController.cs:20`） | `DeploymentEntityController<AppPipeline>`（`Stardust.WebApi/.../AppPipelineController.cs:20`） |
| 表单 GroupView | `BuildNodeId` → `_Form_SelectBuildNode`；`DeployNodeIds` → `_Form_SelectDeployNodes`（`44-59`） | 静态块注释省略 GroupView（`43-44`） |
| CopyWebhook / Trigger / GetDeployNodes / GetDeployProject | 有 | 有（`72-120`） |
| Search 重写 | 有 | 有（逻辑一致，`58-66`） |
| ListFields「流水线历史」链接 | 有 | 有（`37-40`） |

**自定义 Action**：`CopyWebhook`、`Trigger`、`GetDeployNodes`、`GetDeployProject` 在 WebApi **均有对应**。

**缺失的 HTTP Action：无**（相对 MVC 自定义 Action）。

**行为差异（非 Action）**：WebApi 不提供 MVC 表单 partial 与 bootstrap-suggest / ListBox 级联 UI；MVC 独有 `_Form_SelectBuildNode.cshtml`、`_Form_SelectDeployNodes.cshtml`、`_List_Data_Action.cshtml` 中的复制 Webhook 前端逻辑。

### 2026-11-04 WebApi 补齐记录

- 对照：`CopyWebhook`/`Trigger`/`GetDeployNodes`/`GetDeployProject`/`Search` 与 MVC 逐行一致；敏感字段裁剪（Id/Token/Secret/DeployNodeIds/TraceId）与表单字段裁剪配置一致。
- 结论：无缺失 Action，无需修改。
- 不补（横切）：BuildNodeId/DeployNodeIds 的 GroupView 表单部分视图（SPA 自建级联与 suggest）；MVC `LocalizedTraceUrl("TraceId")` 在 WebApi 为 `TraceUrl` shim。
- 验证：`dotnet build Stardust.WebApi/Stardust.WebApi.csproj -c Release --no-restore` **0 错误**（2026-11-04）。
- 差距矩阵全文：`.temp/gap/deploy.md`

## 8. 新前端必须保留

- [ ] 侧栏「流水线」入口（`[Menu(30, true)]`，图标 `fa-code-fork`）
- [ ] 列表过滤：`deployId`、`enable`、`UpdateTime` 区间（`dtStart`/`dtEnd` 与 UI 控件对齐）
- [ ] 列表列全集（§4）与敏感列隐藏（Token、Secret、DeployNodeIds 等不在列表）
- [ ] 列「流水线历史」→ `/Deployment/AppPipelineRun?pipelineId=`
- [ ] 行操作：复制 Webhook（剪贴板 + 短暂「已复制」反馈）、启动（触发后提示含运行编号）
- [ ] 行操作：编辑/查看/删除（含只读与权限分支）
- [ ] 标准新增/编辑/详情/删除
- [ ] 保存：名称必填；新建自动生成 Token；表单不展示 Token/Secret/TraceId
- [ ] 编辑编译节点：按项目 `NodeSearch`（`product=StarDeploy`）
- [ ] 选部署集级联：项目 Id（`GetDeployProject`）→ 刷新编译节点 suggest
- [ ] 选部署集级联：部署节点多选（`GetDeployNodes`，仅启用节点）
- [ ] 提交前部署节点 Id 逗号串同步
- [ ] WebApi 四套自定义 Action 与 MVC 语义一致

## 9. 证据

- `Stardust.Web/Areas/Deployment/Controllers/AppPipelineController.cs`
- `Stardust.WebApi/Areas/Deployment/Controllers/AppPipelineController.cs`
- `Stardust.Web/Areas/Deployment/Views/AppPipeline/_List_Data_Action.cshtml`
- `Stardust.Web/Areas/Deployment/Views/AppPipeline/_Form_SelectBuildNode.cshtml`
- `Stardust.Web/Areas/Deployment/Views/AppPipeline/_Form_SelectDeployNodes.cshtml`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Stardust.Web/Areas/Deployment/DeploymentArea.cs`
- `Stardust.Data/Deployment/流水线.cs`
- `Stardust.Data/Deployment/流水线.Biz.cs`
- `Cube/NewLife.Cube/ViewModels/FieldCollection.cs`（RemoveCreateField / RemoveRemarkField）
