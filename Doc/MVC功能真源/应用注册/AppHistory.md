# 应用历史（Registry/AppHistory）

> 块：应用注册  
> MVC：`Stardust.Web/Areas/Registry/Controllers/AppHistoryController.cs`  
> WebApi：`Stardust.WebApi/Areas/Registry/Controllers/AppHistoryController.cs`  
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

`[Menu(0, false)]`（`Stardust.Web/Areas/Registry/Controllers/AppHistoryController.cs:13`）：不进 Cube 侧栏菜单，主要从应用上下文页签或关联列表进入。

记录应用在注册中心侧的关键操作事件（登录、心跳、命令等），按应用、客户端、操作类型、成功与否与时间范围检索历史行，并通过列链接下钻或跳到应用、追踪详情。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Registry/AppHistory` | Cube 标准 `Index`；无独立 `Index.cshtml`，沿用默认列表 |
| 带应用上下文 | `/Registry/AppHistory?appId={appId}` | `Stardust.Web/Views/Shared/_App_Nav.cshtml:46` |
| 按客户端筛选 | `/Registry/AppHistory?appId={AppId}&client={Client}` | `Stardust.Web/Areas/Registry/Controllers/AppHistoryController.cs:37` |
| 按操作筛选 | `/Registry/AppHistory?appId={AppId}&action={Action}` | `Stardust.Web/Areas/Registry/Controllers/AppHistoryController.cs:42` |
| 编辑/详情 | `/Registry/AppHistory/Edit?Id={Id}` | 未在源码确认是否禁用；控制器无 `EnableAdd` 等生效配置（仅注释，`AppHistoryController.cs:59-60`） |

`Search` 还支持查询参数 `nodeId`、`success`、`dtStart`、`dtEnd`、`Q`（`AppHistoryController.cs:61-72`）；其中 `nodeId`/`client`/`action`/`appId` 多由链接或页签带入，而非搜索区控件。

### 谁链进来

| 来源 | 文案 | URL | 依据 |
|------|------|-----|------|
| 应用顶栏 `_App_Nav` | 历史 | `/Registry/AppHistory?appId=` + appId | `Stardust.Web/Views/Shared/_App_Nav.cshtml:46` |
| 应用在线列表 | 历史 | `/Registry/AppHistory?appId={AppId}&client={Client}` | `Stardust.Web/Areas/Registry/Controllers/AppOnlineController.cs:45-47` |
| `_Node_Nav` | — | 无 `AppHistory` 链接 | 已读 `Stardust.Web/Views/Shared/_Node_Nav.cshtml`，无匹配 |
| `_Project_Nav` | — | 无 `AppHistory` 链接 | 已读 `Stardust.Web/Views/Shared/_Project_Nav.cshtml`，无匹配 |

有 `appId` 时 `WebEntityController` 挂载 `_App_Nav` 并关闭默认 Navbar（`Stardust.Web/Areas/WebEntityController.cs:19-22`）。有 `nodeId`/`projectId` 时分别挂 `_Node_Nav` / `_Project_Nav`（同文件 `25-36`），但上述两导航未直接链到本页。

### 本页链出去

| 列/控件 | 目标 | 依据 |
|---------|------|------|
| 应用（`AppName`） | `/Registry/App?Id={AppId}`，`_frame`，标题 `应用: {AppName}` | `AppHistoryController.cs:30-33` |
| 客户端（`Client`） | `/Registry/AppHistory?appId={AppId}&client={Client}` | `AppHistoryController.cs:36-37` |
| 操作（`Action`） | `/Registry/AppHistory?appId={AppId}&action={Action}` | `AppHistoryController.cs:40-42` |
| 追踪（`TraceId`） | `ListFields.TraceUrl()` 配置的跳转 | `AppHistoryController.cs:27`；具体 URL 模板未在本仓库源码中展开（扩展在 NewLife.Cube，非 Stardust.Web 内文件） |

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| AH-01 | 从应用顶栏打开「历史」 | `_App_Nav` 页签 | GET `/Registry/AppHistory` | `appId` | 展示该应用历史列表，显示 `_App_Nav` | `appId` 无效时页签不出现（`_App_Nav.cshtml:89` 起 `appId > 0`） |
| AH-02 | 从「应用在线」点「历史」 | AppOnline 列表列 | GET `/Registry/AppHistory` | `appId`, `client` | 列表按应用+客户端过滤 | 行无 `Client` 时链接仍带空 client，过滤行为取决于 `AppHistory.Search`（`Stardust.Data/Entity/应用历史.cs:220` 空 client 不加条件） |
| AH-03 | 打开列表（无侧栏菜单入口） | 直接 URL 或外链 | GET `/Registry/AppHistory` | 可选 `appId`/`nodeId`/`client`/`action`/`success`/`dtStart`/`dtEnd`/`Q` | 分页列表 | `[Menu(0, false)]` 无菜单注册（`AppHistoryController.cs:13`） |
| AH-04 | 选「操作」并查询 | `_List_Search` 下拉 | GET `/Registry/AppHistory`（Cube 搜索提交） | `action` | `Search` 调用 `AppHistory.Search`，`action` 非空则等值过滤（`应用历史.cs:221`） | 选「全部」时不传或空，不加 action 条件 |
| AH-05 | 选「状态」并查询 | `_List_Search` 下拉 | 同上 | `success`（选项值 `1`/`0`，文案成功/失败） | `success != null` 时按布尔过滤（`应用历史.cs:222`） | 选「全部」时不加 success 条件 |
| AH-06 | 选时间范围并查询 | `_List_Search` 引用 `_DateRange` | 同上 | `dtStart`, `dtEnd` | 按雪花 `Id` 区间过滤（`应用历史.cs:224`） | `_DateRange` 控件定义不在本仓库；字段名来自 `AppHistoryController.Search`（`68-69`） |
| AH-07 | 带 `appId` 浏览 | URL 或页签 | GET `/Registry/AppHistory` | `appId >= 0` | `SearchData` 设 `PageSetting.OrderByKey = true`（`AppHistoryController.cs:48-49`）；`Search` 过滤 `AppId`（`应用历史.cs:219`） | `appId < 0` 不按应用过滤 |
| AH-08 | 带 `nodeId` 浏览 | URL | 同上 | `nodeId >= 0` | `Search` 过滤 `NodeId`（`应用历史.cs:223`） | `nodeId < 0` 不按节点过滤；搜索区无 nodeId 控件 |
| AH-09 | 点击「客户端」列 | 列表列链接 | GET `/Registry/AppHistory` | `appId`, `client` | 同 AH-02 | 同 AH-02 |
| AH-10 | 点击「操作」列 | 列表列链接 | GET `/Registry/AppHistory` | `appId`, `action` | 同 AH-04 过滤效果 | 同 AH-04 |
| AH-11 | 点击「应用」列 | 列表列链接 | GET `/Registry/App` | `Id={AppId}` | 在 `_frame` 打开应用页（`AppHistoryController.cs:31-32`） | 请求带 `appId>0` 时列表字段移除 `AppName`，列不显示（`WebEntityController.cs:46-47`） |
| AH-12 | 点击「追踪」列 | 列表列链接 | 由 `TraceUrl()` 决定 | `TraceId` | 跳转追踪详情（行为由 Cube 扩展实现） | `TraceId` 为空时是否可点：未在源码确认；控制器内自定义 TraceId Url 已注释（`AppHistoryController.cs:21-26`） |
| AH-13 | 标准 Cube 列表分页 | 列表底部分页 | GET `/Registry/AppHistory` | Cube `Pager` | `Search`/`SearchData` 返回当前页数据 | 无额外控制器钩子 |
| AH-14 | 标准 Cube CRUD（若 UI 暴露） | 默认工具栏/行按钮 | Insert/Update/Delete 等 Cube 标准路径 | 实体字段 | 实体 `InsertOnly = true`（`Stardust.Data/Entity/应用历史.Biz.cs:21`）；`Valid` 截断 `Remark`、空 `TraceId` 填当前 Span（`应用历史.Biz.cs:41-47`） | 控制器未重写 `OnInsert`/`OnUpdate`/`Valid`；新增/编辑/删除按钮是否展示：未在源码确认 |

## 4. 列表

### 搜索控件（以 cshtml 为准）

视图目录无 `Index.cshtml`，仅 `Stardust.Web/Areas/Registry/Views/AppHistory/_List_Search.cshtml`：

| 控件 label | 参数名 | 类型 | 依据 |
|------------|--------|------|------|
| 操作 | `action` | 下拉，`AppHistory.FindAllAction()`，首项「全部」 | `_List_Search.cshtml:16-17` |
| 状态 | `success` | 下拉，`1`=成功、`0`=失败，首项「全部」 | `_List_Search.cshtml:11-13`, `19-21` |
| 时间范围 | `dtStart` / `dtEnd` | `@await Html.PartialAsync("_DateRange")` | `_List_Search.cshtml:23` + `AppHistoryController.cs:68-69` |

未在 `_List_Search.cshtml` 出现的 `Search` 参数：`appId`、`nodeId`、`client`、`action`（链入）、`Q`（`AppHistoryController.cs:72` 参与 `SearchWhereByKeys`；`AppHistory` 实体未在本仓库定义 `SearchWhereByKeys`，匹配字段：未在源码确认）。

### 列

静态配置（`AppHistoryController` 静态构造，`16-42`）：

- 移除列：`Id`、`Version`（`18`）
- 在 `TraceId` 后插入列表字段 `Remark`（`19`）
- 链接列：`AppName` → 应用；`Client`、`Action` → 本页带参；`TraceId` → `ListFields.TraceUrl()`（`27`）

实体字段显示名（无单独列配置时，Cube 默认列来源，`Stardust.Data/Entity/应用历史.cs`）：

| 字段 | 显示名 | 列表说明 |
|------|--------|----------|
| AppName | 应用 | Map；`appId>0` 时从列表字段移除（`WebEntityController.cs:47`） |
| Client | 客户端 | 链接列 |
| NodeName | 节点 | Map（`应用历史.cs:187`）；`nodeId>0` 时移除（`WebEntityController.cs:58-59`） |
| Action | 操作 | 链接列 |
| Success | 成功 | 布尔 |
| TraceId | 追踪 | TraceUrl |
| Remark | 内容 | 位于 TraceId 之后 |
| Creator | 创建者 | 扩展分类 |
| CreateTime | 创建时间 | 扩展分类 |
| CreateIP | 创建地址 | 扩展分类 |

`AppId`、`NodeId` 是否在 MVC 列表中显示为数字列：未在源码确认（控制器未 `RemoveField` 二者）。

### 行操作

无 `_List_Toolbar_Custom.cshtml`、无自定义行按钮视图。标准 Cube 行操作（查看/编辑/删除）：未在源码确认是否因 `InsertOnly` 隐藏。

### 工具栏

无独立 `_List_Toolbar_Custom.cshtml`。

### 图表

无。

## 5. 表单与副作用

- 无 `_Form_*.cshtml` 自定义表单；若走 Cube 默认表单，字段以实体为准（`应用历史.cs` 各 `[DisplayName]`）。
- 表级 `InsertOnly = true`（`应用历史.Biz.cs:21`）：数据层偏只增。
- 保存时实体 `Valid`：`Remark` 超长截断；`TraceId` 为空则取 `DefaultSpan.Current?.TraceId`（`应用历史.Biz.cs:41-47`）。
- 控制器无 `OnInsert` / `OnUpdate` 连带写表逻辑。

## 6. 接口一览

无 `public` 自定义 Action；仅重写 `SearchData`、`Search`（`AppHistoryController.cs:46-74`）。

| 类型 | 说明 |
|------|------|
| 列表数据 | GET `/Registry/AppHistory`（Index）→ `SearchData` → `Search` → `AppHistory.Search(...)` |
| Cube 标准 | GetPage / Get / Insert / Update / Delete 等由 `RegistryEntityController` / `EntityController` 提供，本控制器无额外权限或返回体重写 |

## 7. WebApi 差异

| 项 | MVC | WebApi |
|----|-----|--------|
| `Search` / `SearchData` | `AppHistoryController.cs:46-74` | 同逻辑 `Stardust.WebApi/Areas/Registry/Controllers/AppHistoryController.cs:45-73` |
| `ListFields` 链接（AppName/Client/Action） | 已配置 Url | 相同配置（WebApi 文件 `28-42`） |
| `ListFields.TraceUrl()` | Cube 扩展，配置 TraceId 跳转 Url | `WebApiCompatExtensions.TraceUrl` 仅 `GetField("TraceId")`，不写入跳转 Url（`Stardust.WebApi/Compatibility/WebApiCompatExtensions.cs:15-18`） |

自定义 Action：MVC 与 WebApi 均无 → **无缺失的自定义 Action**。  
行为差异：**TraceId 列追踪链接**在 WebApi 字段元数据中无 Url，需新前端自建（与 MVC `TraceUrl()` 不对等）。

### 2026-11-04 WebApi 补齐记录

- 对照结论：`SearchData`（`appId>=0` → `OrderByKey`）、`Search`、ListFields 链接列与 MVC 逐行一致，本轮无代码改动。
- `ListFields.LocalizedTraceUrl()`（MVC `AppHistoryController.cs:27`）vs WebApi `TraceUrl()` shim：**不补**——追踪链接属视图辅助，前端自建 `/trace/:traceId` 页。
- 本轮新增/修改 Action 路由：无。

## 8. 新前端必须保留

- [ ] 应用 `_App_Nav`「历史」页签：`/Registry/AppHistory?appId=`
- [ ] AppOnline 列表「历史」列：`appId` + `client`
- [ ] 搜索：操作下拉（`FindAllAction` 语义）、状态下拉（成功/失败）、日期范围 `dtStart`/`dtEnd`
- [ ] URL 过滤：`appId`、`nodeId`、`client`、`action`（与 `AppHistory.Search` 一致）
- [ ] `appId >= 0` 时列表按主键排序（`OrderByKey`）
- [ ] 列表列：应用（链到 App，且 `appId>0` 时隐藏应用列）、客户端、节点、操作、成功、追踪、内容、创建者、创建时间、创建地址；隐藏 `Id`、`Version`
- [ ] 列链接：应用 → `/Registry/App?Id=`；客户端/操作 → 本页带参
- [ ] 追踪列：MVC `TraceUrl()` 同等跳转（WebApi 需自建 Url）
- [ ] 实体只增与 `Valid` 副作用（Remark 截断、TraceId 默认）

## 9. 证据

- `Stardust.Web/Areas/Registry/Controllers/AppHistoryController.cs`
- `Stardust.Web/Areas/Registry/Views/AppHistory/_List_Search.cshtml`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Stardust.Web/Areas/WebEntityController.cs`
- `Stardust.Web/Areas/Registry/Controllers/AppOnlineController.cs`
- `Stardust.Data/Entity/应用历史.cs`
- `Stardust.Data/Entity/应用历史.Biz.cs`
- `Stardust.WebApi/Areas/Registry/Controllers/AppHistoryController.cs`
- `Stardust.WebApi/Compatibility/WebApiCompatExtensions.cs`
