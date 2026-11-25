# 节点历史（Nodes/NodeHistory）

> 块：节点代理  
> MVC：`Stardust.Web/Areas/Nodes/Controllers/NodeHistoryController.cs`  
> WebApi：`Stardust.WebApi/Areas/Nodes/Controllers/NodeHistoryController.cs`  
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

`[Menu(60, false)]`（`Stardust.Web/Areas/Nodes/Controllers/NodeHistoryController.cs:13`）：不进 Cube 侧栏菜单，主要从节点上下文顶栏「历史」进入。

记录节点侧登录、登出、升级等关键操作事件，按节点、操作类型、成功与否与时间范围检索历史行；列表可通过「节点」「操作」「追踪」列链接下钻或跳转。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Nodes/NodeHistory` | Cube 标准 `Index`；视图目录无 `Index.cshtml`，沿用 Cube 默认列表 |
| 带节点上下文 | `/Nodes/NodeHistory?nodeId={nodeId}` | `Stardust.Web/Views/Shared/_Node_Nav.cshtml:21` |
| 按操作筛选 | `/Nodes/NodeHistory?nodeId={NodeID}&action={Action}` | `Stardust.Web/Areas/Nodes/Controllers/NodeHistoryController.cs:31-32` |
| 编辑/详情 | `/Nodes/NodeHistory/Edit?Id={Id}` | 未在源码确认是否禁用；控制器无 `EnableAdd` 等生效配置 |

`Search` 还支持查询参数 `areaId`、`success`、`dtStart`、`dtEnd`、`Q`（`NodeHistoryController.cs:41-54`）；其中 `nodeId`、`action` 可由 URL 或列表列链入；`areaId` 未出现在本页 `_List_Search.cshtml`。

### 谁链进来

| 来源 | 文案 | URL | 依据 |
|------|------|-----|------|
| 节点顶栏 `_Node_Nav` | 历史 | `/Nodes/NodeHistory?nodeId=` + nodeId | `Stardust.Web/Views/Shared/_Node_Nav.cshtml:21` |
| `_App_Nav` | — | 无 `NodeHistory` 链接 | 已读 `Stardust.Web/Views/Shared/_App_Nav.cshtml`，无匹配 |
| `_Project_Nav` | — | 无 `NodeHistory` 链接 | 已读 `Stardust.Web/Views/Shared/_Project_Nav.cshtml`，无匹配 |
| `Node` 列表 | — | 链到本页的配置已注释 | `Stardust.Web/Areas/Nodes/Controllers/NodeController.cs:68` |

有 `nodeId > 0` 时 `WebEntityController` 挂载 `_Node_Nav` 并关闭默认 Navbar（`Stardust.Web/Areas/WebEntityController.cs:34-38`）。页签 URL 会附带当前请求的 `dtStart`/`dtEnd`（`_Node_Nav.cshtml:60-61`）。

### 本页链出去

| 列/控件 | 目标 | 依据 |
|---------|------|------|
| 节点（`NodeName`） | `/Nodes/Node?Id={NodeID}`，`_frame`，标题 `节点: {NodeName}` | `NodeHistoryController.cs:25-28` |
| 操作（`Action`） | `/Nodes/NodeHistory?nodeId={NodeID}&action={Action}` | `NodeHistoryController.cs:30-32` |
| 追踪（`TraceId`） | `ListFields.TraceUrl()` 配置的跳转 | `NodeHistoryController.cs:22`；具体 URL 模板未在本仓库源码中展开（扩展在 NewLife.Cube，非 Stardust.Web 内文件） |

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| NH-01 | 从节点顶栏打开「历史」 | `_Node_Nav` 页签 | GET `/Nodes/NodeHistory` | `nodeId` | 展示该节点相关历史列表，显示 `_Node_Nav` | `nodeId` 无效时页签不出现（`_Node_Nav.cshtml:32` 起 `nodeId > 0`） |
| NH-02 | 打开列表（无侧栏菜单入口） | 直接 URL | GET `/Nodes/NodeHistory` | 可选 `nodeId`/`action`/`areaId`/`success`/`dtStart`/`dtEnd`/`Q` | 分页列表 | `[Menu(60, false)]` 无菜单注册（`NodeHistoryController.cs:13`） |
| NH-03 | 选「操作」并查询 | `_List_Search` 下拉 | GET `/Nodes/NodeHistory`（Cube 搜索提交） | `action` | `Search` 调用 `NodeHistory.Search`，`action` 非空则 `Action.In(action.Split(","))`（`Stardust.Data/Nodes/节点历史.Biz.cs:121`） | 选「全部」时不传或空，不加 action 条件 |
| NH-04 | 选「状态」并查询 | `_List_Search` 下拉 | 同上 | `success`（选项值 `1`/`0`，文案成功/失败） | `success != null` 时按布尔过滤（`节点历史.Biz.cs:122`） | 选「全部」时不加 success 条件 |
| NH-05 | 选节点并查询 | `_List_Search` 引用 `_SelectNode` | 同上 | `nodeId`（hidden + 搜索框） | `nodeId > 0` 时过滤 `NodeID`（`节点历史.Biz.cs:118`） | 清空节点时 `nodeId` 为空，不按节点过滤 |
| NH-06 | 选时间范围并查询 | `_List_Search` 引用 `_DateRange` | 同上 | `dtStart`, `dtEnd` | 按雪花 `Id` 区间过滤（`节点历史.Biz.cs:125`） | `_DateRange` 控件定义不在本仓库；字段名来自 `NodeHistoryController.Search`（`49-50`） |
| NH-07 | 带 `nodeId` 浏览 | URL 或页签 | GET `/Nodes/NodeHistory` | `nodeId` | 列表过滤该节点；`nodeId > 0` 时列表字段移除 `NodeName`（`WebEntityController.cs:60-61`） | `nodeId <= 0` 不按节点过滤（`节点历史.Biz.cs:118`） |
| NH-08 | 带 `action` 浏览 | URL 或「操作」列 | GET `/Nodes/NodeHistory` | `nodeId`, `action` | 同 NH-03 过滤效果 | 同 NH-03 |
| NH-09 | 带 `areaId` 浏览 | URL | GET `/Nodes/NodeHistory` | `areaId`（`省/市` 用 `/` 分隔） | `Search` 解析为 `provinceId`/`cityId` 并传入 `NodeHistory.Search`（`NodeHistoryController.cs:41-43`、`54`）；`provinceId >= 0`/`cityId >= 0` 时过滤（`节点历史.Biz.cs:119-120`） | 搜索区无 `areaId` 控件；未填时 `provinceId`/`cityId` 为 `-1`，不加省/市条件 |
| NH-10 | 关键字查询 | 未在 `_List_Search` 出现 | GET `/Nodes/NodeHistory` | `Q` | `Name`/`Remark` 包含关键字或 `CreateIP` 等值（`节点历史.Biz.cs:127-129`） | 本页搜索区是否暴露 Cube 默认关键字框：未在源码确认 |
| NH-11 | 点击「节点」列 | 列表列链接 | GET `/Nodes/Node` | `Id={NodeID}` | 在 `_frame` 打开节点页（`NodeHistoryController.cs:26-28`） | 请求带 `nodeId>0` 时列表字段移除 `NodeName`，列不显示（`WebEntityController.cs:60-61`） |
| NH-12 | 点击「操作」列 | 列表列链接 | GET `/Nodes/NodeHistory` | `nodeId`, `action` | 同 NH-08 | 同 NH-08 |
| NH-13 | 点击「追踪」列 | 列表列链接 | 由 `TraceUrl()` 决定 | `TraceId` | 跳转追踪详情（行为由 Cube 扩展实现） | `TraceId` 为空时是否可点：未在源码确认 |
| NH-14 | 标准 Cube 列表分页 | 列表底部分页 | GET `/Nodes/NodeHistory` | Cube `Pager` | `Search` 返回当前页；未指定排序时默认 `Id` 降序（`NodeHistoryController.cs:52-53`） | 无额外控制器钩子 |
| NH-15 | 标准 Cube CRUD（若 UI 暴露） | 默认工具栏/行按钮 | Insert/Update/Delete 等 Cube 标准路径 | 实体字段 | 实体 `InsertOnly = true`（`Stardust.Data/Nodes/节点历史.Biz.cs:20`）；`Valid` 截断 `Remark`、空 `TraceId` 填当前 Span（`节点历史.Biz.cs:33-42`） | 控制器未重写 `OnInsert`/`OnUpdate`/`Valid`；新增/编辑/删除按钮是否展示：未在源码确认 |

## 4. 列表

### 搜索控件（以 cshtml 为准）

视图目录 `Stardust.Web/Areas/Nodes/Views/NodeHistory/` 仅含 `_List_Search.cshtml`（无 `Index.cshtml`）：

| 控件 label | 参数名 | 类型 | 依据 |
|------------|--------|------|------|
| 操作 | `action` | 下拉，`NodeHistory.FindAllAction()`，首项「全部」 | `_List_Search.cshtml:15-16` |
| 状态 | `success` | 下拉，`1`=成功、`0`=失败，首项「全部」 | `_List_Search.cshtml:10-13`, `18-20` |
| 节点 | `nodeId` | hidden `#nodeId` + 文本框 `#nodeId_select`，占位「搜索节点」；远程 `/Nodes/Node/NodeSearch?key=` | `_List_Search.cshtml:22`；`Stardust.Web/Areas/Nodes/Views/Shared/_SelectNode.cshtml:23-24`, `36` |
| 时间范围 | `dtStart` / `dtEnd` | `@await Html.PartialAsync("_DateRange")` | `_List_Search.cshtml:23` + `NodeHistoryController.cs:49-50` |

未在 `_List_Search.cshtml` 出现的 `Search` 参数：`areaId`（`NodeHistoryController.cs:41-43`）、`Q`（`NodeHistoryController.cs:54`）。

### 列

静态配置（`NodeHistoryController` 静态构造，`17-33`）：

- 移除列：`ID`、`ProvinceName`、`Version`、`CompileTime`（`19`）
- 在 `TraceId` 后插入列表字段 `Remark`（`20`）
- 链接列：`NodeName` → 节点编辑；`Action` → 本页带参；`TraceId` → `ListFields.TraceUrl()`（`22-32`）

实体字段显示名（Cube 默认列来源，`Stardust.Data/Nodes/节点历史.cs`）：

| 字段 | 显示名 | 列表说明 |
|------|--------|----------|
| NodeName | 节点 | Map（`节点历史.Biz.cs:52-53`）；`nodeId>0` 时从列表字段移除（`WebEntityController.cs:60-61`） |
| Name | 名称 | Master |
| CityName | 城市名 | Map（`节点历史.Biz.cs:68-69`） |
| Action | 操作 | 链接列 |
| Success | 成功 | 布尔 |
| TraceId | 追踪 | TraceUrl |
| Remark | 内容 | 位于 TraceId 之后（`NodeHistoryController.cs:20`） |
| Creator | 创建者 | 扩展分类 |
| CreateTime | 创建时间 | 扩展分类 |
| CreateIP | 创建地址 | 扩展分类 |

`NodeID`、`ProvinceID`、`CityID` 是否在 MVC 列表中显示为数字列：未在源码确认（控制器未 `RemoveField` 三者）。

### 行操作

无 `_List_Toolbar_Custom.cshtml`、无自定义行按钮视图。标准 Cube 行操作（查看/编辑/删除）：未在源码确认是否因 `InsertOnly` 隐藏。

### 工具栏

无独立 `_List_Toolbar_Custom.cshtml`。

### 图表

无。

## 5. 表单与副作用

- 无 `_Form_*.cshtml` 自定义表单；若走 Cube 默认表单，字段以实体为准（`节点历史.cs` 各 `[DisplayName]`）。
- 表级 `InsertOnly = true`（`节点历史.Biz.cs:20`）：数据层偏只增。
- 保存时实体 `Valid`：`Remark` 超长截断；`TraceId` 为空则取 `DefaultSpan.Current?.TraceId`（`节点历史.Biz.cs:33-42`）。
- 控制器无 `OnInsert` / `OnUpdate` 连带写表逻辑。

## 6. 接口一览

无 `public` 自定义 Action；仅重写 `Search`（`NodeHistoryController.cs:39-55`）。

| 类型 | 说明 |
|------|------|
| 列表数据 | GET `/Nodes/NodeHistory`（Index）→ Cube 标准 `SearchData` → `Search` → `NodeHistory.Search(...)` |
| Cube 标准 | GetPage / Get / Insert / Update / Delete 等由 `NodesEntityController` / `EntityController` 提供，本控制器无额外权限或返回体重写 |

## 7. WebApi 差异

| 项 | MVC | WebApi |
|----|-----|--------|
| `Search` / `ListFields` 链接（NodeName/Action） | `NodeHistoryController.cs:17-55` | 同逻辑 `Stardust.WebApi/Areas/Nodes/Controllers/NodeHistoryController.cs:17-55` |
| `ListFields.TraceUrl()` | Cube 扩展，配置 TraceId 跳转 Url | `WebApiCompatExtensions.TraceUrl` 仅 `GetField("TraceId")`，不写入跳转 Url（`Stardust.WebApi/Compatibility/WebApiCompatExtensions.cs:15-18`） |

自定义 Action：MVC 与 WebApi 均无 → **无缺失的自定义 Action**。  
行为差异：**TraceId 列追踪链接**在 WebApi 字段元数据中无 Url，需新前端自建（与 MVC `TraceUrl()` 不对等）。


### 2026-11-04 WebApi 补齐记录

- 2026-11-04 复核：无自定义 Action，`Search` / 列表链接列一致，**无需改动**。
- 原有差异属有意不补：`TraceUrl` shim（追踪列跳转由前端自建）。
## 8. 新前端必须保留

- [ ] 节点 `_Node_Nav`「历史」页签：`/Nodes/NodeHistory?nodeId=`（并继承页签对 `dtStart`/`dtEnd` 的拼接规则）
- [ ] 搜索：操作下拉（`FindAllAction` 语义）、状态下拉（成功/失败）、节点选择（`NodeSearch` + `nodeId` hidden）、日期范围 `dtStart`/`dtEnd`
- [ ] URL 过滤：`nodeId`、`action`、`areaId`（省/市）、`success`、`Q`（与 `NodeHistory.Search` 一致）
- [ ] `nodeId > 0` 时隐藏「节点」列（`NodeName`）
- [ ] 列表列：节点、名称、城市、操作、成功、追踪、内容、创建者、创建时间、创建地址；隐藏 `Id`、`ProvinceName`、`Version`、`CompileTime`
- [ ] 列链接：节点 → `/Nodes/Node?Id=`（`_frame`）；操作 → 本页 `nodeId` + `action`
- [ ] 追踪列：MVC `TraceUrl()` 同等跳转（WebApi 需自建 Url）
- [ ] 默认排序：无用户排序时 `Id` 降序
- [ ] 实体只增与 `Valid` 副作用（Remark 截断、TraceId 默认）

## 9. 证据

- `Stardust.Web/Areas/Nodes/Controllers/NodeHistoryController.cs`
- `Stardust.Web/Areas/Nodes/Views/NodeHistory/_List_Search.cshtml`
- `Stardust.Web/Areas/Nodes/Views/Shared/_SelectNode.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Stardust.Web/Areas/WebEntityController.cs`
- `Stardust.Web/Areas/Nodes/Controllers/NodeController.cs`
- `Stardust.Data/Nodes/节点历史.cs`
- `Stardust.Data/Nodes/节点历史.Biz.cs`
- `Stardust.WebApi/Areas/Nodes/Controllers/NodeHistoryController.cs`
- `Stardust.WebApi/Compatibility/WebApiCompatExtensions.cs`
