# 应用在线（Registry/AppOnline）

> 块：应用注册  
> MVC：`Stardust.Web/Areas/Registry/Controllers/AppOnlineController.cs`  
> WebApi：`Stardust.WebApi/Areas/Registry/Controllers/AppOnlineController.cs`  
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(95)]`（`AppOnlineController.cs:16`，未写 `false`，按 Cube 惯例进 Registry 区域菜单；菜单显示名称为实体描述「应用在线」，见 `Stardust.Data/Entity/应用在线.cs:19`）。

应用在线列表展示各应用当前在线的部署实例（客户端会话），可按项目、应用、节点、类别与更新时间筛选。运维可在列表上跳转到应用详情、节点、性能采样与历史记录，并对选中实例远程执行命令或触发释放内存。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Registry/AppOnline` | Cube 默认 Index；控制器无自定义 Index |
| 列表（带项目） | `/Registry/AppOnline?projectId={projectId}` | `AppOnlineController.cs:74`、`Stardust.Web/Views/Shared/_Project_Nav.cshtml:21` |
| 列表（带应用） | `/Registry/AppOnline?appId={appId}` | `AppOnlineController.cs:72`、`_App_Nav.cshtml:45` |
| 列表（带节点） | `/Registry/AppOnline?nodeId={nodeId}` | `AppOnlineController.cs:73`、`_Node_Nav.cshtml:28` |
| 释放内存 | `/Registry/AppOnline/FreeMemory` | `_List_Toolbar_Batch.cshtml:9` |
| 执行命令 | `/Registry/AppOnline/Execute` | `_List_Toolbar_Batch.cshtml:18` |

视图目录无 `Index.cshtml`，列表 UI 为 Cube 默认列表，自定义片段仅 `_List_Search.cshtml`、`_List_Toolbar_Batch.cshtml`。

### 谁链进来

| 页签文案 | 条件 | URL | 文件:行号 |
|----------|------|-----|-----------|
| 实例 | 应用导航，`appId > 0` | `/Registry/AppOnline?appId=` + appId | `Stardust.Web/Views/Shared/_App_Nav.cshtml:45` |
| 应用在线 | 节点导航，`nodeId > 0` 且节点 `ProductCode == "StarAgent"` | `/Registry/AppOnline?nodeId=` + nodeId | `Stardust.Web/Views/Shared/_Node_Nav.cshtml:26-28` |
| 应用在线 | 项目导航，`projectId > 0` | `/Registry/AppOnline?projectId=` + projectId | `Stardust.Web/Views/Shared/_Project_Nav.cshtml:21` |
| Registry 菜单 | `[Menu(95)]` | `/Registry/AppOnline` | `AppOnlineController.cs:16` |

### 本页链出去

| 列/按钮文案 | 目标 URL | 打开方式 | 文件:行号 |
|-------------|----------|----------|-----------|
| `{AppName}`（应用名列） | `/Registry/App/Detail?id={AppId}` | 新窗口 `_blank` | `AppOnlineController.cs:26-29` |
| `{NodeName}`（节点列，表头「节点」） | `/Nodes/Node?Id={NodeId}` | 新窗口 `_blank` | `AppOnlineController.cs:31-36` |
| 性能 | `/Registry/AppMeter?appId={AppId}&clientId={Client}` | 未在源码确认 | `AppOnlineController.cs:39-42` |
| 历史 | `/Registry/AppHistory?appId={AppId}&client={Client}` | 未在源码确认 | `AppOnlineController.cs:44-47` |
| 追踪（TraceId 列，`ListFields.TraceUrl()`） | 未在源码确认（Cube `TraceUrl` 扩展不在本仓库） | 未在源码确认 | `AppOnlineController.cs:55` |

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| F01 | 打开应用在线列表 | Registry 菜单 `[Menu(95)]` | GET `/Registry/AppOnline` | 分页参数（Cube 默认） | 展示在线实例列表 | 未在源码确认鉴权失败表现 |
| F02 | 从应用页签「实例」进入并限定应用 | `_App_Nav.cshtml:45` | GET `/Registry/AppOnline?appId={appId}` | `appId` | `Search` 按应用过滤（`AppOnlineController.cs:72-80`） | `appId < 0` 时不加应用条件（`应用在线.Biz.cs:247`） |
| F03 | 从项目页签「应用在线」进入并限定项目 | `_Project_Nav.cshtml:21` | GET `/Registry/AppOnline?projectId={projectId}` | `projectId` | `Search` 按项目过滤（`AppOnlineController.cs:74-80`） | `projectId < 0` 时不加项目条件（`应用在线.Biz.cs:246`） |
| F04 | 从节点页签「应用在线」进入并限定节点 | `_Node_Nav.cshtml:28` | GET `/Registry/AppOnline?nodeId={nodeId}` | `nodeId` | `Search` 按节点过滤（`AppOnlineController.cs:73-80`） | 页签仅在 `ProductCode == "StarAgent"` 出现（`_Node_Nav.cshtml:26-28`）；`nodeId < 0` 时不加节点条件（`应用在线.Biz.cs:248`） |
| F05 | 按类别筛选 | 搜索区下拉「类别：」 | GET `/Registry/AppOnline`（列表刷新） | `category`（空为「全部」） | 非空时 `Category == category`（`应用在线.Biz.cs:249`） | 控件：`AppOnline/Views/AppOnline/_List_Search.cshtml:12-13` |
| F06 | 按更新时间范围筛选 | 搜索区 `@await Html.PartialAsync("_DateRange")` | GET `/Registry/AppOnline` | `dtStart`、`dtEnd` | `UpdateTime` 落在区间内（`AppOnlineController.cs:77-78`、`应用在线.Biz.cs:250`） | `_DateRange` 片段 cshtml 不在本仓库，具体控件 DOM：未在源码确认；参数名由控制器 `Search` 确认 |
| F07 | 浏览分页列表 | Cube 默认分页 | GET `/Registry/AppOnline` | 分页 | 返回当前页 `AppOnline.Search(...)` 结果 | 标准 Cube 行为 |
| F08 | 点击应用名进入应用详情 | 列表列 `{AppName}` | GET `/Registry/App/Detail?id={AppId}` | `AppId` | 新窗口打开应用详情 | 链接配置 `AppOnlineController.cs:26-29` |
| F09 | 点击节点名进入节点页 | 列表列 `{NodeName}` | GET `/Nodes/Node?Id={NodeId}` | `NodeId` | 新窗口打开节点 | 链接配置 `AppOnlineController.cs:31-36` |
| F10 | 打开实例性能页 | 列表列「性能」 | GET `/Registry/AppMeter?appId={AppId}&clientId={Client}` | `AppId`、`Client` | 跳转性能采样列表 | `AppOnlineController.cs:39-42` |
| F11 | 打开实例历史页 | 列表列「历史」 | GET `/Registry/AppHistory?appId={AppId}&client={Client}` | `AppId`、`Client` | 跳转应用历史列表 | `AppOnlineController.cs:44-47` |
| F12 | 打开追踪（TraceId 列） | 列表 TraceId 链接列 | 未在源码确认 | `TraceId` | MVC 由 `ListFields.TraceUrl()` 配置（`AppOnlineController.cs:55`） | URL 模板不在本仓库 |
| F13 | 勾选一行或多行 | Cube 列表复选框 | — | `keys`（选中主键） | 供批量按钮提交 | 批量区渲染条件 `PageSetting.EnableSelect`（`_List_Toolbar_Batch.cshtml:7`）；本控制器未赋值 `EnableSelect`，默认是否开启：未在源码确认 |
| F14 | 释放内存 | 批量按钮「释放内存」 | 未在源码确认 HTTP 动词；路径 `/Registry/AppOnline/FreeMemory` | `keys`（`data-fields="keys"`，`_List_Toolbar_Batch.cshtml:9`） | 对每个选中在线记录向应用下发命令 `app/freeMemory`（超时 300s，重试 5，`AppOnlineController.cs:125`）；汇总下发/响应/超时与各应用返回数据后 `JsonRefresh(msg)`（`AppOnlineController.cs:131-141`） | 需 `[EntityAuthorize((PermissionFlags)32)]`（`AppOnlineController.cs:116`）；按钮初始 `disabled`（`_List_Toolbar_Batch.cshtml:9`）；无关联 `App` 的选中行跳过（`AppOnlineController.cs:122-126`） |
| F15 | 执行命令 | 批量按钮「执行命令」 | 未在源码确认 HTTP 动词；路径 `/Registry/AppOnline/Execute` | `keys`、`command`、`argument`（`_List_Toolbar_Batch.cshtml:14-19`） | 对每个选中在线记录调用 `SendAppCommandAsync(appName, client, command, argument, ...)`（`AppOnlineController.cs:96`）；汇总结果后 `JsonRefresh(msg)`（`AppOnlineController.cs:102-112`） | 需 `[EntityAuthorize((PermissionFlags)16)]`（`AppOnlineController.cs:84`）；`keys` 为空抛 `ArgumentNullException`（`AppOnlineController.cs:87`）；`command` 为空抛 `ArgumentNullException`（`AppOnlineController.cs:88`）；无关联 `App` 的选中行跳过（`AppOnlineController.cs:93-97`） |
| F16 | 标准列表 CRUD（无独立表单视图） | Cube 默认 | GetPage / Get / Delete 等 | — | `Search` 重写过滤逻辑（`AppOnlineController.cs:70-80`）；`OnActionExecuting` 设置 `PageSetting.EnableAdd = false` 禁用新增（`AppOnlineController.cs:60-65`） | 无 `_Form_*.cshtml`；编辑/删除/查看详情是否仍可用：未在源码确认 |

说明：`Search` 还读取 `p["Q"]` 关键字（`AppOnlineController.cs:80`，匹配名称/客户端/版本/进程名，`应用在线.Biz.cs:251`），但 `_List_Search.cshtml` 未画出关键字控件，是否另有 Cube 默认搜索框：未在源码确认。

## 4. 列表

### 搜索控件（以 cshtml 为准）

| 控件 | 字段名 | 说明 | 文件:行号 |
|------|--------|------|-----------|
| 下拉「类别：」 | `category` | 选项 `App.FindAllCategory()`，首项「全部」 | `Stardust.Web/Areas/Registry/Views/AppOnline/_List_Search.cshtml:12-13` |
| 日期范围片段 | 未在源码确认控件 id | 引用共享 Partial `_DateRange`；对应查询参数 `dtStart`、`dtEnd` 见 `AppOnlineController.cs:77-78` | `_List_Search.cshtml:16` |

URL 查询参数（非搜索区控件，由导航或链接带入）：`appId`、`nodeId`、`projectId`（`AppOnlineController.cs:72-74`）。

### 列

**显式从列表移除**（不展示）：`ProjectName`、`ProcessName`、`MachineName`、`UserName`、`Token`（`AppOnlineController.cs:23`）。

**显式增加或改写的列**

| 列名/表头 | 字段 | 展示与链接 | 文件:行号 |
|-----------|------|------------|-----------|
| `{AppName}` | AppName | 链到 `/Registry/App/Detail?id={AppId}`，新窗口 | `AppOnlineController.cs:26-29` |
| 节点 | NodeName | 链到 `/Nodes/Node?Id={NodeId}`，新窗口 | `AppOnlineController.cs:31-36` |
| 性能 | Meter（虚拟，源字段 LongLink） | 链到 `/Registry/AppMeter?appId={AppId}&clientId={Client}` | `AppOnlineController.cs:39-42` |
| 历史 | History（虚拟，源字段 LongLink） | 链到 `/Registry/AppHistory?appId={AppId}&client={Client}` | `AppOnlineController.cs:44-47` |
| 追踪 | TraceId | `ListFields.TraceUrl()` | `AppOnlineController.cs:55` |

**实体其余字段（未在 `RemoveField` 中移除，默认参与 Cube 列表元数据）**

编号（Id）、项目（ProjectId）、类别（Category）、应用（AppId）、名称（Name）、节点（NodeId）、客户端（Client）、作用域（Scope）、版本（Version）、编译时间（Compile）、心跳（PingCount）、雪花标识（WorkerId）、长连接（LongLink）、进程（ProcessId）、命令行（CommandLine）、机器标识（Uuid）、网卡地址（Macs）、进程时间（StartTime）、本地IP（IP）、监听端口（Listens）、创建者（Creator）、创建时间（CreateTime）、创建地址（CreateIP）、更新时间（UpdateTime）、更新地址（UpdateIP）——字段中文名见 `Stardust.Data/Entity/应用在线.cs` 各 `[DisplayName]`。

列在页面上的**完整顺序**与是否隐藏 AppId/ProjectId/NodeId 等 ID 列：依赖 Cube GetPage 下发，本页无 `Index.cshtml`，**未在源码确认**。

### 行操作

无 `_List_Toolbar_Custom.cshtml` 或行内自定义按钮；除链接列外是否有 Cube 默认「编辑/删除」：未在源码确认。

### 工具栏

| 控件 | 说明 | 文件:行号 |
|------|------|-----------|
| 释放内存 | `data-action="action"`，`data-url` → `FreeMemory`，`data-fields="keys"`，默认 disabled | `_List_Toolbar_Batch.cshtml:9-11` |
| 命令 | 文本框 `command` | `_List_Toolbar_Batch.cshtml:13-14` |
| 参数 | 文本框 `argument` | `_List_Toolbar_Batch.cshtml:15-16` |
| 执行命令 | `data-url` → `Execute`，`data-fields="keys,command,argument"` | `_List_Toolbar_Batch.cshtml:18-20` |

整块批量工具栏包在 `@if (set.EnableSelect)` 内（`_List_Toolbar_Batch.cshtml:7-21`）。

### 图表

无。

## 5. 表单与副作用

无 `_Form_*.cshtml` 或 `OnInsert` / `OnUpdate` / `Valid` 重写。

`OnActionExecuting` 仅设置 `PageSetting.EnableAdd = false`（`AppOnlineController.cs:64`），禁止从本页新建在线记录。

`Execute` / `FreeMemory` 通过 `StarFactory.SendAppCommandAsync` 向客户端下发远程命令，不直接改 `AppOnline` 表结构；命令结果仅体现在 `JsonRefresh` 消息文本（`AppOnlineController.cs:104-110`、`133-139`）。

实体层 `AppOnline.Valid` 含编译时间补全、TraceId 默认、字段截断等（`应用在线.Biz.cs:39-63`），与本 MVC 列表页无直接保存入口的关联：未在源码确认用户是否可从本页触发。

## 6. 接口一览

| 接口 | 说明 | 权限 | 返回 |
|------|------|------|------|
| 标准 Cube 列表 | Index / GetPage / GetList 等 | 未在源码确认 | 分页 JSON + 列表元数据 |
| `Execute` | 批量下发应用命令 | `[EntityAuthorize((PermissionFlags)16)]`（`AppOnlineController.cs:84`） | `JsonRefresh(msg)`（`AppOnlineController.cs:112`） |
| `FreeMemory` | 批量下发 `app/freeMemory` | `[EntityAuthorize((PermissionFlags)32)]`（`AppOnlineController.cs:116`） | `JsonRefresh(msg)`（`AppOnlineController.cs:141`） |

`PermissionFlags` 16/32 在本仓库中的枚举名：未在源码确认。

## 7. WebApi 差异

| 项 | MVC | WebApi |
|----|-----|--------|
| `Execute` | 有（`Stardust.Web/.../AppOnlineController.cs:83-113`） | 有（`Stardust.WebApi/.../AppOnlineController.cs:74-104`） |
| `FreeMemory` | 有（`AppOnlineController.cs:115-142`） | 有（`Stardust.WebApi/.../AppOnlineController.cs:106-133`） |
| `Search` | 有（`AppOnlineController.cs:70-80`） | 有（`Stardust.WebApi/.../AppOnlineController.cs:61-72`） |
| 禁用新增 | `OnActionExecuting` → `EnableAdd = false`（`AppOnlineController.cs:60-65`） | **无** `OnActionExecuting` 钩子 |
| `ListFields.TraceUrl()` | Cube 完整扩展 | 降级 shim，仅 `GetField("TraceId")`（`Stardust.WebApi/Compatibility/WebApiCompatExtensions.cs:15-18`），追踪列跳转 URL 与 MVC 可能不一致 |

**自定义 Action 在 WebApi 均有同名实现**；差异为 MVC 独有禁用新增与 TraceUrl 行为。

### 2026-11-04 WebApi 补齐记录

- 已补（对齐 MVC 上游 9d117ab1「应用在线列表增加在线状态并跳过离线会话」，该改动晚于本页盘点）：
  - 新增列表虚拟列 `OnlineState`（`AddListField` 锚在 `PingCount` 前；`GetValue` 按心跳输出 在线/离线，`GetClass` text-success/text-muted），经 `/meta` 列表字段与 `Index` 行内计算值下发。
  - 新增私有静态 `IsOnline(AppOnline)`：按 `StarServerSetting.Current.SessionTimeout`（兜底 600 秒）判定心跳活跃，对齐 MVC 同名方法（MVC `AppOnlineController.cs:175-183`）。
  - `Execute` / `FreeMemory`：离线会话跳过（`skipped++`），消息追加「，跳过离线N个」（对齐 MVC `:106-111`、`:144-149`）。
  - 新增 `OnActionExecuting` → `PageSetting.EnableAdd = false`（对齐 MVC `:69-74`）。
  - `Snapshot`（BE-1 增量 API）在线判定改走 `IsOnline`（原兜底 60 秒与 MVC 600 秒不一致，已统一）。
- **不补**：`ListFields.LocalizedTraceUrl()` vs WebApi `TraceUrl()` shim——追踪链接属视图辅助，前端自建 `/trace/:traceId` 页。
- BE-1（2026-11-03）已补的 `Snapshot`/`Execute`/`FreeMemory` 主体本轮仅对照增强，未重复实现。
- 本轮新增/修改 Action 路由：无新增路由；`Index`（GET `/api/Registry/AppOnline`，行内含 `OnlineState` 计算值）、`Execute`（keys/command/argument）、`FreeMemory`（keys）行为对齐 MVC；`Snapshot?appId=`（GET `/api/Registry/AppOnline/Snapshot`）在线口径统一。

## 8. 新前端必须保留

- [ ] Registry 菜单 `[Menu(95)]` 进入 `/Registry/AppOnline`
- [ ] 应用导航页签「实例」→ `?appId=`
- [ ] 项目导航页签「应用在线」→ `?projectId=`
- [ ] 节点导航（StarAgent）页签「应用在线」→ `?nodeId=`
- [ ] 搜索：类别下拉（`App.FindAllCategory()` 语义）
- [ ] 搜索：更新时间范围 `dtStart` / `dtEnd`
- [ ] 列表列：移除 ProjectName、ProcessName、MachineName、UserName、Token
- [ ] 链接列：应用名 → `/Registry/App/Detail?id={AppId}`（新窗口）
- [ ] 链接列：节点 → `/Nodes/Node?Id={NodeId}`（新窗口）
- [ ] 链接列：性能 → `/Registry/AppMeter?appId={AppId}&clientId={Client}`
- [ ] 链接列：历史 → `/Registry/AppHistory?appId={AppId}&client={Client}`
- [ ] 链接列：TraceId 追踪（与 MVC `TraceUrl` 行为对齐）
- [ ] 禁止新增（等价 `EnableAdd = false`）
- [ ] 行多选 + 批量「释放内存」（PermissionFlags 32）
- [ ] 命令/参数输入 + 批量「执行命令」（PermissionFlags 16）
- [ ] 远程命令结果汇总提示（下发数、响应数、超时、各应用返回文本）

## 9. 证据

- `Stardust.Web/Areas/Registry/Controllers/AppOnlineController.cs`
- `Stardust.WebApi/Areas/Registry/Controllers/AppOnlineController.cs`
- `Stardust.Web/Areas/Registry/Views/AppOnline/_List_Search.cshtml`
- `Stardust.Web/Areas/Registry/Views/AppOnline/_List_Toolbar_Batch.cshtml`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Stardust.Data/Entity/应用在线.cs`
- `Stardust.Data/Entity/应用在线.Biz.cs`
- `Stardust.WebApi/Compatibility/WebApiCompatExtensions.cs`
- `Stardust.Web/Areas/Registry/RegistryArea.cs`
