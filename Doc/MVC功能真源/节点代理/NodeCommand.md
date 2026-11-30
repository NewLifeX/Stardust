# 节点命令（Nodes/NodeCommand）

> 块：节点代理  
> MVC：`Stardust.Web/Areas/Nodes/Controllers/NodeCommandController.cs`  
> WebApi：`Stardust.WebApi/Areas/Nodes/Controllers/NodeCommandController.cs`  
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(58, false)]`（`NodeCommandController.cs:12`，第二个参数为 `false`，**不进** Nodes 区域菜单）。

节点命令列表展示下发到 StarAgent 节点的命令记录（命令文本、参数、状态、执行结果、追踪标识等），供运维按节点与更新时间检索历史命令、从命令名钻取同命令记录，并通过 TraceId 跳转调用链。命令数据主要由服务端/其它页面下发产生，本页以只读浏览为主。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Nodes/NodeCommand` | Cube 默认 Index；控制器无自定义 Index |
| 列表（带节点） | `/Nodes/NodeCommand?nodeId={nodeId}` | `NodeCommandController.cs:35-40`、`_Node_Nav.cshtml:22` |
| 列表（带节点 + 命令） | `/Nodes/NodeCommand?nodeId={nodeId}&command={command}` | `NodeCommandController.cs:26`、`NodeCommandController.cs:61-62` |
| 详情 / 编辑 / 新增 | `/Nodes/NodeCommand/Detail`、`/Edit`、`/Add` 等 | Cube 标准路由；本视图目录无自定义表单片段 |

视图目录无 `Index.cshtml`，列表 UI 为 Cube 默认列表；自定义片段仅 `_List_Search.cshtml`。无 `_List_Toolbar_Custom.cshtml`、`_List_Toolbar_Batch.cshtml`、`_Form_*.cshtml`。

### 谁链进来

| 页签/来源 | 条件 | URL | 文件:行号 |
|-----------|------|-----|-----------|
| 命令 | 节点导航，`nodeId > 0` | `/Nodes/NodeCommand?nodeId=` + nodeId | `Stardust.Web/Views/Shared/_Node_Nav.cshtml:22` |
| `_App_Nav` | — | **无**指向本页的链接 | 已检索 `Stardust.Web/Views/Shared/_App_Nav.cshtml`，无 `NodeCommand` 匹配 |
| `_Project_Nav` | — | **无**指向本页的链接 | 已检索 `Stardust.Web/Views/Shared/_Project_Nav.cshtml`，无 `NodeCommand` 匹配 |

节点页签切换时，若当前请求带 `dtStart` / `dtEnd`，导航会把它们追加到各页签 URL（`Stardust.Web/Views/Shared/_Node_Nav.cshtml:60-61`）。

### 本页链出去

| 列/按钮文案 | 目标 URL | 打开方式 | 文件:行号 |
|-------------|----------|----------|-----------|
| 命令（`Command` 列） | `/Nodes/NodeCommand?nodeId={NodeId}&command={Command}` | 未在源码确认 | `NodeCommandController.cs:25-27` |
| 追踪（TraceId 列，`ListFields.TraceUrl()`） | 运行时由 `StarUrlExtend` 解析为 `CubeSetting.Current.StarWeb` + `trace?id={TraceId}`（或配置含 `{traceId}` 占位符时替换） | 新窗口 `_blank` | `NodeCommandController.cs:28`；`Cube/NewLife.CubeNC/Extensions/StarHelper.cs:44-58`、`69` |

`Stardust.Web/Areas/Nodes/Controllers/NodeController.cs:73` 存在已注释的列表链到本页的配置，**当前未生效**。

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| NC-01 | 直接打开节点命令列表 | 手工输入 URL 或外链 | GET `/Nodes/NodeCommand` | Cube 默认分页 | 展示命令记录列表 | 无 `[Menu]` 侧栏入口（`NodeCommandController.cs:12`）；鉴权失败表现：未在源码确认 |
| NC-02 | 从节点页签「命令」进入 | `_Node_Nav.cshtml:22` | GET `/Nodes/NodeCommand?nodeId={nodeId}` | `nodeId` | `Search` 在 `nodeId > 0` 时按节点过滤（`NodeCommandController.cs:61`、`Stardust.Data/Nodes/节点命令.Biz.cs:115`） | `nodeId <= 0` 时不加节点条件（`节点命令.Biz.cs:115`） |
| NC-03 | 带节点上下文时显示节点顶栏 | 请求含 `nodeId > 0` | 同上 | `nodeId` | `PageSetting.NavView = "_Node_Nav"`、`EnableNavbar = false`（`NodeCommandController.cs:35-40`） | 无 `nodeId` 时不设置节点导航 |
| NC-04 | 按节点筛选 | 搜索区节点选择器 | GET `/Nodes/NodeCommand`（列表刷新） | `nodeId`（hidden `#nodeId`） | 同 NC-02 | 控件：`NodeCommand/_List_Search.cshtml:9` + `Stardust.Web/Views/Shared/_SelectNode.cshtml:21-22`；远程搜索 `/Nodes/Node/NodeSearch?...`（`_SelectNode.cshtml:34`） |
| NC-05 | 按更新时间范围筛选 | 搜索区 `@await Html.PartialAsync("_DateRange")` | GET `/Nodes/NodeCommand` | `dtStart`、`dtEnd` | `UpdateTime` 落在区间内（`NodeCommandController.cs:64-65`、`节点命令.Biz.cs:118`） | `_DateRange.cshtml` 不在本仓库，控件 DOM：未在源码确认；参数名由 `Search` 确认 |
| NC-06 | 浏览分页列表 | Cube 默认分页 | GET `/Nodes/NodeCommand` | 分页 | 返回 `NodeCommand.Search(...)` 当前页 | 标准 Cube 行为 |
| NC-07 | 点击命令名列钻取同命令 | 列表 `Command` 链接列 | GET `/Nodes/NodeCommand?nodeId={NodeId}&command={Command}` | `nodeId`、`command` | `command` 非空时 `Command == command`（`NodeCommandController.cs:62`、`节点命令.Biz.cs:116`） | 链接占位 `{NodeId}` 与实体字段 `NodeID` 的绑定规则：未在 Cube 列表渲染层确认 |
| NC-08 | 通过 URL 带入命令条件（无搜索框） | 从 NC-07 或外部链接 | GET 同上 | `command` | 同 NC-07 | `_List_Search.cshtml` **未**渲染 `command` 输入控件 |
| NC-09 | 打开调用链追踪 | 列表 TraceId 列 | GET 解析后的 trace URL | `TraceId` | 跳转星尘 Web 追踪页 | `TraceId` 为空时列隐藏（`StarHelper.cs:56-57`）；`StarWeb` 未配置时 URL 为空（`StarHelper.cs:23-25`） |
| NC-10 | 限定节点时隐藏「节点」名列 | 请求 `nodeId > 0` | 列表渲染 | `nodeId` | 列表字段集移除 `NodeName`（`NodeCommandController.cs:47-51`） | 无 `nodeId` 时仍显示 `NodeName`（扩展属性，实体 `节点命令.Biz.cs:55-57`） |
| NC-11 | 节点页签间保留时间范围 | 从其它节点页签切到「命令」 | GET `/Nodes/NodeCommand?nodeId=...&dtStart=...&dtEnd=...` | `dtStart`、`dtEnd` | 搜索 `Search` 使用同一时间参数 | `_Node_Nav.cshtml:60-61` |
| NC-12 | 标准 Cube CRUD（无控制器级额外钩子） | Cube 默认行操作 / 工具栏 | GetPage / Get / Add / Edit / Update / Delete 等 | — | `Search` 重写（`NodeCommandController.cs:59-68`）；静态 `ListFields` 配置（`:16-28`）；实体 `Valid` 截断 `Result`、补 `TraceId`（`节点命令.Biz.cs:33-43`） | 本页是否仍暴露新增/编辑/删除：控制器未设 `EnableAdd = false`；是否只读：未在源码确认 |
| NC-13 | 关键字搜索（后端支持、搜索区未画控件） | 未在 `_List_Search.cshtml` 出现 | GET `/Nodes/NodeCommand` | `Q` | 非空时 `Command == key`（`NodeCommandController.cs:67`、`节点命令.Biz.cs:120`） | Cube 默认列表是否另有 `Q` 搜索框：未在源码确认 |

说明：`Search` 同时读取 URL/分页中的 `command`（`NodeCommandController.cs:62`）与 `Q`（`:67`）；若两者均非空且值不同，条件为 **AND**，可能无结果——是否会在 UI 出现：未在源码确认。

## 4. 列表

### 搜索控件（以 cshtml 为准）

| 控件 | 字段名 | 说明 | 文件:行号 |
|------|--------|------|-----------|
| 节点搜索（bootstrap-suggest） | `nodeId` | placeholder「搜索节点」；hidden `#nodeId`；远程 `/Nodes/Node/NodeSearch?projectId=&category=&product=&key=` | `Stardust.Web/Areas/Nodes/Views/NodeCommand/_List_Search.cshtml:9`；`Stardust.Web/Views/Shared/_SelectNode.cshtml:21-34` |
| 日期范围片段 | `dtStart`、`dtEnd`（控制器侧） | `@await Html.PartialAsync("_DateRange")` | `_List_Search.cshtml:10`；`NodeCommandController.cs:64-65` |

URL 查询参数（非搜索区控件，由导航或链接带入）：`nodeId`、`command`（`NodeCommandController.cs:61-62`）。

### 列

**显式从列表移除**（`RemoveField`）：`StartTime`、`Expire`（随后又加回）、`UpdateUserId`（`NodeCommandController.cs:18`）。

**显式增加或改写的列**

| 列名/表头 | 字段 | 展示与链接 | 文件:行号 |
|-----------|------|------------|-----------|
| 过期时间 | Expire | 插入在 `Result` 附近 | `NodeCommandController.cs:21` |
| 创建者 | CreateUser | 插入在 `UpdateTime` 前（`RemoveCreateField` 后单独加回） | `NodeCommandController.cs:19`、`22`；`RemoveCreateField` 语义见 `Cube/NewLife.Cube/ViewModels/FieldCollection.cs:344-348` |
| 命令 | Command | 链到 `/Nodes/NodeCommand?nodeId={NodeId}&command={Command}` | `NodeCommandController.cs:25-27` |
| 追踪 | TraceId | `ListFields.TraceUrl()`，显示文案默认「追踪」 | `NodeCommandController.cs:28`；`StarHelper.cs:44-50` |

**`RemoveCreateField` 从列表移除的审计列**：`CreateUserID`、`CreateUser`、`CreateUserName`、`CreateTime`、`CreateIP`（`FieldCollection.cs:346`）；其中 `CreateUser` 已通过 `AddListField` 加回（`NodeCommandController.cs:22`）。

**实体其余字段（未在 `RemoveField` 中移除，默认参与 Cube 列表元数据）**

编号（Id）、节点（NodeID）、节点（NodeName，扩展）、命令（Command）、参数（Argument）、状态（Status）、次数（Times）、结果（Result）、追踪（TraceId）、更新时间（UpdateTime）、更新地址（UpdateIP）——中文名见 `Stardust.Data/Nodes/节点命令.cs` 各 `[DisplayName]`。

**已从列表移除的实体字段**：开始执行时间（StartTime）、更新者（UpdateUserID）。

列在页面上的**完整顺序**与 Id/NodeID 等是否隐藏：依赖 Cube GetPage 下发，本页无 `Index.cshtml`，**未在源码确认**。

### 行操作

无 `_List_Toolbar_Custom.cshtml` 或行内自定义按钮；除链接列外是否有 Cube 默认「编辑/删除/查看」：**未在源码确认**。

### 工具栏

无自定义 `_List_Toolbar_*.cshtml`；仅 Cube 默认工具栏（是否含「新增」：**未在源码确认**）。

### 图表

无。

## 5. 表单与副作用

无 `_Form_*.cshtml`；控制器无 `OnInsert` / `OnUpdate` / `Valid` 重写。

实体 `NodeCommand.Valid`：脏数据时截断过长 `Result`、空 `TraceId` 时写入当前 Span（`Stardust.Data/Nodes/节点命令.Biz.cs:33-43`）。用户从本页保存是否触发：**未在源码确认**（取决于 Cube 是否开放编辑）。

命令记录的业务写入（如 `NodeCommand.Add`、`StarFactory.SendNodeCommandAsync`）发生在其它模块，不在本 MVC 控制器内。

## 6. 接口一览

| 接口 | 说明 | 权限 | 返回 |
|------|------|------|------|
| 标准 Cube 列表与 CRUD | Index / GetPage / Get / Add / Edit / Update / Delete 等 | 未在源码确认 | 分页 JSON + 列表/表单元数据（WebApi 侧） |
| 自定义 Action | **无**（控制器无 `public` 自定义 Action 方法） | — | — |

`Search` 后端过滤逻辑：`nodeId`、`command`、`dtStart`/`dtEnd` → `NodeCommand.Search`（`NodeCommandController.cs:59-68`、`节点命令.Biz.cs:111-122`）。

## 7. WebApi 差异

| 项 | MVC | WebApi |
|----|-----|--------|
| 自定义 Action | 无 | 无 |
| `Search` / `ListFields` 静态配置 | 有（`Stardust.Web/Areas/Nodes/Controllers/NodeCommandController.cs:16-68`） | 有（`Stardust.WebApi/Areas/Nodes/Controllers/NodeCommandController.cs:16-56`），与 MVC 除基类外**一致** |
| 控制器基类 | `EntityController<NodeCommand>`（`NodeCommandController.cs:14`） | `NodesEntityController<NodeCommand>` → `WebEntityController<T>`（`Stardust.WebApi/Areas/Nodes/Controllers/NodeCommandController.cs:14`） |
| `OnActionExecuting`（节点顶栏） | 本控制器重写，仅 `nodeId > 0` 时设 `_Node_Nav`（`NodeCommandController.cs:31-41`） | **无**本控制器重写；由 `WebEntityController.OnActionExecuting` 统一处理 `nodeId`/`appId`/`projectId`（`Stardust.WebApi/Areas/WebEntityController.cs:13-40`） |
| `OnGetFields` 隐藏 `NodeName` | 有（`NodeCommandController.cs:43-54`） | 有（`NodeCommandController.cs:31-42`）；且基类 `WebEntityController` 在 `nodeId > 0` 时同样移除 `NodeName`（`Stardust.Web/Areas/WebEntityController.cs:60-61`，WebApi 同路径） |
| `ListFields.TraceUrl()` | 完整 `StarHelper.TraceUrl`（`Cube/NewLife.CubeNC/Extensions/StarHelper.cs`） | 降级 shim，仅 `GetField("TraceId")`，**不**设置追踪跳转 Url（`Stardust.WebApi/Compatibility/WebApiCompatExtensions.cs:15-18`） |

**自定义 Action 在 WebApi 均有对应**（双方均无自定义 Action）。**WebApi 不缺失**同名 Action；差异为 TraceUrl 行为与基类/导航钩子来源。


### 2026-11-04 WebApi 补齐记录

- 2026-11-04 复核：无自定义 Action，`Search` / `ListFields` 一致，**无需改动**。
- 原有差异属有意不补：`OnActionExecuting` 节点导航（视图横切，由 `WebEntityController` 基类统一处理）、`TraceUrl` shim（前端自建 /trace 链）。
## 8. 新前端必须保留

- [ ] 节点导航页签「命令」→ `/Nodes/NodeCommand?nodeId=`
- [ ] 请求带 `nodeId > 0` 时展示节点顶栏（等价 `_Node_Nav`）
- [ ] 搜索：节点选择器（语义同 `_SelectNode` + `NodeSearch` API）
- [ ] 搜索：更新时间范围 `dtStart` / `dtEnd`（过滤字段为 `UpdateTime`）
- [ ] URL/链接参数：`command` 过滤（无独立搜索控件时也须支持）
- [ ] 列表：移除 `StartTime`、`UpdateUserID`；`RemoveCreateField` 审计列规则 + 单独展示 `CreateUser`
- [ ] 列表：`Expire` 列、`CreateUser` 相对 `UpdateTime` 的位置语义
- [ ] 链接列：命令 → 同页 `nodeId` + `command` 钻取
- [ ] 链接列：TraceId → 星尘 trace 页（对齐 MVC `TraceUrl` / `StarWeb` 配置）
- [ ] `nodeId > 0` 时隐藏节点名列 `NodeName`
- [ ] 节点页签切换时保留 `dtStart` / `dtEnd`
- [ ] 标准列表分页与 CRUD 元数据（若旧站开放编辑，需与 Cube 行为对齐；只读与否待产品确认）
- [ ] 可选：关键字 `Q` 对 `Command` 的精确匹配（若保留 Cube 默认关键字框）

## 9. 证据

- `Stardust.Web/Areas/Nodes/Controllers/NodeCommandController.cs`
- `Stardust.WebApi/Areas/Nodes/Controllers/NodeCommandController.cs`
- `Stardust.Web/Areas/Nodes/Views/NodeCommand/_List_Search.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`（检索无本页链接）
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`（检索无本页链接）
- `Stardust.Web/Views/Shared/_SelectNode.cshtml`
- `Stardust.Web/Areas/WebEntityController.cs`
- `Stardust.WebApi/Areas/WebEntityController.cs`
- `Stardust.WebApi/Compatibility/WebApiCompatExtensions.cs`
- `Stardust.Data/Nodes/节点命令.cs`
- `Stardust.Data/Nodes/节点命令.Biz.cs`
- `Cube/NewLife.Cube/ViewModels/FieldCollection.cs`
- `Cube/NewLife.CubeNC/Extensions/StarHelper.cs`
- `Doc/MVC功能真源/README.md`（节点旅程表「命令」行）
