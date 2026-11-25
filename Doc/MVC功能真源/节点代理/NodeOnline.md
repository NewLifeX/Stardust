# 节点在线（Nodes/NodeOnline）

> 块：节点代理  
> MVC：`Stardust.Web/Areas/Nodes/Controllers/NodeOnlineController.cs`  
> WebApi：`Stardust.WebApi/Areas/Nodes/Controllers/NodeOnlineController.cs`  
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(80)]`（`NodeOnlineController.cs:19`，未写 `false`，按 Cube 惯例进 Nodes 区域菜单；菜单显示名称为实体描述「节点在线」，见 `Stardust.Data/Nodes/节点在线.cs:19`）。

节点在线列表展示各节点当前 WebSocket 长连接会话及实时性能指标（内存、磁盘、CPU、网络质量等）。运维可按项目、节点、地区、类别与创建时间筛选，跳转到节点详情，并对选中会话批量下发检查更新、对时、重启服务、重启系统或自定义命令。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Nodes/NodeOnline` | Cube 默认 Index；控制器无自定义 Index |
| 列表（带项目） | `/Nodes/NodeOnline?projectId={projectId}` | `NodeOnlineController.cs:66`、`Stardust.Web/Views/Shared/_Project_Nav.cshtml:18` |
| 列表（带节点） | `/Nodes/NodeOnline?nodeId={nodeId}` | `NodeOnlineController.cs:61`、`_Node_Nav.cshtml:20` |
| 截屏/抓日志（Trace） | `/Nodes/NodeOnline/Trace?id={id}` | `NodeOnlineController.cs:77-89`；`id` 为 **Node 主键**（`Node.FindByID(id)`，`NodeOnlineController.cs:79`） |
| 检查更新 | `/Nodes/NodeOnline/CheckUpgrade` | `_List_Toolbar_Batch.cshtml:9` |
| 同步时间 | `/Nodes/NodeOnline/SyncTime` | `_List_Toolbar_Batch.cshtml:12` |
| 重启服务 | `/Nodes/NodeOnline/Restart` | `_List_Toolbar_Batch.cshtml:15` |
| 重启系统 | `/Nodes/NodeOnline/Reboot` | `_List_Toolbar_Batch.cshtml:18` |
| 执行命令 | `/Nodes/NodeOnline/Execute` | `_List_Toolbar_Batch.cshtml:27` |
| 升级到版本 | `/Nodes/NodeOnline/UpgradeTo` | `NodeOnlineController.cs:121-178`；视图目录无按钮 |

视图目录无 `Index.cshtml`，列表 UI 为 Cube 默认列表，自定义片段为 `_List_Search.cshtml`、`_List_Toolbar_Batch.cshtml`。

### 谁链进来

| 页签/入口文案 | 条件 | URL | 文件:行号 |
|---------------|------|-----|-----------|
| 在线 | 节点导航，`nodeId > 0` | `/Nodes/NodeOnline?nodeId=` + nodeId | `Stardust.Web/Views/Shared/_Node_Nav.cshtml:20` |
| 节点在线 | 项目导航，`projectId > 0` | `/Nodes/NodeOnline?projectId=` + projectId | `Stardust.Web/Views/Shared/_Project_Nav.cshtml:18` |
| Nodes 菜单 | `[Menu(80)]` | `/Nodes/NodeOnline` | `NodeOnlineController.cs:19` |
| 工作台 KPI「在线节点」 | 点击 KPI 卡片 | `/Nodes/NodeOnline` | `Stardust.Web/Widgets/OnlineNodeWidget.cs:20` |

`_App_Nav.cshtml` 中无 `NodeOnline` 链接（已检索，无匹配）。

节点导航在 `nodeId > 0` 时会把当前请求的 `dtStart` / `dtEnd` 追加到各页签 URL（`_Node_Nav.cshtml:47-48`、`60-61`）。

### 本页链出去

| 列/按钮文案 | 目标 URL | 打开方式 | 文件:行号 |
|-------------|----------|----------|-----------|
| `{Name}`（名称列，展示节点名） | `/Nodes/Node/Detail?Id={NodeID}` | 新窗口 `_blank` | `NodeOnlineController.cs:37-41` |
| 追踪（TraceId 列，`ListFields.TraceUrl()`） | 未在源码确认（Cube `TraceUrl` 扩展不在本仓库） | 未在源码确认 | `NodeOnlineController.cs:44` |

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| NO-01 | 打开节点在线列表 | Nodes 菜单 `[Menu(80)]` | GET `/Nodes/NodeOnline` | 分页参数（Cube 默认） | 展示在线会话列表 | 未在源码确认鉴权失败表现 |
| NO-02 | 从工作台 KPI 进入 | `OnlineNodeWidget` 的 `Url` | GET `/Nodes/NodeOnline` | — | 打开全量在线列表 | `OnlineNodeWidget.cs:20` |
| NO-03 | 从项目页签「节点在线」进入并限定项目 | `_Project_Nav.cshtml:18` | GET `/Nodes/NodeOnline?projectId={projectId}` | `projectId` | `Search` 按项目过滤（`NodeOnlineController.cs:66-74`） | `projectId < 0` 时不加项目条件（`节点在线.Biz.cs:161`） |
| NO-04 | 从节点页签「在线」进入并限定节点 | `_Node_Nav.cshtml:20` | GET `/Nodes/NodeOnline?nodeId={nodeId}` | `nodeId` | `Search` 按节点过滤（`NodeOnlineController.cs:61-74`） | `nodeId < 0` 时不加节点条件（`节点在线.Biz.cs:162`） |
| NO-05 | 按类别筛选 | 搜索区下拉「类别：」 | GET `/Nodes/NodeOnline`（列表刷新） | `category`（空为「全部」） | 非空时 `Category == category`（`节点在线.Biz.cs:165`） | 控件：`_List_Search.cshtml:10-11` |
| NO-06 | 按省/市地区筛选 | 搜索区 `@await Html.PartialAsync("_Area2", "")` | GET `/Nodes/NodeOnline` | `areaId`（`Search` 按 `/` 拆成 `provinceId`、`cityId`，`NodeOnlineController.cs:62-64`） | 省/市 ID ≥ 0 时分别过滤（`节点在线.Biz.cs:163-164`） | `_Area2` 片段 cshtml 不在本仓库，具体控件 DOM：未在源码确认；引用：`_List_Search.cshtml:13` |
| NO-07 | 按创建时间范围筛选 | 未在 `_List_Search.cshtml` 画出独立控件 | GET `/Nodes/NodeOnline` | `dtStart`、`dtEnd` | `CreateTime` 落在区间内（`NodeOnlineController.cs:68-69`、`节点在线.Biz.cs:167`） | 是否由 Cube 默认日期控件或 `_Area2` 提供：未在源码确认 |
| NO-08 | 关键字搜索 | 未在 `_List_Search.cshtml` 画出 | GET `/Nodes/NodeOnline` | `Q` | 匹配名称、Data、SessionID（`NodeOnlineController.cs:74`、`节点在线.Biz.cs:169`） | 是否另有 Cube 默认搜索框：未在源码确认 |
| NO-09 | 浏览分页列表 | Cube 默认分页 | GET `/Nodes/NodeOnline` | 分页 | 返回 `NodeOnline.Search(...)` 结果；`p.RetrieveState = true`（`NodeOnlineController.cs:72`） | 标准 Cube 行为 |
| NO-10 | 点击名称进入节点详情 | 列表列 `{Name}` | GET `/Nodes/Node/Detail?Id={NodeID}` | `NodeID` | 新窗口打开节点详情 | `NodeOnlineController.cs:37-41` |
| NO-11 | 打开追踪（TraceId 列） | 列表 TraceId 链接列 | 未在源码确认 | `TraceId` | MVC 由 `ListFields.TraceUrl()` 配置（`NodeOnlineController.cs:44`） | URL 模板不在本仓库 |
| NO-12 | 勾选一行或多行 | Cube 列表复选框 | — | `keys`（选中 **NodeOnline 记录主键 ID**） | 供批量按钮提交 | `Search` 内 `PageSetting.EnableSelect = true`（`NodeOnlineController.cs:71`）；批量区包在 `@if (set.EnableSelect)`（`_List_Toolbar_Batch.cshtml:7`） |
| NO-13 | 检查更新 | 批量按钮「检查更新」 | 未在源码确认 HTTP 动词；路径 `/Nodes/NodeOnline/CheckUpgrade` | `keys`（`data-fields="keys"`，`_List_Toolbar_Batch.cshtml:9`） | 对每个选中在线记录向节点下发 `node/upgrade`，参数 `null`，超时 **600** 秒，重试 **3**（`NodeOnlineController.cs:102`）；汇总下发/响应/超时与各节点 `reply.Data` 后 `JsonRefresh(msg)`（`NodeOnlineController.cs:108-118`） | 需 `[EntityAuthorize((PermissionFlags)16)]`（`NodeOnlineController.cs:93`）；按钮初始 `disabled`（`_List_Toolbar_Batch.cshtml:9`）；无关联 `Node` 的选中行跳过（`NodeOnlineController.cs:100-103`） |
| NO-14 | 升级到指定产品版本 | 控制器 Action，视图无按钮 | 未在源码确认 HTTP 动词；路径 `/Nodes/NodeOnline/UpgradeTo` | `keys`、`releaseId`（`NodeOnlineController.cs:123`） | 加载 `ProductRelease`（`NodeOnlineController.cs:127-128`）；对每个选中在线记录 `release.MatchPackage(online.Node)`，无匹配则 `skipCount++`（`NodeOnlineController.cs:137-141`）；有匹配则组装 `UpgradeInfo`（版本、Source、FileHash、FileSize、Preinstall、Executor、Force、Description，`NodeOnlineController.cs:148-158`）JSON 为参数，下发 `node/upgrade`，超时 **600** 秒，重试 **0**（`NodeOnlineController.cs:160`）；全部无匹配时 `JsonRefresh("选中节点均无匹配的包。跳过{skipCount}个")`（`NodeOnlineController.cs:164`）；否则汇总后 `JsonRefresh(msg)`（`NodeOnlineController.cs:166-178`） | `releaseId` 空抛 `ArgumentNullException`（`NodeOnlineController.cs:125`）；版本不存在返回 `JsonRefresh("指定版本不存在！")`（`NodeOnlineController.cs:128`）；需 `[EntityAuthorize((PermissionFlags)16)]`（`NodeOnlineController.cs:122`） |
| NO-15 | 同步时间 | 批量按钮「同步时间」 | 未在源码确认 HTTP 动词；路径 `/Nodes/NodeOnline/SyncTime` | `keys` | 对每个选中在线记录下发 `node/syncTime`，参数 `null`，超时 **600** 秒，重试 **5**（`NodeOnlineController.cs:191`）；汇总后 `JsonRefresh(msg)`（`NodeOnlineController.cs:197-207`） | 需 `[EntityAuthorize((PermissionFlags)16)]`（`NodeOnlineController.cs:182`）；按钮初始 `disabled`（`_List_Toolbar_Batch.cshtml:12`）；无关联 `Node` 跳过 |
| NO-16 | 重启服务 | 批量按钮「重启服务」 | 未在源码确认 HTTP 动词；路径 `/Nodes/NodeOnline/Restart` | `keys` | 对每个选中在线记录下发 `node/restart`，参数 `null`，超时 **600** 秒，重试 **5**（`NodeOnlineController.cs:220`）；**副作用：节点 Agent 服务进程重启**；汇总后 `JsonRefresh(msg)`（`NodeOnlineController.cs:226-236`） | 需 `[EntityAuthorize((PermissionFlags)32)]`（`NodeOnlineController.cs:211`）；按钮初始 `disabled`（`_List_Toolbar_Batch.cshtml:15`） |
| NO-17 | 重启系统 | 批量按钮「重启系统」 | 未在源码确认 HTTP 动词；路径 `/Nodes/NodeOnline/Reboot` | `keys` | 对每个选中在线记录下发 `node/reboot`，参数 `null`，超时 **600** 秒，重试 **5**（`NodeOnlineController.cs:249`）；**副作用：节点操作系统重启**；汇总后 `JsonRefresh(msg)`（`NodeOnlineController.cs:255-265`） | 需 `[EntityAuthorize((PermissionFlags)64)]`（`NodeOnlineController.cs:240`）；按钮初始 `disabled`（`_List_Toolbar_Batch.cshtml:18`） |
| NO-18 | 执行命令 | 批量按钮「执行命令」 | 未在源码确认 HTTP 动词；路径 `/Nodes/NodeOnline/Execute` | `keys`、`command`、`argument`（`_List_Toolbar_Batch.cshtml:22-27`） | 对每个选中在线记录调用 `SendNodeCommandAsync(online.Node.Code, command, argument, 0, 300, 0, ...)`（`NodeOnlineController.cs:281`）；**副作用：由 `command`/`argument` 决定，服务端不校验命令内容**；汇总后 `JsonRefresh(msg)`（`NodeOnlineController.cs:287-297`） | 需 `[EntityAuthorize((PermissionFlags)16)]`（`NodeOnlineController.cs:269`）；`GetRequest("keys") == null` 抛 `ArgumentNullException`（`NodeOnlineController.cs:272`）；`command` 空抛 `ArgumentNullException`（`NodeOnlineController.cs:273`） |
| NO-19 | 截屏并抓日志（Trace） | 未在视图目录 cshtml 发现链入 | GET `/Nodes/NodeOnline/Trace`（未在源码确认动词） | `id`（**Node** 主键，非 NodeOnline.ID） | 若节点存在，依次下发 `截屏`、`抓日志`（`NodeOnlineController.cs:85-86`）；MVC `RedirectToAction("Index")`（`NodeOnlineController.cs:89`） | 节点不存在时不发命令仍重定向；本页 UI 入口：未在源码确认 |
| NO-20 | 标准列表 CRUD | Cube 默认 | GetPage / Get / Insert / Update / Delete | — | `Search` 重写过滤（`NodeOnlineController.cs:59-74`）；`OnActionExecuting` 设置 `PageSetting.EnableAdd = false` 禁用新增（`NodeOnlineController.cs:49-54`） | 无 `_Form_*.cshtml`；编辑/删除/查看详情是否仍可用：未在源码确认 |

`SendNodeCommandAsync` 各参数含义（除 command/argument 外）在本仓库调用点均为：第 4 参 `0`、第 5 参超时秒数、第 6 参重试次数、第 7 参 `HttpContext.RequestAborted`（见 `NodeOnlineController.cs:102`、`160`、`191`、`220`、`249`、`281`）。枚举名与 `PermissionFlags` 16/32/64 在本仓库中的具体权限名：未在源码确认。

## 4. 列表

### 搜索控件（以 cshtml 为准）

| 控件 | 字段名 | 说明 | 文件:行号 |
|------|--------|------|-----------|
| 下拉「类别：」 | `category` | 选项 `Node.FindAllCategory()`，首项「全部」 | `Stardust.Web/Areas/Nodes/Views/NodeOnline/_List_Search.cshtml:10-11` |
| 地区片段 | 未在源码确认控件 id | 引用共享 Partial `_Area2`；对应查询参数 `areaId` → 省/市见 `NodeOnlineController.cs:62-64` | `_List_Search.cshtml:13` |

URL 查询参数（非搜索区控件，由导航或链接带入）：`projectId`、`nodeId`（`NodeOnlineController.cs:61`、`66`）。

### 列

**列表字段白名单**（`ListFields.Clear()` 后仅保留以下列，顺序与静态构造函数一致，`NodeOnlineController.cs:29-35`）：

| 顺序 | 字段名 | 实体显示名（`节点在线.cs`） | 备注 |
|------|--------|------------------------------|------|
| 1 | ID | 编号 | `节点在线.cs:31` |
| 2 | ProjectName | 计算属性，项目名 | `节点在线.cs:684` `ProjectName => Project?.Name` |
| 3 | Name | 名称 | 链到 `/Nodes/Node/Detail?Id={NodeID}`，新窗口（`NodeOnlineController.cs:37-41`） |
| 4 | Category | 分类 | |
| 5 | ProductCode | 产品 | |
| 6 | CityName | 计算属性，城市路径 | `节点在线.Biz.cs:73` |
| 7 | Address | 地址 | |
| 8 | PingCount | 心跳 | |
| 9 | LongLink | 长连接 | |
| 10 | Version | 版本 | |
| 11 | OSKind | 系统种类 | |
| 12 | IP | 本地IP | |
| 13 | AvailableMemory | 可用内存 | |
| 14 | MemoryUsed | 已用内存 | |
| 15 | AvailableFreeSpace | 可用磁盘 | |
| 16 | SpaceUsed | 已用磁盘 | |
| 17 | CpuRate | CPU率 | |
| 18 | ProcessCount | 进程数 | |
| 19 | Signal | 信号 | |
| 20 | Offset | 偏移 | |
| 21 | UplinkSpeed | 上行速度 | |
| 22 | DownlinkSpeed | 下行速度 | |
| 23 | IntranetScore | 内网质量 | |
| 24 | InternetScore | 外网质量 | |
| 25 | TraceId | 追踪 | `ListFields.TraceUrl()`（`NodeOnlineController.cs:44`） |
| 26 | LocalTime | 本地时间 | |
| 27 | CreateTime | 创建时间 | |
| 28 | UpdateTime | 更新时间 | |
| 29 | UpdateIP | 更新地址 | |

注释掉的 `RemoveField` 说明 SessionID、IP 等曾考虑隐藏，当前实现为白名单列且含 IP（`NodeOnlineController.cs:27`）。

### 行操作

无 `_List_Toolbar_Custom.cshtml` 或行内自定义按钮；除链接列外是否有 Cube 默认「编辑/删除」：未在源码确认。

### 工具栏

| 控件 | 说明 | 文件:行号 |
|------|------|-----------|
| 检查更新 | `data-action="action"`，`data-url` → `CheckUpgrade`，`data-fields="keys"`，默认 disabled | `_List_Toolbar_Batch.cshtml:9-11` |
| 同步时间 | 同上 → `SyncTime` | `_List_Toolbar_Batch.cshtml:12-14` |
| 重启服务 | 同上 → `Restart` | `_List_Toolbar_Batch.cshtml:15-17` |
| 重启系统 | 同上 → `Reboot` | `_List_Toolbar_Batch.cshtml:18-20` |
| 命令 | 文本框 `command` | `_List_Toolbar_Batch.cshtml:22-23` |
| 参数 | 文本框 `argument` | `_List_Toolbar_Batch.cshtml:24-25` |
| 执行命令 | `data-url` → `Execute`，`data-fields="keys,command,argument"`（无 disabled） | `_List_Toolbar_Batch.cshtml:27-29` |

整块批量工具栏包在 `@if (set.EnableSelect)` 内（`_List_Toolbar_Batch.cshtml:7-30`）。视图中无「检查更新」以外的升级 UI（无 `UpgradeTo` 按钮）。

### 图表

无。

## 5. 表单与副作用

无 `_Form_*.cshtml` 或 `OnInsert` / `OnUpdate` / `Valid` 重写。

`OnActionExecuting` 仅设置 `PageSetting.EnableAdd = false`（`NodeOnlineController.cs:49-54`），禁止从本页新建在线会话记录。

批量 Action 通过 `StarFactory.SendNodeCommandAsync` 向节点 Agent 下发远程命令，不直接改 `NodeOnline` 表；命令结果仅体现在 `JsonRefresh` 消息文本。`UpgradeTo` 可能触发节点下载并安装指定版本包（由客户端处理 `UpgradeInfo` JSON，`NodeOnlineController.cs:148-160`）。

`Trace` 向节点下发「截屏」「抓日志」，不在服务端持久化命令结果（`NodeOnlineController.cs:85-86`）。

## 6. 接口一览

| 接口 | 说明 | 权限 | 返回 |
|------|------|------|------|
| 标准 Cube 列表 | Index / GetPage / GetList | 未在源码确认 | 分页 JSON + 列表元数据 |
| `Trace` | 对 Node 下发截屏+抓日志 | 未标注 `EntityAuthorize` | MVC：`RedirectToAction("Index")`（`NodeOnlineController.cs:89`） |
| `CheckUpgrade` | 批量检查更新 | `[EntityAuthorize((PermissionFlags)16)]`（`NodeOnlineController.cs:93`） | `JsonRefresh(msg)`（`NodeOnlineController.cs:118`） |
| `UpgradeTo` | 批量升级到指定 ProductRelease | `[EntityAuthorize((PermissionFlags)16)]`（`NodeOnlineController.cs:122`） | `JsonRefresh(msg)` 或错误提示（`NodeOnlineController.cs:128`、`164`、`178`） |
| `SyncTime` | 批量对时 | `[EntityAuthorize((PermissionFlags)16)]`（`NodeOnlineController.cs:182`） | `JsonRefresh(msg)`（`NodeOnlineController.cs:207`） |
| `Restart` | 批量重启 Agent 服务 | `[EntityAuthorize((PermissionFlags)32)]`（`NodeOnlineController.cs:211`） | `JsonRefresh(msg)`（`NodeOnlineController.cs:236`） |
| `Reboot` | 批量重启操作系统 | `[EntityAuthorize((PermissionFlags)64)]`（`NodeOnlineController.cs:240`） | `JsonRefresh(msg)`（`NodeOnlineController.cs:265`） |
| `Execute` | 批量自定义命令 | `[EntityAuthorize((PermissionFlags)16)]`（`NodeOnlineController.cs:269`） | `JsonRefresh(msg)`（`NodeOnlineController.cs:297`） |

## 7. WebApi 差异

| 项 | MVC | WebApi |
|----|-----|--------|
| `Trace` | 有；成功后 `RedirectToAction("Index")`（`Stardust.Web/.../NodeOnlineController.cs:89`） | 有；`JsonRefresh("已发送命令")`（`Stardust.WebApi/.../NodeOnlineController.cs:78`） |
| `CheckUpgrade` | 有 | 有（`Stardust.WebApi/.../NodeOnlineController.cs:81-108`） |
| `UpgradeTo` | 有 | 有（`Stardust.WebApi/.../NodeOnlineController.cs:110-168`） |
| `SyncTime` | 有 | 有（`Stardust.WebApi/.../NodeOnlineController.cs:170-197`） |
| `Restart` | 有 | 有（`Stardust.WebApi/.../NodeOnlineController.cs:199-226`） |
| `Reboot` | 有 | 有（`Stardust.WebApi/.../NodeOnlineController.cs:228-255`） |
| `Execute` | 有 | 有（`Stardust.WebApi/.../NodeOnlineController.cs:257-287`） |
| `Search` | 有；且 `PageSetting.EnableSelect = true`（`NodeOnlineController.cs:71`） | 有；**无** `EnableSelect` 赋值（`Stardust.WebApi/.../NodeOnlineController.cs:52-67`） |
| 禁用新增 | `OnActionExecuting` → `EnableAdd = false`（`NodeOnlineController.cs:49-54`） | **无** `OnActionExecuting` 钩子 |
| `ListFields.TraceUrl()` | Cube 完整扩展 | 降级 shim，仅 `GetField("TraceId")`（`Stardust.WebApi/Compatibility/WebApiCompatExtensions.cs:15-18`），追踪列跳转 URL 与 MVC 可能不一致 |

**自定义 Action 在 WebApi 均有同名实现**；缺失项为 MVC 页面行为（非 Action 名）：`EnableAdd = false`、`Search` 内开启多选、Trace 重定向列表、`TraceUrl` 完整跳转配置。


### 2026-11-04 WebApi 补齐记录

- 2026-11-04 复核：`Trace` / `CheckUpgrade` / `UpgradeTo` / `SyncTime` / `Restart` / `Reboot` / `Execute` 及权限位逐一 diff 对照，逻辑一致，**无需改动**（红线：已有 Action 不重复新建）。
- 原有差异属有意不补：`EnableAdd=false` / `EnableSelect`（PageSetting 视图横切）、`Trace` 成功 Redirect→已为 JsonRefresh（保留）、`TraceUrl` shim。
## 8. 新前端必须保留

- [ ] Nodes 菜单 `[Menu(80)]` 进入 `/Nodes/NodeOnline`
- [ ] 工作台 KPI「在线节点」→ `/Nodes/NodeOnline`
- [ ] 项目导航页签「节点在线」→ `?projectId=`
- [ ] 节点导航页签「在线」→ `?nodeId=`
- [ ] 搜索：类别下拉（`Node.FindAllCategory()` 语义）
- [ ] 搜索：地区 `areaId`（省/市拆分逻辑与 MVC `Search` 一致）
- [ ] 搜索：创建时间范围 `dtStart` / `dtEnd`（过滤字段为 `CreateTime`）
- [ ] 列表列：白名单 29 列及顺序与 `NodeOnlineController.cs:31` 一致
- [ ] 链接列：名称 → `/Nodes/Node/Detail?Id={NodeID}`（新窗口）
- [ ] 链接列：TraceId 追踪（与 MVC `TraceUrl` 行为对齐）
- [ ] 禁止新增（等价 `EnableAdd = false`）
- [ ] 行多选（等价 `EnableSelect = true`）
- [ ] 批量「检查更新」（PermissionFlags 16，`node/upgrade` 无参，600s，重试 3）
- [ ] 批量「同步时间」（PermissionFlags 16，`node/syncTime`，600s，重试 5）
- [ ] 批量「重启服务」（PermissionFlags 32，`node/restart`，600s，重试 5）
- [ ] 批量「重启系统」（PermissionFlags 64，`node/reboot`，600s，重试 5）
- [ ] 命令/参数输入 + 批量「执行命令」（PermissionFlags 16，300s，重试 0）
- [ ] API「升级到版本」`UpgradeTo(releaseId)` + 选中 keys（PermissionFlags 16，600s，重试 0，无匹配包跳过）
- [ ] 远程命令结果汇总提示（下发数、响应数、超时、跳过数、各节点返回文本）
- [ ] `Trace(id)`：对 Node 下发截屏+抓日志（MVC 成功回列表）

## 9. 证据

- `Stardust.Web/Areas/Nodes/Controllers/NodeOnlineController.cs`
- `Stardust.WebApi/Areas/Nodes/Controllers/NodeOnlineController.cs`
- `Stardust.Web/Areas/Nodes/Views/NodeOnline/_List_Search.cshtml`
- `Stardust.Web/Areas/Nodes/Views/NodeOnline/_List_Toolbar_Batch.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`（确认无 NodeOnline 链接）
- `Stardust.Web/Widgets/OnlineNodeWidget.cs`
- `Stardust.Data/Nodes/节点在线.cs`
- `Stardust.Data/Nodes/节点在线.Biz.cs`
- `Stardust.WebApi/Compatibility/WebApiCompatExtensions.cs`
