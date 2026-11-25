# Redis 节点（Redis/RedisNode）

> 块：数据中间件  
> MVC：`Stardust.Web/Areas/Redis/Controllers/RedisNodeController.cs`  
> WebApi：`Stardust.WebApi/Areas/Redis/Controllers/RedisNodeController.cs`（2026-11-04 复核：NodeSearch/Refresh/Search 一致，[LovList] 为 WebApi 增强）  
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(50)]`（`RedisNodeController.cs:16`，未写 `false`，按 Cube 惯例进 Redis 区域菜单；菜单显示名称取自实体 `[Description("Redis节点。Redis管理")]`，见 `Stardust.Data/RedisNodes/Redis节点.cs:19`）。

Redis 节点页用于登记并维护受监控的 Redis 实例（连接地址、认证、启用与队列扫描开关等），查看从 Redis 拉取回填的版本/模式/角色/内存等运行态字段，并从列表一键进入该节点的监控数据页、消息队列页，或手动触发一次节点与关联队列的追踪刷新。变更写入审计（`LogOnChange = true`，`RedisNodeController.cs:24`）。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Redis/RedisNode` | Cube 默认 Index；控制器无自定义 Index |
| 列表（带项目上下文） | `/Redis/RedisNode?projectId={projectId}` | `Stardust.Web/Views/Shared/_Project_Nav.cshtml:19` |
| 列表（单节点） | `/Redis/RedisNode?Id={id}` | `RedisNodeController.cs:70-74` |
| 编辑 | `/Redis/RedisNode/Edit?Id={id}` | Cube 默认 |
| 详情 | `/Redis/RedisNode/Detail?id={id}` | Cube 默认 |
| 节点 Lov JSON | `/Redis/RedisNode/NodeSearch` | `RedisNodeController.cs:92-107` |
| 行内刷新 | `/Redis/RedisNode/Refresh?Id={id}` | `RedisNodeController.cs:48-52`、`111-139` |

视图目录无 `Index.cshtml`、无 `_Form_*.cshtml`、无 `_List_Toolbar_Custom.cshtml`；自定义片段仅 `_List_Search.cshtml`（`Stardust.Web/Areas/Redis/Views/RedisNode/_List_Search.cshtml`）。

### 谁链进来

| 页签/入口文案 | 条件 | URL | 文件:行号 |
|---------------|------|-----|-----------|
| Redis 节点 | 项目导航 `_Project_Nav`，`projectId > 0` | `/Redis/RedisNode?projectId=` + projectId | `Stardust.Web/Views/Shared/_Project_Nav.cshtml:19` |
| Redis 区域菜单 | `[Menu(50)]` | `/Redis/RedisNode` | `RedisNodeController.cs:16` |

`_App_Nav.cshtml`、`_Node_Nav.cshtml` 全文未出现 `/Redis/RedisNode`（已检索 `Stardust.Web/Views/Shared/_App_Nav.cshtml`、`_Node_Nav.cshtml`）。

### 本页链出去

| 列/按钮文案 | 目标 URL | 打开方式 | 行为说明 | 文件:行号 |
|-------------|----------|----------|----------|-----------|
| `{ProjectName}`（项目列） | `/Platform/GalaxyProject?projectId={ProjectId}` | `_frame` | 打开所属星系项目 | `RedisNodeController.cs:31-33` |
| 监控 | `/Redis/RedisData?redisId={Id}` | 未设置 `Target`（Cube 默认当前窗口/框架） | 按节点 Id 进入 Redis 监控数据列表 | `RedisNodeController.cs:36-39` |
| 队列 | `/Redis/RedisMessageQueue?redisId={Id}` | 未设置 `Target` | 按节点 Id 进入该 Redis 下的消息队列列表 | `RedisNodeController.cs:42-45` |
| 刷新 | `/Redis/RedisNode/Refresh?Id={Id}` | `DataAction = "action"` | Ajax 调用自定义 `Refresh`，非整页跳转；成功返回 `JsonRefresh` 文案 | `RedisNodeController.cs:48-52`、`111-139` |
| 审计日志 | `/Admin/Log?category=Redis节点&linkId={Id}`（`category` 经 UrlEncode） | `_frame` | 查看该节点关联管理日志 | `RedisNodeController.cs:55-59` |

### 对外提供的 Lov（非本页 UI，调本控制器）

| 调用方 | 请求 | 说明 | 文件:行号 |
|--------|------|------|-----------|
| Redis 区域 Redis 选择器 `_SelectRedis` | GET `/Redis/RedisNode/NodeSearch?key=` + 用户输入 | `bsSuggest`；展示别名 编号/名称/地址/类别 | `Stardust.Web/Areas/Redis/Views/Shared/_SelectRedis.cshtml:36-38` |
| Redis 数据搜索 | 引用 `_SelectRedis` 片段 | 字段名 `redisId` | `Stardust.Web/Areas/Redis/Views/RedisData/_List_Search.cshtml:9` |

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| F01 | 打开 Redis 节点列表 | Redis 菜单 `[Menu(50)]` | GET `/Redis/RedisNode` | Cube 分页参数 | 展示节点列表 | 未在源码确认鉴权失败表现 |
| F02 | 从项目页签「Redis 节点」进入 | `_Project_Nav.cshtml:19` | GET `/Redis/RedisNode?projectId={projectId}` | `projectId` | 列表 `Search` 未读本控制器内 `projectId` 键（`RedisNodeController.cs:68-84`）；是否由 Cube/数据权限扩展过滤：**未在源码确认** |
| F03 | 只查看单个节点 | URL `Id` | GET `/Redis/RedisNode?Id={id}` | `Id` | `nodeId > 0` 时 `FindById` 后仅返回该节点数组（`RedisNodeController.cs:70-74`） | 节点不存在时返回空列表：**未在源码确认** |
| F04 | 按类别筛选 | 搜索区「类别：」下拉 | GET `/Redis/RedisNode` | `category`（空为「全部」） | 传入 `RedisNode.Search(..., category, ...)`（`RedisNodeController.cs:77-84`） | `_List_Search.cshtml:11-12` |
| F05 | 按更新时间范围筛选 | `@await Html.PartialAsync("_DateRange")` | GET `/Redis/RedisNode` | `dtStart`、`dtEnd` | 传入 `Search` 起止时间（`RedisNodeController.cs:81-84`） | `_List_Search.cshtml:14`；`_DateRange` 片段 cshtml 不在本仓库，控件 DOM：**未在源码确认** |
| F06 | URL 带入地址/启用/关键字（搜索区无控件） | 手工 URL 或它页跳转 | GET `/Redis/RedisNode` | `server`、`enable`、`Q` | `Search` 读取并传入 `RedisNode.Search`（`RedisNodeController.cs:78-79`、`84`） | `_List_Search.cshtml` 未画对应控件 |
| F07 | 浏览分页列表 | Cube 默认 | GET `/Redis/RedisNode` | 分页 | 当前页 `Search(p)` 结果 | 标准 Cube 行为 |
| F08 | 点击项目名打开星系项目 | 列表项目列 | GET `/Platform/GalaxyProject?projectId={ProjectId}` | `ProjectId` | `_frame` 内打开 | `RedisNodeController.cs:31-33` |
| F09 | 打开该节点监控数据 | 列表「监控」列 | GET `/Redis/RedisData?redisId={Id}` | `redisId` | 进入 Redis 数据列表（目标控制器 `RedisDataController`） | `RedisNodeController.cs:36-39` |
| F10 | 打开该节点消息队列 | 列表「队列」列 | GET `/Redis/RedisMessageQueue?redisId={Id}` | `redisId` | 进入消息队列列表 | `RedisNodeController.cs:42-45` |
| F11 | 手动刷新节点与关联队列 | 列表「刷新」列 | 未在 cshtml 写死动词；Cube `DataAction="action"` 调 `/Redis/RedisNode/Refresh?Id={Id}` | `Id`（Action 形参 `id`） | `_redisService.TraceNode(node)`；对该节点下 `Enable=true` 的队列逐个 `TraceQueue` 并 `Update`（`RedisNodeController.cs:121-127`）；写成功审计日志（`129`）；`JsonRefresh($"刷新[{node}]成功！")`（`139`） | 需 `[EntityAuthorize(PermissionFlags.Update)]`（`110`）；异常写失败日志并 `throw`（`132-135`）；`node == null` 仍返回 `JsonRefresh`（`113-139`） |
| F12 | 打开节点审计日志 | 列表「审计日志」列 | GET `/Admin/Log?category=...&linkId={Id}` | `linkId` | `_frame` 内打开 | `RedisNodeController.cs:55-59` |
| F13 | Lov 搜索 Redis 节点 JSON | `_SelectRedis` Ajax | GET `/Redis/RedisNode/NodeSearch` | `category`、`key` | JSON 数组元素含 `Id`、`Name`、`Server`、`Category`（`101-106`）；固定 `enable=true` 与全时间范围（`99`）；默认排序 `Name`（`97-98`） | 无显式 `[EntityAuthorize]`（`92`）；MVC 无 `[LovList]`（WebApi 有，见 §7） |
| F14 | 标准 Cube 增删改查 | Cube 默认工具栏/表单 | GetPage / Get / Insert / Update / Delete / Detail | — | `Search` 重写（`68-84`）；`LogOnChange = true`（`24`）；无 `OnInsert`/`OnUpdate`/`Valid` 重写 | 列表已 `RemoveCreateField()`（`27`）；表单字段布局无 `_Form_*.cshtml`，依赖实体元数据 |

## 4. 列表

### 搜索控件（以 cshtml 为准）

| 控件 | 字段名 | 说明 | 文件:行号 |
|------|--------|------|-----------|
| 下拉「类别：」 | `category` | `RedisNode.GetCategoryList()`，首项「全部」 | `Stardust.Web/Areas/Redis/Views/RedisNode/_List_Search.cshtml:11-12` |
| 日期范围片段 | 未在源码确认控件 id | Partial `_DateRange`；参数 `dtStart`、`dtEnd` 见 `RedisNodeController.cs:81-82` | `_List_Search.cshtml:14` |

URL 查询参数（搜索区无控件，由 `Search` 读取）：`Id`、`server`、`enable`、`Q`（`RedisNodeController.cs:70-84`）。

### 列

**从列表移除的字段（不在列表展示）**

| 字段 | 文件:行号 |
|------|-----------|
| WebHook | `RedisNodeController.cs:26` |
| AlarmMemoryRate | `RedisNodeController.cs:26` |
| AlarmConnections | `RedisNodeController.cs:26` |
| AlarmSpeed | `RedisNodeController.cs:26` |
| AlarmInputKbps | `RedisNodeController.cs:26` |
| AlarmOutputKbps | `RedisNodeController.cs:26` |
| UpdateUser | `RedisNodeController.cs:28` |
| UpdateUserID | `RedisNodeController.cs:28` |
| UpdateIP | `RedisNodeController.cs:28` |
| Remark | `RedisNodeController.cs:28` |
| 创建相关列（`RemoveCreateField()`） | `RedisNodeController.cs:27` |

**仍可能在列表展示的实体字段（未在 `RemoveField` 中删除）**

| 列名（DisplayName） | 字段 | 链接 | 文件:行号 |
|---------------------|------|------|-----------|
| 编号 | Id | 无 | `Stardust.Data/RedisNodes/Redis节点.cs:25-31` |
| 项目 | ProjectId | 无 | `Stardust.Data/RedisNodes/Redis节点.cs:33-39` |
| 项目（名称） | ProjectName | `/Platform/GalaxyProject?projectId={ProjectId}`，`_frame` | `RedisNodeController.cs:31-33`；映射 `Stardust.Data/RedisNodes/Redis节点.cs:367-368` |
| 名称 | Name | 无 | `Stardust.Data/RedisNodes/Redis节点.cs:41-47` |
| 分类 | Category | 无 | `Stardust.Data/RedisNodes/Redis节点.cs:49-55` |
| 地址 | Server | 无 | `Stardust.Data/RedisNodes/Redis节点.cs:57-63` |
| 用户名称 | UserName | 无 | `Stardust.Data/RedisNodes/Redis节点.cs:65-71` |
| 密码 | Password | 无 | `Stardust.Data/RedisNodes/Redis节点.cs:73-79` |
| 版本 | Version | 无 | `Stardust.Data/RedisNodes/Redis节点.cs:81-87` |
| 模式 | Mode | 无 | `Stardust.Data/RedisNodes/Redis节点.cs:89-95` |
| 角色 | Role | 无 | `Stardust.Data/RedisNodes/Redis节点.cs:97-103` |
| 内存容量 | MaxMemory | 无 | `Stardust.Data/RedisNodes/Redis节点.cs:105-111` |
| 内存策略 | MemoryPolicy | 无 | `Stardust.Data/RedisNodes/Redis节点.cs:113-119` |
| 分配器 | MemoryAllocator | 无 | `Stardust.Data/RedisNodes/Redis节点.cs:121-127` |
| 启用 | Enable | 无 | `Stardust.Data/RedisNodes/Redis节点.cs:129-135` |
| 队列 | ScanQueue | 无（布尔字段，非下列「队列」链接列） | `Stardust.Data/RedisNodes/Redis节点.cs:137-143` |
| 更新时间 | UpdateTime | 无 | `Stardust.Data/RedisNodes/Redis节点.cs:253-260` |

**虚拟链接列（源字段均为 UpdateTime）**

| 表头 | 字段名 | 目标 | 交互 | 文件:行号 |
|------|--------|------|------|-----------|
| 监控 | Monitor | `/Redis/RedisData?redisId={Id}` | 导航 | `RedisNodeController.cs:36-39` |
| 队列 | Queue | `/Redis/RedisMessageQueue?redisId={Id}` | 导航 | `RedisNodeController.cs:42-45` |
| 刷新 | Refresh | `/Redis/RedisNode/Refresh?Id={Id}` | `DataAction = "action"`，Ajax 刷新 | `RedisNodeController.cs:48-52` |
| 审计日志 | Log | `/Admin/Log?category=Redis节点&linkId={Id}` | `_frame` | `RedisNodeController.cs:55-59` |

列在页面上的**完整顺序**是否等于上表顺序：依赖 Cube GetPage 元数据，**未在源码确认**。

### 行操作

本视图目录无 `_List_Toolbar_Custom.cshtml` 或行内除链接列外的按钮。

### 工具栏

无自定义 `_List_Toolbar_*.cshtml`。标准 Cube 工具栏（新增/编辑/删除等）是否可用及与 `RemoveCreateField()` 的关系：**未在源码确认**。

### 图表

无。

## 5. 表单与副作用

无 `_Form_*.cshtml`。编辑/新增表单字段来自实体元数据；告警类字段带 `[Category("告警")]`（`Stardust.Data/RedisNodes/Redis节点.cs:147-197`），列表中已隐藏告警列但表单仍可能存在。

**实体层（非本控制器重写）**

- 拦截器：`UserInterceptor`、`TimeInterceptor`、`IPInterceptor`（`Stardust.Data/RedisNodes/Redis节点.Biz.cs:25-27`）。
- `Valid`：仅调用 `base.Valid`，无额外业务（`Stardust.Data/RedisNodes/Redis节点.Biz.cs:32-55`）。
- `Fill(IDictionary<String,String> inf)`：由监控服务回填 Version/Mode/Role/内存等（`Stardust.Data/RedisNodes/Redis节点.Biz.cs:146-161`），非保存表单时在本控制器触发。

**保存副作用**

- `LogOnChange = true`：实体变更写审计（`RedisNodeController.cs:24`）。
- 本控制器无 `OnInsert` / `OnUpdate` 重写。

密码字段在实体为明文列（`Stardust.Data/RedisNodes/Redis节点.cs:73-79`）；编辑页是否掩码显示：**未在源码确认**。

## 6. 接口一览

| 接口 | 说明 | 权限 | 返回 |
|------|------|------|------|
| 标准 Cube 列表/CRUD | Index / GetPage / Get / Insert / Update / Delete / Detail | 未在源码确认 | 分页 JSON + 元数据；`Search` 见 `68-84` |
| `NodeSearch` | Lov 节点搜索 | 无显式特性（`92`） | JSON `{ Id, Name, Server, Category }[]`（`101-106`） |
| `Refresh` | 追踪节点并刷新其启用队列 | `[EntityAuthorize(PermissionFlags.Update)]`（`110`） | `JsonRefresh("刷新[{node}]成功！")`（`139`） |

## 7. WebApi 差异

| 项 | MVC | WebApi |
|----|-----|--------|
| 基类 | `EntityController<RedisNode>`（`RedisNodeController.cs:18`） | `WebEntityController<RedisNode>`（`Stardust.WebApi/Areas/Redis/Controllers/RedisNodeController.cs:18`） |
| `NodeSearch` | 无 `[LovList]`（`RedisNodeController.cs:92`） | 有 `[LovList]`（`Stardust.WebApi/Areas/Redis/Controllers/RedisNodeController.cs:91`） |
| 审计日志列 URL 编码 | `HttpUtility.UrlEncode`（`RedisNodeController.cs:58`） | `WebUtility.UrlEncode`（`Stardust.WebApi/Areas/Redis/Controllers/RedisNodeController.cs:57`） |
| `Search` / `NodeSearch` / `Refresh` / 列表链接列配置 | 有 | 有（静态构造函数与逻辑一致，`Stardust.WebApi/Areas/Redis/Controllers/RedisNodeController.cs:22-140`） |

**WebApi 缺失自定义 Action：无（`NodeSearch`、`Refresh` 均有对应）。**

### 2026-11-04 WebApi 补齐记录

- 核验：MVC 与 WebApi 的 RedisNodeController.cs 逐行 diff（忽略行尾），基线 HEAD 89c6a95f；对照本文 §3/§5/§6。
- 结论：NodeSearch、Refresh、Search 逐行一致（三者 WebApi 均已有）。差异仅两处：[LovList] 仅 WebApi 有（SPA 增强，不回补 MVC）；HttpUtility→WebUtility UrlEncode（等价）。
- 处理：新增 Action 0 个、修改 0 处；不补项：无。
- 差距矩阵：.temp/gap/platform.md；构建 0 错误。

## 8. 新前端必须保留

- [ ] Redis 菜单 `[Menu(50)]` → `/Redis/RedisNode`
- [ ] 项目导航「Redis 节点」→ `/Redis/RedisNode?projectId=`（`Doc/MVC功能真源/README.md:62` 与 `_Project_Nav.cshtml:19`）
- [ ] 搜索：类别下拉 `category`（`RedisNode.GetCategoryList()`）
- [ ] 搜索：更新时间 `dtStart` / `dtEnd`（与 `_DateRange` 行为对齐）
- [ ] URL 筛选：`Id` 单节点、`server`、`enable`、`Q`
- [ ] 列表列：实体字段（含密码列是否展示需与 MVC 一致）+ 项目名链接 + 监控/队列/刷新/审计日志四列
- [ ] 监控列 → `/Redis/RedisData?redisId={Id}`
- [ ] 队列列 → `/Redis/RedisMessageQueue?redisId={Id}`
- [ ] 刷新列 → `/Redis/RedisNode/Refresh?Id={Id}`（Ajax，`DataAction="action"` 语义）
- [ ] 审计日志列 → `/Admin/Log?category=Redis节点&linkId={Id}`，`target=_frame`
- [ ] 项目列 → `/Platform/GalaxyProject?projectId={ProjectId}`，`target=_frame`
- [ ] `NodeSearch` Lov（仅 `enable=true` 节点，返回 Id/Name/Server/Category）
- [ ] `Refresh`：Update 权限；TraceNode + 启用队列 TraceQueue；成功/失败审计日志
- [ ] 变更审计（`LogOnChange`）

## 9. 证据

- `Stardust.Web/Areas/Redis/Controllers/RedisNodeController.cs`
- `Stardust.WebApi/Areas/Redis/Controllers/RedisNodeController.cs`
- `Stardust.Web/Areas/Redis/Views/RedisNode/_List_Search.cshtml`
- `Stardust.Web/Areas/Redis/Views/Shared/_SelectRedis.cshtml`
- `Stardust.Web/Areas/Redis/Views/RedisData/_List_Search.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Data/RedisNodes/Redis节点.cs`
- `Stardust.Data/RedisNodes/Redis节点.Biz.cs`
- `Doc/MVC功能真源/README.md`
