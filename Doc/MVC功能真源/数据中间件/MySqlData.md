# MySQL 数据（MySql/MySqlData）

> 块：数据中间件  
> MVC：`Stardust.Web/Areas/MySql/Controllers/MySqlDataController.cs`  
> WebApi：`Stardust.WebApi/Areas/MySql/Controllers/MySqlDataController.cs`（2026-11-04 复核：与 MVC 逐字节一致，无缺失 Action）  
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：控制器**无** `[Menu(...)]`（`Stardust.Web/Areas/MySql/Controllers/MySqlDataController.cs:11-12`）。是否仍出现在 MySQL 区域侧栏：**未在源码确认**（本 Area 无任何自定义 `.cshtml`，见 §2）。

实体描述：`[Description("MySql数据。MySql监控")]`（`Stardust.Data/MySqlNodes/MySql数据.cs:16-19`）。页面用于只读浏览监控服务写入的 MySQL 实例性能采样时序：按 MySQL 节点与主键雪花时间范围筛选，列表展示连接数、QPS/TPS、流量、InnoDB 缓冲池与命中率、慢查询、线程等指标。控制器继承 `ReadOnlyEntityController<MySqlData>`（`MySqlDataController.cs:12`），仅重写保护成员 `Search`（`MySqlDataController.cs:23-31`）。控制器 XML 注释写「表结构和数据内容」（`MySqlDataController.cs:10`），与实体字段含义（监控指标）不一致；以实体与 `Search` 行为为准。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/MySql/MySqlData` | Cube 默认 Index；控制器无公开自定义 Action |
| 列表（带节点） | `/MySql/MySqlData?mysqlId={mysqlId}` | `MySqlDataController.cs:25`、`Stardust.Web/Areas/MySql/Controllers/MySqlNodeController.cs:36-39` |
| 列表（带时间范围） | `/MySql/MySqlData?mysqlId={mysqlId}&dtStart={dtStart}&dtEnd={dtEnd}` | `MySqlDataController.cs:27-28` |
| 详情 | `/MySql/MySqlData/Detail?id={id}` | Cube 默认只读详情；本控制器无重写 |

**视图目录**：`Stardust.Web/Areas/MySql/Views/MySqlData` **不存在**（已确认 `Stardust.Web/Areas/MySql/` 下无任何 `.cshtml`）。无 `Index.cshtml`、无 `_List_Search.cshtml`、无 `_List_Toolbar_Custom.cshtml`、无 `_Form_*.cshtml`；列表与搜索 UI 依赖 Cube 默认模板，**未在源码确认**默认搜索区是否包含日期范围或关键字框。

### 谁链进来

| 页签/来源 | 条件 | URL | 文件:行号 |
|-----------|------|-----|-----------|
| 监控 | MySQL 节点列表虚拟列「监控」 | `/MySql/MySqlData?mysqlId={Id}` | `Stardust.Web/Areas/MySql/Controllers/MySqlNodeController.cs:36-39` |
| `_Project_Nav` | — | 未链到本页 | 已检索 `Stardust.Web/Views/Shared/_Project_Nav.cshtml`，无 `MySqlData` / `/MySql/MySqlData` |
| `_App_Nav` | — | 未链到本页 | 已检索 `Stardust.Web/Views/Shared/_App_Nav.cshtml`，无 `MySqlData` |
| `_Node_Nav` | — | 未链到本页 | 已检索 `Stardust.Web/Views/Shared/_Node_Nav.cshtml`，无 `MySqlData` |
| MySQL 区域菜单 | 控制器无 `[Menu]` | **未在源码确认**菜单项 | `MySqlDataController.cs:11-12` |

区域显示名：`[DisplayName("MySql监控")]`（`Stardust.Web/Areas/MySql/MySqlArea.cs:7`）。

### 本页链出去

本控制器未配置 `ListFields` 列外链、未配置工具栏跳转；除 Cube 默认行为（如可能存在的 Detail、追踪列）外，**未在源码确认**其它出站链接。

### 对外 Lov（非本控制器）

MySQL 区域无 `_SelectMySql` 或类似片段（已检索 `Stardust.Web` 下全部 `.cshtml`，无 `mysqlId` / `MySqlData` 引用）。节点筛选依赖 URL 参数 `mysqlId`（通常由节点列表「监控」列带入）。

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| F01 | 打开 MySQL 数据列表 | 直接 URL | GET `/MySql/MySqlData` | Cube 分页参数 | 渲染 Cube 默认只读列表 | 未在源码确认鉴权失败表现 |
| F02 | 从 MySQL 节点「监控」进入并限定节点 | 节点列表「监控」列 | GET `/MySql/MySqlData?mysqlId={Id}` | `mysqlId` | `Search` 读 `mysqlId` 并传入 `MySqlData.Search`（`MySqlDataController.cs:25-30`）；`mysqlId >= 0` 时按 `MySqlId == mysqlId` 过滤（`Stardust.Data/MySqlNodes/MySql数据.cs:316`） | 链接由 `MySqlNodeController` 静态列表字段（`MySqlNodeController.cs:36-39`） |
| F03 | URL 限定 MySQL 节点（搜索区无专用控件） | 手工 URL | GET `/MySql/MySqlData` | `mysqlId` | 同上；默认 `mysqlId` 缺省为 `-1` 时不加节点等式（`MySqlDataController.cs:25`、`MySql数据.cs:316`） | 无 `_List_Search.cshtml` 画节点选择器 |
| F04 | 按时间范围筛选 | Cube 默认搜索区或手工 URL | GET `/MySql/MySqlData` | `dtStart`、`dtEnd` | 传入 `MySqlData.Search`；主键 `Id` 雪花区间 `Between(start, end, Meta.Factory.Snow)`（`MySqlDataController.cs:27-28`、`MySql数据.cs:317`） | 默认搜索区是否含 `_DateRange`：**未在源码确认** |
| F05 | 关键字筛选 | Cube 默认搜索框或手工 URL | GET `/MySql/MySqlData` | `Q` | `MySqlData.Search` 非空时 `SearchWhereByKeys(key)`（`MySqlDataController.cs:30`、`MySql数据.cs:318`）；匹配字段集合 MySqlData 未在 `Search` 内写死，**未在源码确认** |
| F06 | 浏览分页列表 | Cube 默认 | GET `/MySql/MySqlData` | 分页 | 当前页 `Search(p)` 结果 | 标准 Cube 行为 |
| F07 | 标准只读 Cube 读接口 | 新前端 / API 客户端 | GET `/MySql/MySqlData` / GetPage / Get / Detail（GetPage 后缀 **未在源码确认**） | `mysqlId`、`dtStart`、`dtEnd`、`Q`、分页 | `ReadOnlyEntityController` 标准只读；查询由重写 `Search` 完成（`MySqlDataController.cs:23-31`）；无 Insert/Update 重写 | 是否在 UI 仍暴露写操作：**未在源码确认** |

## 4. 列表

### 搜索控件（以 cshtml 为准）

**无**本控制器专属 `_List_Search.cshtml`（视图目录不存在）。下表为 `Search` 实际读取的查询参数；页面上是否有对应控件依赖 Cube 默认列表模板，**未在源码确认**。

| 参数 | 读取位置 | 说明 | 文件:行号 |
|------|----------|------|-----------|
| `mysqlId` | `p["mysqlId"].ToInt(-1)` | 节点 Id；`-1` 表示不按节点过滤 | `MySqlDataController.cs:25` |
| `dtStart` | `p["dtStart"].ToDateTime()` | 时间范围起 | `MySqlDataController.cs:27` |
| `dtEnd` | `p["dtEnd"].ToDateTime()` | 时间范围止 | `MySqlDataController.cs:28` |
| `Q` | `p["Q"]` | 关键字 | `MySqlDataController.cs:30` |

### 列

**显式从列表移除**（静态构造函数）

| 操作 | 移除字段名 | 文件:行号 |
|------|------------|-----------|
| `RemoveCreateField()` | CreateUserID、CreateUser、CreateUserName、CreateTime、CreateIP | `MySqlDataController.cs:16`；定义 `Cube/NewLife.Cube/ViewModels/FieldCollection.cs:344-348` |
| `RemoveRemarkField()` | Remark、Description | `MySqlDataController.cs:17`；`Cube/NewLife.Cube/ViewModels/FieldCollection.cs:362-366` |

对本实体生效的移除包括：**创建时间**（CreateTime）、**备注**（Remark）（`MySql数据.cs:185-210`）。实体无 CreateUser 系列字段。

**未在 `RemoveField` 中移除、默认参与 Cube 列表元数据的实体字段**

| 列名（DisplayName） | 字段 | 说明摘要 | 文件:行号 |
|---------------------|------|----------|-----------|
| 编号 | Id | 雪花时间主键 | `Stardust.Data/MySqlNodes/MySql数据.cs:25-31` |
| MySql节点 | MySqlId | — | `MySql数据.cs:33-39` |
| 名称 | Name | 主字段 Master | `MySql数据.cs:41-47` |
| 启动时间 | Uptime | 单位秒 | `MySql数据.cs:49-55` |
| 当前连接数 | Connections | — | `MySql数据.cs:57-63` |
| 最大连接数 | MaxConnections | — | `MySql数据.cs:65-71` |
| 每秒查询数 | Qps | — | `MySql数据.cs:73-79` |
| 每秒事务数 | Tps | — | `MySql数据.cs:81-87` |
| 接收字节数 | BytesReceived | — | `MySql数据.cs:89-95` |
| 发送字节数 | BytesSent | — | `MySql数据.cs:97-103` |
| InnoDB缓冲池大小 | InnodbBufferPoolSize | 单位 MB | `MySql数据.cs:105-111` |
| InnoDB缓冲池页数 | InnodbBufferPoolPages | — | `MySql数据.cs:113-119` |
| InnoDB缓冲池命中率 | InnodbBufferPoolHitRate | — | `MySql数据.cs:121-127` |
| 键缓存命中率 | KeyCacheHitRate | — | `MySql数据.cs:129-135` |
| 查询缓存命中率 | QueryCacheHitRate | — | `MySql数据.cs:137-143` |
| 慢查询数 | SlowQueries | — | `MySql数据.cs:145-151` |
| 打开表数 | OpenTables | — | `MySql数据.cs:153-159` |
| 表锁等待数 | TableLocksWaited | — | `MySql数据.cs:161-167` |
| 线程数 | Threads | — | `MySql数据.cs:169-175` |
| 运行线程数 | ThreadsRunning | — | `MySql数据.cs:177-183` |
| 追踪 | TraceId | 扩展分类 | `MySql数据.cs:194-201` |

**扩展映射列（实体 Biz；是否出现在 GetPage 列表元数据：未在源码确认）**

| 列名 | 字段 | 映射 | 文件:行号 |
|------|------|------|-----------|
| 节点（名称） | MySqlName | `MySqlId` → `MySqlNode.Name` | `Stardust.Data/MySqlNodes/MySql数据.Biz.cs:124-127` |
| 开机时间（格式化） | UptimeName | `Uptime` → `TimeSpan` 字符串 | `MySql数据.Biz.cs:129-131` |

列在页面上的**完整顺序**、数值格式化是否与实体一致：依赖 Cube GetPage 下发，本页无 `Index.cshtml`，**未在源码确认**。

### 行操作

无 `_List_Toolbar_Custom.cshtml`；除 Cube 默认只读行操作外是否有「编辑/删除」：**未在源码确认**（基类为 `ReadOnlyEntityController`，`MySqlDataController.cs:12`）。

### 工具栏

无 `_List_Toolbar_Batch.cshtml`、无 `_List_Toolbar_Custom.cshtml`；批量操作：**无**。

### 图表

**无**。控制器 `Search` 未设置 `ViewBag.Charts`，无 ECharts 或其它图表配置（`MySqlDataController.cs:23-31`）。

## 5. 表单与副作用

无 `_Form_*.cshtml`；控制器无 `OnInsert` / `OnUpdate` / `Valid` 重写。

实体层：`Valid` 仅调用 `base.Valid`（`Stardust.Data/MySqlNodes/MySql数据.Biz.cs:49-66`）；拦截器 `TimeInterceptor`、`TraceInterceptor`（`MySql数据.Biz.cs:38-40`）；`Fill(IDictionary<String,String> status)` 由监控服务写入采样字段（`MySql数据.Biz.cs:150-210`），非本页保存触发。

无加密字段、无保存时自动创建关联对象、无表单隐藏字段配置：**无特殊副作用**（相对列表只读浏览）。

## 6. 接口一览

无 `[HttpGet]` / `[HttpPost]` 等**公开自定义 Action**；行为均通过 Cube 标准路由 + 保护成员 `Search` 实现。

| 类型 | 说明 |
|------|------|
| 列表 Index / GetPage | GET，路径前缀 `/MySql/MySqlData`（GetPage 后缀 **未在源码确认**）；查询由重写 `Search` 完成（`MySqlDataController.cs:23-31`） |
| Get / Detail | Cube 标准只读实体 API；本页无额外钩子 |
| Insert / Update / Delete | 继承 `ReadOnlyEntityController`；是否在路由层禁用：**未在源码确认** |

## 7. WebApi 差异

| 项 | MVC | WebApi | 文件:行号 |
|----|-----|--------|-----------|
| 基类 | `ReadOnlyEntityController<MySqlData>` | `ReadOnlyEntityController<MySqlData>`（未使用 `WebReadOnlyEntityController`，与同区 Redis 数据 WebApi 不同） | MVC `MySqlDataController.cs:12`；WebApi `Stardust.WebApi/Areas/MySql/Controllers/MySqlDataController.cs:12` |
| 静态 `ListFields` | `RemoveCreateField()`、`RemoveRemarkField()` | 相同 | MVC `14-17`；WebApi `14-17` |
| `Search` 逻辑 | `mysqlId` / `dtStart` / `dtEnd` / `Q` → `MySqlData.Search` | 与 MVC 相同 | MVC `23-31`；WebApi `23-31` |
| MVC 专属 `PageSetting` / 图表 | 无 | 无 | — |

备注：WebApi 文件物理路径在 `Stardust.WebApi`，命名空间仍为 `Stardust.Web.Areas.MySql.Controllers`（`Stardust.WebApi/Areas/MySql/Controllers/MySqlDataController.cs:8`）。

**WebApi 缺失自定义 Action：无（MVC 亦无公开自定义 Action）。**

**WebApi 相对 MVC 用户可感知缺失：无**（两端控制器源码一致）。

### 2026-11-04 WebApi 补齐记录

- 核验：MVC 与 WebApi 的 MySqlDataController.cs 逐行 diff（忽略行尾），基线 HEAD 89c6a95f；对照本文 §3/§5/§6。
- 结论：两文件逐字节一致，同用 ReadOnlyEntityController（含 mysqlId、dtStart/dtEnd 过滤雪花 Id、Q）。
- 处理：新增 Action 0 个、修改 0 处；不补项：无。
- 差距矩阵：.temp/gap/platform.md；构建 0 错误。

## 8. 新前端必须保留

- [ ] MySQL 节点列表「监控」→ `/MySql/MySqlData?mysqlId={Id}`（`MySqlNodeController.cs:36-39`）
- [ ] 查询参数 `mysqlId`（`MySqlDataController.cs:25`；缺省 `-1` 不过滤节点，`MySql数据.cs:316`）
- [ ] 查询参数 `dtStart` / `dtEnd`（`MySqlDataController.cs:27-28`，与 `MySql数据.cs:317` 一致）
- [ ] 查询参数 `Q`（`MySqlDataController.cs:30`，与 `MySql数据.cs:318` 一致）
- [ ] 列表列：隐藏 CreateTime、Remark（`MySqlDataController.cs:16-17`）；展示 §4 所列未移除字段
- [ ] 只读：无新增/编辑/自定义 Action；GetPage 查询与 MVC `Search` 一致
- [ ] 无服务端 ECharts；本页 MVC 亦无图表（`MySqlDataController.cs:23-31`）

## 9. 证据

- `Stardust.Web/Areas/MySql/Controllers/MySqlDataController.cs`
- `Stardust.WebApi/Areas/MySql/Controllers/MySqlDataController.cs`
- `Stardust.Web/Areas/MySql/Controllers/MySqlNodeController.cs`
- `Stardust.Web/Areas/MySql/MySqlArea.cs`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`（检索无 MySqlData）
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`（检索无 MySqlData）
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`（检索无 MySqlData）
- `Stardust.Data/MySqlNodes/MySql数据.cs`
- `Stardust.Data/MySqlNodes/MySql数据.Biz.cs`
- `Stardust.Data/MySqlNodes/Model.xml`
- `Cube/NewLife.Cube/ViewModels/FieldCollection.cs`（RemoveCreateField / RemoveRemarkField）
- `Stardust.WebApiTests/Areas/MySqlTests.cs`（`MySql/MySqlData/GetFields` 端点引用）

（已确认 `Stardust.Web/Areas/MySql/Views/MySqlData/` 无 `.cshtml`；功能清单 §3 共 7 条。）
