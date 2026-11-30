# Redis 消息队列（Redis/RedisMessageQueue）

> 块：数据中间件  
> MVC：`Stardust.Web/Areas/Redis/Controllers/RedisMessageQueueController.cs`  
> WebApi：`Stardust.WebApi/Areas/Redis/Controllers/RedisMessageQueueController.cs`（2026-11-04 复核：Search/CRUD 一致；TraceUrl 追踪链属视图横切不补）  
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(30, false)]`（`RedisMessageQueueController.cs:11`，`false` 表示不进 Redis 区域菜单；显示名称取自实体 `[Description("Redis消息队列。Redis消息队列状态监控")]`，见 `Stardust.Data/RedisNodes/Redis消息队列.cs:19`）。

类注释：「Redis消息队列。管理 Redis 消息队列的消费状态和积压情况」（`RedisMessageQueueController.cs:10`）。

页面用于查看各 Redis 节点上消息队列（主题、类型、消费组、消费者数、积压消息数等）的监控快照，按节点、类别与更新时间筛选，并可从列表打开调用链追踪与管理审计日志。数据主要由后台服务写入/刷新；本控制器仅重写列表查询，变更仍走标准 Cube 保存并记审计（`LogOnChange = true`，`RedisMessageQueueController.cs:17`）。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Redis/RedisMessageQueue` | Cube 默认 Index；控制器无自定义 Index |
| 列表（带 Redis 节点） | `/Redis/RedisMessageQueue?redisId={redisId}` | `RedisMessageQueueController.cs:45-50`；`Stardust.Web/Areas/Redis/Views/RedisMessageQueue/_List_Search.cshtml:10` |
| 编辑 | `/Redis/RedisMessageQueue/Edit?Id={id}` | Cube 默认 |
| 详情 | `/Redis/RedisMessageQueue/Detail?id={id}` | Cube 默认 |

视图目录无 `Index.cshtml`、无 `_Form_*.cshtml`、无 `_List_Toolbar_Custom.cshtml`；自定义片段仅 `_List_Search.cshtml`（`Stardust.Web/Areas/Redis/Views/RedisMessageQueue/_List_Search.cshtml`）。

### 谁链进来

| 页签/入口文案 | 条件 | URL | 文件:行号 |
|---------------|------|-----|-----------|
| Redis 节点列表「队列」列 | 从 Redis 节点页点击 | `/Redis/RedisMessageQueue?redisId={Id}` | `Stardust.Web/Areas/Redis/Controllers/RedisNodeController.cs:42-45` |

`_App_Nav.cshtml`、`_Node_Nav.cshtml`、`_Project_Nav.cshtml` 全文未出现 `/Redis/RedisMessageQueue`（已检索 `Stardust.Web/Views/Shared/_App_Nav.cshtml`、`_Node_Nav.cshtml`、`_Project_Nav.cshtml`）。

`[Menu(30, false)]` 不在区域菜单暴露本页（`RedisMessageQueueController.cs:11`）；仍可通过上述 URL 或书签访问。

### 本页链出去

| 列/按钮文案 | 目标 URL | 打开方式 | 行为说明 | 文件:行号 |
|-------------|----------|----------|----------|-----------|
| 追踪（`TraceId` 列，`ListFields.TraceUrl()`） | `CubeSetting.Current.StarWeb` + `trace?id={TraceId}`（或配置含 `{traceId}` 占位符时替换） | `_blank` | `TraceId` 非空时显示；由 `StarUrlExtend` 解析 | `RedisMessageQueueController.cs:30`；`Cube/NewLife.CubeNC/Extensions/StarHelper.cs:44-69` |
| 审计日志 | `/Admin/Log?category=Redis消息队列&linkId={Id}` | `_frame` | 查看该队列记录关联管理日志 | `RedisMessageQueueController.cs:31-36` |

### 搜索区引用的共享片段

| 片段 | 作用 | 文件:行号 |
|------|------|-----------|
| `_SelectRedis` | 字段名 `redisId`；`bsSuggest` 调 `/Redis/RedisNode/NodeSearch?key=` | `Stardust.Web/Areas/Redis/Views/RedisMessageQueue/_List_Search.cshtml:10`；`Stardust.Web/Areas/Redis/Views/Shared/_SelectRedis.cshtml:20-37` |
| `_DateRange` | 日期范围；参数 `dtStart`、`dtEnd` 由 `Search` 读取 | `_List_Search.cshtml:15`；`RedisMessageQueueController.cs:47-48` |

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| F01 | 打开消息队列列表 | 直接 URL / 书签 | GET `/Redis/RedisMessageQueue` | Cube 分页参数 | 展示队列列表 | 未在源码确认鉴权失败表现 |
| F02 | 从 Redis 节点「队列」列进入 | `RedisNodeController` 列表链接 | GET `/Redis/RedisMessageQueue?redisId={Id}` | `redisId` | 搜索区带入节点；`Search` 过滤 `RedisId`（`RedisMessageQueueController.cs:45-50`；`Stardust.Data/RedisNodes/Redis消息队列.Biz.cs:99`） | `redisId` 缺省为 `-1` 时不按节点过滤（`RedisMessageQueueController.cs:45`；`Redis消息队列.Biz.cs:99`） |
| F03 | 按 Redis 节点筛选 | 搜索区 `_SelectRedis`（占位「搜索Redis」） | GET `/Redis/RedisMessageQueue` | `redisId` | 写入隐藏域 `#redisId`（`_SelectRedis.cshtml:23-24`）；选中时 Ajax GET `/Redis/RedisNode/NodeSearch?key=`（`:36`） | 清空选择时 `redisId` 置空（`:59-60`） |
| F04 | 按类别筛选 | 搜索区「类别：」下拉 | GET `/Redis/RedisMessageQueue` | `category`（空为「全部」） | `RedisMessageQueue.Search(..., category, ...)`（`RedisMessageQueueController.cs:46-50`；`Redis消息队列.Biz.cs:100`） | `_List_Search.cshtml:12-13` |
| F05 | 按更新时间范围筛选 | `@await Html.PartialAsync("_DateRange")` | GET `/Redis/RedisMessageQueue` | `dtStart`、`dtEnd` | 传入 `Search` 起止时间（`RedisMessageQueueController.cs:47-48`；`Redis消息队列.Biz.cs:102`） | `_List_Search.cshtml:15`；`_DateRange` 片段 cshtml 不在本仓库，控件 DOM：**未在源码确认** |
| F06 | 关键字搜索（搜索区无独立 cshtml 控件） | Cube 列表关键字或手工 URL | GET `/Redis/RedisMessageQueue` | `Q` | 匹配 `Name`、`Type`、创建/更新人 IP、备注等 Contains（`RedisMessageQueueController.cs:51`；`Redis消息队列.Biz.cs:103`） | `_List_Search.cshtml` 未画 `Q` 控件 |
| F07 | 浏览分页列表 | Cube 默认 | GET `/Redis/RedisMessageQueue` | 分页 | 当前页 `Search(p)` 结果 | 标准 Cube 行为 |
| F08 | 打开调用链追踪 | 列表「追踪」列（`TraceId`） | GET（外链，由 `StarHelper.BuildUrl` 生成） | `TraceId` | 新窗口打开星尘 trace 页 | `TraceId` 为空时列不显示（`StarHelper.cs:56`）；`StarWeb` 未配置时 Url 为 null（`:23-25`） |
| F09 | 打开队列审计日志 | 列表「审计日志」列 | GET `/Admin/Log?category=Redis消息队列&linkId={Id}` | `linkId` | `_frame` 内打开 | `RedisMessageQueueController.cs:31-36` |
| F10 | 标准 Cube 增删改查 | Cube 默认工具栏/表单 | GetPage / Get / Insert / Update / Delete / Detail / Edit | — | `Search` 重写（`RedisMessageQueueController.cs:43-52`）；`LogOnChange = true`（`:17`）；无 `OnInsert`/`OnUpdate`/`Valid` 控制器重写；实体 `Valid` 见 §5 | 列表已 `RemoveCreateField()`（`:19`）；表单无 `_Form_*.cshtml`，依赖实体元数据 |

## 4. 列表

### 搜索控件（以 cshtml 为准）

| 控件 | 字段名 | 说明 | 文件:行号 |
|------|--------|------|-----------|
| Redis 节点 suggest | `redisId` | Partial `_SelectRedis`；placeholder「搜索Redis」 | `Stardust.Web/Areas/Redis/Views/RedisMessageQueue/_List_Search.cshtml:10`；`Stardust.Web/Areas/Redis/Views/Shared/_SelectRedis.cshtml:24-25` |
| 下拉「类别：」 | `category` | `RedisMessageQueue.GetCategoryList()`，首项「全部」 | `_List_Search.cshtml:12-13` |
| 日期范围片段 | 未在源码确认控件 id | Partial `_DateRange`；参数 `dtStart`、`dtEnd` 见 `RedisMessageQueueController.cs:47-48` | `_List_Search.cshtml:15` |

URL 查询参数（搜索区无控件，由 `Search` 读取）：`Q`（`RedisMessageQueueController.cs:51`）。

### 列

**从列表移除的字段（不在列表展示）**

| 字段 | 文件:行号 |
|------|-----------|
| WebHook | `RedisMessageQueueController.cs:21` |
| CreateUserID | `RedisMessageQueueController.cs:19`；`Cube/NewLife.Cube/ViewModels/FieldCollection.cs:344-347`（`RemoveCreateField`） |
| CreateUser | 同上 |
| CreateUserName | 同上 |
| CreateTime | 同上 |
| CreateIP | 同上 |
| UpdateUserID | `RedisMessageQueueController.cs:20`；`FieldCollection.cs:353-356`（`RemoveUpdateField`） |
| UpdateUser | 同上 |
| UpdateUserName | 同上 |
| UpdateIP | 同上 |

**仍可能在列表展示的实体字段（未在 `RemoveField` 中删除）**

| 列名（DisplayName） | 字段 | 链接 | 文件:行号 |
|---------------------|------|------|-----------|
| 编号 | Id | 无 | `Stardust.Data/RedisNodes/Redis消息队列.cs:25-31` |
| Redis节点 | RedisId | 无 | `Stardust.Data/RedisNodes/Redis消息队列.cs:33-39` |
| 名称 | Name | 无 | `Stardust.Data/RedisNodes/Redis消息队列.cs:41-47` |
| 分类 | Category | 无 | `Stardust.Data/RedisNodes/Redis消息队列.cs:49-55` |
| 库 | Db | 无 | `Stardust.Data/RedisNodes/Redis消息队列.cs:57-63` |
| 主题 | Topic | 无 | `Stardust.Data/RedisNodes/Redis消息队列.cs:65-71` |
| 类型 | Type | 无 | `Stardust.Data/RedisNodes/Redis消息队列.cs:73-79` |
| 消费组 | Groups | 无 | `Stardust.Data/RedisNodes/Redis消息队列.cs:81-87` |
| 消费者 | Consumers | 无 | `Stardust.Data/RedisNodes/Redis消息队列.cs:89-95` |
| 总消费 | Total | 无 | `Stardust.Data/RedisNodes/Redis消息队列.cs:97-103` |
| 消息数 | Messages | 无 | `Stardust.Data/RedisNodes/Redis消息队列.cs:105-111` |
| 最大积压 | MaxMessages | 无 | `Stardust.Data/RedisNodes/Redis消息队列.cs:113-119` |
| 启用 | Enable | 无 | `Stardust.Data/RedisNodes/Redis消息队列.cs:121-127` |
| 消费者信息 | ConsumerInfo | 无 | `Stardust.Data/RedisNodes/Redis消息队列.cs:129-135` |
| 最早消费 | FirstConsumer | 无 | `Stardust.Data/RedisNodes/Redis消息队列.cs:137-143` |
| 最后活跃 | LastActive | 无 | `Stardust.Data/RedisNodes/Redis消息队列.cs:145-151` |
| 追踪 | TraceId | `ListFields.TraceUrl()` → 星尘 trace 外链 | `RedisMessageQueueController.cs:30`；`StarHelper.cs:44-58` |
| 更新时间 | UpdateTime | 无 | `Stardust.Data/RedisNodes/Redis消息队列.cs:224-231`；显式 `AddField("UpdateTime")`（`RedisMessageQueueController.cs:21`） |
| 备注 | Remark | 无 | `Stardust.Data/RedisNodes/Redis消息队列.cs:242-249` |

**扩展映射列（实体 Biz，是否出现在 GetPage 元数据：未在源码确认）**

| 列名 | 字段 | 说明 | 文件:行号 |
|------|------|------|-----------|
| 节点（名称） | RedisName | `[Map(nameof(RedisId), typeof(RedisNode), "Id")]` | `Stardust.Data/RedisNodes/Redis消息队列.Biz.cs:51-54` |

**虚拟链接列（源字段 UpdateTime）**

| 表头 | 字段名 | 目标 | 交互 | 文件:行号 |
|------|--------|------|------|-----------|
| 审计日志 | Log | `/Admin/Log?category=Redis消息队列&linkId={Id}` | `_frame` | `RedisMessageQueueController.cs:31-36` |

**已注释、未生效的列表配置**

| 说明 | 文件:行号 |
|------|-----------|
| 原计划自定义 `TraceId` 列文案「跟踪」与 `StarHelper.BuildUrl` | `RedisMessageQueueController.cs:23-28`（整段注释） |

列在页面上的**完整顺序**是否等于上表顺序：依赖 Cube GetPage 元数据，**未在源码确认**。

### 行操作

本视图目录无 `_List_Toolbar_Custom.cshtml` 或行内除链接列外的按钮。

### 工具栏

无自定义 `_List_Toolbar_*.cshtml`。标准 Cube 工具栏（新增/编辑/删除等）是否可用：**未在源码确认**。

### 图表

无。

## 5. 表单与副作用

无 `_Form_*.cshtml`。编辑/新增表单字段来自实体元数据。

**实体层（非本控制器重写）**

- 拦截器：`UserInterceptor`、`TimeInterceptor`、`IPInterceptor`（`Stardust.Data/RedisNodes/Redis消息队列.Biz.cs:25-27`）。
- `Valid`：`Groups` 超长截断（`:37-38`）；`TraceId` 为空时写入 `DefaultSpan.Current?.TraceId`（`:42`）；其余调用 `base.Valid`（`:40`）。

**保存副作用**

- `LogOnChange = true`：实体变更写审计（`RedisMessageQueueController.cs:17`）。
- 本控制器无 `OnInsert` / `OnUpdate` 重写。

## 6. 接口一览

| 接口 | 说明 | 权限 | 返回 |
|------|------|------|------|
| 标准 Cube 列表/CRUD | Index / GetPage / Get / Insert / Update / Delete / Detail / Edit | 未在源码确认 | 分页 JSON + 元数据；`Search` 见 `RedisMessageQueueController.cs:43-52` |

无本控制器内声明的自定义 `Action` 方法。

## 7. WebApi 差异

| 项 | MVC | WebApi |
|----|-----|--------|
| 基类 | `EntityController<RedisMessageQueue>`（`Stardust.Web/Areas/Redis/Controllers/RedisMessageQueueController.cs:13`） | `WebEntityController<RedisMessageQueue>`（`Stardust.WebApi/Areas/Redis/Controllers/RedisMessageQueueController.cs:12`） |
| `using NewLife.Cube.Extensions` | 有（MVC `:3`），`ListFields.TraceUrl()` 走 `StarHelper.TraceUrl` | 无；`TraceUrl()` 为兼容桩（`Stardust.WebApi/Compatibility/WebApiCompatExtensions.cs:15-18`） |
| 静态 `ListFields` / `Search` / `LogOnChange` | 有 | 与 MVC 一致（WebApi 文件 `:14-51`） |
| 源文件命名空间 | `Stardust.Web.Areas.Redis.Controllers` | 文件路径在 `Stardust.WebApi`，但命名空间仍为 `Stardust.Web.Areas.Redis.Controllers`（WebApi 文件 `:7`） |

**WebApi 缺失自定义 Action：无。**

**行为差异：** WebApi 的 `TraceUrl()` 不注册 `StarUrlExtend`，GetPage 元数据中 `TraceId` 列通常无追踪跳转 Url，新前端需自建（与 MVC `StarHelper.cs:44-69` 不对等）。

### 2026-11-04 WebApi 补齐记录

- 核验：MVC 与 WebApi 的 RedisMessageQueueController.cs 逐行 diff（忽略行尾），基线 HEAD 89c6a95f；对照本文 §3/§5/§6。
- 结论：Search/CRUD/LogOnChange 逐行一致。
- 不补项（视图横切）：追踪列外链——MVC LocalizedTraceUrl 经 StarHelper 拼 StarWeb trace 链；WebApi TraceUrl() 为兼容桩不写 Url，前端自建 /trace 链接。
- 处理：新增 Action 0 个、修改 0 处。差距矩阵：.temp/gap/platform.md；构建 0 错误。

## 8. 新前端必须保留

- [ ] 隐藏菜单页 `[Menu(30, false)]`，路由 `/Redis/RedisMessageQueue` 可访问
- [ ] Redis 节点列表「队列」→ `/Redis/RedisMessageQueue?redisId={Id}`（`RedisNodeController.cs:42-45`）
- [ ] 搜索：Redis 节点 `redisId`（`_SelectRedis` + `NodeSearch` Lov）
- [ ] 搜索：类别下拉 `category`（`RedisMessageQueue.GetCategoryList()`）
- [ ] 搜索：更新时间 `dtStart` / `dtEnd`（与 `_DateRange` 行为对齐）
- [ ] 关键字 `Q`（与 `Redis消息队列.Biz.cs:103` 字段范围一致）
- [ ] 列表列：§4 所列字段（含 `RedisName` 若 MVC 展示）+ 追踪 + 审计日志
- [ ] 追踪列：与 MVC `TraceUrl()` / `StarHelper.BuildUrl` 同等外链（WebApi meta 需自建 Url）
- [ ] 审计日志列 → `/Admin/Log?category=Redis消息队列&linkId={Id}`，`target=_frame`
- [ ] 标准 CRUD + 变更审计（`LogOnChange`）
- [ ] 保存时实体 `Valid`：`Groups` 截断、`TraceId` 默认填充（`Redis消息队列.Biz.cs:32-43`）

## 9. 证据

- `Stardust.Web/Areas/Redis/Controllers/RedisMessageQueueController.cs`
- `Stardust.WebApi/Areas/Redis/Controllers/RedisMessageQueueController.cs`
- `Stardust.Web/Areas/Redis/Views/RedisMessageQueue/_List_Search.cshtml`
- `Stardust.Web/Areas/Redis/Views/Shared/_SelectRedis.cshtml`
- `Stardust.Web/Areas/Redis/Controllers/RedisNodeController.cs`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Stardust.Data/RedisNodes/Redis消息队列.cs`
- `Stardust.Data/RedisNodes/Redis消息队列.Biz.cs`
- `Cube/NewLife.CubeNC/Extensions/StarHelper.cs`
- `Cube/NewLife.Cube/ViewModels/FieldCollection.cs`
- `Stardust.WebApi/Compatibility/WebApiCompatExtensions.cs`
