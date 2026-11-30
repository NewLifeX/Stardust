# 编译节点（Deployment/AppBuildNode）

> 块：发布部署  
> MVC：`Stardust.Web/Areas/Deployment/Controllers/AppBuildNodeController.cs`  
> WebApi：`Stardust.WebApi/Areas/Deployment/Controllers/AppBuildNodeController.cs`（2026-11-04 对照：无缺失 Action，Operate/Search 与 MVC 一致）
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(20, true, Icon = "fa-table")]`（`AppBuildNodeController.cs:14`，第二参数 `true` 表示进 Deployment 区域菜单；菜单显示名称为实体描述「编译节点」，见 `Stardust.Data/Deployment/编译节点.cs:19`）。

维护「应用部署集 ↔ 编译节点」的绑定：每个部署集可在多台节点上登记编译能力（源代码目录、拉代码/编译/打包/上传开关、输出目录等）。列表上对启用行可手动触发「编译上传」（拉代码并编译后上传包）或「打包上传」（不拉代码、不编译，只打包输出目录并上传）。发布中心（应用部署集列表）的「编译节点」列进入本页并按部署集过滤。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Deployment/AppBuildNode` | Cube 默认 Index；控制器无自定义 Index |
| 列表（按部署集） | `/Deployment/AppBuildNode?deployId={deployId}` | `AppBuildNodeController.cs:73-74`、`AppDeployController.cs:53-55` |
| 执行编译/打包上传 | `/Deployment/AppBuildNode/Operate?Id={Id}&act={act}` | `AppBuildNodeController.cs:35-36`、`42-43`；`act` 为 `Build-Upload` 或 `Package-Upload`（`AppBuildNodeController.cs:88-89`） |
| 新增 / 编辑 / 详情 | `/Deployment/AppBuildNode/Add`、`/Edit`、`/Detail` | Cube 标准 CRUD；控制器无自定义 Action 名 |

视图目录无 `Index.cshtml`、无 `_List_Search.cshtml`、无 `_List_Toolbar_Custom.cshtml`，列表 UI 为 Cube 默认列表；自定义片段仅 `_Form_SelectNode.cshtml`（节点字段分组视图）。

### 谁链进来

| 来源 | 文案 | URL | 文件:行号 |
|------|------|-----|-----------|
| 发布中心列表 | 编译节点 | `/Deployment/AppBuildNode?deployId={Id}` | `Stardust.Web/Areas/Deployment/Controllers/AppDeployController.cs:53-55` |
| Deployment 菜单 | `[Menu(20, true)]` 对应菜单项 | `/Deployment/AppBuildNode` | `AppBuildNodeController.cs:14` |

共享导航片段**未**链到本页：

| 片段 | 结论 | 文件:行号 |
|------|------|-----------|
| `_App_Nav.cshtml` | 含「发布中心」→ `AppDeploy`，无「编译节点」页签 | `Stardust.Web/Views/Shared/_App_Nav.cshtml:70-74` |
| `_Node_Nav.cshtml` | 含「应用发布」→ `AppDeployNode`，无 `AppBuildNode` | `Stardust.Web/Views/Shared/_Node_Nav.cshtml:26-29` |
| `_Project_Nav.cshtml` | 「发布」→ `AppDeploy`，无 `AppBuildNode` | `Stardust.Web/Views/Shared/_Project_Nav.cshtml:24` |

### 本页链出去

| 列/按钮文案 | 目标 URL | 说明 | 文件:行号 |
|-------------|----------|------|-----------|
| 应用部署集名（`DeployName` 列） | `/Deployment/AppDeploy?deployId={DeployId}` | 列表链接列 | `AppBuildNodeController.cs:28-29` |
| 编译上传 | `/Deployment/AppBuildNode/Operate?Id={Id}&act=Build-Upload` | `DataAction = "action"`，描述「拉代码及编译」 | `AppBuildNodeController.cs:32-36` |
| 打包上传 | `/Deployment/AppBuildNode/Operate?Id={Id}&act=Package-Upload` | `DataAction = "action"`，描述「不拉代码不编译，直接打包输出目录」 | `AppBuildNodeController.cs:39-43` |
| 追踪（TraceId） | 未在源码确认（`ListFields.TraceUrl` 模板不在本仓库） | Cube 追踪链接 | `AppBuildNodeController.cs:25` |

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| F01 | 从 Deployment 菜单打开编译节点列表 | 菜单 `[Menu(20, true)]` | GET `/Deployment/AppBuildNode` | Cube 分页参数 | 展示列表 | 未在源码确认鉴权失败表现 |
| F02 | 从发布中心列表进入并限定部署集 | `AppDeploy` 列「编译节点」 | GET `/Deployment/AppBuildNode?deployId={deployId}` | `deployId` | `Search` 中 `deployId >= 0` 时过滤（`AppBuildNodeController.cs:73-74`、`编译节点.Biz.cs:145`） | `deployId < 0` 时不按部署集过滤（`编译节点.Biz.cs:145`） |
| F03 | 按节点 ID 过滤（URL 或高级搜索带入） | URL 查询或 Cube 高级搜索 | GET `/Deployment/AppBuildNode` | `nodeId` | `nodeId >= 0` 时 `NodeId == nodeId`（`AppBuildNodeController.cs:74`、`编译节点.Biz.cs:146`） | 无独立 cshtml 搜索控件；是否默认展示：未在源码确认 |
| F04 | 按更新时间范围过滤 | Cube 默认高级搜索（无本页 `_List_Search.cshtml`） | GET `/Deployment/AppBuildNode` | `dtStart`、`dtEnd` | `UpdateTime` 区间（`AppBuildNodeController.cs:81-82`、`编译节点.Biz.cs:152`） | 日期控件 DOM：未在源码确认 |
| F05 | 按拉取源代码/编译项目/打包输出/上传应用包/启用过滤 | `Search` 读取同名参数 | GET `/Deployment/AppBuildNode` | `pullCode`、`buildProject`、`packageOutput`、`uploadPackage`、`enable` | 对应布尔字段等值过滤（`AppBuildNodeController.cs:75-79`、`编译节点.Biz.cs:147-151`） | cshtml 未画出上述控件：未在源码确认页面上是否可见 |
| F06 | 关键字搜索 | `Search` 读 `p["Q"]` | GET `/Deployment/AppBuildNode` | `Q` | `SearchWhereByKeys(key)`（`AppBuildNodeController.cs:84`、`编译节点.Biz.cs:153`） | 关键字框是否渲染：未在源码确认 |
| F07 | 浏览分页列表 | Cube 默认分页 | GET `/Deployment/AppBuildNode` | 分页排序 | 返回 `AppBuildNode.Search(...)` 结果 | 标准 Cube 行为 |
| F08 | 点击部署集名进入发布中心该部署集 | 列表 `DeployName` 链 | GET `/Deployment/AppDeploy?deployId={DeployId}` | `DeployId` | 跳转应用部署集页 | `AppBuildNodeController.cs:28-29` |
| F09 | 编译上传 | 列表列「编译上传」 | 未在源码确认 HTTP 动词；路径 `/Deployment/AppBuildNode/Operate` | `Id`、`act=Build-Upload`（URL 模板见 `AppBuildNodeController.cs:35`） | 校验通过后 `DeployService.Compile`：`act` 非 `Package-Upload` 时使用记录上的 `PullCode`/`BuildProject`/`PackageOutput`/`UploadPackage`（`Stardust.Web/Services/DeployService.cs:42-45`）；向节点下发 `deploy/compile`（`DeployService.cs:95`）；`JsonRefresh` 提示「在节点[…]上对应用[…]执行[Build-Upload]操作」并刷新列表（`AppBuildNodeController.cs:103-105`） | 需 `[EntityAuthorize(PermissionFlags.Update)]`（`AppBuildNodeController.cs:91`）；记录不存在或 `Node == null` → `Json(500, "编译节点[{id}]不存在")`（`AppBuildNodeController.cs:94-95`）；未关联部署集 → `Json(500, "编译节点[{id}]未关联应用部署集")`（`AppBuildNodeController.cs:97-98`）；`Compile` 抛异常时控制器未捕获：未在源码确认 JSON 形态；列绑定源字段 `Enable`，禁用时是否隐藏/禁用链接：未在源码确认 |
| F10 | 打包上传 | 列表列「打包上传」 | 同上 | `Id`、`act=Package-Upload` | `Compile` 内强制 `pullCode=false`、`buildProject=false`、`packageOutput=true`、`uploadPackage=true`（`DeployService.cs:48-54`），其余同 F09 | 同 F09；`act=Package-Upload` |
| F11 | 打开追踪 | TraceId 链接列 | 未在源码确认 | `TraceId` | `ListFields.TraceUrl("TraceId")` | URL：未在源码确认 |
| F12 | 新增编译节点 | Cube 默认「添加」 | POST `/Deployment/AppBuildNode/Add` 等 | 表单字段 | 写入 `AppBuildNode`；实体拦截器写入用户/时间/IP/追踪（`编译节点.Biz.cs:40-43`）；变更记审计 `LogOnChange = true`（`AppBuildNodeController.cs:20`） | `Valid` 无额外业务规则（`编译节点.Biz.cs:52-75`） |
| F13 | 编辑编译节点 | Cube 默认「编辑」 | POST `/Deployment/AppBuildNode/Edit` | 主键 + 表单字段 | 同 F12 拦截器与审计 | 同上 |
| F14 | 删除编译节点 | Cube 默认「删除」 | 未在源码确认动词；Cube Delete | `Id` / 批量 keys | 标准删除；`LogOnChange` | 未在源码确认 |
| F15 | 查看详情 | Cube 默认「详细」 | GET `/Deployment/AppBuildNode/Detail` | `Id` | 展示 `DetailFields`；节点字段用 `_Form_SelectNode` 分组（`AppBuildNodeController.cs:54-56`） | — |
| F16 | 导出 Excel / Json、分享页查询 | Cube 标准（注释称高级搜索用于导出） | 未在源码确认路径 | 与 `Search` 相同查询参数 | 使用同一 `Search`（`AppBuildNodeController.cs:65-68` 注释） | 本页无自定义导出 Action |

## 4. 列表

### 搜索控件（以 cshtml 为准）

本控制器视图目录**无** `_List_Search.cshtml`，**未在 cshtml 中单独定义**搜索控件。

下列参数由 `Search(Pager p)` 读取，是否出现在 Cube 默认高级搜索 UI：**未在源码确认**（`AppBuildNodeController.cs:71-84`）：

- `deployId`、`nodeId`
- `pullCode`、`buildProject`、`packageOutput`、`uploadPackage`、`enable`
- `dtStart`、`dtEnd`
- `Q`（关键字）

**URL 查询（非搜索区控件，由外链带入）**：`deployId`（来自 `AppDeploy`「编译节点」列，`AppDeployController.cs:55`）。

### 列

**显式从列表移除**：创建人/创建时间等（`ListFields.RemoveCreateField()`）、备注（`RemoveRemarkField()`）（`AppBuildNodeController.cs:22-23`）。

**显式增加或改写的列**

| 列名/表头 | 字段 | 展示与链接 | 文件:行号 |
|-----------|------|------------|-----------|
| 应用部署集（`DeployName`） | DeployName | 链到 `/Deployment/AppDeploy?deployId={DeployId}` | `AppBuildNodeController.cs:28-29` |
| 编译上传 | BuildUpload（虚拟，源字段 Enable） | 链到 `Operate`，`act=Build-Upload`；`DataAction = "action"` | `AppBuildNodeController.cs:32-36` |
| 打包上传 | PackageUpload（虚拟，源字段 Enable） | 链到 `Operate`，`act=Package-Upload`；`DataAction = "action"` | `AppBuildNodeController.cs:39-43` |
| 追踪 | TraceId | `ListFields.TraceUrl("TraceId")` | `AppBuildNodeController.cs:25` |

**实体其余字段（未在 `RemoveField` 中逐条移除，默认参与 Cube 列表元数据）**

编号（Id）、应用部署集（DeployId）、节点（NodeId）、节点名（NodeName，扩展）、启用（Enable）、源代码目录（SourcePath）、拉取源代码（PullCode）、编译项目（BuildProject）、打包输出（PackageOutput）、上传应用包（UploadPackage）、输出目录（OutputPath）、更新者（UpdateUserId）、更新时间（UpdateTime）、更新地址（UpdateIP）——中文名见 `Stardust.Data/Deployment/编译节点.cs` 各 `[DisplayName]`。

列在页面上的**完整顺序**与是否隐藏 Id/DeployId/NodeId：**未在源码确认**（依赖 GetPage 元数据，无 `Index.cshtml`）。

### 行操作

除「编译上传」「打包上传」链接列外，是否有 Cube 默认「编辑/删除/详细」：**未在源码确认**。

### 工具栏

无 `_List_Toolbar_Custom.cshtml`、无 `_List_Toolbar_Batch.cshtml`；是否仍有 Cube 默认「添加」、导出：**未在源码确认**。

### 图表

无。

## 5. 表单与副作用

| 项 | 说明 | 文件:行号 |
|----|------|-----------|
| 节点选择 UI | 新增/编辑/详情中 `NodeName` 字段 `GroupView = "_Form_SelectNode"` | `AppBuildNodeController.cs:46-56` |
| 节点下拉片段 | 标签「节点」；`PartialAsync("_SelectNode", … Product = "StarDeploy", ProjectId = -1)` | `Stardust.Web/Areas/Deployment/Views/AppBuildNode/_Form_SelectNode.cshtml:18-21` |
| 新增表单 | `AddFormFields.RemoveCreateField()`，不展示标准创建人/创建时间表单项 | `AppBuildNodeController.cs:22` |
| 保存拦截 | `UserInterceptor`、`TimeInterceptor`、`IPInterceptor`、`TraceInterceptor` | `编译节点.Biz.cs:40-43` |
| 变更审计 | `LogOnChange = true` | `AppBuildNodeController.cs:20` |
| 编译命令副作用 | `Operate` 成功路径调用 `DeployService.Compile`，`writeHistory` 默认 true 时异步写入 `AppDeployHistory`（命令名 `deploy/compile/{action}`） | `Stardust.Web/Services/DeployService.cs:107-112`；控制器 `AppBuildNodeController.cs:103` |
| 仓库密码 | 在 `DeployService.Compile` 内解密部署集仓库密码并用节点密钥再加密下发，非本控制器字段 | `DeployService.cs:76-87` |

无本控制器内的字段加密、自动创建其它实体、隐藏/只读字段配置（除 Cube 默认与上述 GroupView）。

## 6. 接口一览

| 接口 | 说明 |
|------|------|
| `Operate` | 自定义。路径 `/Deployment/AppBuildNode/Operate`；参数 `act`（`Build-Upload` / `Package-Upload`）、`id`；权限 `PermissionFlags.Update`（`AppBuildNodeController.cs:91-105`）；成功 `JsonRefresh` 文案 + 刷新；失败见 F09/F10 |
| GetPage / Get / Insert / Update / Delete | Cube 标准；列表/导出共用重写后的 `Search`（`AppBuildNodeController.cs:71-84`）；Insert/Update 无控制器级 `OnInsert`/`OnUpdate` 钩子 |

WebApi 侧同名 `Operate` 与 `Search` 签名与实现一致（`Stardust.WebApi/Areas/Deployment/Controllers/AppBuildNodeController.cs:59-94`）。

## 7. WebApi 差异

| 项 | MVC | WebApi |
|----|-----|--------|
| `Operate`、`Search`、列表列（DeployName 链接、编译上传、打包上传、TraceUrl）、`LogOnChange` | 有 | 有（`AppBuildNodeController.cs` WebApi 版 `18-44`、`59-94`） |
| `NodeName` 表单 `GroupView = "_Form_SelectNode"`（Add/Edit/Detail） | 有（`AppBuildNodeController.cs:45-56`） | **缺失**（WebApi 静态构造在 `44` 行结束，无 FormField 配置） |

自定义 Action `Operate` 在 WebApi 有对应；差异主要为 MVC 专用表单节点选择部分视图，API 元数据不会携带 `GroupView`（与同区域 `AppPipelineController` 注释模式一致：API 版省略 GroupView）。

### 2026-11-04 WebApi 补齐记录

- 对照：MVC 与 WebApi 控制器逐行 diff + public Action 清单比对；`DeployService` 两宿主逐行一致。
- 结论：无缺失 Action。`Operate`（Build-Upload/Package-Upload，走同一 `DeployService.Compile`，错误文案「编译节点[{id}]不存在/未关联应用部署集」一致）与 `Search`（deployId/nodeId/四开关/enable/时间/Q）与 MVC 逐行一致。
- 修改：无。
- 不补（横切）：MVC `ListFields.LocalizedTraceUrl("TraceId")` 在 WebApi 为 `TraceUrl` shim（追踪列无服务端跳转 Url，前端自建 /trace/:traceId）；NodeName 表单 `GroupView="_Form_SelectNode"`（API 无表单部分视图，SPA 自建选择器）。
- 验证：`dotnet build Stardust.WebApi/Stardust.WebApi.csproj -c Release --no-restore` **0 错误**（2026-11-04）。
- 差距矩阵全文：`.temp/gap/deploy.md`

## 8. 新前端必须保留

- [ ] Deployment 菜单进入编译节点列表（`[Menu(20, true)]`）
- [ ] 发布中心 `AppDeploy` 列表「编译节点」→ 本列表且 `deployId` 过滤
- [ ] 列表展示部署集名并可跳回 `AppDeploy`
- [ ] 列表「编译上传」：`Build-Upload`，拉代码/编译/打包/上传按节点记录开关（`DeployService` 默认步骤）
- [ ] 列表「打包上传」：`Package-Upload`，强制只打包输出并上传
- [ ] 操作需 Update 权限；节点或部署集缺失时 500 文案与 MVC 一致
- [ ] 操作成功可感知提示并刷新列表（`JsonRefresh` 语义）
- [ ] 下发 `deploy/compile` 与部署历史写入（`AppDeployHistory`）
- [ ] 新增/编辑：节点选择（StarDeploy 节点）、源代码目录、四步开关、输出目录、启用
- [ ] 列表 TraceId 追踪入口（若平台统一支持）
- [ ] 标准 CRUD + 与 `Search` 一致的筛选参数（含 `deployId`、`nodeId`、布尔开关、时间、`Q`）
- [ ] 变更审计（`LogOnChange`）

## 9. 证据

- `Stardust.Web/Areas/Deployment/Controllers/AppBuildNodeController.cs`
- `Stardust.WebApi/Areas/Deployment/Controllers/AppBuildNodeController.cs`
- `Stardust.Web/Areas/Deployment/Controllers/AppDeployController.cs`
- `Stardust.Web/Areas/Deployment/Views/AppBuildNode/_Form_SelectNode.cshtml`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Stardust.Web/Areas/Deployment/DeploymentArea.cs`
- `Stardust.Data/Deployment/编译节点.cs`
- `Stardust.Data/Deployment/编译节点.Biz.cs`
- `Stardust.Web/Services/DeployService.cs`
