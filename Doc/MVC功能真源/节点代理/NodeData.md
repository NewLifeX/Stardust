# 节点数据 / 性能（Nodes/NodeData）

> 块：节点代理  
> MVC：`Stardust.Web/Areas/Nodes/Controllers/NodeDataController.cs`  
> WebApi：`Stardust.WebApi/Areas/Nodes/Controllers/NodeDataController.cs`  
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(60, false)]`（`NodeDataController.cs:15`，第二个参数 `false` 表示不进 Cube 侧栏菜单）。

节点数据页用于查看指定节点上报的性能采样：列表展示 CPU、内存、磁盘、网络与质量类指标，并在选定节点且有数据时绘制本地时间轴上的 ECharts 折线图（`NodeDataController.cs:14-15`、`NodeDataController.cs:66-143`）。数据表为仅插入（`Stardust.Data/Nodes/节点数据.Biz.cs:20`），列表侧禁用新增（`NodeDataController.cs:30`）。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Nodes/NodeData` | Cube 默认 Index；控制器无公开自定义 Action |
| 列表（带节点） | `/Nodes/NodeData?nodeId={nodeId}` | `NodeDataController.cs:32`、`Stardust.Web/Views/Shared/_Node_Nav.cshtml:23` |
| 列表（带时间范围） | `/Nodes/NodeData?nodeId={nodeId}&dtStart={dtStart}&dtEnd={dtEnd}` | `NodeDataController.cs:34-35`、`_Node_Nav.cshtml:60-61` |

视图目录无 `Index.cshtml`，自定义片段仅 `_List_Search.cshtml`（`Stardust.Web/Areas/Nodes/Views/NodeData/_List_Search.cshtml`）。

### 谁链进来

| 页签/来源 | 条件 | URL | 文件:行号 |
|-----------|------|-----|-----------|
| 性能 | 节点导航，`nodeId > 0` | `/Nodes/NodeData?nodeId=` + nodeId（若当前请求带有效 `dtStart`/`dtEnd` 会追加到链接） | `Stardust.Web/Views/Shared/_Node_Nav.cshtml:23`、`60-61` |
| 告警详情「更多信息」 | 服务端构造告警正文时 | `Nodes/NodeData?nodeId={node.ID}`（相对路径，经 `BuildMoreInfo` 拼接） | `Stardust.Server/Services/AlarmService.cs:754` |
| `_App_Nav` | — | 未链到本页 | 已检索 `Stardust.Web/Views/Shared/_App_Nav.cshtml`，无 `NodeData` |
| `_Project_Nav` | — | 未链到本页 | 已检索 `Stardust.Web/Views/Shared/_Project_Nav.cshtml`，无 `NodeData` |
| Registry/Nodes 区域菜单 | `[Menu(60, false)]` | 不进菜单 | `NodeDataController.cs:15` |
| 节点列表列链（已注释） | — | 原注释 `/Nodes/NodeData?nodeId={ID}` 未启用 | `Stardust.Web/Areas/Nodes/Controllers/NodeController.cs:63` |

### 本页链出去

| 列/按钮文案 | 目标 URL | 打开方式 | 文件:行号 |
|-------------|----------|----------|-----------|
| 追踪（TraceId 列，`ListFields.TraceUrl()`） | 未在源码确认（Cube `TraceUrl` 扩展不在本仓库） | 未在源码确认 | `NodeDataController.cs:21` |
| 节点导航其它页签（编辑/在线/历史/命令/框架推荐/应用在线/应用发布） | 见 `_Node_Nav` 字典 | 同窗口 `<a href>` | `Stardust.Web/Views/Shared/_Node_Nav.cshtml:19-29` |

本控制器未配置应用名/节点名列外链（对比 `AppOnlineController` 的 `AddLinkField`）；除 TraceId 外是否有 Cube 默认主键/名称链到 Detail/Edit：**未在源码确认**。

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| F01 | 打开节点数据列表 | 直接 URL 或节点页签「性能」 | GET `/Nodes/NodeData` | Cube 分页参数 | 渲染默认列表 + 搜索区 | 未在源码确认鉴权失败表现 |
| F02 | 从节点上下文进入并限定节点 | `_Node_Nav` 页签「性能」 | GET `/Nodes/NodeData?nodeId={nodeId}` | `nodeId` | `Search` 按 `NodeID == nodeId` 过滤（`节点数据.Biz.cs:123`） | 页签仅在 `nodeId > 0` 时渲染导航（`_Node_Nav.cshtml:32`） |
| F03 | 选择/搜索节点 | 搜索区节点选择器 | GET `/Nodes/NodeData`（列表刷新） | `nodeId`（hidden） | 提交后按节点过滤 | 控件：`NodeData/_List_Search.cshtml:9`；远程建议 `/Nodes/Node/NodeSearch?key=`（`Stardust.Web/Areas/Nodes/Views/Shared/_SelectNode.cshtml:36-37`） |
| F04 | 按日期范围筛选 | 搜索区 `_DateRange` 片段 | GET `/Nodes/NodeData` | `dtStart`、`dtEnd` | 主键雪花时间或 `CreateTime` 落在区间内（`NodeDataController.cs:34-35`、`节点数据.Biz.cs:126-130`） | `_DateRange` 片段 cshtml 不在本仓库，具体控件 DOM：**未在源码确认**；格式参数 `yyyy-MM-dd`（`_List_Search.cshtml:10`） |
| F05 | 刷新列表（搜索提交） | Cube 默认搜索按钮 | GET `/Nodes/NodeData` | 上述 + 分页 | 调用重写 `Search`（`NodeDataController.cs:28-64`） | 标准 Cube 行为 |
| F06 | 指定节点且默认页大小时拉取约 24 小时采样 | 首次进入且 `PageSize == 20` | GET `/Nodes/NodeData` | `nodeId > 0` | `PageSize` 改为 `24 * 60`；若节点 `Period > 0` 则改为 `24 * 3600 / node.Period`（`NodeDataController.cs:40-49`） | 仅当 `nodeId > 0` 且 `p.PageSize == 20` 触发 |
| F07 | 默认按编号降序 | 未指定排序 | GET `/Nodes/NodeData` | — | `OrderBy = _.Id.Desc()`（`NodeDataController.cs:61`） | — |
| F08 | 禁用列表「新增」 | 每次 `Search` | — | — | `PageSetting.EnableAdd = false`（`NodeDataController.cs:30`） | — |
| F09 | 指定节点时隐藏列表导航条 | `nodeId > 0` 的 `Search` | — | — | `PageSetting.EnableNavbar = false`（`NodeDataController.cs:52`） | 仅 MVC；WebApi 无此设置 |
| F10 | 查看性能时序图 | 列表有数据且能解析节点 | GET `/Nodes/NodeData`（Index 视图） | `nodeId` | `IndexView` 注入 `ViewBag.Charts` 单图 ECharts（`NodeDataController.cs:66-143`） | `nodeId >= 0` 且 `Node.FindByID` 非空且 `list.Count > 0`；否则无图表 |
| F11 | 列表最多展示 1000 行 | 同上 | — | — | 图表用排序后全量 `list2`；返回前若 `list.Count > 1000` 则截断为 1000 条（`NodeDataController.cs:145-146`） | — |
| F12 | 打开追踪采样 | TraceId 链接列 | 未在源码确认 | `TraceId` | `ListFields.TraceUrl()`（`NodeDataController.cs:21`） | URL 模板不在本仓库 |
| F13 | 在节点页签间切换并保留时间范围 | `_Node_Nav` 其它页签 | GET 各目标路径 | 当前 Query 的 `dtStart`、`dtEnd` | 有效日期时追加到链接（`_Node_Nav.cshtml:60-61`） | — |
| F14 | 标准列表 API 分页查询 | 新前端 / API 客户端 | GET `/Nodes/NodeData/GetPage`（Cube 约定，动词与路由前缀 **未在源码确认**） | `nodeId`、`dtStart`、`dtEnd`、`Q`、分页 | WebApi 控制器 `Search` 与 MVC 查询逻辑一致（`Stardust.WebApi/.../NodeDataController.cs:27-52`） | 无 `IndexView`，API 不返回 ECharts 配置 |
| F15 | 标准 CRUD 钩子 | Cube 默认 | Get / Insert / Update / Delete | — | 实体 `InsertOnly = true`（`节点数据.Biz.cs:20`）；控制器无 `OnInsert`/`OnUpdate`/`Valid` 重写；列表禁用新增（F08） | 更新/删除是否在 UI 仍可见：**未在源码确认** |

说明：`Search` 还读取 `p["Q"]` 关键字（`NodeDataController.cs:63`，匹配 `Name`/`Creator`/`CreateIP`，`节点数据.Biz.cs:132`），但 `_List_Search.cshtml` 未画出关键字控件；是否另有 Cube 默认搜索框：**未在源码确认**。

## 4. 列表

### 搜索控件（以 cshtml 为准）

| 控件 | 字段名 | 说明 | 文件:行号 |
|------|--------|------|-----------|
| 节点选择（hidden `nodeId` + 文本「搜索节点」） | `nodeId` | bootstrap-suggest，`NodeSearch` 远程 | `NodeData/_List_Search.cshtml:9`；片段 `Stardust.Web/Areas/Nodes/Views/Shared/_SelectNode.cshtml:23-37` |
| 日期范围片段 | 未在源码确认控件 id | Partial `_DateRange`，格式 `yyyy-MM-dd`；查询参数 `dtStart`、`dtEnd` 见 `NodeDataController.cs:34-35` | `NodeData/_List_Search.cshtml:10` |

### 列

**显式从列表移除**（`ListFields.RemoveField`）：`Id`；匹配 `*Latency` 的字段（实体含「网关延迟」「DNS延迟」「服务器延迟」，见 `Stardust.Data/Nodes/节点数据.cs:193-230`）；匹配 `*LossRate` 的字段（「网关丢包率」「DNS丢包率」「服务器丢包率」，见同文件 `201-238`）——配置见 `NodeDataController.cs:21`。

**Trace 列**

| 列 | 配置 | 文件:行号 |
|----|------|-----------|
| TraceId | `ListFields.TraceUrl()` | `NodeDataController.cs:21` |

**实体其余字段（未在 `RemoveField` 中移除，默认参与 Cube 列表元数据）**

节点（NodeID）、名称（Name）、系统负载（SystemLoad）、CPU率（CpuRate）、可用内存（AvailableMemory）、空闲内存（FreeMemory）、可用磁盘（AvailableFreeSpace）、磁盘IOPS（DiskIOPS）、磁盘活动（DiskActiveTime）、温度（Temperature）、电量（Battery）、信号（Signal）、上行速度（UplinkSpeed）、下行速度（DownlinkSpeed）、进程数（ProcessCount）、连接数（TcpConnections）、主动关闭（TcpTimeWait）、被动关闭（TcpCloseWait）、内网质量（IntranetScore）、外网质量（InternetScore）、延迟（Delay）、偏移（Offset）、本地时间（LocalTime）、开机时间（Uptime）、追踪（TraceId）、创建者（Creator）、创建时间（CreateTime）、创建地址（CreateIP）——中文名见 `Stardust.Data/Nodes/节点数据.cs` 各 `[DisplayName]`。

列在页面上的**完整顺序**、百分比/GMK 格式化是否与实体 `ItemType` 一致：依赖 Cube GetPage 下发，本页无 `Index.cshtml`，**未在源码确认**。

### 行操作

无 `_List_Toolbar_Custom.cshtml`；除 TraceId 链接外是否有 Cube 默认「编辑/删除/查看」：**未在源码确认**。

### 工具栏

无 `_List_Toolbar_Batch.cshtml`、无 `_List_Toolbar_Custom.cshtml`；批量操作：**无**。

### 图表

当 F10 条件满足时，列表上方（经 `ViewBag.Charts`）渲染 **1 个** ECharts 折线图（`NodeDataController.cs:80-142`）。

| 项 | 内容 | 文件:行号 |
|----|------|-----------|
| 标题 | 当前节点 `node.Name` | `NodeDataController.cs:82` |
| 高度 | 400px | `NodeDataController.cs:83` |
| X 轴 | `LocalTime`（数据按 `LocalTime` 升序） | `NodeDataController.cs:78`、`85` |
| Y 轴 0 | 名称「指标」，`type: value` | `NodeDataController.cs:87-88` |
| Y 轴 1 | 名称「网络」，`type: value` | `NodeDataController.cs:89` |
| 交互 | `AddDataZoom()`、`SetTooltip()` | `NodeDataController.cs:91`、`141` |

**折线序列（左 Y「指标」，除非注明右 Y）**

| 图例/系列名 | 数据字段 | 取值变换 | 右 Y（网络轴） | 条件 | 文件:行号 |
|-------------|----------|----------|----------------|------|-----------|
| 系统负载（字段 DisplayName） | SystemLoad | `Round(SystemLoad * 100)` | 否 | 始终 | `NodeDataController.cs:92` |
| CPU率 | CpuRate | `Round(CpuRate * 100)` | 否 | 始终 | `NodeDataController.cs:93` |
| 已用内存 | AvailableMemory（系列名手动设为「已用内存」） | `node.Memory==0 → 0`，否则 `100 - ((FreeMemory>0 ? FreeMemory : AvailableMemory) * 100 / node.Memory)` | 否 | 始终 | `NodeDataController.cs:95-96` |
| 已用磁盘 | AvailableFreeSpace（系列名「已用磁盘」） | `node.TotalSize==0 → 0`，否则 `100 - (AvailableFreeSpace * 100 / node.TotalSize)` | 否 | 始终 | `NodeDataController.cs:97-98` |
| 磁盘IOPS | DiskIOPS | 原值 | 否 | 始终 | `NodeDataController.cs:100` |
| 磁盘活动 | DiskActiveTime | `Round(DiskActiveTime * 100)` | 否 | 始终 | `NodeDataController.cs:101` |
| 温度 | Temperature | `Round(Temperature, 2)` | 否 | 存在任一点 `Temperature > 0` | `NodeDataController.cs:103-104` |
| 电量 | Battery | `Round(Battery * 100)` | 否 | 存在任一点 `Battery > 0` | `NodeDataController.cs:105-106` |
| 网络上行 | UplinkSpeed | `UplinkSpeed / 1000`（实体单位为字节/秒，DisplayName「上行速度」） | 是（`YAxisIndex = 1`） | 存在任一点 `UplinkSpeed > 0` | `NodeDataController.cs:108-112` |
| 网络下行 | DownlinkSpeed | `DownlinkSpeed / 1000` | 是 | 存在任一点 `DownlinkSpeed > 0` | `NodeDataController.cs:114-118` |
| 连接数 | TcpConnections | 原值 | 是 | 存在任一点 `TcpConnections > 0` | `NodeDataController.cs:121-124` |
| 内网质量 | IntranetScore | `Round(IntranetScore * 100)` | 否 | 始终 | `NodeDataController.cs:137` |
| 外网质量 | InternetScore | `Round(InternetScore * 100)` | 否 | 始终 | `NodeDataController.cs:138` |

**源码中已注释、当前不绘制**：TcpTimeWait、TcpCloseWait（原拟右 Y）、Offset（`NodeDataController.cs:126-135`、`140`）。

**未进图表但仍在列表中的性能相关字段**（在 RemoveField 未移除时）：信号（Signal）、进程数（ProcessCount）、主动关闭（TcpTimeWait）、被动关闭（TcpCloseWait）、延迟（Delay）、偏移（Offset）、开机时间（Uptime），以及被 RemoveField 隐藏的各 `*Latency`/`*LossRate` 字段——图表侧 **无** 对应序列。

## 5. 表单与副作用

无 `_Form_*.cshtml`；控制器无 `OnInsert`/`OnUpdate`/`Valid` 重写。

实体层：`InsertOnly = true`（仅插入、无更新 SQL，`节点数据.Biz.cs:20`）；`Valid` 在 `TraceId` 为空时写入 `DefaultSpan.Current?.TraceId`（`节点数据.Biz.cs:50`）；拦截器 `TimeInterceptor`、`IPInterceptor`、`TraceInterceptor`（`节点数据.Biz.cs:27-29`）。列表页 `EnableAdd = false`（`NodeDataController.cs:30`）。

无加密字段、无保存时自动创建关联对象：**未在源码确认**其它副作用。

## 6. 接口一览

无 `[HttpGet]`/`[HttpPost]` 等**公开自定义 Action**；行为均通过 Cube 标准路由 + 保护成员实现。

| 类型 | 说明 |
|------|------|
| 列表 Index / GetPage | GET，路径前缀 `/Nodes/NodeData`（GetPage 后缀 **未在源码确认**）；查询由重写 `Search` 完成（`NodeDataController.cs:28-64`） |
| Get / Insert / Update / Delete | Cube 标准实体 API；本页无额外钩子；插入受实体 `InsertOnly` 与 `EnableAdd=false` 约束 |

## 7. WebApi 差异

| 项 | MVC | WebApi | 文件:行号 |
|----|-----|--------|-----------|
| `Search` 查询逻辑 | `nodeId`/`dtStart`/`dtEnd`/`Q`、24h 页大小、`Id` 降序 | 与 MVC 相同 | MVC `28-64`；WebApi `27-52` |
| `PageSetting.EnableAdd = false` | 有 | **无** | MVC `30` |
| `PageSetting.EnableNavbar = false`（`nodeId > 0`） | 有 | **无** | MVC `52` |
| `IndexView` + ECharts | 有完整时序图 | **无**（控制器未重写 `IndexView`） | MVC `66-149` |
| 静态 `ListFields` | `RemoveField` + `TraceUrl` | 相同 | MVC `19-22`；WebApi `18-21` |

备注：WebApi 文件物理路径在 `Stardust.WebApi`，但命名空间仍为 `Stardust.Web.Areas.Nodes.Controllers`（`Stardust.WebApi/Areas/Nodes/Controllers/NodeDataController.cs:11`），与 MVC 文件并列对比时以方法体为准。

**自定义 Action**：MVC 与 WebApi 均无；差异仅在保护成员 `Search`/`IndexView` 与 `PageSetting`。


### 2026-11-04 WebApi 补齐记录

- 2026-11-04 复核：`Search`（nodeId/日期/24h 页大小/Id 降序）逐一 diff 对照，逻辑一致，无自定义 Action，**无需改动**。
- 原有差异属有意不补：`EnableAdd`/`EnableNavbar`（PageSetting 视图横切）、`IndexView` ECharts 时序图（前端用 GetPage 行数据自绘）。
## 8. 新前端必须保留

- [ ] 节点上下文入口：页签「性能」→ `/Nodes/NodeData?nodeId=`（`_Node_Nav.cshtml:23`）
- [ ] 搜索：节点选择器 `nodeId`（`_List_Search.cshtml:9` + `_SelectNode.cshtml`）
- [ ] 搜索：日期范围 `dtStart`/`dtEnd`（`_List_Search.cshtml:10`，与 `Search` 一致）
- [ ] 指定节点 + 默认 pageSize 20 时自动扩大为约 24 小时采样条数（含按 `node.Period` 换算，`NodeDataController.cs:40-49`）
- [ ] 默认排序：Id 降序（`NodeDataController.cs:61`）
- [ ] 列表禁用新增（`NodeDataController.cs:30`）
- [ ] 指定节点时隐藏列表 Navbar（`NodeDataController.cs:52`）
- [ ] 列表列：隐藏 Id 与各 `*Latency`/`*LossRate` 字段（`NodeDataController.cs:21`）
- [ ] TraceId 追踪链接列（`TraceUrl`，`NodeDataController.cs:21`）
- [ ] 有数据且节点存在时展示 ECharts：X=LocalTime；左 Y 指标序列（系统负载、CPU、已用内存、已用磁盘、磁盘 IOPS、磁盘活动、温度、电量、内网/外网质量）；右 Y 网络序列（上行/下行/连接数）及条件显示规则（`NodeDataController.cs:78-138`）
- [ ] 图表数据与列表：图表用时间排序全量点；列表展示最多 1000 行（`NodeDataController.cs:145-146`）
- [ ] 节点页签切换时保留 `dtStart`/`dtEnd`（`_Node_Nav.cshtml:60-61`）
- [ ] API 消费：`GetPage` 查询参数与 MVC `Search` 一致；若只做 API 需自行实现图表（WebApi 无 `IndexView`）

## 9. 证据

- `Stardust.Web/Areas/Nodes/Controllers/NodeDataController.cs`
- `Stardust.WebApi/Areas/Nodes/Controllers/NodeDataController.cs`
- `Stardust.Web/Areas/Nodes/Views/NodeData/_List_Search.cshtml`
- `Stardust.Web/Areas/Nodes/Views/Shared/_SelectNode.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`（检索无 NodeData）
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`（检索无 NodeData）
- `Stardust.Web/Areas/Nodes/Controllers/NodeController.cs`（注释链接）
- `Stardust.Data/Nodes/节点数据.cs`
- `Stardust.Data/Nodes/节点数据.Biz.cs`
- `Stardust.Server/Services/AlarmService.cs`（告警更多链接）
