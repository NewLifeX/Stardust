# 部署历史（Deployment/AppDeployHistory）

> 块：发布部署  
> MVC：`Stardust.Web/Areas/Deployment/Controllers/AppDeployHistoryController.cs`  
> WebApi：`Stardust.WebApi/Areas/Deployment/Controllers/AppDeployHistoryController.cs`（2026-11-04 对照：Search 一致；TraceUrl 为 shim 横切）
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

`[Menu(70, false)]`（`Stardust.Web/Areas/Deployment/Controllers/AppDeployHistoryController.cs:12`）：不进 Cube 侧栏菜单，主要从应用部署集列表或带参 URL 进入。

按应用部署集、时间范围与关键字查看每次部署相关操作的下发记录（操作类型、节点、成功与否、内容与追踪 ID），用于追溯与审计；数据主要由服务端在部署流程中写入，页面以只读浏览为主。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Deployment/AppDeployHistory` | Cube 标准 `Index`；**无** `Areas/Deployment/Views/AppDeployHistory` 目录，沿用 Cube 默认列表 |
| 按部署集 | `/Deployment/AppDeployHistory?deployId={deployId}` | `AppDeployHistoryController.cs:45-46`、`AppDeployController.cs:73` |
| 按应用（别名） | `/Deployment/AppDeployHistory?appId={appId}` | `AppDeployHistoryController.cs:46`（`deployId` 无效时读 `appId`） |
| 单条 | `/Deployment/AppDeployHistory?id={Id}` | `AppDeployHistoryController.cs:38-42` |
| 带节点上下文 | `/Deployment/AppDeployHistory?nodeId={nodeId}` | `AppDeployHistoryController.cs:47`（仅参与 `Search` 入参，见 ADH-06） |
| 编辑/详情 | `/Deployment/AppDeployHistory/Edit?Id={Id}` | Cube 标准路径；是否暴露新增/编辑/删除按钮：未在源码确认 |

`Search` 还读取 `dtStart`、`dtEnd`、`Q`（`AppDeployHistoryController.cs:49-52`）；本控制器无自定义 `_List_Search.cshtml`，这些参数多由 URL 或 Cube 默认搜索模板带入，而非本仓库可核对的 cshtml 控件（见 §4）。

### 谁链进来

| 来源 | 文案 | URL | 依据 |
|------|------|-----|------|
| 应用部署集列表 `AppDeploy` | 部署历史 | `/Deployment/AppDeployHistory?deployId={Id}` | `Stardust.Web/Areas/Deployment/Controllers/AppDeployController.cs:71-73` |
| `_App_Nav` | — | 无 `AppDeployHistory` 链接 | 已读 `Stardust.Web/Views/Shared/_App_Nav.cshtml`，无匹配 |
| `_Node_Nav` | — | 无 `AppDeployHistory` 链接 | 已读 `Stardust.Web/Views/Shared/_Node_Nav.cshtml`，无匹配 |
| `_Project_Nav` | — | 无 `AppDeployHistory` 链接 | 已读 `Stardust.Web/Views/Shared/_Project_Nav.cshtml`，无匹配 |

访问本页且查询串含 `deployId`（或 `WebEntityController` 将 `deployId`/`appId` 等解析为应用上下文）时，可挂载 `_App_Nav`（`Stardust.Web/Areas/WebEntityController.cs:17-25`）；含 `nodeId` 时挂 `_Node_Nav`（同文件 `34-38`）；含 `projectId` 时挂 `_Project_Nav`（同文件 `27-31`）。三条导航均未直接链到本页。

### 本页链出去

| 列/控件 | 目标 | 依据 |
|---------|------|------|
| 应用部署集（`DeployName`） | `/Deployment/AppDeploy?deployId={DeployId}` | `AppDeployHistoryController.cs:23-24` |
| 节点（`NodeName`） | `/Nodes/Node?Id={NodeId}`，`_frame` | `AppDeployHistoryController.cs:27-29` |
| 追踪（`TraceId`） | `ListFields.TraceUrl()` 配置的跳转 | `AppDeployHistoryController.cs:20`；具体 URL 模板未在本仓库 Stardust.Web 内展开（扩展在 NewLife.Cube，非本仓库文件） |

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| ADH-01 | 从「应用部署集」列表点「部署历史」 | AppDeploy 列表列 | GET `/Deployment/AppDeployHistory` | `deployId` | 列表按部署集过滤（`deployId >= 0` 时，`Stardust.Data/Deployment/部署历史.Biz.cs:144`） | 行 `Id` 无效时链接仍生成，过滤行为取决于参数 |
| ADH-02 | 打开列表（无侧栏菜单入口） | 直接 URL | GET `/Deployment/AppDeployHistory` | 可选见 ADH-03～ADH-08 | 分页列表 | `[Menu(70, false)]` 无菜单注册（`AppDeployHistoryController.cs:12`） |
| ADH-03 | 按部署集浏览 | URL 或 ADH-01 | GET `/Deployment/AppDeployHistory` | `deployId`（`ToInt(-1)`，缺省为 -1 不按部署集过滤） | 调用 7 参数 `AppDeployHistory.Search`（`AppDeployHistoryController.cs:52` → `部署历史.Biz.cs:140-150`） | `deployId < 0` 不加部署集条件 |
| ADH-04 | 按 `appId` 浏览（与 deployId 二选一） | URL | 同上 | `appId`（仅当 `deployId` 无效时使用，`AppDeployHistoryController.cs:45-46`） | 同 ADH-03，传入 `Search` 第一参数 | `deployId` 已有效时忽略 `appId` |
| ADH-05 | 按主键只看一条 | URL | GET `/Deployment/AppDeployHistory` | `id` | `FindById` 命中则列表仅含该实体（`AppDeployHistoryController.cs:38-42`） | `id` 无效或找不到：未在源码确认是否回落全量搜索 |
| ADH-06 | URL 带 `nodeId` | URL | GET `/Deployment/AppDeployHistory` | `nodeId` | 传入 `Search` 第二参数（`AppDeployHistoryController.cs:47`） | **7 参数重载未使用 `nodeId` 过滤**（`部署历史.Biz.cs:140-150` 无 `nodeId` 条件）；实体另有 8 参数 `Search` 含 `nodeId`/`success`（`部署历史.cs:185-197`），**控制器未调用** |
| ADH-07 | 时间范围过滤 | URL 或 Cube 默认搜索提交 | GET `/Deployment/AppDeployHistory` | `dtStart`, `dtEnd` | 按雪花 `Id` 区间过滤（`部署历史.Biz.cs:148`） | 无 cshtml 控件定义；控件形态：未在源码确认 |
| ADH-08 | 关键字搜索 | URL 或 Cube 默认搜索提交 | GET `/Deployment/AppDeployHistory` | `Q` | `Remark` 包含关键字或 `CreateIP` 包含关键字（`部署历史.Biz.cs:146`） | 空关键字不加条件 |
| ADH-09 | 点击「应用部署集」列 | 列表列链接 | GET `/Deployment/AppDeploy` | `deployId={DeployId}` | 打开对应部署集页 | 请求带 `deployId>0` 时列表移除 `DeployName` 列（`WebEntityController.cs:54-55`），列不可点 |
| ADH-10 | 点击「节点」列 | 列表列链接 | GET `/Nodes/Node` | `Id={NodeId}` | 在 `_frame` 打开节点页（`AppDeployHistoryController.cs:28-29`） | 请求带 `nodeId>0` 时移除 `NodeName` 列（`WebEntityController.cs:60-61`） |
| ADH-11 | 点击「追踪」列 | 列表列链接 | 由 `TraceUrl()` 决定 | `TraceId` | 跳转追踪详情（Cube 扩展） | `TraceId` 为空时是否可点：未在源码确认 |
| ADH-12 | 标准 Cube 列表分页 | 列表底部分页 | GET `/Deployment/AppDeployHistory` | Cube `Pager` | `Search` 返回当前页 | 无额外控制器钩子 |
| ADH-13 | 标准 Cube CRUD（若 UI 暴露） | 默认工具栏/行按钮 | Insert / Update / Delete 等 Cube 标准路径 | 实体字段 | 保存走实体 `Valid`（`部署历史.Biz.cs:28-44`） | 控制器无 `OnInsert`/`OnUpdate`/`Valid` 重写；历史行是否允许人工增删改：未在源码确认 |
| ADH-14 | 应用/节点/项目上下文顶栏 | 带 `deployId`/`appId`/`nodeId`/`projectId` 打开 | GET `/Deployment/AppDeployHistory` | 见 `WebEntityController` | 显示 `_App_Nav` / `_Node_Nav` / `_Project_Nav` 之一并关闭默认 Navbar | 对应 ID ≤0 时不挂导航（`WebEntityController.cs:21-38`） |

## 4. 列表

### 搜索控件（以 cshtml 为准）

**无独立视图目录**：`Stardust.Web/Areas/Deployment/Views/AppDeployHistory` 不存在，本仓库内无 `_List_Search.cshtml`、无 `_List_Toolbar_Custom.cshtml`、无 `_Form_*.cshtml`。

MVC 列表搜索区具体控件（下拉、日期、关键字框等）**未在 Stardust.Web cshtml 中定义** → **未在源码确认**（沿用 Cube 默认列表模板，实现在 NewLife.Cube，非本仓库）。

`Search` 实际使用的查询参数（不等同于搜索区控件）：`id`、`deployId`、`appId`、`nodeId`、`dtStart`、`dtEnd`、`Q`（见 `AppDeployHistoryController.cs:38-52`）。

### 列

静态配置（`AppDeployHistoryController.cs:16-30`）：

- 移除列：`Id`（`18`）
- 在 `TraceId` 后插入列表字段 `Remark`（`19`，`AddDataField("Remark", null, "TraceId")`）
- `ListFields.TraceUrl()`（`20`）
- 链接列：`DeployName` → 部署集；`NodeName` → 节点（`_frame`）

实体字段与显示名（`Stardust.Data/Deployment/部署历史.cs`）：

| 字段 | 显示名 | 列表说明 |
|------|--------|----------|
| DeployId | 应用部署集 | 数值列；Map 字段 `DeployName` 为链接列 |
| DeployName | （Map 字符串） | 链接列；`deployId>0` 时从列表移除（`WebEntityController.cs:54-55`） |
| NodeId | 节点 | 数值列 |
| NodeName | （Map 字符串） | 链接列；`nodeId>0` 时移除（`WebEntityController.cs:60-61`） |
| Action | 操作 | 文本 |
| Success | 成功 | 布尔 |
| Remark | 内容 | 位于 `TraceId` 之后（控制器 `AddDataField`） |
| TraceId | 追踪 | `TraceUrl` |
| CreateUserId | 创建者 | 扩展分类 |
| CreateTime | 创建时间 | 扩展分类 |
| CreateIP | 创建地址 | 扩展分类 |

### 行操作

无自定义行按钮视图。标准 Cube 行操作（查看/编辑/删除）：未在源码确认。

### 工具栏

无 `_List_Toolbar_Custom.cshtml`。

### 图表

无。

## 5. 表单与副作用

- 无 `_Form_*.cshtml`；若走 Cube 默认表单，字段以实体为准（`部署历史.cs` 各 `[DisplayName]`）。
- 实体 `Valid`（`部署历史.Biz.cs:28-44`）：`Remark` 超长按元数据长度截断（`34-35`）；`Action` 为空抛参异常（`38`）；`TraceId` 为空则取 `DefaultSpan.Current?.TraceId`（`43`）。
- 静态构造注册拦截器 `UserInterceptor`、`TimeInterceptor`、`IPInterceptor`（`部署历史.Biz.cs:21-23`），插入时写用户/时间/IP。
- 控制器无 `OnInsert` / `OnUpdate` 连带写表逻辑。
- 业务写入多由 `Stardust.Web/Services/DeployService.cs` 等调用 `AppDeployHistory.Create(...).Insert()`（非本控制器 Action）。

## 6. 接口一览

无 `public` 自定义 Action；仅静态 `ListFields` 配置与重写 `Search`（`AppDeployHistoryController.cs:16-53`）。

| 类型 | 说明 |
|------|------|
| 列表数据 | GET `/Deployment/AppDeployHistory`（Index）→ `Search` → 7 参数 `AppDeployHistory.Search`（`部署历史.Biz.cs:140-150`） |
| Cube 标准 | GetPage / Get / Insert / Update / Delete 等由 `DeploymentEntityController` / `EntityController` 提供，本控制器无额外权限或返回体重写 |

## 7. WebApi 差异

| 项 | MVC | WebApi |
|----|-----|--------|
| 控制器源码 | `AppDeployHistoryController.cs` | 与 MVC **逐行相同**（`fc` 对比无差异） |
| `ListFields` 链接（DeployName / NodeName） | 已配置 Url | 相同 |
| `ListFields.TraceUrl()` | NewLife.Cube 扩展，为 `TraceId` 配置追踪跳转 Url | `WebApiCompatExtensions.TraceUrl` 仅 `GetField("TraceId")`，不写入跳转 Url（`Stardust.WebApi/Compatibility/WebApiCompatExtensions.cs:15-18`） |

自定义 Action：MVC 与 WebApi 均无 → **无缺失的自定义 Action**。  
行为差异：**TraceId 列追踪链接**在 WebApi 字段元数据中无 Url，新前端需自建（与 MVC `TraceUrl()` 不对等）。

### 2026-11-04 WebApi 补齐记录

- 对照：控制器全文 diff——与 MVC 逐行一致（id 单条、deployId→appId 二选一、时间雪花区间、Q）。
- 结论：无缺失 Action，无需修改。
- 不补（横切）：MVC `LocalizedTraceUrl()` 在 WebApi 为 `TraceUrl` shim（追踪列无服务端跳转 Url，前端自建 /trace/:traceId）。
- 验证：`dotnet build Stardust.WebApi/Stardust.WebApi.csproj -c Release --no-restore` **0 错误**（2026-11-04）。
- 差距矩阵全文：`.temp/gap/deploy.md`

## 8. 新前端必须保留

- [ ] AppDeploy 列表「部署历史」列：`/Deployment/AppDeployHistory?deployId=`
- [ ] URL 过滤：`deployId` / `appId`（二选一逻辑同 `Search`）、`id` 单条、`dtStart`/`dtEnd`、`Q`（Remark / CreateIP）
- [ ] **勿假定** URL 的 `nodeId` 会后端过滤（当前 7 参数 `Search` 忽略 `nodeId`）；若需按节点筛，须另接 8 参数重载或改后端
- [ ] 列表列：应用部署集（链到 AppDeploy，且 `deployId>0` 时隐藏该列）、节点（链到 Node `_frame`，且 `nodeId>0` 时隐藏）、操作、成功、追踪、内容（在追踪后）、创建者、创建时间、创建地址；隐藏 `Id`
- [ ] 列链接：DeployName → `/Deployment/AppDeploy?deployId=`；NodeName → `/Nodes/Node?Id=`
- [ ] 追踪列：MVC `TraceUrl()` 同等跳转（WebApi meta 需自建 Url）
- [ ] 实体 `Valid` 与拦截器副作用（Remark 截断、Action 必填、TraceId 默认）
- [ ] 带 `deployId`/`appId`/`nodeId`/`projectId` 时对应顶栏导航（与 `WebEntityController` 一致）
- [ ] `[Menu(70, false)]`：无全局菜单入口，保留从 AppDeploy 与深链进入

## 9. 证据

- `Stardust.Web/Areas/Deployment/Controllers/AppDeployHistoryController.cs`
- `Stardust.Web/Areas/Deployment/Controllers/AppDeployController.cs`
- `Stardust.Web/Areas/Deployment/DeploymentArea.cs`
- `Stardust.Web/Areas/WebEntityController.cs`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Stardust.Data/Deployment/部署历史.cs`
- `Stardust.Data/Deployment/部署历史.Biz.cs`
- `Stardust.Data/Deployment/Model.xml`（AppDeployHistory 表）
- `Stardust.WebApi/Areas/Deployment/Controllers/AppDeployHistoryController.cs`
- `Stardust.WebApi/Compatibility/WebApiCompatExtensions.cs`
