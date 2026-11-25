# MCP审计日志（Platform/McpAudit）

> 块：平台  
> MVC：`Stardust.Web/Areas/Platform/Controllers/McpAuditController.cs`  
> WebApi：`Stardust.WebApi/Areas/Platform/Controllers/McpAuditController.cs`（2026-11-04 复核：ListFields/Search 一致；TraceUrl 属视图横切不补）  
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(10, true, Icon = "fa-table")]`（`Stardust.Web/Areas/Platform/Controllers/McpAuditController.cs:15`），第二参数为 `true`，进平台侧栏；区域显示名为「平台管理」（`Stardust.Web/Areas/Platform/PlatformArea.cs:7-8`）。控制器与实体描述均为「MCP审计日志。记录每次MCP工具调用」（`McpAuditController.cs:14`、`Stardust.Data/Platform/MCP审计日志.cs:16-19`）。

运维与管理员在此按令牌、工具名、动作名、成功与否、调用时间区间与关键字分页查看 MCP 工具调用审计：调用方 IP、工具与动作、成功标志、耗时、风险级别、项目编号快照、生效 Scopes、写前/写后快照。列表隐藏过长或不宜扫视的列（入参 JSON、客户端 UA、错误信息、链路追踪 Id）；详情与编辑表单仍可能展示实体全部字段。运行时审计由 `McpAudit.WriteAsync`（`Stardust.Data/Platform/MCP审计日志.Biz.cs:153-176`）及 `McpAuditWriter` 写入，本页以查询为主。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Platform/McpAudit` | Cube 默认 Index；控制器无自定义 Index |
| 新增 | `/Platform/McpAudit/Add` | Cube 默认 |
| 编辑 | `/Platform/McpAudit/Edit?Id={id}` | Cube 默认 |
| 详情 | `/Platform/McpAudit/Detail?id={id}` | Cube 默认 |
| 删除 | POST `/Platform/McpAudit/Delete` | Cube 默认 |

视图目录 `Stardust.Web/Areas/Platform/Views/McpAudit/` 下**无任何** `.cshtml`（盘点时目录存在且为空）；列表与表单沿用 Cube 默认视图，无 `_List_Search.cshtml`、无 `_List_Toolbar_Custom.cshtml`、无 `_Form_*.cshtml`。

### 谁链进来

| 页签/入口文案 | URL | 文件:行号 |
|---------------|-----|-----------|
| 平台侧栏 MCP 审计日志 | `/Platform/McpAudit` | `McpAuditController.cs:15`（`[Menu(10, true)]`） |

`Stardust.Web/Views/Shared/_App_Nav.cshtml`、`_Node_Nav.cshtml`、`_Project_Nav.cshtml` 全文未出现 `/Platform/McpAudit`（已检索 `Stardust.Web/Views/Shared`，无匹配）。

`Stardust.Web/Areas/Platform` 下其它控制器与视图未出现 `McpAudit` 字符串（已检索该 Area，仅命中 `McpAuditController.cs`）。

### 本页链出去

本控制器静态 `ListFields` **未配置**自定义链接列或按钮列（`McpAuditController.cs:19-24`）。`ListFields.TraceUrl("TraceId")`（`:24`）因 `TraceId` 已从列表移除（`:22`），**列表内无**追踪外链。

标准 Cube 行操作目标 URL 为 Cube 默认（编辑 `/Platform/McpAudit/Edit`、详情 `/Platform/McpAudit/Detail`、删除 POST `/Platform/McpAudit/Delete`）；按钮文案**未在源码确认**（本目录无 `_List_Data`）。

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| A01 | 打开 MCP 审计日志列表 | 侧栏 `[Menu(10, true)]` | GET `/Platform/McpAudit` | Cube 分页、排序参数 | 渲染 Cube 默认列表 + 静态 `ListFields` 配置 | 未在源码确认鉴权失败表现 |
| A02 | 列表高级查询（服务端） | Cube 列表刷新、导出 Excel、导出 Json、分享页（`Search` 注释，`McpAuditController.cs:27`） | GET `/Platform/McpAudit` | `tokenId`、`toolName`、`actionName`、`success`、`dtStart`、`dtEnd`、`Q`（`McpAuditController.cs:32-40`）及分页 | 调用 `McpAudit.Search(tokenId, toolName, actionName, success, start, end, p["Q"], p)`（`:40`）；`tokenId >= 0` 时 `TokenId == tokenId`（`MCP审计日志.cs:285`）；`toolName` 非空时 `ToolName == toolName`（`:286`）；`actionName` 非空时 `ActionName == actionName`（`:287`）；`success` 非 null 时 `Success == success`（`:288`）；`CreateTime` 落在 `dtStart`～`dtEnd`（`:289`）；`Q` 非空时 `SearchWhereByKeys(key)`（`:290`） | 控制器 `tokenId` 默认 `-1`（`:32`），不满足 `>= 0` 时不按令牌过滤；`toolName`/`actionName` 空则跳过；`success` 未传则不过滤；日期未填时 `Between` 行为依赖 XCode 默认，**未在源码确认**；`Q` 匹配字段：`SearchWhereByKeys` 未在本实体重写，实现位于 XCode 基类，**未在源码确认** |
| A03 | 导出 Excel | Cube 标准工具栏 | GET 等同列表查询 | 同 A02 | 走同一 `Search`（`McpAuditController.cs:27` 注释） | 工具栏是否展示、权限：**未在源码确认** |
| A04 | 导出 Json | Cube 标准工具栏 | GET 等同列表查询 | 同 A02 | 走同一 `Search`（`McpAuditController.cs:27` 注释） | 工具栏是否展示、权限：**未在源码确认** |
| A05 | 标准新增 / 编辑 / 详情 / 删除 | Cube 默认「添加」与行操作 | GET/POST `/Platform/McpAudit/Add`、`/Edit`、`/Detail`、`/Delete`；WebApi `/api/Platform/McpAudit` 及 Cube 标准 JSON 端点 | 实体字段见 `MCP审计日志.cs:28-173` | 控制器无 `OnInsert`/`OnUpdate`/`Valid` 重写；实体 `Valid` 脏数据时走 `base.Valid`（`MCP审计日志.Biz.cs:53-65`）；实体静态构造注册 `TimeInterceptor`、`TraceInterceptor`（`:42-44`） | 未在源码确认各操作权限与删除确认文案；业务上审计行主要由 `WriteAsync` 异步 Insert（`MCP审计日志.Biz.cs:153-176`），手工增删改是否受限：**未在源码确认** |

## 4. 列表

### 搜索控件（以 cshtml 为准）

本控制器视图目录**无** `_List_Search.cshtml`。列表搜索区**未在 cshtml 画出任何控件**。

以下参数仅在 `Search(Pager p)` 中读取，依赖 Cube 默认搜索 UI、URL Query、导出或分享请求是否携带：

| 参数名 | 含义 | 过滤语义 | 证据 |
|--------|------|----------|------|
| `tokenId` | 令牌 Id | `tokenId >= 0` 时 `TokenId == tokenId`；控制器默认解析为 `-1` 表示不按令牌过滤 | `McpAuditController.cs:32`、`MCP审计日志.cs:285` |
| `toolName` | 工具名 | 非空时与 `ToolName` **精确相等**（非模糊） | `McpAuditController.cs:33`、`MCP审计日志.cs:286` |
| `actionName` | 动作名 | 非空时与 `ActionName` **精确相等** | `McpAuditController.cs:34`、`MCP审计日志.cs:287` |
| `success` | 是否成功 | 可空布尔；有值时 `Success == success` | `McpAuditController.cs:35`、`MCP审计日志.cs:288` |
| `dtStart` | 调用时间起 | 与 `dtEnd` 一起用于 `CreateTime.Between(start, end)` | `McpAuditController.cs:37`、`MCP审计日志.cs:289` |
| `dtEnd` | 调用时间止 | 与 `dtStart` 一起用于 `CreateTime.Between(start, end)` | `McpAuditController.cs:38`、`MCP审计日志.cs:289` |
| `Q` | 关键字 | 非空时 `SearchWhereByKeys(key)` | `McpAuditController.cs:40`、`MCP审计日志.cs:290` |

实体 `GetToolNameList()`、`GetActionNameList()` 供 Cube 前台工具名/动作名下拉（字段缓存 10 分钟、分组 Top20，`MCP审计日志.Biz.cs:114-131`）。本页无 cshtml，是否在列表搜索区渲染 `toolName`/`actionName` 下拉：**未在源码确认**。

是否存在 Cube 默认关键字框（绑定 `Q`）：**未在源码确认**。

**说明**：`MCP审计日志.Biz.cs` 另有一组参数较少的 `Search(tokenId, success, start, end, key, page)`（`:143-151`），其中 `tokenId > 0` 才过滤、`Q` 为 `ActionName`/`ToolName`/`ErrorMessage` 的 Contains（`:149`）；**本控制器未调用该重载**（`:40` 调用七参数 `Search`，`MCP审计日志.cs:281-293`）。

### 列

静态构造（`McpAuditController.cs:19-24`）：

- **移除列表字段**：`Arguments`、`CallerUserAgent`、`ErrorMessage`、`TraceId`（`:22`）
- **移除创建元数据列**：`RemoveCreateField()`（`:23`）
- **移除备注列**：`RemoveRemarkField()`（`:23`）
- **TraceId 链配置**：`ListFields.TraceUrl("TraceId")`（`:24`）；`TraceId` 已从列表移除，**列表内不展示**该链

其余实体字段按 Cube 默认顺序展示（未在 `RemoveField` 中移除的），含 `[DisplayName]` 如下：

| 列/显示名 | 字段 | 列表是否展示 |
|-----------|------|--------------|
| 编号 | Id | 是 |
| 令牌 | TokenId | 是 |
| 令牌名称 | TokenName | 是 |
| 工具名 | ToolName | 是 |
| 动作名 | ActionName | 是 |
| 调用方IP | CallerIp | 是 |
| 成功 | Success | 是 |
| 耗时 | Duration | 是 |
| 调用时间 | CreateTime | 是 |
| 风险级别 | RiskLevel | 是 |
| 项目编号 | ProjectId | 是 |
| 生效Scopes | ScopesUsed | 是 |
| 写前快照 | BeforeValue | 是 |
| 写后快照 | AfterValue | 是 |

**不在列表**：`Arguments`、`CallerUserAgent`、`ErrorMessage`、`TraceId`、创建者、创建时间、创建地址、备注（见上移除规则）。

### 行操作

Cube 默认行操作（编辑、删除、详情：具体按钮文案**未在源码确认**）；本目录无 `_List_Data`、无 `_List_Toolbar_Custom.cshtml`。

### 工具栏

无自定义 `_List_Toolbar_*.cshtml`。Cube 默认「添加」、导出 Excel、导出 Json、批量删除：文案与可见性**未在源码确认**。

### 图表

无。

## 5. 表单与副作用

本控制器视图目录无 `_Form_*.cshtml`；Add/Edit 沿用 Cube 默认表单，字段集为实体全部可编辑字段（控制器未调用 `EditFormFields.RemoveField`）。

| 项 | 说明 | 证据 |
|----|------|------|
| 控制器侧表单定制 | 无 | `McpAuditController.cs` 全文无 `EditFormFields` |
| 实体校验 | 脏数据时 `base.Valid` | `MCP审计日志.Biz.cs:53-65` |
| 拦截器 | `TimeInterceptor`、`TraceInterceptor` 在实体静态构造注册 | `MCP审计日志.Biz.cs:42-44` |
| 运行时写入 | `WriteAsync` 异步 Insert；`Arguments` 经 `SanitizeArguments` 脱敏并截断 2000 | `MCP审计日志.Biz.cs:153-189` |
| 列表隐藏字段在表单 | `Arguments`、`CallerUserAgent`、`ErrorMessage`、`TraceId` 仅列表 `RemoveField`；表单仍可能出现 | `McpAuditController.cs:22` 与 Cube 默认表单行为；详情页与列表展示差异：**未在源码确认** |

无控制器层加密、自动创建关联对象、保存时连带写其它表等特殊逻辑。

## 6. 接口一览

| 类型 | 动词 | 路径 | 权限 | 返回 |
|------|------|------|------|------|
| 标准 CRUD + 分页列表 | GET/POST | MVC `/Platform/McpAudit`、`/Add`、`/Edit`、`/Detail`、`/Delete`；WebApi `/api/Platform/McpAudit` 及 Cube 标准 JSON 端点 | Cube `[EntityAuthorize]` 默认 | 页面或 JSON |
| 列表数据源 | GET | 同上 Index / GetPage | 同上 | 走重写 `Search`（`McpAuditController.cs:30-40`） |

**自定义 Action：无**（控制器内无 `public` 非继承 Action 方法）。

## 7. WebApi 差异

| 项 | MVC（`Stardust.Web/Areas/Platform/Controllers/McpAuditController.cs`） | WebApi（`Stardust.WebApi/Areas/Platform/Controllers/McpAuditController.cs`） |
|----|------------------------------------------------------------------------|-------------------------------------------------------------------------------|
| 基类 | `EntityController<McpAudit>`（`:17`） | `WebEntityController<McpAudit>`（`:16`） |
| 静态 `ListFields` | `RemoveField(Arguments, CallerUserAgent, ErrorMessage, TraceId)`、`RemoveCreateField`、`RemoveRemarkField`、`TraceUrl(TraceId)`（`:19-24`） | 一致（`:18-23`） |
| `Search` | `tokenId`、`toolName`、`actionName`、`success`、`dtStart`、`dtEnd`、`Q`（`:30-40`） | 一致（`:29-39`） |

**自定义 Action**：MVC 与 WebApi 均无。

**WebApi 缺失的 HTTP Action：无。**

**行为差异（非 Action）**：WebApi 基类 `WebEntityController` 在请求带 `appId`/`projectId`/`nodeId`/`deployId`/`configId`/`monitorId` 时会切换 `NavView` 并在列表动态 `RemoveField` 部分名称列（`Stardust.WebApi/Areas/WebEntityController.cs:66-107`）；MVC 本控制器继承 `EntityController`，**无**上述过滤器。对本实体列表字段无 `ProjectName`、`AppName`、`NodeName`、`DeployName`、`ConfigName`、`Category`，该差异**通常无可见影响**；带上述 query 打开 WebApi 列表时的实际列集：**未在源码确认**。

### 2026-11-04 WebApi 补齐记录

- 核验：MVC 与 WebApi 的 McpAuditController.cs 逐行 diff（忽略行尾），基线 HEAD 89c6a95f；对照本文 §3/§5/§6。
- 结论：ListFields、Search（tokenId/toolName/actionName/success/dtStart/dtEnd/Q）逐行一致。
- 不补项（视图横切）：ListFields.TraceUrl("TraceId")——TraceId 列已从列表移除，MVC 列表内本就无该链；WebApi 用 TraceUrl 兼容桩。
- 处理：新增 Action 0 个、修改 0 处。差距矩阵：.temp/gap/platform.md；构建 0 错误。

## 8. 新前端必须保留

- [ ] 侧栏 MCP 审计日志入口（`[Menu(10, true, Icon = "fa-table")]`，`McpAuditController.cs:15`）
- [ ] 列表列全集与隐藏列：不展示 `Arguments`、`CallerUserAgent`、`ErrorMessage`、`TraceId`、创建元数据、备注；展示 `Id`、`TokenId`、`TokenName`、`ToolName`、`ActionName`、`CallerIp`、`Success`、`Duration`、`CreateTime`、`RiskLevel`、`ProjectId`、`ScopesUsed`、`BeforeValue`、`AfterValue`（`McpAuditController.cs:22-23`）
- [ ] 列表查询 API 契约：`tokenId`（默认 -1 表示不过滤）、`toolName`、`actionName`、`success`、`dtStart`、`dtEnd`、`Q`；`toolName`/`actionName` 精确匹配；`CreateTime` 区间（`McpAuditController.cs:32-40`、`MCP审计日志.cs:281-293`）
- [ ] 导出 Excel 与导出 Json 与列表共用同一 `Search` 条件（`McpAuditController.cs:27`）
- [ ] 标准新增、编辑、详情、删除（控制器无额外钩子；与 Cube 默认权限一致）
- [ ] 详情或表单可查看列表隐藏的 `Arguments`、`CallerUserAgent`、`ErrorMessage`、`TraceId`（若沿用 Cube 默认详情行为）
- [ ] 可选：工具名/动作名下拉与 `GetToolNameList`/`GetActionNameList` 一致（Top20 字段缓存，`MCP审计日志.Biz.cs:114-131`），与旧站 Cube 高级搜索对齐时启用

## 9. 证据

- `Stardust.Web/Areas/Platform/Controllers/McpAuditController.cs`
- `Stardust.WebApi/Areas/Platform/Controllers/McpAuditController.cs`
- `Stardust.Web/Areas/Platform/Views/McpAudit/`（空目录，无 `.cshtml`）
- `Stardust.Web/Areas/Platform/PlatformArea.cs`
- `Stardust.Data/Platform/MCP审计日志.cs`
- `Stardust.Data/Platform/MCP审计日志.Biz.cs`
- `Stardust.WebApi/Areas/WebEntityController.cs`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`（无 McpAudit 链，检索）
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`（无 McpAudit 链，检索）
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`（无 McpAudit 链，检索）
