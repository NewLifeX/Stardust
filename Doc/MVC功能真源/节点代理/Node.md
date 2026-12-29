# 节点（Nodes/Node）

> 块：节点代理  
> MVC：`Stardust.Web/Areas/Nodes/Controllers/NodeController.cs`  
> WebApi：`Stardust.WebApi/Areas/Nodes/Controllers/NodeController.cs`  
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(90)]`（`NodeController.cs:21`，未写 `false`，按 Cube 惯例进 Nodes 区域菜单；菜单显示名称为实体 `[Description("节点")]`，见 `Stardust.Data/Nodes/节点.cs:19`）。

节点列表展示平台接入的全部监控节点，可按类别、产品、版本、系统类型与更新时间等筛选，并支持项目维度、单节点 Id 等 URL 条件。运维可查看节点详情与编辑参数、查看关联日志、批量调整告警开关与资源阈值、修正 OS/框架字段，在节点上下文打开「框架推荐」页获取 .NET 运行时升级建议并下发安装，以及触发 DNS 刷新与远程追踪命令（截屏、抓日志）。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Nodes/Node` | Cube 默认 Index；控制器无自定义 Index |
| 列表（带项目） | `/Nodes/Node?projectId={projectId}` | `NodeController.cs:139`、`Stardust.Web/Views/Shared/_Project_Nav.cshtml:17` |
| 列表（单节点） | `/Nodes/Node?Id={id}` | `NodeController.cs:128-132` |
| 详情 | `/Nodes/Node/Detail?id={id}` | 列表「名称」列链接 `NodeController.cs:41-43` |
| 编辑 | `/Nodes/Node/Edit?Id={id}` | `_Node_Nav.cshtml:19` |
| 框架推荐 | `/Nodes/Node/FrameworkRecommend?id={id}` | `NodeController.cs:275-286`、`_Node_Nav.cshtml:24` |
| 节点搜索 JSON | `/Nodes/Node/NodeSearch` | `NodeController.cs:165-188` |
| 追踪 | `/Nodes/Node/Trace?id={id}` | `NodeController.cs:198-211` |
| 启用/禁用告警 | `/Nodes/Node/SetAlarm?enable={true\|false}` | `_List_Toolbar_Batch.cshtml:8-12` |
| 重置阈值 | `/Nodes/Node/ResetAlarm` | `_List_Toolbar_Batch.cshtml:15-16` |
| 修正 | `/Nodes/Node/Fix` | `_List_Toolbar_Batch.cshtml:18-19` |
| 刷新 DNS | `/Nodes/Node/RefreshDns?id={id}` | `NodeController.cs:292-301` |

视图目录无 `Index.cshtml`、无 `Detail.cshtml`、无 `_Form_*.cshtml`；自定义片段为 `_List_Search.cshtml`、`_List_Toolbar_Batch.cshtml`、`_Node_FrameworkRec.cshtml`（仅 `FrameworkRecommend` Action 使用）。

### 谁链进来

| 页签/入口文案 | 条件 | URL | 文件:行号 |
|---------------|------|-----|-----------|
| 节点 | 项目导航，`projectId > 0` | `/Nodes/Node?projectId=` + projectId | `Stardust.Web/Views/Shared/_Project_Nav.cshtml:17` |
| `{节点名称}`（编辑） | 节点导航，`nodeId > 0` | `/Nodes/Node/Edit?Id=` + nodeId | `Stardust.Web/Views/Shared/_Node_Nav.cshtml:19` |
| 框架推荐 | 节点导航，`nodeId > 0` | `/Nodes/Node/FrameworkRecommend?id=` + nodeId | `Stardust.Web/Views/Shared/_Node_Nav.cshtml:24` |
| Nodes 区域菜单 | `[Menu(90)]` | `/Nodes/Node` | `NodeController.cs:21` |
| 工作台 KPI「节点总数」 | Widget 点击 | `/Nodes/Node` | `Stardust.Web/Widgets/NodeCountWidget.cs:20` |
| 星系项目列表「节点数」列 | 列表字段 `Nodes` | `/Nodes/Node?projectId={Id}` | `Stardust.Web/Areas/Platform/Controllers/GalaxyProjectController.cs:30-34` |
| 节点统计钻取 | `NodeStat` 列表链接解析 | `/Nodes/Node?product=`、`?version=`、`?osKind=`、`?runtime=`、`?framework=`、`?areaid=`、`?arch=`、`?projectId=` 或 `?q=` | `Stardust.Web/Areas/Nodes/Controllers/NodeStatController.cs:73-81` |
| 应用在线「节点」列 | 列表 | `/Nodes/Node?Id={NodeId}` | `Stardust.Web/Areas/Registry/Controllers/AppOnlineController.cs:31-36` |
| 应用服务「节点」列 | 列表 | `/Nodes/Node?Id={NodeId}` | `Stardust.Web/Areas/Registry/Controllers/AppServiceController.cs:29` |
| 应用消费「节点」列 | 列表 | `/Nodes/Node?Id={NodeId}` | `Stardust.Web/Areas/Registry/Controllers/AppConsumeController.cs:29` |
| 节点历史「节点」列 | 列表 | `/Nodes/Node?Id={NodeID}` | `Stardust.Web/Areas/Nodes/Controllers/NodeHistoryController.cs:26` |
| 部署实例「节点名」 | 列表单元格 | `/Nodes/Node?Id={NodeId}` | `Stardust.Web/Areas/Deployment/Views/AppDeployNode/_List_Data.cshtml:70` |
| 追踪数据「节点」 | 列表 | `/Nodes/Node?Id={nodeId}` | `Stardust.Web/Areas/Monitors/Views/TraceData/_List_Data.cshtml:82` |

`_App_Nav.cshtml` 全文未出现 `/Nodes/Node` 列表入口（仅含 `/Deployment/AppDeployNode` 等，见 `Stardust.Web/Views/Shared/_App_Nav.cshtml:74`）。

### 本页链出去

| 列/按钮文案 | 目标 URL | 打开方式 | 文件:行号 |
|-------------|----------|----------|-----------|
| `{Name}`（名称列） | `/Nodes/Node/Detail?id={ID}` | 新窗口 `_blank` | `NodeController.cs:41-43` |
| `{ProjectName}`（项目列） | `/Platform/GalaxyProject?projectId={ProjectId}` | `_frame` | `NodeController.cs:46-48` |
| 日志 | `/Admin/Log?category=节点&linkId={ID}` | `_frame` | `NodeController.cs:76-79` |
| 安装（框架推荐表内） | POST `/Nodes/NodeFramework/InstallFramework` | 当前页表单提交 | `Stardust.Web/Areas/Nodes/Views/Node/_Node_FrameworkRec.cshtml:47-52` |

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| F01 | 打开节点列表 | Nodes 菜单 `[Menu(90)]` | GET `/Nodes/Node` | Cube 分页参数 | 展示节点列表 | 未在源码确认鉴权失败表现 |
| F02 | 从项目页签「节点」进入并限定项目 | `_Project_Nav.cshtml:17` | GET `/Nodes/Node?projectId={projectId}` | `projectId` | `Search` 传入 `Node.Search(..., projectId, ...)`（`NodeController.cs:139`、`159`） | `projectId` 无效时过滤语义见 `节点.Biz.cs` Search 实现：未在本页控制器展开 |
| F03 | 从 KPI 或菜单进入全量列表 | `NodeCountWidget.cs:20` | GET `/Nodes/Node` | — | 同 F01 | — |
| F04 | 从星系项目「节点数」进入项目节点 | `GalaxyProjectController.cs:30-34` | GET `/Nodes/Node?projectId={Id}` | `projectId` | 同 F02 | — |
| F05 | 从节点统计钻取带筛选条件 | `NodeStatController.cs:73-81` | GET `/Nodes/Node?{product\|version\|osKind\|runtime\|framework\|areaid\|arch\|projectId\|q}=` | 对应查询键 | `Search` 读取同名 `p[...]`（`NodeController.cs:135-159`） | 统计类别与参数映射见 `NodeStatController.cs:71-81` |
| F06 | 只查看单个节点 | 外链 `?Id=` 或 `Search` 内 `p["Id"]` | GET `/Nodes/Node?Id={id}` | `Id` | `nodeId > 0` 时仅返回该节点数组（`NodeController.cs:128-132`） | 节点不存在时返回空列表：未在源码确认 |
| F07 | 按类别筛选 | 搜索区「类别：」 | GET `/Nodes/Node` | `category`（空为「全部」） | 传入 `Node.Search`（`NodeController.cs:140`） | `_List_Search.cshtml:11-12` |
| F08 | 按产品筛选 | 搜索区「产品：」 | GET `/Nodes/Node` | `product` | 同上 | `_List_Search.cshtml:15-16` |
| F09 | 按版本筛选 | 搜索区「版本：」 | GET `/Nodes/Node` | `version` | 同上 | `_List_Search.cshtml:19-20` |
| F10 | 按系统类型筛选 | 搜索区「系统：」 | GET `/Nodes/Node` | `osKind` | 解析为 `OSKinds` 后搜索（`NodeController.cs:152-156`） | `_List_Search.cshtml:23-24` |
| F11 | 按更新时间范围筛选 | `@await Html.PartialAsync("_DateRange")` | GET `/Nodes/Node` | `dtStart`、`dtEnd` | 传入 `Node.Search` 起止时间（`NodeController.cs:149-150`） | `_List_Search.cshtml:27`；`_DateRange` 片段 cshtml 不在本仓库，控件 DOM：未在源码确认 |
| F12 | URL 带入的其它搜索条件（搜索区无控件） | 统计钻取或手工 URL | GET `/Nodes/Node` | `areaId`、`runtime`、`framework`、`arch`、`enable` | `Search` 读取（`NodeController.cs:135-147`） | 视图中未画对应控件；`_List_Search.cshtml` 中 `_Area2` 已注释（`26`） |
| F13 | 关键字搜索 | 未在 cshtml 画出 | GET `/Nodes/Node` | `Q` | 传入 `Node.Search` 最后一参（`NodeController.cs:158`） | 是否有 Cube 默认关键字框：未在源码确认 |
| F14 | 浏览分页列表 | Cube 默认 | GET `/Nodes/Node` | 分页 | 当前页 `Search(p)` 结果 | 标准 Cube 行为 |
| F15 | 点击名称打开详情 | 列表名称列 | GET `/Nodes/Node/Detail?id={ID}` | `id` | 新窗口打开 Cube 详情 | `NodeController.cs:41-43` |
| F16 | 点击项目名打开星系项目 | 列表项目列 | GET `/Platform/GalaxyProject?projectId={ProjectId}` | `ProjectId` | `_frame` 内打开 | `NodeController.cs:46-48` |
| F17 | 打开节点管理日志 | 列表「日志」列 | GET `/Admin/Log?category=节点&linkId={ID}` | `linkId` | `_frame` 内打开 | `NodeController.cs:76-79` |
| F18 | 带节点上下文时切换导航 | 请求带 `Id` | GET 各 Node 相关页 | `Id` | `OnActionExecuting` 设 `NavView=_Node_Nav`、`EnableNavbar=false`（`NodeController.cs:97-102`） | `Id <= 0` 时不生效 |
| F19 | 打开框架推荐 | 节点导航「框架推荐」 | GET `/Nodes/Node/FrameworkRecommend?id={id}` | `id` | 渲染 `_Node_FrameworkRec`，展示节点环境概览，以及最新兼容的运行时和 SDK 各一张卡片；无可用包时显示原因（`DotNetPackage.GetRecommendation`） | 需 `[EntityAuthorize(PermissionFlags.Update)]`；节点不存在返回纯文本 `Node does not exist.` |
| F20 | 在框架推荐页安装或升级运行时/SDK | 双卡主按钮（安装/升级运行时、安装 SDK） | POST `/Nodes/NodeFramework/InstallFramework` | `keys`（节点 ID）、`ver`、`kind` | 提交至 `NodeFramework` 控制器（非本 Action）；运行时不高于当前版本或无可用包时不显示运行时按钮 | `_Node_FrameworkRec.cshtml`；SDK 是否已安装节点未上报，卡片固定提供最新兼容 SDK 的安装入口 |
| F21 | 勾选一行或多行 | Cube 列表复选框 | — | `keys` | 供批量按钮 | 批量区在 `PageSetting.EnableSelect` 内（`_List_Toolbar_Batch.cshtml:6`）；本控制器未赋值 `EnableSelect`，默认是否开启：未在源码确认 |
| F22 | 批量启用下线告警 | 「启用告警」 | 未在源码确认 HTTP 动词；`/Nodes/Node/SetAlarm?enable=true` | `keys` | 选中节点 `AlarmOnOffline = true` 并 `Save`（`NodeController.cs:216-223`） | `[EntityAuthorize(PermissionFlags.Update)]`（`213`）；按钮默认 `disabled`（`_List_Toolbar_Batch.cshtml:8-9`） |
| F23 | 批量禁用下线告警 | 「禁用告警」 | 同上；`enable=false` | `keys` | `AlarmOnOffline = false`（`NodeController.cs:216-223`） | `_List_Toolbar_Batch.cshtml:11-12` |
| F24 | 批量重置 CPU/内存/磁盘告警阈值 | 「重置阈值」+ 数字框 | `/Nodes/Node/ResetAlarm` | `keys`、`alarmRate`（默认 80，`_List_Toolbar_Batch.cshtml:14`） | 三字段设为同一 `alarmRate`（`NodeController.cs:237-239`） | `[EntityAuthorize(PermissionFlags.Update)]`（`229`） |
| F25 | 批量修正 OS 类型与框架字段 | 「修正」 | `/Nodes/Node/Fix` | `keys` | 重算 `OSKind`；必要时拆分 `Frameworks`/`Framework`（`NodeController.cs:259-264`）；`list.Update(true)`（`270`） | `[EntityAuthorize(PermissionFlags.Update)]`（`247`） |
| F26 | 远程追踪（截屏+抓日志） | 未在本控制器视图目录出现按钮 | GET `/Nodes/Node/Trace?id={id}` | `id` | 对节点下发 `截屏`、`抓日志` 命令（`NodeController.cs:206-207`）；`RedirectToAction("Index")`（`210`） | 无 `[EntityAuthorize]`（`198`）；`node == null` 时不发命令仍重定向列表（`200-210`） |
| F27 | 刷新节点 DNS | 未在本控制器视图目录出现按钮 | 未在源码确认动词；`/Nodes/Node/RefreshDns?id={id}` | `id` | `RefreshNodeDomainsAsync(node)`（`NodeController.cs:298`）；`JsonRefresh("DNS刷新操作已触发！")`（`300`） | `[EntityAuthorize(PermissionFlags.Update)]`（`292`）；节点不存在抛 `InvalidOperationException`（`296`） |
| F28 | Lov/选择器搜索节点 JSON | `_SelectNode.cshtml` 等 Ajax | GET `/Nodes/Node/NodeSearch` | `projectId`、`category`、`product`、`key` | JSON 数组（ID/Code/Name/ProjectName/Category/IP）（`NodeController.cs:180-187`） | 无显式 `[EntityAuthorize]`（`165`） |
| F29 | 标准 Cube 增删改查与详情 | Cube 默认工具栏/表单 | GetPage / Get / Insert / Update / Delete / Detail | — | `Search` 重写（`126-159`）；`LogOnChange = true`（`87`）；`OnUpdate` 在 `Domains` 变更时写历史（`108-120`） | 编辑/新增表单字段布局无 `_Form_*.cshtml`，依赖实体元数据；`Secret` 等未列入 `ListFields` 但仍可能在表单：未在源码确认 |

## 4. 列表

### 搜索控件（以 cshtml 为准）

| 控件 | 字段名 | 说明 | 文件:行号 |
|------|--------|------|-----------|
| 下拉「类别：」 | `category` | `Node.FindAllCategory()`，首项「全部」 | `Stardust.Web/Areas/Nodes/Views/Node/_List_Search.cshtml:11-12` |
| 下拉「产品：」 | `product` | `Node.FindAllProduct()` | `_List_Search.cshtml:15-16` |
| 下拉「版本：」 | `version` | `Node.FindAllVersion()` | `_List_Search.cshtml:19-20` |
| 下拉「系统：」 | `osKind` | `Node.FindAllOSKind()` | `_List_Search.cshtml:23-24` |
| 日期范围片段 | 未在源码确认控件 id | Partial `_DateRange`；参数 `dtStart`、`dtEnd` 见 `NodeController.cs:149-150` | `_List_Search.cshtml:27` |

URL 查询参数（搜索区无控件，由 `Search` 读取）：`Id`、`projectId`、`areaId`、`runtime`、`framework`、`arch`、`enable`、`Q`（`NodeController.cs:128-159`）。

### 列

**显式配置的列（`ListFields` 清空后仅保留下列 + 日志虚拟列）**

| 列名/表头 | 字段 | 展示与链接 | 文件:行号 |
|-----------|------|------------|-----------|
| 编号 | ID | 无链接 | `NodeController.cs:34-37` |
| 项目 | ProjectName | `/Platform/GalaxyProject?projectId={ProjectId}`，`_frame` | `NodeController.cs:34-37`、`45-48` |
| 名称 | Name | `/Nodes/Node/Detail?id={ID}`，`_blank` | `NodeController.cs:34-37`、`41-43` |
| 编码 | Code | 无链接 | `NodeController.cs:34` |
| 类别 | Category | 无链接 | `NodeController.cs:34` |
| 产品 | ProductCode | 无链接 | `NodeController.cs:34` |
| 城市 | CityName | 无链接 | `NodeController.cs:34` |
| 启用 | Enable | 无链接 | `NodeController.cs:34` |
| 版本 | Version | 无链接 | `NodeController.cs:34` |
| 系统 | OSKind | 无链接 | `NodeController.cs:34` |
| 运行时 | Runtime | 无链接 | `NodeController.cs:34` |
| 框架 | Framework | 无链接 | `NodeController.cs:34` |
| IP | IP | 无链接 | `NodeController.cs:34` |
| 操作系统 | OS | 无链接 | `NodeController.cs:34` |
| 机器名 | MachineName | 无链接 | `NodeController.cs:34` |
| CPU | Cpu | 无链接 | `NodeController.cs:34` |
| 内存 | Memory | 无链接 | `NodeController.cs:34` |
| 磁盘 | TotalSize | 无链接 | `NodeController.cs:34` |
| 登录 | Logins | 无链接 | `NodeController.cs:34` |
| 最后活跃 | LastActive | 无链接 | `NodeController.cs:34` |
| 在线时长 | OnlineTime | 无链接 | `NodeController.cs:34` |
| 更新时间 | UpdateTime | 无链接 | `NodeController.cs:34` |
| 更新地址 | UpdateIP | 无链接 | `NodeController.cs:34` |
| 日志 | Log（虚拟，源字段 UpdateTime） | `/Admin/Log?category=节点&linkId={ID}`，`_frame` | `NodeController.cs:76-79` |

静态构造函数中注释掉的链接列（应用实例、部署实例、性能、历史、命令）**不在当前列表展示**（`NodeController.cs:50-74`）。

列在页面上的**完整顺序**是否与 `allows` 数组一致：依赖 Cube GetPage，**未在源码确认**。

### 行操作

本视图目录无 `_List_Toolbar_Custom.cshtml` 或行内按钮。`Trace`、`RefreshDns` 在 `Areas/Nodes/Views/Node` 下无 cshtml 入口：**未在源码确认**列表是否另有 Cube 默认或它处配置。

### 工具栏

| 控件 | 说明 | 文件:行号 |
|------|------|-----------|
| 启用告警 | `SetAlarm?enable=true`，`data-fields="keys"`，默认 disabled | `_List_Toolbar_Batch.cshtml:8-9` |
| 禁用告警 | `SetAlarm?enable=false` | `_List_Toolbar_Batch.cshtml:11-12` |
| 阈值数字框 | `name="alarmRate"`，默认 80 | `_List_Toolbar_Batch.cshtml:14` |
| 重置阈值 | `ResetAlarm`，`data-fields="keys,alarmRate"` | `_List_Toolbar_Batch.cshtml:15-16` |
| 修正 | `Fix`，`data-fields="keys"` | `_List_Toolbar_Batch.cshtml:18-19` |

整块包在 `@if (set.EnableSelect)`（`_List_Toolbar_Batch.cshtml:6-21`）。

### 图表

无。

## 5. 表单与副作用

无 `_Form_*.cshtml`。编辑/详情表单字段来自实体 `[Category(...)]` 等元数据；控制器注释说明 `Domains` 在「参数设置」分类自动渲染（`NodeController.cs:82`）。

**参数设置**（节选，见 `Stardust.Data/Nodes/节点.cs`）：采样周期（`444-448`）、同步时间（`453-457`）、新服务器（`462-466`）、最后版本（`471-475`）、通道（`480-484`）、域名列表 Domains（`489-494`）。

**保存副作用**

- `OnUpdate`：若 `Domains` 脏且与库中旧值不同，调用 `WriteHistory` 记录域名变更（`NodeController.cs:111-117`）。
- `LogOnChange = true`：变更写审计日志（`NodeController.cs:87`）。
- 实体 `Valid` / 加密字段等：见 `节点.Biz.cs`，与本页无独立 Valid 重写：**未在源码确认**编辑页是否全部暴露。

框架推荐页「安装」不在本控制器内执行，POST 至 `NodeFramework/InstallFramework`（`_Node_FrameworkRec.cshtml:47`）。

## 6. 接口一览

| 接口 | 说明 | 权限 | 返回 |
|------|------|------|------|
| 标准 Cube 列表/CRUD | Index / GetPage / Get / Insert / Update / Delete / Detail | 未在源码确认 | 分页 JSON + 元数据；`Search`、`OnUpdate` 见上 |
| `NodeSearch` | Lov 节点搜索 | 无显式特性（`165`） | JSON `{ ID, Code, Name, ProjectName, Category, IP }[]`（`180-187`） |
| `Trace` | 下发截屏、抓日志 | 无 `[EntityAuthorize]` | 重定向 Index（`210`） |
| `SetAlarm` | 批量设置 `AlarmOnOffline` | `[EntityAuthorize(PermissionFlags.Update)]`（`213`） | `JsonRefresh("操作成功！")`（`226`） |
| `ResetAlarm` | 批量设置 CPU/内存/磁盘告警阈值 | Update（`229`） | `JsonRefresh("操作成功！")`（`244`） |
| `Fix` | 批量修正 OSKind/Framework | Update（`247`） | `JsonRefresh("操作成功！")`（`272`） |
| `FrameworkRecommend` | 框架推荐页 | Update（`278`） | View `_Node_FrameworkRec` 或 Content 错误文案（`282-286`） |
| `RefreshDns` | 触发 DNS 刷新 | Update（`292`） | `JsonRefresh("DNS刷新操作已触发！")`（`300`） |

## 7. WebApi 差异

| 项 | MVC | WebApi |
|----|-----|--------|
| `FrameworkRecommend` | 有（`Stardust.Web/.../NodeController.cs:275-286`） | **无**（`Stardust.WebApi/.../NodeController.cs` 止于 `RefreshDns`） |
| `OnActionExecuting`（`_Node_Nav`） | 有（`NodeController.cs:93-102`） | **无** |
| `Trace` 成功响应 | `RedirectToAction("Index")`（`NodeController.cs:210`） | `JsonRefresh("已发送命令")`（`Stardust.WebApi/.../NodeController.cs:170`） |
| `NodeSearch` | 无 `[LovList]` | 有 `[LovList]`（`Stardust.WebApi/.../NodeController.cs:127`） |
| `NodeSearch` / `SetAlarm` / `ResetAlarm` / `Fix` / `RefreshDns` / `Search` / `OnUpdate` | 有 | 有（逻辑大体一致） |
| 列表链接列（Name/Project/Log） | 静态构造函数配置 | 同配置（WebApi `NodeController.cs:39-53`） |

**WebApi 缺失自定义 Action：`FrameworkRecommend`。**



### 2026-12-30 框架推荐重构

- 推荐数据改由 `DotNetPackage.GetRecommendation(node)` 生成：运行时按系统场景选 `aspnet`/`desktop`/`host`/`runtime`，SDK 单独选择；只从发布通道取各类别最新兼容包，按系统版本、架构和 GLIBC 校验，不兼容时回退到最近兼容版本。
- 页面 `_Node_FrameworkRec.cshtml` 只保留环境概览与运行时、SDK 双卡，不再铺开版本表；已是最新时不提供运行时升级按钮，SDK 始终给出最新兼容版本。
- WebApi `FrameworkRecommend` 新增 `runtime`、`sdk`、`runtimeKind`、`currentRuntimeVersion`、`currentRuntimeVersions`、`runtimeUpdateAvailable`、`runtimeReason`、`sdkReason`、`environment`；旧 `recommendations` 字段保留，但每类最多一条。
- 节点侧 `NetRuntime` 补齐 `sdk` 包类型：Windows 安装 `dotnet-sdk-*-win-{arch}.exe`，Linux 解压 `dotnet-sdk-*-linux-{arch}.tar.gz`，macOS 通过 `installer` 安装 `dotnet-sdk-*-osx-{arch}.pkg`。安装仍走 `NodeFramework/InstallFramework`。
- 修复 Alpine 枚举值 90 被误归为 Windows 的问题，现映射为 `LinuxMusl`；Windows 7/8.1/Server 2008 不再推荐或推送 .NET 7+。

### 2026-11-04 WebApi 补齐记录

- **新增** `GET /Nodes/Node/FrameworkRecommend?id=`（`Stardust.WebApi/.../NodeController.cs:235-258`，`[EntityAuthorize(PermissionFlags.Update)]` 对齐 MVC `278`）：按 `DotNetPackage.GetRecommendations(node)` 返回 JSON `{ node: { id, name, code, framework, osKind, architecture }, recommendations: [ { version, kind, osKind, architecture, label } ] }`（camelCase）。前端安装沿用已有 `POST /Nodes/NodeFramework/InstallFramework`（`keys`=节点ID、`ver`、`kind`，与 MVC `_Node_FrameworkRec.cshtml:44-47` 表单同参）。
- **差异**：MVC 节点不存在时 `Content("Node does not exist.")`（HTTP 200 文本），WebApi 为 `Json(500, "Node does not exist.")`（沿用 WebApi 错误信封约定）。
- 其余差异维持原状：`OnActionExecuting` 导航（不补，视图横切，`nodeId` 导航由 `WebEntityCompat.ApplyNav` 承担）、`Trace` JsonRefresh（保留）、`NodeSearch` `[LovList]`（WebApi 增强）。
- 复核方式：MVC/WebApi 全部 Nodes 控制器逐一 `git diff --no-index` + public/protected 钩子比对，矩阵见 `.temp/gap/node.md`。
## 8. 新前端必须保留

- [ ] Nodes 菜单 `[Menu(90)]` → `/Nodes/Node`
- [ ] 项目导航「节点」→ `?projectId=`
- [ ] 节点导航「框架推荐」→ `/Nodes/Node/FrameworkRecommend?id=`
- [ ] 节点导航节点名 → `/Nodes/Node/Edit?Id=`
- [ ] KPI「节点总数」→ `/Nodes/Node`
- [ ] 搜索：类别、产品、版本、系统下拉
- [ ] 搜索：更新时间 `dtStart` / `dtEnd`（与 `_DateRange` 行为对齐）
- [ ] URL 筛选：`Id` 单节点、`projectId`、`areaId`、`runtime`、`framework`、`arch`、`enable`、`Q`
- [ ] 列表列：与 `allows` + 日志列一致（含链接：名称→Detail、项目→GalaxyProject、日志→Admin/Log）
- [ ] 请求带 `Id` 时使用节点导航（等价 `NavView=_Node_Nav`）
- [ ] 框架推荐页：环境概览、最新兼容运行时与 SDK 双卡、当前版本对比/「已是最新」/无可用包原因、安装跳转 `NodeFramework/InstallFramework`
- [ ] 行多选 + 批量启用/禁用告警、重置阈值（默认 80）、修正 OS/框架
- [ ] `NodeSearch` Lov（优先本项目节点排序语义，`NodeController.cs:176-178`）
- [ ] `Trace`：截屏 + 抓日志命令
- [ ] `RefreshDns`：触发 DNS 刷新并提示
- [ ] 保存节点时 Domains 变更写历史
- [ ] 变更审计（`LogOnChange`）

## 9. 证据

- `Stardust.Web/Areas/Nodes/Controllers/NodeController.cs`
- `Stardust.WebApi/Areas/Nodes/Controllers/NodeController.cs`
- `Stardust.Web/Areas/Nodes/Views/Node/_List_Search.cshtml`
- `Stardust.Web/Areas/Nodes/Views/Node/_List_Toolbar_Batch.cshtml`
- `Stardust.Web/Areas/Nodes/Views/Node/_Node_FrameworkRec.cshtml`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Stardust.Web/Widgets/NodeCountWidget.cs`
- `Stardust.Web/Areas/Platform/Controllers/GalaxyProjectController.cs`
- `Stardust.Web/Areas/Nodes/Controllers/NodeStatController.cs`
- `Stardust.Web/Areas/Registry/Controllers/AppOnlineController.cs`
- `Stardust.Web/Areas/Registry/Controllers/AppServiceController.cs`
- `Stardust.Web/Areas/Registry/Controllers/AppConsumeController.cs`
- `Stardust.Web/Areas/Nodes/Controllers/NodeHistoryController.cs`
- `Stardust.Web/Areas/Deployment/Views/AppDeployNode/_List_Data.cshtml`
- `Stardust.Web/Areas/Monitors/Views/TraceData/_List_Data.cshtml`
- `Stardust.Web/Views/Shared/_SelectNode.cshtml`
- `Stardust.Web/Areas/Nodes/Views/Shared/_SelectNode.cshtml`
- `Stardust.Web/Areas/Deployment/Views/AppPipeline/_Form_SelectBuildNode.cshtml`
- `Stardust.Data/Nodes/节点.cs`
- `Stardust.Data/Nodes/节点.Biz.cs`
