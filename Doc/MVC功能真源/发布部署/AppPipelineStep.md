# 流水线步骤（Deployment/AppPipelineStep）

> 块：发布部署  
> MVC：`Stardust.Web/Areas/Deployment/Controllers/AppPipelineStepController.cs`  
> WebApi：`Stardust.WebApi/Areas/Deployment/Controllers/AppPipelineStepController.cs`（2026-11-04 对照：只读一致，无需修改）
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(35, false)]`（`AppPipelineStepController.cs:12`，第二个参数为 `false`，不进 Deployment 区域侧栏菜单）。

本页是流水线运行（`AppPipelineRun`）的子表只读列表：一次运行中的每个阶段（拉代码、编译、打包、上传、部署等）对应一条 `AppPipelineStep` 记录，用于查看阶段类型、序号、执行节点、命令、状态、输出消息与起止时间。控制器继承 `ReadOnlyEntityController<AppPipelineStep>`（`AppPipelineStepController.cs:14`），不提供新增、修改、删除入口。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Deployment/AppPipelineStep` | Cube 默认 `Index`（`Cube/NewLife.CubeNC/Common/ReadOnlyEntityController.cs:102-109`）；本控制器无自定义 `Index` |
| 列表（按运行过滤） | `/Deployment/AppPipelineStep?runId={runId}` | `AppPipelineStepController.cs:30-33`；上游链接 `AppPipelineRunController.cs:34` |
| 查看单行 | `/Deployment/AppPipelineStep/Detail?id={id}` | Cube 默认 `Detail(String id)`（`ReadOnlyEntityController.cs:144-158`）；本控制器无重载 |
| 页面元数据 | `/Deployment/AppPipelineStep/GetPage` | `ReadOnlyEntityController.cs:970-1005` |
| 字段元数据 | `/Deployment/AppPipelineStep/GetFields?kind={kind}` | `ReadOnlyEntityController.cs:1012-1018` |

视图目录 `Stardust.Web/Areas/Deployment/Views/AppPipelineStep/` **不存在任何 `.cshtml` 文件**（无 `Index.cshtml`、无 `_List_Search.cshtml`、无 `_List_Toolbar_Custom.cshtml`、无 `_Form_*.cshtml`），列表与详情 UI 为 Cube 默认 `List` / `Detail` 视图。

### 谁链进来

| 来源 | 列/文案 | URL | 文件:行号 |
|------|---------|-----|-----------|
| 流水线运行列表 | 「步骤」 | `/Deployment/AppPipelineStep?runId={Id}`（`{Id}` 为运行行主键） | `Stardust.Web/Areas/Deployment/Controllers/AppPipelineRunController.cs:30-35` |

间接路径（经运行列表）：流水线配置列表「流水线历史」→ `/Deployment/AppPipelineRun?pipelineId={Id}`（`AppPipelineController.cs:36-40`）→ 运行列表「步骤」→ 本页。

**三条共享导航未链到本页**

| 导航文件 | 是否含 `AppPipelineStep` | 文件:行号 |
|----------|---------------------------|-----------|
| `_App_Nav.cshtml` | 否（发布相关仅「发布中心」「上传新版本」「部署发布」，约 `70-75`） | `Stardust.Web/Views/Shared/_App_Nav.cshtml` |
| `_Node_Nav.cshtml` | 否（部署相关仅「应用发布」，约 `29`） | `Stardust.Web/Views/Shared/_Node_Nav.cshtml` |
| `_Project_Nav.cshtml` | 否（发布为 `/Deployment/AppDeploy?projectId=`，约 `24`） | `Stardust.Web/Views/Shared/_Project_Nav.cshtml` |

Registry / Deployment 菜单：`[Menu(35, false)]` 不展示本控制器菜单项（`AppPipelineStepController.cs:12`）。

### 本页链出去

本控制器静态构造仅 `ListFields.RemoveField`（`AppPipelineStepController.cs:17-19`），**未**配置 `AddListField` 链接列或工具栏 URL。列表行内跳转、双击行为依赖 Cube 默认（如 `PageSetting.EnableTableDoubleClick`，构造函数 `ReadOnlyEntityController2.cs:47-48`）：具体是否双击进 `Detail`、各 ID 列是否带外链：**未在源码确认**。

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| F01 | 从运行列表打开某次运行的步骤列表 | 运行列表列「步骤」 | GET `/Deployment/AppPipelineStep?runId={runId}` | `runId`（运行 `AppPipelineRun.Id`） | `Search` 增加 `RunId == runId` 条件（`AppPipelineStepController.cs:30-33`），展示该运行下步骤 | 需 `[EntityAuthorize(PermissionFlags.Detail)]` 访问 `Index`（`ReadOnlyEntityController.cs:99`）；鉴权失败表现：**未在源码确认** |
| F02 | 直接打开步骤列表（无运行过滤） | 地址栏或书签 | GET `/Deployment/AppPipelineStep` | 无 `runId` 或 `runId` 解析为 `< 0` | `runId < 0` 时不加 `RunId` 条件（`AppPipelineStepController.cs:31-32`），返回 `AppPipelineStep.FindAll(null, p)` 语义下的数据集 | 同上鉴权；数据量过大时的性能：**未在源码确认** |
| F03 | 分页浏览列表 | Cube 默认分页控件 | GET `/Deployment/AppPipelineStep`（刷新） | Cube 分页参数（`PageIndex`、`PageSize` 等，经 `Pager`） | `IndexView` → `SearchData` → `Search`（`ReadOnlyEntityController.cs:115-123`、`AppPipelineStepController.cs:28-34`） | 标准 Cube 行为 |
| F04 | 查看单条步骤详情 | Cube 默认详情入口（链接或双击，具体控件：**未在源码确认**） | GET `/Deployment/AppPipelineStep/Detail?id={id}` | `id`（步骤主键，列表已隐藏 Id 列但详情仍用主键） | 加载实体并渲染 `Detail` 视图（`ReadOnlyEntityController.cs:144-158`） | 数据不存在抛 `XException`（`ReadOnlyEntityController.cs:147`）；只读页无编辑提交 |
| F05 | 获取页面与字段元数据（供 SPA / 工具） | 前端或调试 | GET `/Deployment/AppPipelineStep/GetPage` | 无 | 返回 `setting`、list/addForm/editForm/detail/search 字段描述（`ReadOnlyEntityController.cs:970-1005`） | `[AllowAnonymous]`（`ReadOnlyEntityController.cs:969`） |
| F06 | 按 kind 获取字段元数据 | 前端或调试 | GET `/Deployment/AppPipelineStep/GetFields` | `kind`（ViewKinds） | 返回对应字段数组（`ReadOnlyEntityController.cs:1012-1018`） | `[AllowAnonymous]` |
| F07 | 标准只读实体能力（无本控制器自定义 Action） | Cube 工具栏 / 基类 | `Index`；`Detail`；`GetPage`；`GetFields`；导出 `ExportXml` / `ExportJson` / `ExportExcel` / `ExportExcelTemplate` / `ExportCsv` / `ExportZip`（`ReadOnlyEntityController.cs:403-591`）；WebApi 侧 REST 列表 `GET /api/Deployment/AppPipelineStep` 等（`Cube/NewLife.Cube/Common/ReadOnlyEntityController.cs:58-82`） | 随动作而异 | `PageSetting.IsReadOnly = true`（`ReadOnlyEntityController2.cs:45`），无 `Insert`/`Update`/`Delete` 业务入口；列表列配置见 §4 | 本页无 `_List_Toolbar_*` 自定义按钮；导出/图表是否在 UI 暴露：**未在源码确认** |

说明：控制器注释写「按步骤顺序升序展示」（`AppPipelineStepController.cs:22-23`），但 `Search` 未设置 `p.OrderBy` / `p.Sort`；默认排序是否按 `StepIndex` 或主键降序（`SearchData` 中 `OrderByKey`，`ReadOnlyEntityController2.cs:131-137`）：**未在源码确认**。

## 4. 列表

### 搜索控件（以 cshtml 为准）

无。视图目录无 `_List_Search.cshtml` 或其它片段，**未在页面上画出**类别、日期、关键字等搜索控件。

URL 查询参数（非搜索区控件，由上游链接带入）：

| 参数 | 作用 | 文件:行号 |
|------|------|-----------|
| `runId` | `runId >= 0` 时过滤 `RunId` | `AppPipelineStepController.cs:30-33` |

基类 `Search` 还支持 `dtStart`/`dtEnd`、`Q`/`q`、实体字段映射查询（`ReadOnlyEntityController2.cs:66-114`），但本页无 cshtml 控件对应：**不记为用户可见搜索项**。

### 列

**显式从列表移除**（不展示）：`Id`、`CreateTime`（`AppPipelineStepController.cs:19`）。

**实体字段（未在 `RemoveField` 中移除，默认参与 Cube 列表元数据）**

| 表头（DisplayName） | 字段名 | 说明 |
|---------------------|--------|------|
| 运行 | RunId | 对应 `AppPipelineRun.Id` |
| 步骤类型 | StepType | Build / Upload / Deploy |
| 步骤序号 | StepIndex | 同一运行内从 0 递增 |
| 节点 | NodeId | 执行节点 |
| 命令 | CommandId | 对应 `NodeCommand.Id` |
| 状态 | Status | Pending / Running / Success / Failed / Skipped |
| 消息 | Message | 输出与失败原因 |
| 开始 | StartedTime | |
| 完成 | FinishedTime | |

字段定义见 `Stardust.Data/Deployment/流水线步骤.cs:34-112` 各 `[DisplayName]`。

列在页面上的**完整顺序**、是否展示扩展映射 `RunPipelineId`（`流水线步骤.cs:163-164`）：依赖 Cube `GetPage` / 视图渲染，本页无自定义列表 cshtml，**未在源码确认**。

### 行操作

无 `_List_Data_Action.cshtml` 或行内自定义按钮；除 Cube 默认行为外无额外行操作配置。

### 工具栏

无 `_List_Toolbar_Custom.cshtml`、无 `_List_Toolbar_Batch.cshtml`。是否仍显示 Cube 默认导出等只读工具栏：**未在源码确认**（`PageSetting.EnableToolbar` 默认）。

### 图表

无。本控制器未注册 `ChartFields` 或自定义图表 Action。

## 5. 表单与副作用

无 `_Form_*.cshtml`；控制器未重写 `OnInsert` / `OnUpdate` / `Valid`。

只读控制器构造函数设置 `PageSetting.IsReadOnly = true`（`ReadOnlyEntityController2.cs:45`），用户不能通过本 MVC 页保存步骤记录。

实体 `AppPipelineStep.Valid` 为通用校验（`流水线步骤.Biz.cs:49-64`），步骤数据由流水线服务 / 节点回包等业务写入（如 `Stardust.Web/Services/PipelineService.cs`、`Stardust.Server/Services/NodeService.cs`），**非本页用户操作**。

## 6. 接口一览

| 接口 | 说明 | 权限 | 返回 |
|------|------|------|------|
| 标准 Cube 只读列表 | MVC `Index`；WebApi `GET /api/Deployment/AppPipelineStep`（`ReadOnlyEntityController.cs:58-82`） | `[EntityAuthorize(PermissionFlags.Detail)]`（MVC Index） | 分页数据 + 列表字段 |
| 标准查看 | MVC `Detail` | `[EntityAuthorize(PermissionFlags.Detail)]` | 详情视图 / JSON |
| 元数据 | `GetPage`、`GetFields`；WebApi `GET .../meta` | MVC 为 `[AllowAnonymous]`；WebApi meta 权限见基类测试（`ReadOnlyEntityControllerRouteTests.cs:87-89`） | JSON 字段与页面设置 |
| 导出 | 基类 `ExportXml`、`ExportJson`、`ExportExcel`、`ExportExcelTemplate`、`ExportCsv`、`ExportZip` | 未在本控制器重载 | 文件下载 |

**本控制器无自定义 public Action**（除继承基类外，仅重写 `protected Search`）。

## 7. WebApi 差异

MVC 与 WebApi 控制器源码除基类类型外一致：

| 项 | MVC | WebApi |
|----|-----|--------|
| 基类 | `ReadOnlyEntityController<AppPipelineStep>` | `WebReadOnlyEntityController<AppPipelineStep>`（`Stardust.WebApi/Areas/WebEntityController.cs:39`） |
| `[Menu(35, false)]` | 有 | 有 |
| `ListFields.RemoveField("Id", "CreateTime")` | 有 | 有 |
| `Search`（`runId` 过滤） | 有 | 有 |

**自定义 Action 在 WebApi 均有对应**（本控制器无自定义 Action，**仅标准只读 CRUD / 元数据 / 导出**）。

### 2026-11-04 WebApi 补齐记录

- 对照：只读控制器（基类 WebReadOnlyEntityController）与 MVC 一致：`ListFields.RemoveField("Id","CreateTime")`、`Search` 的 runId>=0 过滤；无自定义 Action。
- 结论：无需修改。
- 不补：无（本控制器无 TraceUrl/GroupView 涉及）。
- 验证：`dotnet build Stardust.WebApi/Stardust.WebApi.csproj -c Release --no-restore` **0 错误**（2026-11-04）。
- 差距矩阵全文：`.temp/gap/deploy.md`

## 8. 新前端必须保留

- [ ] 不进侧栏菜单（等价 `[Menu(35, false)]`）
- [ ] 从流水线运行列表「步骤」进入：`#/Deployment/AppPipelineStep?runId={AppPipelineRun.Id}`（与 MVC `/Deployment/AppPipelineStep?runId=` 语义一致）
- [ ] 列表过滤：`runId >= 0` 时仅展示该运行的步骤；无有效 `runId` 时不加运行条件（与 `Search` 一致）
- [ ] 列表列：不展示 `Id`、`CreateTime`
- [ ] 列表列展示：RunId、StepType、StepIndex、NodeId、CommandId、Status、Message、StartedTime、FinishedTime（DisplayName 与实体一致）
- [ ] 只读：无新增、编辑、删除
- [ ] 支持查看单条详情（主键为实体 `Id`，即使用户列表不见 Id 列）
- [ ] 三条应用 / 节点 / 项目导航不出现本页入口（与 MVC 一致）

## 9. 证据

- `Stardust.Web/Areas/Deployment/Controllers/AppPipelineStepController.cs`
- `Stardust.WebApi/Areas/Deployment/Controllers/AppPipelineStepController.cs`
- `Stardust.Web/Areas/Deployment/Controllers/AppPipelineRunController.cs`
- `Stardust.Web/Areas/Deployment/Controllers/AppPipelineController.cs`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Stardust.Data/Deployment/流水线步骤.cs`
- `Stardust.Data/Deployment/流水线步骤.Biz.cs`
- `Cube/NewLife.CubeNC/Common/ReadOnlyEntityController.cs`
- `Cube/NewLife.Cube/Common/ReadOnlyEntityController.cs`
- `Cube/NewLife.Cube/Common/ReadOnlyEntityController2.cs`
- `Stardust.WebApi/Areas/WebEntityController.cs`

（已确认 `Stardust.Web/Areas/Deployment/Views/AppPipelineStep/` 目录下无 `.cshtml` 文件。）
