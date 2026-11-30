# Redis 数据（Redis/RedisData）

> 块：数据中间件  
> MVC：`Stardust.Web/Areas/Redis/Controllers/RedisDataController.cs`  
> WebApi：`Stardust.WebApi/Areas/Redis/Controllers/RedisDataController.cs`（2026-11-04 复核：Search 一致；ECharts/PageSetting 属视图横切不补）  
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(40, false)]`（`RedisDataController.cs:12`，第二个参数 `false` 表示不进 Cube 侧栏菜单）。

Redis 数据页用于查看监控服务采集的 Redis 实例性能时序采样：按 Redis 节点与主键雪花时间范围筛选，列表展示 ops、流量、连接、内存、Keys 等指标；在选定节点且查询有结果时，列表上方绘制 ECharts 折线图（`RedisDataController.cs:11-14`、`RedisDataController.cs:46-71`）。控制器继承 `ReadOnlyEntityController<RedisData>`（`RedisDataController.cs:14`），列表侧每次 `Search` 禁用新增（`RedisDataController.cs:27`）。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Redis/RedisData` | Cube 默认 Index；控制器无公开自定义 Action |
| 列表（带节点） | `/Redis/RedisData?redisId={redisId}` | `RedisDataController.cs:29`、`Stardust.Web/Areas/Redis/Controllers/RedisNodeController.cs:39` |
| 列表（带时间范围） | `/Redis/RedisData?redisId={redisId}&dtStart={dtStart}&dtEnd={dtEnd}` | `RedisDataController.cs:31-32` |

视图目录无 `Index.cshtml`、无 `_Form_*.cshtml`、无 `_List_Toolbar_Custom.cshtml`；自定义片段仅 `_List_Search.cshtml`（`Stardust.Web/Areas/Redis/Views/RedisData/_List_Search.cshtml`）。

### 谁链进来

| 页签/来源 | 条件 | URL | 文件:行号 |
|-----------|------|-----|-----------|
| 监控 | Redis 节点列表虚拟列「监控」 | `/Redis/RedisData?redisId={Id}` | `Stardust.Web/Areas/Redis/Controllers/RedisNodeController.cs:36-39` |
| `_Project_Nav` | — | 未链到本页（仅「Redis 节点」→ `/Redis/RedisNode?projectId=`） | 已检索 `Stardust.Web/Views/Shared/_Project_Nav.cshtml:19`，无 `RedisData` |
| `_App_Nav` | — | 未链到本页 | 已检索 `Stardust.Web/Views/Shared/_App_Nav.cshtml`，无 `RedisData` |
| `_Node_Nav` | — | 未链到本页 | 已检索 `Stardust.Web/Views/Shared/_Node_Nav.cshtml`，无 `RedisData` |
| Redis 区域菜单 | `[Menu(40, false)]` | 不进菜单 | `RedisDataController.cs:12` |

### 本页链出去

本控制器未配置列表列外链或工具栏跳转；除 Cube 默认行为（如可能存在的 Detail/追踪列）外，**未在源码确认**其它出站链接。

### 对外依赖的 Lov（搜索区，非本控制器 Action）

| 调用方 | 请求 | 说明 | 文件:行号 |
|--------|------|------|-----------|
| 搜索区 `_SelectRedis` | GET `/Redis/RedisNode/NodeSearch?key=` + 用户输入 | `bsSuggest`；展示别名 编号/名称/地址/类别 | `Stardust.Web/Areas/Redis/Views/Shared/_SelectRedis.cshtml:36-38` |
| Redis 数据搜索 | 引用 `_SelectRedis`，字段名 `redisId` | hidden `redisId` + 文本「搜索Redis」 | `Stardust.Web/Areas/Redis/Views/RedisData/_List_Search.cshtml:9` |

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| F01 | 打开 Redis 数据列表 | 直接 URL | GET `/Redis/RedisData` | Cube 分页参数 | 渲染默认列表 + 搜索区 | 未在源码确认鉴权失败表现 |
| F02 | 从 Redis 节点「监控」进入并限定节点 | 节点列表「监控」列 | GET `/Redis/RedisData?redisId={Id}` | `redisId` | `Search` 按 `RedisId == redisId` 过滤（`Stardust.Data/RedisNodes/Redis数据.Biz.cs:191`） | 链接由 `RedisNodeController` 静态列表字段配置（`RedisNodeController.cs:36-39`） |
| F03 | 选择/搜索 Redis 节点 | 搜索区 Redis 选择器 | GET `/Redis/RedisData`（列表刷新） | `redisId`（hidden） | 提交后按节点过滤 | `RedisData/_List_Search.cshtml:9`；远程建议见 `_SelectRedis.cshtml:36-37` |
| F04 | 按日期范围筛选 | 搜索区 `_DateRange` 片段 | GET `/Redis/RedisData` | `dtStart`、`dtEnd` | 主键雪花 `Id` 落在区间内（`RedisDataController.cs:31-32`、`Redis数据.Biz.cs:193`） | `_DateRange` 片段 cshtml 不在本仓库，具体控件 DOM：**未在源码确认**；引用 `RedisData/_List_Search.cshtml:10` |
| F05 | 关键字筛选（搜索区无控件） | 手工 URL 或 Cube 默认搜索框（若存在） | GET `/Redis/RedisData` | `Q` | 匹配 `Name` / `TopCommand` / `Remark` 包含关键字（`RedisDataController.cs:44`、`Redis数据.Biz.cs:192`） | `_List_Search.cshtml` 未画 `Q` 控件 |
| F06 | 默认按编号降序 | 未指定排序 | GET `/Redis/RedisData` | — | `OrderBy = _.Id.Desc()`（`RedisDataController.cs:42`） | — |
| F07 | 指定节点且默认页大小时拉取约 24 小时采样 | `redisId > 0` 且 `PageSize == 20` | GET `/Redis/RedisData` | `redisId` | `PageSize` 改为 `24 * 60`（注释写「最近10小时」，代码为 1440 条/分钟采样假设，见 `RedisDataController.cs:36-37`） | 仅当 `redisId > 0` 且 `p.PageSize == 20` 触发 |
| F08 | 禁用列表「新增」 | 每次 `Search` | — | — | `PageSetting.EnableAdd = false`（`RedisDataController.cs:27`） | 仅 MVC `PageSetting` |
| F09 | 指定节点时隐藏列表导航条 | `redisId > 0` 的 `Search` | — | — | `PageSetting.EnableNavbar = false`（`RedisDataController.cs:39`） | 仅 MVC |
| F10 | 查看 Redis 性能时序图 | 列表有数据且能解析节点 | GET `/Redis/RedisData`（Index 视图） | `redisId` | `Search` 内设置 `ViewBag.Charts` 单图 ECharts（`RedisDataController.cs:46-71`） | 需 `list.Count > 0` 且 `redisId >= 0` 且 `RedisNode.FindById(redisId)` 非空（`RedisDataController.cs:46-50`）；`redisId == -1` 时不绘图（`RedisDataController.cs:50`） |
| F11 | 标准只读列表/详情 API | 新前端 / API 客户端 | GET `/Redis/RedisData` / GetPage / Get / Detail（Cube 约定，GetPage 后缀 **未在源码确认**） | `redisId`、`dtStart`、`dtEnd`、`Q`、分页 | `ReadOnlyEntityController` 标准只读；查询由重写 `Search` 完成（`RedisDataController.cs:25-75`） | 无 Insert/Update 重写；是否在 UI 仍暴露写操作：**未在源码确认** |

## 4. 列表

### 搜索控件（以 cshtml 为准）

| 控件 | 字段名 | 说明 | 文件:行号 |
|------|--------|------|-----------|
| Redis 选择（hidden `redisId` + 文本「搜索Redis」） | `redisId` | bootstrap-suggest，`NodeSearch` 远程 | `RedisData/_List_Search.cshtml:9`；片段 `Stardust.Web/Areas/Redis/Views/Shared/_SelectRedis.cshtml:23-24` |
| 日期范围片段 | 未在源码确认控件 id | Partial `_DateRange`；查询参数 `dtStart`、`dtEnd` 见 `RedisDataController.cs:31-32` | `RedisData/_List_Search.cshtml:10` |

URL 查询参数（搜索区无控件，由 `Search` / 实体 `Search` 读取）：`Q`（`RedisDataController.cs:44`、`Redis数据.Biz.cs:192`）。

### 列

**显式从列表移除**（`ListFields.RemoveField`）

| 字段 | DisplayName | 文件:行号 |
|------|-------------|-----------|
| Id | 编号 | `RedisDataController.cs:18` |
| TopCommand | 最忙命令 | `RedisDataController.cs:19` |

**实体其余字段（未在 `RemoveField` 中移除，默认参与 Cube 列表元数据）**

| 列名（DisplayName） | 字段 | 说明摘要 | 文件:行号 |
|---------------------|------|----------|-----------|
| Redis节点 | RedisId | — | `Stardust.Data/RedisNodes/Redis数据.cs:33-39` |
| 名称 | Name | 主字段 | `Stardust.Data/RedisNodes/Redis数据.cs:41-47` |
| 速度 | Speed | 每秒操作数 | `Stardust.Data/RedisNodes/Redis数据.cs:49-55` |
| 入流量 | InputKbps | 单位 kbps | `Stardust.Data/RedisNodes/Redis数据.cs:57-63` |
| 出流量 | OutputKbps | 单位 kbps | `Stardust.Data/RedisNodes/Redis数据.cs:65-71` |
| 启动时间 | Uptime | 单位秒 | `Stardust.Data/RedisNodes/Redis数据.cs:73-79` |
| 连接数 | ConnectedClients | — | `Stardust.Data/RedisNodes/Redis数据.cs:81-87` |
| 已用内存 | UsedMemory | 单位 MB | `Stardust.Data/RedisNodes/Redis数据.cs:89-95` |
| 碎片率 | FragmentationRatio | — | `Stardust.Data/RedisNodes/Redis数据.cs:97-103` |
| Keys数 | Keys | — | `Stardust.Data/RedisNodes/Redis数据.cs:105-111` |
| 过期Keys | ExpiredKeys | — | `Stardust.Data/RedisNodes/Redis数据.cs:113-119` |
| 驱逐Keys | EvictedKeys | maxmemory 回收 | `Stardust.Data/RedisNodes/Redis数据.cs:121-127` |
| 命中数 | KeySpaceHits | — | `Stardust.Data/RedisNodes/Redis数据.cs:129-135` |
| Miss数 | KeySpaceMisses | — | `Stardust.Data/RedisNodes/Redis数据.cs:137-143` |
| 命令数 | Commands | — | `Stardust.Data/RedisNodes/Redis数据.cs:145-151` |
| 读取数 | Reads | — | `Stardust.Data/RedisNodes/Redis数据.cs:153-159` |
| 写入数 | Writes | — | `Stardust.Data/RedisNodes/Redis数据.cs:161-167` |
| 平均过期 | AvgTtl | 毫秒 | `Stardust.Data/RedisNodes/Redis数据.cs:169-175` |
| 创建时间 | CreateTime | 扩展分类 | `Stardust.Data/RedisNodes/Redis数据.cs:185-192` |
| 追踪 | TraceId | 扩展分类 | `Stardust.Data/RedisNodes/Redis数据.cs:194-201` |
| 备注 | Remark | 扩展分类 | `Stardust.Data/RedisNodes/Redis数据.cs:203-210` |

**扩展映射列（实体 Biz，是否出现在 GetPage 列表元数据：未在源码确认）**

| 列名 | 字段 | 映射 | 文件:行号 |
|------|------|------|-----------|
| 节点（名称） | RedisName | `RedisId` → `RedisNode.Name` | `Stardust.Data/RedisNodes/Redis数据.Biz.cs:112-115` |
| 开机时间（格式化） | UptimeName | `Uptime` → `TimeSpan` 字符串 | `Stardust.Data/RedisNodes/Redis数据.Biz.cs:117-119` |
| 平均存活时间（格式化） | AvgTtlName | `AvgTtl` → `TimeSpan` 字符串 | `Stardust.Data/RedisNodes/Redis数据.Biz.cs:121-123` |

列在页面上的**完整顺序**、数值格式化是否与实体一致：依赖 Cube GetPage 下发，本页无 `Index.cshtml`，**未在源码确认**。

### 行操作

无 `_List_Toolbar_Custom.cshtml`；除 Cube 默认只读行操作外是否有「编辑/删除」：**未在源码确认**。

### 工具栏

无 `_List_Toolbar_Batch.cshtml`、无 `_List_Toolbar_Custom.cshtml`；批量操作：**无**。

### 图表

当 F10 条件满足时，列表上方（经 `ViewBag.Charts`）渲染 **1 个** ECharts 折线图（`RedisDataController.cs:54-70`）。

| 项 | 内容 | 文件:行号 |
|----|------|-----------|
| 标题 | 当前 Redis 节点 `node.Name` | `RedisDataController.cs:56` |
| 高度 | 400px | `RedisDataController.cs:57` |
| X 轴 | `CreateTime`（数据按 `Id` 升序后取 `CreateTime`） | `RedisDataController.cs:52`、`59` |
| Y 轴 | 名称「指标」，`SetY("指标")` | `RedisDataController.cs:60` |
| 交互 | `AddDataZoom()`、`SetTooltip()` | `RedisDataController.cs:61`、`69` |

**折线序列（均绑定左 Y「指标」；数据点为当前页 `Search` 返回列表排序后全量 `list2`）**

| 图例/系列名（字段 DisplayName） | 数据字段 | 绘制 API | 平滑 | 文件:行号 |
|----------------------------------|----------|----------|------|-----------|
| 速度 | Speed | `AddLine(..., true)` | 是（第 4 参数 `true`） | `RedisDataController.cs:63` |
| 入流量 | InputKbps | `Add` | 未在源码确认 | `RedisDataController.cs:64` |
| 出流量 | OutputKbps | `Add` | 未在源码确认 | `RedisDataController.cs:65` |
| 连接数 | ConnectedClients | `Add` | 未在源码确认 | `RedisDataController.cs:66` |
| 已用内存 | UsedMemory | `Add` | 未在源码确认 | `RedisDataController.cs:67` |
| Keys数 | Keys | `Add` | 未在源码确认 | `RedisDataController.cs:68` |

**未进图表但仍在列表中的指标字段**（在 `RemoveField` 未移除时）：Redis节点（RedisId）、名称（Name）、启动时间（Uptime）、碎片率（FragmentationRatio）、过期Keys（ExpiredKeys）、驱逐Keys（EvictedKeys）、命中数（KeySpaceHits）、Miss数（KeySpaceMisses）、命令数（Commands）、读取数（Reads）、写入数（Writes）、平均过期（AvgTtl）、创建时间（CreateTime）、追踪（TraceId）、备注（Remark）；已从列表隐藏的编号（Id）、最忙命令（TopCommand）——图表侧 **无** 对应序列。

## 5. 表单与副作用

无 `_Form_*.cshtml`；控制器无 `OnInsert` / `OnUpdate` / `Valid` 重写。

实体层：`Valid` 仅调用 `base.Valid`（`Stardust.Data/RedisNodes/Redis数据.Biz.cs:33-39`）；拦截器 `TimeInterceptor`、`IPInterceptor`（`Redis数据.Biz.cs:27-28`）；`Fill(IDictionary<String,String> inf)` 由监控服务写入采样字段（`Redis数据.Biz.cs:212-287`），非本页保存触发。列表页 `EnableAdd = false`（`RedisDataController.cs:27`）。

无加密字段、无保存时自动创建关联对象：**未在源码确认**其它表单副作用。

## 6. 接口一览

无 `[HttpGet]` / `[HttpPost]` 等**公开自定义 Action**；行为均通过 Cube 标准路由 + 保护成员 `Search` 实现。

| 类型 | 说明 |
|------|------|
| 列表 Index / GetPage | GET，路径前缀 `/Redis/RedisData`（GetPage 后缀 **未在源码确认**）；查询由重写 `Search` 完成（`RedisDataController.cs:25-75`）；MVC 列表响应附带 `ViewBag.Charts`（`RedisDataController.cs:70`） |
| Get / Detail | Cube 标准只读实体 API；本页无额外钩子 |
| Insert / Update / Delete | 继承 `ReadOnlyEntityController`；是否在路由层禁用：**未在源码确认** |

## 7. WebApi 差异

| 项 | MVC | WebApi | 文件:行号 |
|----|-----|--------|-----------|
| 基类 | `ReadOnlyEntityController<RedisData>` | `WebReadOnlyEntityController<RedisData>` | MVC `RedisDataController.cs:14`；WebApi `Stardust.WebApi/Areas/Redis/Controllers/RedisDataController.cs:13` |
| `Search` 查询逻辑 | `redisId` / `dtStart` / `dtEnd` / `Q`、`Id` 降序、24h 页大小 | 与 MVC 相同 | MVC `25-44`；WebApi `24-41` |
| `PageSetting.EnableAdd = false` | 有 | **无** | MVC `27` |
| `PageSetting.EnableNavbar = false`（`redisId > 0`） | 有 | **无** | MVC `39` |
| `ViewBag.Charts` + ECharts | 有（`Search` 内构建） | **无**（注释「纯 API 无视图，原 MVC 图表(ECharts)已删除」，`Stardust.WebApi/.../RedisDataController.cs:26`） | MVC `46-71` |
| 静态 `ListFields` | 移除 `Id`、`TopCommand` | 相同 | MVC `16-19`；WebApi `15-18` |

备注：WebApi 文件物理路径在 `Stardust.WebApi`，命名空间仍为 `Stardust.Web.Areas.Redis.Controllers`（`Stardust.WebApi/Areas/Redis/Controllers/RedisDataController.cs:8`）。

**WebApi 缺失自定义 Action：无（MVC 亦无公开自定义 Action）。**

**WebApi 相对 MVC 用户可感知缺失**：服务端 ECharts 配置（需客户端用 GetPage 行数据自建图）；列表元数据中的 `EnableAdd=false` 与 `EnableNavbar=false`（WebApi GetPage 是否下发等价标志：**未在源码确认**）。

### 2026-11-04 WebApi 补齐记录

- 核验：MVC 与 WebApi 的 RedisDataController.cs 逐行 diff（忽略行尾），基线 HEAD 89c6a95f；对照本文 §3/§5/§6。
- 结论：Search 逐行一致（redisId、dtStart/dtEnd 过滤雪花 Id、Q、Id 降序、redisId>0 且 PageSize==20 时改 24*60）。
- 不补项（视图横切）：①服务端 ECharts（ViewBag.Charts；WebApi 注释「纯 API 无视图，原 MVC 图表(ECharts)已删除」，前端用 GetPage 行数据自绘）；②PageSetting.EnableAdd/EnableNavbar（Razor 列表 UI 专用）。
- 处理：新增 Action 0 个、修改 0 处。差距矩阵：.temp/gap/platform.md；构建 0 错误。

## 8. 新前端必须保留

- [ ] Redis 节点列表「监控」→ `/Redis/RedisData?redisId={Id}`（`RedisNodeController.cs:36-39`）
- [ ] 搜索：Redis 选择器 `redisId`（`RedisData/_List_Search.cshtml:9` + `_SelectRedis.cshtml`）
- [ ] 搜索：日期范围 `dtStart` / `dtEnd`（`RedisData/_List_Search.cshtml:10`，与 `Search` 一致）
- [ ] URL 关键字 `Q`（与 `Redis数据.Biz.cs:192` 一致，即使搜索区无控件）
- [ ] 指定节点 + 默认 pageSize 20 时 `PageSize` 改为 `24 * 60`（`RedisDataController.cs:36-37`）
- [ ] 默认排序：Id 降序（`RedisDataController.cs:42`）
- [ ] 列表禁用新增（`RedisDataController.cs:27`）
- [ ] 指定节点时隐藏列表 Navbar（`RedisDataController.cs:39`）
- [ ] 列表列：隐藏 Id、TopCommand（`RedisDataController.cs:18-19`）；展示实体其余指标列（见 §4）
- [ ] 有数据且节点存在且 `redisId >= 0` 时展示 ECharts：X=CreateTime；Y 轴「指标」；序列 速度（平滑线）、入流量、出流量、连接数、已用内存、Keys数（`RedisDataController.cs:52-68`）
- [ ] API 消费：GetPage 查询参数与 MVC `Search` 一致；WebApi 不返回图表 JSON，需前端用列表行自建图（`Stardust.WebApi/.../RedisDataController.cs:26`）

## 9. 证据

- `Stardust.Web/Areas/Redis/Controllers/RedisDataController.cs`
- `Stardust.WebApi/Areas/Redis/Controllers/RedisDataController.cs`
- `Stardust.Web/Areas/Redis/Views/RedisData/_List_Search.cshtml`
- `Stardust.Web/Areas/Redis/Views/Shared/_SelectRedis.cshtml`
- `Stardust.Web/Areas/Redis/Controllers/RedisNodeController.cs`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`（检索无 RedisData）
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`（检索无 RedisData）
- `Stardust.Data/RedisNodes/Redis数据.cs`
- `Stardust.Data/RedisNodes/Redis数据.Biz.cs`
