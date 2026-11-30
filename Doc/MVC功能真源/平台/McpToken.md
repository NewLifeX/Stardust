# MCP令牌（Platform/McpToken）

> 块：平台  
> MVC：`Stardust.Web/Areas/Platform/Controllers/McpTokenController.cs`  
> WebApi：`Stardust.WebApi/Areas/Platform/Controllers/McpTokenController.cs`（2026-11-04 复核：Reset/Search/OnInsert/OnUpdate 与 MVC 一致）  
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(30, true, Icon = "fa-table")]`（`McpTokenController.cs:15`），第二参数为 `true`，进平台侧栏；区域显示名为「平台管理」（`PlatformArea.cs:7-8`）。控制器与实体描述均为「MCP令牌。用于LLM/智能体调用MCP服务的资源授权凭证」（`McpTokenController.cs:14`、`Stardust.Data/Platform/MCP令牌.cs:16-19`）。

管理员在此维护 MCP 访问令牌：命名、启用与过期、绑定用户/项目、配置逗号分隔的授权范围（Scopes），并在表单中勾选项目/节点/应用资源授权。新建时服务端自动生成 Token 字符串；编辑时 Token 只读，列表可「重置Token」使旧串立即失效。保存时可将勾选结果同步到 `McpTokenResource` 表。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Platform/McpToken` | Cube 默认 Index；控制器无自定义 Index |
| 新增 | `/Platform/McpToken/Add` | Cube 默认 |
| 编辑 | `/Platform/McpToken/Edit?Id={id}` | Cube 默认 |
| 详情 | `/Platform/McpToken/Detail?id={id}` | Cube 默认 |
| 重置 Token | GET `/Platform/McpToken/Reset?id={id}`（列表列配置）；Action 显式路由 GET `/api/Platform/McpToken/Reset?id={id}` | `McpTokenController.cs:37`、`103-104` |

视图目录无 `Index.cshtml`、`Edit.cshtml`；自定义片段仅 `_Form_Body.cshtml`（`Stardust.Web/Areas/Platform/Views/McpToken/`）。

### 谁链进来

| 页签/入口文案 | URL | 文件:行号 |
|---------------|-----|-----------|
| 平台侧栏 MCP 令牌 | `/Platform/McpToken` | `McpTokenController.cs:15`（`[Menu(30, true)]`） |

`_App_Nav.cshtml`、`_Node_Nav.cshtml`、`_Project_Nav.cshtml` 全文未出现 `/Platform/McpToken`（已检索 `Stardust.Web/Views/Shared`，无匹配）。

### 本页链出去

| 列/按钮文案 | 目标 | 文件:行号 |
|-------------|------|-----------|
| 重置Token | GET `/Platform/McpToken/Reset?id={Id}`（`DataAction=action`，Ajax 刷新） | `McpTokenController.cs:33-38` |

列表未配置其它自定义链接列；标准 Cube 行操作（编辑、删除等）**未在源码确认**具体文案（本目录无 `_List_Data`）。

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| T01 | 打开 MCP 令牌列表 | 侧栏 `[Menu(30, true)]` | GET `/Platform/McpToken` | Cube 分页参数 | 渲染 Cube 默认列表 + 静态 `ListFields` 配置 | 未在源码确认鉴权失败表现 |
| T02 | 列表高级查询（后端） | Cube 列表查询/导出/分享页（`Search` 注释，`McpTokenController.cs:42`） | GET `/Platform/McpToken` | `token`、`enable`、`dtStart`、`dtEnd`、`Q`（`McpTokenController.cs:47-53`） | 调用 `McpToken.Search(token, enable, start, end, Q, p)`；`UpdateTime` 落在 `dtStart`～`dtEnd`（`Stardust.Data/Platform/MCP令牌.cs:313-322`） | 参数为空时对应条件不参与过滤（`MCP令牌.cs:317-320`） |
| T03 | 导出 Excel / Json | Cube 标准工具栏 | GET 等同列表查询 | 同 T02 | 走同一 `Search`（`McpTokenController.cs:42` 注释） | 未在源码确认 |
| T04 | 新增令牌 | 列表「添加」 | POST `/Platform/McpToken/Add` | 表单字段 + 资源授权 `res_*`（见 §5） | `OnInsert`：空 `Token` 时 `McpToken.GenerateToken()`（`sk-mcp-` + 48 位字母数字，`MCP令牌.Biz.cs:160-169`）；`ProjectId>0` 且 `Scopes` 为空时写入 `DefaultProjectReadScopes`（`McpTokenController.cs:59-63`、`MCP令牌.Biz.cs:128-129`）；`base.OnInsert` 后若 `ParseResourcesFromForm()` 非空则 `McpTokenResource.SyncByToken`（`McpTokenController.cs:65-73`）；`LogOnChange=true`（`McpTokenController.cs:22`） | `Valid`：`Name`、`Token` 不能为空（`MCP令牌.Biz.cs:63-64`）；插入失败时不同步资源（`McpTokenController.cs:66`） |
| T05 | 编辑令牌 | 行操作编辑 | GET+POST `/Platform/McpToken/Edit?Id=` | `Id` + 表单 + 可选 `res_*` | `OnUpdate`：从库还原 `Token`，忽略表单修改（`McpTokenController.cs:82-84`）；更新成功后若表单解析出资源非空则 `SyncByToken` 全量替换授权（`McpTokenController.cs:86-94`、`MCP令牌资源授权.Biz.cs:166-179`） | 无 Update 权限时 Cube 拦截，未在源码确认文案 |
| T06 | 查看详情 | Cube 行操作 | GET `/Platform/McpToken/Detail?id=` | `id` | Cube 默认详情 | 未在源码确认 |
| T07 | 删除令牌 | Cube 行操作 | POST `/Platform/McpToken/Delete` | `keys` | Cube 标准删除 | 未在源码确认是否级联删 `McpTokenResource` |
| T08 | 重置 Token | 列表列「重置Token」 | GET `/api/Platform/McpToken/Reset` | `id`（Query） | `entity.Reset()` 生成新串并 `Update`（`McpTokenController.cs:111`、`MCP令牌.Biz.cs:172-176`）；写掩码旧 Token 日志（`McpTokenController.cs:114-115`）；`JsonRefresh({ id, token })`（`McpTokenController.cs:117`） | 记录不存在抛 `Token record not found.`（`McpTokenController.cs:107`）；需 `[EntityAuthorize(PermissionFlags.Update)]`（`McpTokenController.cs:102`） |
| T09 | 表单只读展示 Token | 编辑页 | 随 Edit POST/GET | — | 只读输入框 + 锁图标提示可列表重置（`_Form_Body.cshtml:35-40`） | 新建不展示 Token 字段（`_Form_Body.cshtml:31-43`） |
| T10 | 勾选「授权全部项目/节点/应用」 | 表单资源区 | 随 Add/Edit POST | `res_all_project`、`res_all_node`、`res_all_app` = `true` | `ParseResourcesFromForm` 写入 `IsAll=true` 的 `McpTokenResource`（`McpTokenController.cs:135-139`）；存储 `ResourceType` 为大驼峰 `Project`/`Node`/`App`（`McpResourceType.cs:40-46`、`McpTokenController.cs:137-139`） | 勾选「全部」时前端脚本禁用并清空同 panel 内具体勾选（`_Form_Body.cshtml:115-133`） |
| T11 | 勾选具体项目/节点/应用 | 表单资源区 | 随 Add/Edit POST | `res_project`、`res_node`、`res_app`（多值 checkbox） | 每条有效 Id 生成一条 `ResourceId` 授权（`McpTokenController.cs:142-149`）；数据源 `GalaxyProject.FindAllWithCache()`、`Node.FindAllWithCache()`、`App.FindAllWithCache()`（`_Form_Body.cshtml:66-110`） | Id≤0 或解析失败则跳过（`McpTokenController.cs:145-148`） |
| T12 | 编辑页预选已有授权 | 打开 Edit | GET Edit | `Id` | `McpTokenResource.FindAllByToken` + `Enable` 过滤后勾选（`_Form_Body.cshtml:11-18`） | 新建无预选（`_Form_Body.cshtml:11`） |
| T13 | JSON/API 更新令牌字段且不碰资源 | 非表单 Content-Type 的 Update | POST/PUT WebApi 或 MVC API | JSON 体，无 `res_*` | `ParseResourcesFromForm` 因 `!Request.HasFormContentType` 返回空列表，不调用 `SyncByToken`（`McpTokenController.cs:78-79`、`124-125`、`89-94`） | 若误对空列表调用 `SyncByToken` 会清空全部授权（注释 `McpTokenController.cs:78-79`） |
| T14 | 表单提交但未勾选任何资源 | Add/Edit POST | POST Add/Edit | 无 `res_*` 或全未选 | `resources.Count==0`，不调用 `SyncByToken`（`McpTokenController.cs:69-73`、`90-94`） | 已有授权保持不变 |

## 4. 列表

### 搜索控件（以 cshtml 为准）

本控制器视图目录**无** `_List_Search.cshtml`。列表搜索区**未在 cshtml 画出任何控件**。

以下参数仅在 `Search(Pager p)` 中读取，依赖 Cube 默认搜索 UI、URL 或导出请求是否携带：

| 参数名 | 含义 | 证据 |
|--------|------|------|
| `token` | Token 字符串精确匹配 | `McpTokenController.cs:47`、`MCP令牌.cs:317` |
| `enable` | 启用布尔 | `McpTokenController.cs:48`、`MCP令牌.cs:318` |
| `dtStart` | 更新时间起 | `McpTokenController.cs:50`、`MCP令牌.cs:319` |
| `dtEnd` | 更新时间止 | `McpTokenController.cs:51`、`MCP令牌.cs:319` |
| `Q` | 关键字（实体 `SearchWhereByKeys`） | `McpTokenController.cs:53`、`MCP令牌.cs:320` |

是否存在 Cube 默认关键字框：**未在源码确认**。

### 列

静态构造（`McpTokenController.cs:24-38`）：

- **移除列表字段**：`Token`、`LastIP`、`TraceId`（`McpTokenController.cs:25`）
- **移除创建元数据列**：`RemoveCreateField()`（`McpTokenController.cs:26`）
- **移除备注列**：`RemoveRemarkField()`（`McpTokenController.cs:26`）
- **TraceId 链配置**：`ListFields.TraceUrl("TraceId")`（`McpTokenController.cs:27`）；但 `TraceId` 已从列表移除，该链**未在列表展示**
- **新增操作列**：显示名「重置Token」，锚在 `Enable` 后，URL `/Platform/McpToken/Reset?id={Id}`，`DataAction=action`（`McpTokenController.cs:33-38`）

其余实体字段按 Cube 默认顺序展示（未在 `RemoveField` 中移除的），含 `[DisplayName]` 如下：

| 列/显示名 | 字段 | 列表是否展示 |
|-----------|------|--------------|
| 编号 | Id | 是 |
| 名称 | Name | 是 |
| 启用 | Enable | 是 |
| 重置Token | Reset（虚拟列） | 是 |
| 过期时间 | ExpireTime | 是 |
| 最后调用时间 | LastTime | 是 |
| 调用次数 | CallCount | 是 |
| 绑定用户 | UserId | 是 |
| 绑定项目 | ProjectId | 是 |
| 授权范围 | Scopes | 是 |
| 更新者 | UpdateUserId | 是（创建列已 RemoveCreateField） |
| 更新时间 | UpdateTime | 是 |
| 更新地址 | UpdateIP | 是 |

**不在列表**：`Token`、`LastIP`、`TraceId`、创建者/创建时间/创建地址、备注（见上移除规则）。

### 行操作

Cube 默认行操作（编辑、删除、详情等）**未在源码确认**按钮文案；本目录无 `_List_Data`、`_List_Toolbar_Custom.cshtml`。

### 工具栏

无自定义 `_List_Toolbar_*.cshtml`。Cube 默认「添加」、导出、批量等**未在源码确认**文案与可见性。

### 图表

无。

## 5. 表单与副作用

自定义表单体 `_Form_Body.cshtml` 覆盖 Cube 默认 `_Form_Body`（路径 `Stardust.Web/Areas/Platform/Views/McpToken/_Form_Body.cshtml`）。

### 标准字段渲染

- 遍历 `ViewBag.Fields`（`EditFormFields`），跳过主键 `IsIdentity`（`_Form_Body.cshtml:26-28`）
- `Token`：新建不渲染（由 `OnInsert` 生成，`_Form_Body.cshtml:31-43`）；编辑只读 monospace 输入（`_Form_Body.cshtml:35-40`）
- 其它字段：`PartialAsync("_Form_Group")`（`_Form_Body.cshtml:47`）

控制器从编辑表单移除的字段（不在默认 `_Form_Group` 循环中，除非 Cube 另补）：`CallCount`、`LastTime`、`LastIP`、`TraceId`（`McpTokenController.cs:30`）。

### 资源授权表单（项目 / 节点 / 应用）

说明文案（`_Form_Body.cshtml:54-55`）：以「绑定项目 + 授权范围」为主；绑定项目且授权范围留空时保存自动给只读范围；写操作需 `:write` 或 `:admin`；下方勾选为可选收窄。

| UI 区块 | 表单名 | 值 | 证据 |
|---------|--------|-----|------|
| 授权全部项目 | `res_all_project` | `true` | `_Form_Body.cshtml:61-62` |
| 具体项目 | `res_project` | `GalaxyProject.Id` | `_Form_Body.cshtml:69-70` |
| 授权全部节点 | `res_all_node` | `true` | `_Form_Body.cshtml:80-81` |
| 具体节点 | `res_node` | `Node.ID` | `_Form_Body.cshtml:88-89` |
| 授权全部应用 | `res_all_app` | `true` | `_Form_Body.cshtml:99-100` |
| 具体应用 | `res_app` | `App.Id` | `_Form_Body.cshtml:107-108` |

服务端解析与 `McpResourceTypeExtensions.DirectTypes` 一致，仅 **Project、Node、App** 三类（`McpResourceType.cs:40-46`）；**无** Deploy/Pipeline/Service 表单块。

### 默认授权范围（Scopes）

当 **新建/插入** 且 `ProjectId > 0` 且 `Scopes` 为空时，写入常量（`McpTokenController.cs:61-62`）：

`apps:read,nodes:read,config:read,deploy:read,monitor:read,now:read,platform:read`

（`Stardust.Data/Platform/MCP令牌.Biz.cs:128-129`）

实体字段说明：Scopes 为空表示「零授权仅可自检」（`MCP令牌.cs:110-113`）；与 OnInsert 默认只读 7 域并存时，以控制器 OnInsert 逻辑为准。

### 其它副作用

| 副作用 | 说明 | 证据 |
|--------|------|------|
| Token 生成 | `GenerateToken()`：`sk-mcp-` + 48 位 A–Z a–z 0–9 | `MCP令牌.Biz.cs:131-169` |
| Token 不可改 | 更新时用库内旧值覆盖提交值 | `McpTokenController.cs:82-84` |
| 资源同步 | `SyncByToken`：删该 TokenId 全部旧行再 Insert 新行，`Enable=true` | `MCP令牌资源授权.Biz.cs:166-179` |
| 变更审计 | `LogOnChange = true` | `McpTokenController.cs:22` |
| 校验 | `Name`、`Token` 非空 | `MCP令牌.Biz.cs:63-64` |

## 6. 接口一览

| 类型 | 动词 | 路径 | 权限 | 返回 |
|------|------|------|------|------|
| 标准 CRUD | GET/POST | `/Platform/McpToken`、`/Add`、`/Edit`、`/Detail`、`/Delete` 及 WebApi `/api/Platform/McpToken` 系列 | Cube `[EntityAuthorize]` 默认 | 页面或 JSON |
| Reset | GET | `/api/Platform/McpToken/Reset` | `[EntityAuthorize(PermissionFlags.Update)]`（`McpTokenController.cs:102`） | `JsonRefresh({ id, token })`（`McpTokenController.cs:117`） |

`Search`、`OnInsert`、`OnUpdate` 重写行为见 §3 T02、T04、T05、T13。

## 7. WebApi 差异

| 项 | MVC（`Stardust.Web/.../McpTokenController.cs`） | WebApi（`Stardust.WebApi/.../McpTokenController.cs`） |
|----|--------------------------------------------------|--------------------------------------------------------|
| 基类 | `EntityController<McpToken>`（`:17`） | `WebEntityController<McpToken>`（`:16`） |
| 静态 ListFields / EditFormFields | 一致 | 一致（`:18-38`） |
| Search / OnInsert / OnUpdate / ParseResourcesFromForm | 一致 | 一致（`:44-154`） |
| Reset | `[HttpGet("/api/[area]/[controller]/Reset")]`（`:103-104`） | 同路由 + 注释说明避免被 `Detail/{id}` 误匹配（`:103-105`） |
| Reset 响应与日志 | 一致 | 一致（`:106-119`） |

**自定义 Action**：MVC 仅公开 `Reset`；WebApi 有同名 `Reset`，逻辑一致。

**WebApi 缺失的 HTTP Action：无。**

**行为差异（非 Action）**：WebApi 不提供 MVC 6680 端的 Razor 表单与 `_Form_Body.cshtml` 资源勾选 UI；资源同步仍可在 WebApi POST 带 `multipart/form` 的 `res_*` 时触发（`ParseResourcesFromForm` 与 MVC 相同）。

### 2026-11-04 WebApi 补齐记录

- 核验：MVC 与 WebApi 的 McpTokenController.cs 逐行 diff（忽略行尾），基线 HEAD 89c6a95f；对照本文 §3/§5/§6。
- 结论：Reset（GET /api/Platform/McpToken/Reset）、Search、OnInsert（空 Token 生成 sk-mcp-+48 位、ProjectId>0 且 Scopes 空写默认 7 只读域、SyncByToken）、OnUpdate（Token 库值还原、SyncByToken）、ParseResourcesFromForm 逐行一致；WebApi 仅注释更详细（Reset 显式路由防被 Detail/{id} 捕获、JSON 更新跳过 SyncByToken 防清空授权）。
- 处理：新增 Action 0 个、修改 0 处；不补项：无。
- 差距矩阵：.temp/gap/platform.md；构建 0 错误。

## 8. 新前端必须保留

- [ ] 侧栏 MCP 令牌入口（`[Menu(30, true, Icon = "fa-table")]`）
- [ ] 列表列全集与隐藏列：`Token`、`LastIP`、`TraceId`、创建元数据、备注不展示；展示「重置Token」操作列
- [ ] 列表「重置Token」：GET `/api/Platform/McpToken/Reset?id=`，Update 权限，成功后刷新并展示新 `token`
- [ ] 列表查询语义：`token`、`enable`、`UpdateTime` 区间（`dtStart`/`dtEnd`）、关键字 `Q`（无 cshtml 搜索控件时的 API/URL 契约）
- [ ] 标准新增/编辑/详情/删除
- [ ] 新建：自动生成 Token（`sk-mcp-` + 48 位）；表单不展示 Token 输入
- [ ] 编辑：Token 只读，不可通过保存修改
- [ ] 新建且 `ProjectId>0` 且 Scopes 空：默认写入 `apps:read,nodes:read,config:read,deploy:read,monitor:read,now:read,platform:read`
- [ ] 保存时 `Name` 必填；Token 在入库前必须非空（新建靠生成）
- [ ] 资源授权 UI：三块 panel（全部/具体 项目、节点、应用）；字段名 `res_all_project`、`res_project`、`res_all_node`、`res_node`、`res_all_app`、`res_app`
- [ ] 「授权全部」勾选时禁用并清空同类型具体勾选（与 `_Form_Body.cshtml` 脚本一致）
- [ ] 编辑页加载 `McpTokenResource` 已启用授权并预选
- [ ] 仅当解析出的资源列表非空时 `SyncByToken`；JSON 更新不带 `res_*` 时不得清空既有资源授权
- [ ] 变更审计（`LogOnChange`）
- [ ] Reset 失败：无记录时错误文案 `Token record not found.`

## 9. 证据

- `Stardust.Web/Areas/Platform/Controllers/McpTokenController.cs`
- `Stardust.WebApi/Areas/Platform/Controllers/McpTokenController.cs`
- `Stardust.Web/Areas/Platform/Views/McpToken/_Form_Body.cshtml`
- `Stardust.Web/Areas/Platform/PlatformArea.cs`
- `Stardust.Data/Platform/MCP令牌.cs`
- `Stardust.Data/Platform/MCP令牌.Biz.cs`
- `Stardust.Data/Platform/McpResourceType.cs`
- `Stardust.Data/Platform/MCP令牌资源授权.Biz.cs`（`SyncByToken`）
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`（无 McpToken 链，检索）
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`（无 McpToken 链，检索）
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`（无 McpToken 链，检索）
