# 应用部署集 / 发布中心（Deployment/AppDeploy）

> 块：发布部署  
> MVC：`Stardust.Web/Areas/Deployment/Controllers/AppDeployController.cs`  
> WebApi：`Stardust.WebApi/Areas/Deployment/Controllers/AppDeployController.cs`（2026-11-04 对照：与 MVC 逐字节一致）
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

- 菜单：`[Menu(90)]`（`Stardust.Web/Areas/Deployment/Controllers/AppDeployController.cs:20`），所属区域显示名「发布中心」（`Stardust.Web/Areas/Deployment/DeploymentArea.cs:8`）。
- 实体说明：应用部署集，定义部署元信息（部署模式、目标路径、启动参数、环境变量等），一个应用可有多个部署集（`Stardust.Web/Areas/Deployment/Controllers/AppDeployController.cs:18`）。

在应用上下文里，这是 `_App_Nav` 页签 **「发布中心」** 对应的列表页：查看、筛选该应用（或项目下全部）的发布集，维护编译与发布配置，并从列表跳进编译节点、部署节点、版本与部署历史。带 `appId` 且尚无发布集时，列表查询会自动插入一条与注册应用同名的发布集（`Stardust.Web/Areas/Deployment/Controllers/AppDeployController.cs:96-114`）。

## 2. 入口与跳转

### 2.1 本页 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表（Index） | `/Deployment/AppDeploy` | Cube 标准列表 |
| 列表（按项目） | `/Deployment/AppDeploy?projectId={projectId}` | `Stardust.Web/Areas/Deployment/Controllers/AppDeployController.cs:117-124` |
| 列表（按应用，应用页签「发布中心」） | `/Deployment/AppDeploy?appId={appId}&deployId={deployId}` | `Stardust.Web/Views/Shared/_App_Nav.cshtml:70` |
| 列表（单条发布集） | `/Deployment/AppDeploy?deployId={id}` 或 `?id={id}` | `Stardust.Web/Areas/Deployment/Controllers/AppDeployController.cs:88-94` |
| 名称列打开（新窗口） | `/Deployment/AppDeploy?appId={AppId}&deployId={Id}` | `Stardust.Web/Areas/Deployment/Controllers/AppDeployController.cs:43-45` |
| 新增 | `/Deployment/AppDeploy/Add` | Cube 标准（`AddFormFields.RemoveCreateField()` 见 `AppDeployController.cs:28`） |
| 编辑 | `/Deployment/AppDeploy/Edit/{Id}` | Cube 标准 |
| 删除 | `/Deployment/AppDeploy/Delete/{Id}` | Cube 标准 |
| 同步应用 | `/Deployment/AppDeploy/SyncApp` | `Stardust.Web/Areas/Deployment/Controllers/AppDeployController.cs:212-217` |

视图目录无 `Index.cshtml`，列表与表单沿用 Cube 默认模板；仅自定义 `Stardust.Web/Areas/Deployment/Views/AppDeploy/_List_Search.cshtml`、`_List_Toolbar_Custom.cshtml`。

### 2.2 谁链进本页

| 来源 | 页签/链接文案 | URL 模板 | 依据 |
|------|---------------|----------|------|
| 应用导航 | 发布中心 | `/Deployment/AppDeploy?appId={appId}&deployId={deploy?.Id}` | `Stardust.Web/Views/Shared/_App_Nav.cshtml:70` |
| 项目导航 | 发布 | `/Deployment/AppDeploy?projectId={projectId}` | `Stardust.Web/Views/Shared/_Project_Nav.cshtml:24` |
| 节点导航 | — | **不链到本页**（StarAgent 下「应用发布」进 `AppDeployNode`） | `Stardust.Web/Views/Shared/_Node_Nav.cshtml:29` |
| 部署版本列表 | 部署集名称列 | `/Deployment/AppDeploy?deployId={DeployId}` | `Stardust.Web/Areas/Deployment/Controllers/AppDeployVersionController.cs:36` |
| 部署节点列表 | 部署集名称列 | `/Deployment/AppDeploy?deployId={DeployId}` | `Stardust.Web/Areas/Deployment/Controllers/AppDeployNodeController.cs:29` |
| 编译节点列表 | 部署集名称列 | `/Deployment/AppDeploy?deployId={DeployId}` | `Stardust.Web/Areas/Deployment/Controllers/AppBuildNodeController.cs:29` |
| 部署历史列表 | 部署集名称列 | `/Deployment/AppDeploy?deployId={DeployId}` | `Stardust.Web/Areas/Deployment/Controllers/AppDeployHistoryController.cs:24` |
| 应用部署节点自定义列表 | 部署集名单元格 | `/Deployment/AppDeploy?Id={DeployId}`（`target=_blank`） | `Stardust.Web/Areas/Deployment/Views/AppDeployNode/_List_Data.cshtml:66` |

### 2.3 本页链出去（列表列与链接）

| 列显示名 | 目标 URL 模板 | Target | 依据 |
|----------|---------------|--------|------|
| 项目（ProjectName） | `/Platform/GalaxyProject?Id={ProjectId}` | `_frame` | `AppDeployController.cs:33-35` |
| 应用（AppName） | `/Registry/App?Id={AppId}` | `_blank` | `AppDeployController.cs:38-40` |
| 名称（Name） | `/Deployment/AppDeploy?appId={AppId}&deployId={Id}` | `_blank` | `AppDeployController.cs:43-45` |
| **编译节点**（BuildNode，展示字段 Nodes） | `/Deployment/AppBuildNode?deployId={Id}` | 未设置（同页跳转） | `AppDeployController.cs:53-55` |
| **部署节点**（NodeManage，展示字段 Nodes） | `/Deployment/AppDeployNode?deployId={Id}` | 未设置 | `AppDeployController.cs:48-50` |
| **版本**（Version 列头） | `/Deployment/AppDeployVersion?deployId={Id}` | 未设置 | `AppDeployController.cs:58-61` |
| 版本管理（AddVersion） | `/Deployment/AppDeployVersion?deployId={Id}` | 未设置 | `AppDeployController.cs:64-68` |
| 部署历史（History） | `/Deployment/AppDeployHistory?deployId={Id}` | 未设置 | `AppDeployController.cs:71-73` |
| 审计日志（Log） | `/Admin/Log?category=应用部署&linkId={Id}` | `_frame` | `AppDeployController.cs:76-79` |

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| F01 | 打开发布集列表 | 菜单 / 导航 / 外链 | GET `/Deployment/AppDeploy` | 见 F02–F07 | 渲染 Cube 默认列表 + `_List_Search` | 无权限时 Cube 授权拦截（未在源码确认具体 Policy 名） |
| F02 | 按项目 scope 看列表 | 项目页签「发布」 | GET 同上 | `projectId`（Query，≥0 时参与 `AppDeploy.Search`） | 只显示该项目下发布集 | `projectId` 无效时等价于不按项目过滤（`Stardust.Data/Deployment/应用部署.Biz.cs:148`） |
| F03 | 按应用 scope 看列表 | 应用页签「发布中心」 | GET 同上 | `appId`（Query） | 只显示该应用下发布集 | — |
| F04 | 首次进入应用时自动建发布集 | F03 且该 `appId` 下无记录 | GET 同上 | `appId` | 从 `App` 复制 `Name/ProjectId/Category` 并 `Insert`（`AppDeployController.cs:101-112`） | 应用不存在则不插入 |
| F05 | 只看一条发布集 | 版本/节点/历史列表点回部署集 | GET 同上 | `deployId` 或 `id` | `FindByKey` 命中则列表仅一条 | 未找到则走常规 Search |
| F06 | 筛选：类别 | 列表搜索区 | GET 同上 | `category`（下拉，空=全部） | `AppDeploy.Search` 按类别等值过滤 | — |
| F07 | 筛选：启用状态 | 列表搜索区 `_Enable` | GET 同上 | `enable`（1/0，空=全部） | 按 `Enable` 过滤 | — |
| F08 | 筛选：更新时间范围 | 列表搜索区 `_DateRange` | GET 同上 | `dtStart`、`dtEnd` | 按 `UpdateTime` 区间过滤 | 未填日期时行为见 Cube 默认（`应用部署.Biz.cs:152`） |
| F09 | 关键字查询（后端支持，无本页搜索控件） | URL 或 Cube 全局 Q（若存在） | GET 同上 | `Q` | 匹配名称、FileName、Arguments、WorkingDirectory、CreateIP、UpdateIP、Remark（`应用部署.Biz.cs:153`） | **`_List_Search.cshtml` 未画 Q 控件** |
| F10 | 点「项目」列 | 列表 | GET `/Platform/GalaxyProject?Id={ProjectId}` | — | 项目页 `_frame` 打开 | — |
| F11 | 点「应用」列 | 列表 | GET `/Registry/App?Id={AppId}` | — | 应用详情新窗口 | — |
| F12 | 点「名称」列 | 列表 | GET `/Deployment/AppDeploy?appId={AppId}&deployId={Id}` | — | 该发布集列表（新窗口） | — |
| F13 | 点「编译节点」列 | 列表 | GET `/Deployment/AppBuildNode?deployId={Id}` | — | 编译节点管理页 | — |
| F14 | 点「部署节点」列 | 列表 | GET `/Deployment/AppDeployNode?deployId={Id}` | — | 部署节点管理页 | — |
| F15 | 点「版本」列 | 列表 | GET `/Deployment/AppDeployVersion?deployId={Id}` | — | 版本列表 | — |
| F16 | 点「版本管理」列 | 列表 | GET `/Deployment/AppDeployVersion?deployId={Id}` | — | 同 F15 | — |
| F17 | 点「部署历史」列 | 列表 | GET `/Deployment/AppDeployHistory?deployId={Id}` | — | 部署历史列表 | — |
| F18 | 点「审计日志」列 | 列表 | GET `/Admin/Log?category=应用部署&linkId={Id}` | — | 审计日志 `_frame` | — |
| F19 | 新增发布集 | 列表工具栏「添加」 | GET/POST `/Deployment/AppDeploy/Add` | 表单字段 | GET：`Enable=true`（`AppDeployController.cs:132-135`）；POST：实体 `Valid` + 标准 Insert | 校验失败返回表单错误 |
| F20 | 编辑发布集 | 行内编辑 | GET/POST `/Deployment/AppDeploy/Edit/{Id}` | 表单字段 | GET：有仓库密码则显示 `*****`（`AppDeployController.cs:137-140`）；POST：见 F22 | 校验失败返回表单错误 |
| F21 | 删除发布集 | 行内删除 | POST `/Deployment/AppDeploy/Delete/{Id}` | `Id` | 标准 Delete | 授权/引用约束未在源码确认 |
| F22 | 保存时处理仓库密码与统计字段 | 新增/编辑提交 | POST Add 或 Edit | `RepoPassword` 等 | 密码未改（`*****`）则回填库内密文；新密码 AES-CBC 加密（密钥来自 `StarServerSetting.Current.TokenSecret`，`AppDeployController.cs:154-176`）；`entity.Refresh()` 更新 `Nodes`、空 `Version` 时补最新启用版本（`Stardust.Data/Deployment/应用部署.Biz.cs:181-192`） | 加密/查找失败未单独处理 |
| F23 | 新建时按名称对齐应用 Id | POST Add | POST Add | `Name` | `App.FindByName` 命中则 `entity.Id = app.Id`（`AppDeployController.cs:147-151`） | 无同名应用则 Id 仍为 0 |
| F24 | 同步应用 | 工具栏「同步应用」 | POST `/Deployment/AppDeploy/SyncApp` | 无 | 调用 `AppDeploy.Sync()`，JSON 刷新提示「成功同步[n]个应用！」（`AppDeployController.cs:213-217`，`应用部署.Biz.cs:210-229`） | 需 `[EntityAuthorize(PermissionFlags.Update)]` |
| F25 | 变更记审计 | 任意增删改 | — | — | `LogOnChange = true`（`AppDeployController.cs:30`） | — |

**未启用（注释掉，不计入上表）**：`NotifyChange` / `OnUpdate` 启用通知节点（`AppDeployController.cs:183-210`）。

## 4. 列表

### 4.1 视图与搜索

- 自定义搜索：`Stardust.Web/Areas/Deployment/Views/AppDeploy/_List_Search.cshtml`
  - **类别**：`<select name="category">`，选项 `AppDeploy.GetCategoryList()`，含「全部」（`:11-14`）
  - **状态（启用）**：`@await Html.PartialAsync("_Enable")` → 参数名 `enable`，标签「Status」（`Cube/NewLife.CubeNC/Views/Shared/_Enable.cshtml:10-31`）
  - **更新时间**：`@await Html.PartialAsync("_DateRange")` → `dtStart`、`dtEnd`（`Cube/NewLife.CubeNC/Views/Shared/_DateRange.cshtml:28-43`）
  - 注释掉的应用选择器未生效（`_List_Search.cshtml:10`）
- **未在 `_List_Search.cshtml` 出现的 Query 筛选**：`projectId`、`appId`、`deployId`/`id`（来自导航或其它页链接）；`Q` 仅后端 `Search` 支持（F09）。

### 4.2 列（`ListFields` 静态配置）

已从列表移除的字段（不显示）：`AppId`、`MultiVersion`、`Repository`、`Branch`、`ProjectPath`、`PackageFilters`、`WorkingDirectory`、`UserName`、`Environments`、`MaxMemory`、`Mode`、`Remark`、`RepoPassword`（`AppDeployController.cs:26-27`）。`ListFields.RemoveCreateField()`（`:25`）创建者/创建时间等是否隐藏未在本地 Cube 源码确认。

**仍显示或新增的列（按实体元数据顺序 + 控制器追加，表头以 DisplayName/Header 为准）**：

| 列 | 类型 | 链接 URL |
|----|------|----------|
| Id | 字段 | 无 |
| ProjectName | 映射 | `/Platform/GalaxyProject?Id={ProjectId}` |
| AppName | 映射 | `/Registry/App?Id={AppId}` |
| Category | 字段 | 无 |
| Name | 字段 | `/Deployment/AppDeploy?appId={AppId}&deployId={Id}` |
| Enable | 字段 | 无 |
| Nodes | 字段 | 无（同值还被下列虚拟列使用） |
| Version（列头「版本」） | 字段 | `/Deployment/AppDeployVersion?deployId={Id}` |
| AutoPublish | 字段 | 无 |
| PackageName | 字段 | 无 |
| Port | 字段 | 无 |
| Urls | 字段 | 无 |
| DeployKey | 字段 | 无 |
| RepoUserName | 字段 | 无 |
| ProjectKind | 字段 | 无 |
| BuildArgs | 字段 | 无 |
| FileName | 字段 | 无 |
| Arguments | 字段 | 无 |
| Priority | 字段 | 无 |
| AllowMultiple | 字段 | 无 |
| AutoStop | 字段 | 无 |
| ReloadOnChange | 字段 | 无 |
| HealthCheck | 字段 | 无 |
| UpdateUserId | 字段 | 无 |
| UpdateTime | 字段 | 无 |
| UpdateIP | 字段 | 无 |
| 部署节点（NodeManage） | 虚拟，源字段 Nodes | `/Deployment/AppDeployNode?deployId={Id}` |
| 编译节点（BuildNode） | 虚拟，源字段 Nodes | `/Deployment/AppBuildNode?deployId={Id}` |
| 版本管理（AddVersion） | 虚拟，源字段 FileName | `/Deployment/AppDeployVersion?deployId={Id}` |
| 部署历史（History） | 虚拟，源字段 UpdateUserId | `/Deployment/AppDeployHistory?deployId={Id}` |
| 审计日志（Log） | 虚拟，源字段 UpdateUserId | `/Admin/Log?category=应用部署&linkId={Id}` |

### 4.3 行操作

Cube 标准行编辑、删除（无本控制器自定义 `_List_Data`）。具体按钮文案与批量操作未在 AppDeploy 视图目录定义，沿用基类默认。

### 4.4 工具栏

- 自定义：`Stardust.Web/Areas/Deployment/Views/AppDeploy/_List_Toolbar_Custom.cshtml:4-6` — 按钮 **「同步应用」**，`data-url` → `SyncApp`。
- `Stardust.Web/Stardust.Web.csproj:71` 对该文件 `Content Remove`；发布包是否仍加载该视图未在源码确认。
- 标准「添加」等工具栏：Cube 默认（`AddFormFields.RemoveCreateField()` 仅影响表单字段集，`:28`）。

### 4.5 图表

无。

## 5. 表单与副作用

- **无** `_Form_*.cshtml` 自定义片段；新增/编辑为 Cube 默认表单，字段集为实体全字段减去 `AddFormFields.RemoveCreateField()` 所删项（具体字段名未在源码确认）。
- **GET 新增**：默认 `Enable = true`（`AppDeployController.cs:134`）。
- **GET 编辑**：`RepoPassword` 非空则显示 `*****`（`AppDeployController.cs:137-140`）。
- **POST**：仓库密码 AES 加密或保留原值（F22）；`Refresh()` 重算启用节点数、补全版本号（`应用部署.Biz.cs:181-192`）。
- **POST 新建 Id**：按 `Name` 匹配 `App` 写入 `Id`（F23）；实体层 `Valid` 还会按名称补 `AppId`、`Category`（`应用部署.Biz.cs:39-44`）。
- **自动建发布集**（F04）在 **GET 列表** 时写库，非表单保存。
- **审计**：`LogOnChange = true`（F25）。

## 6. 接口一览

| 类型 | 动词与路径 | 权限 | 返回 |
|------|------------|------|------|
| 标准 CRUD | GET/POST `/Deployment/AppDeploy`、`/Add`、`/Edit/{id}`、`/Delete/{id}` | Cube `[EntityAuthorize]` 默认 | HTML / 重定向 |
| 自定义 | POST `/Deployment/AppDeploy/SyncApp` | `PermissionFlags.Update`（`AppDeployController.cs:212`） | `JsonRefresh` 提示文案 |

WebApi 同名控制器路径与签名一致（见 §7）。

## 7. WebApi 差异

`Stardust.WebApi/Areas/Deployment/Controllers/AppDeployController.cs` 与 MVC 文件 **逐段一致**（含 `SyncApp`、`Search`、`Valid` 静态 `ListFields` 配置）。  
**自定义 Action 在 WebApi 均有对应**；无额外缺失 Action。  
注：WebApi 文件中 `namespace` 仍为 `Stardust.Web.Areas.Deployment.Controllers`（`:16`），与路径不一致，行为以文件内容为准。

### 2026-11-04 WebApi 补齐记录

- 对照：MVC 与 WebApi 控制器全文 diff（Compare-Object）——**逐字节一致**（含 `Search` 的 appId 自动建发布集、`deployId`/`id` 单条、category/enable/时间过滤，`Valid` 的仓库密码 AES 加密/`*****` 回填、按 Name 对齐 App.Id，`SyncApp`，`NotifyChange` 两侧同为注释状态）。
- 结论：无缺失 Action，无需修改。
- 不补：无（本控制器无 TraceUrl/GroupView 横切差异）。
- 验证：`dotnet build Stardust.WebApi/Stardust.WebApi.csproj -c Release --no-restore` **0 错误**（2026-11-04）。
- 差距矩阵全文：`.temp/gap/deploy.md`

## 8. 新前端必须保留

- [ ] 应用页签「发布中心」：`/Deployment/AppDeploy?appId=&deployId=`（`_App_Nav.cshtml:70`）
- [ ] 项目页签「发布」：`?projectId=`
- [ ] 列表列：项目 / 应用 / 名称 / 编译节点 / 部署节点 / 版本 / 版本管理 / 部署历史 / 审计日志及对应 URL（§2.3）
- [ ] 搜索：类别、启用状态、更新时间范围（§4.1）
- [ ] `appId` 下无发布集时自动创建（F04）
- [ ] `deployId`/`id` 单条列表模式（F05）
- [ ] 标准新增 / 编辑 / 删除发布集
- [ ] 新增默认启用；编辑仓库密码 `*****` 回显；保存密码加密与不修改回填（F19–F22）
- [ ] 保存后刷新节点数与版本号（`Refresh`）
- [ ] 工具栏「同步应用」→ `SyncApp`（F24）
- [ ] 变更审计（LogOnChange）

## 9. 证据

- `Stardust.Web/Areas/Deployment/Controllers/AppDeployController.cs`
- `Stardust.Web/Areas/Deployment/Views/AppDeploy/_List_Search.cshtml`
- `Stardust.Web/Areas/Deployment/Views/AppDeploy/_List_Toolbar_Custom.cshtml`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Stardust.Web/Areas/Deployment/DeploymentArea.cs`
- `Stardust.Data/Deployment/应用部署.cs`
- `Stardust.Data/Deployment/应用部署.Biz.cs`
- `Cube/NewLife.CubeNC/Views/Shared/_Enable.cshtml`
- `Cube/NewLife.CubeNC/Views/Shared/_DateRange.cshtml`
- `Stardust.WebApi/Areas/Deployment/Controllers/AppDeployController.cs`
- `Stardust.Web/Areas/Deployment/Controllers/AppDeployVersionController.cs`（链入）
- `Stardust.Web/Areas/Deployment/Controllers/AppDeployNodeController.cs`（链入）
- `Stardust.Web/Areas/Deployment/Controllers/AppBuildNodeController.cs`（链入）
- `Stardust.Web/Areas/Deployment/Controllers/AppDeployHistoryController.cs`（链入）
- `Stardust.Web/Areas/Deployment/Views/AppDeployNode/_List_Data.cshtml`（链入）
- `Stardust.Web/Stardust.Web.csproj`（工具栏视图 Content Remove）
