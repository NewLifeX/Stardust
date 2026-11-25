# 链路查询（Monitors/Trace）

> 块：监控调用链
> MVC：`Stardust.Web/Areas/Monitors/Controllers/TraceController.cs`
> WebApi：`Stardust.WebApi/Areas/Monitors/Controllers/TraceController.cs`
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

**范围说明**：`Areas/Monitors` 下 `TraceController` 仅提供菜单入口与 TraceId 搜索框（`TraceController.cs:14-19`，`Areas/Monitors/Views/Trace/Index.cshtml`）。表单提交到根路由 `/trace`，调用链时间轴与「日志详情」由 `Stardust.Web/Controllers/TraceController.cs` 的 `Index` 渲染；关系图由同文件 `Graph` 渲染。以下按用户要求完整记录 **Index（含根控制器 `/trace` 行为）** 与 **Graph**，并标注各自源码位置。

## 1. 用户用它做什么

菜单特性：`[DisplayName("链路查询")]`、`[Menu(10, true)]`（`Stardust.Web/Areas/Monitors/Controllers/TraceController.cs:9-10`），`true` 表示进监控中心侧栏；区域为「监控中心」`MonitorsArea`（`Stardust.Web/Areas/Monitors/MonitorsArea.cs:9-10`）。

用户在监控中心打开「链路查询」页，输入一个或多个 TraceId，跳转到全站 `/trace` 查看跨应用调用链时间轴；可在页内切换到日志详情表、力导向关系图或环形关系图。其它监控列表（SampleData TraceId 列、SampleData2 trace 列、TraceData/TraceDayStat/TraceHourStat/TraceMinuteStat「追踪」）也会链到 `/trace?id={TraceId}`。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL | 证据 |
|------|-----|------|
| 监控中心 TraceId 搜索入口 | GET `/Monitors/Trace` 或 `/Monitors/Trace/Index` | `TraceController.cs:14-18`；Cube `MonitorsArea` 默认路由，**未在源码确认**大小写别名 |
| 调用链（时间轴） | GET `/trace?id={traceId}` | `Stardust.Web/Controllers/TraceController.cs:21-54`；`Areas/Monitors/Views/Trace/Index.cshtml:10` 表单 `action="/trace"` |
| 调用链（日志详情表） | GET `/trace?id={traceId}&layout=detail` | `TraceController.cs:33-52`；`Views/Trace/_Nav.cshtml:8` |
| 关系图（力导向，默认） | GET `/graph?id={traceId}` | `TraceController.cs:57-58`；`Views/Trace/_Nav.cshtml:9` |
| 关系图（环形 layout） | GET `/graph?id={traceId}&layout=circular` | `TraceController.cs:211-216`；`Views/Trace/_Nav.cshtml:10` |

根控制器类标记 `[AllowAnonymous]`（`Stardust.Web/Controllers/TraceController.cs:13`），但当 `StarServerSetting.TraceAnonymous` 为 false 且未登录时，`Index` 与 `Graph` 均重定向登录页（`TraceController.cs:24-25`、`60-61`）。

### 谁链进来

| 来源 | 文案/列 | URL |
|------|---------|-----|
| 监控侧栏 | 链路查询 | GET `/Monitors/Trace`（`TraceController.cs:10`） |
| SampleData 列表 TraceId 列 | 字段链 | `/trace?id={TraceId}`（`SampleDataController.cs:46`） |
| SampleData2 列表 trace 列 | 字段链 | `/trace?id={TraceId}`（`SampleData2Controller.cs:22`） |
| TraceData 行操作「追踪」 | 重定向 | `/trace?id={TraceId}`（`TraceDataController.cs:139`） |
| TraceDayStat / TraceHourStat / TraceMinuteStat `Trace` Action | 重定向 | `/trace?id={traceId}`（`TraceDayStatController.cs:160`、`TraceHourStatController.cs:159`、`TraceMinuteStatController.cs:160`） |

`_App_Nav.cshtml`、`_Node_Nav.cshtml`、`_Project_Nav.cshtml` **未在源码确认**含指向 `/Monitors/Trace` 或 `/trace` 的链接（本次必读范围未覆盖三文件全文）。

### 本页链出去

| 入口 | 目标 |
|------|------|
| 搜索框提交 | GET `/trace?id=`（`Areas/Monitors/Views/Trace/Index.cshtml:10-20`） |
| 顶栏「调用链」 | `/trace?id=@traceId`（`Views/Trace/_Nav.cshtml:7`） |
| 顶栏「日志详情」 | `/trace?id=@traceId&layout=detail`（`Views/Trace/_Nav.cshtml:8`） |
| 顶栏「关系图」 | `/graph?id=@traceId`（`Views/Trace/_Nav.cshtml:9`） |
| 顶栏「关系环」 | `/graph?id=@traceId&layout=circular`（`Views/Trace/_Nav.cshtml:10`） |
| 调用链表「应用」列 | `/Monitors/appDayStat?monitorId={AppId}`（`Views/Trace/_CallChain.cshtml:68-81`） |
| 调用链表「操作名」列 | `/Monitors/traceDayStat?appid={AppId}&itemId={ItemId}`（`Views/Trace/_CallChain.cshtml:69-84`） |
| 调用链/详情表「查看」 | `/monitors/sampledata/detail/{Id}`（`Views/Trace/_CallChain.cshtml:102`、`Views/Trace/Detail.cshtml:76`） |
| 详情表「应用」 | `/Monitors/appDayStat?monitorId={AppId}`（`Views/Trace/Detail.cshtml:42-63`） |
| 详情表「操作名」 | `/Monitors/traceDayStat?appid={AppId}&itemId={ItemId}`（`Views/Trace/Detail.cshtml:43-65`） |

`Views/Trace/Index.cshtml:23-26` 中 `_AppChain` 多应用时间轴片段整段注释，**当前不渲染**。

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| T01 | 打开监控中心链路搜索页 | 侧栏「链路查询」 | GET `/Monitors/Trace` | 无 | `EnableNavbar=false`（`TraceController.cs:16`）；渲染标题「全链路追踪」与 TraceId 搜索框（`Areas/Monitors/Views/Trace/Index.cshtml:8-24`） | 未在源码确认权限粒度 |
| T02 | 提交 TraceId 查询 | 搜索框「查询」按钮 | GET `/trace` | `id`：TraceId，placeholder 说明支持逗号分隔多个（`Index.cshtml:15-19`） | 浏览器跳转到根 `TraceController.Index` | 若 `id` 为空，根 `Index` 抛 `ArgumentNullException`（`TraceController.cs:27`） |
| T03 | 查看调用链时间轴 | `/trace` 默认或顶栏「调用链」 | GET `/trace` | `id`；可选 `layout` 非 `detail` 时走时间轴视图 | 未登录且禁止匿名时跳转 `/Admin/User/Login?r=...`（`TraceController.cs:24-25`）；`id` 为 4 段 `-` 分隔时取第 2 段为 traceId（`TraceController.cs:29-31`）；`Search` 取 `SampleData` 并排序（`TraceController.cs:35`、`229-380`）；`PageSetting.EnableNavbar=false`（`TraceController.cs:43`）；有数据时渲染 `_Nav` + `_CallChain`（`Views/Trace/Index.cshtml:19-30`） | `id` 为空抛异常（`TraceController.cs:27`）；无数据时不渲染 `_CallChain`（`Index.cshtml:27-30`） |
| T04 | 查看日志详情表 | 顶栏「日志详情」 | GET `/trace` | `id`、`layout=detail` | 同 T03 鉴权与 id 解析；返回 `Detail` 视图与排序表（`TraceController.cs:51-52`、`Views/Trace/Detail.cshtml:24-81`） | 同 T03 |
| T05 | 查看力导向关系图 | 顶栏「关系图」或直达 `/graph` | GET `/graph` | `id` | 鉴权同 T03（`TraceController.cs:60-61`）；id 解析同 T03（`TraceController.cs:63-67`）；`Search` 同 T03（`TraceController.cs:69`）；聚合节点/边、分类图标、symbol 尺寸归一化（`TraceController.cs:71-183`）；`layout` 空则 `force`（`TraceController.cs:216`）；渲染 `Graph.cshtml` + ECharts graph（`TraceController.cs:226`、`Views/Trace/Graph.cshtml:36-109`） | `id` 为空抛异常（`TraceController.cs:63`） |
| T06 | 查看环形关系图 | 顶栏「关系环」 | GET `/graph` | `id`、`layout=circular` | 同 T05，ECharts `layout: '@Model.Layout'` 为 circular（`Graph.cshtml:72`） | 同 T05 |
| T07 | 多 TraceId 一次查询 | 搜索框逗号分隔 | GET `/trace` 或 `/graph` | `id` 含逗号 | `Search` 内 `traceId.Split(',').Distinct()`（`TraceController.cs:238`） | 无数据时列表为空，视图无表体 |
| T08 | 主库无数据查备份 | 隐式（任意 `/trace` 或 `/graph`） | GET | `id` | `SampleData.Search` 为空则 `SampleData2.Search` 并 `CopyFrom` 到 `SampleData`（`TraceController.cs:243-256`） | 备份仍无数据则返回空列表 |
| T09 | 边界 Span 补前一天 | 隐式 | GET | `id` | 首条 `CreateTime` 在当天 0 点 0-5 秒内则再查前一天 `SampleData` 合并（`TraceController.cs:262-268`） | 仅当主库已有数据时触发 |
| T10 | 查询结果写入备份 | 隐式 | GET | `id` | 结果数 `< PageSize` 时对每个 traceId 调用 `SampleData2.Backup`（`TraceController.cs:271-278`） | 未在源码确认失败提示 |
| T11 | 更新埋点项最近 TraceId | 隐式 | GET | `id` | 有数据且 `TraceItem` 非空时写 `TraceId` 为最多 5 个 id 拼接并 `Update`（`TraceController.cs:283-290`） | `TraceItem` 为空则跳过 |
| T12 | 调用链深度排序 | 隐式 | GET | `id` | 按 parent/span 栈深度排序并写 `Level`（`TraceController.cs:293-377`） | 残留未入栈数据追加到结果末尾（`TraceController.cs:365`） |
| T13 | 关系图节点按类型归类 | Graph 页 | GET `/graph` | `id` | 每应用首个 span 用 `App` 类；同应用后续当 Kind 为 api、http、rps、rpc、db、redis、mq、event、mqtt、modbus、biz、other 时按 Kind 命名与截断（`TraceController.cs:85-114`）；挂 `TraceData.NodeName` 后缀（`TraceController.cs:120-127`） | `TraceItem` 为空时仍用应用名 |
| T14 | 关系图节点大小 | Graph 页 | GET `/graph` | `id` | 同名校验合并 `Cost`；symbol 尺寸映射 40–100（`TraceController.cs:140-183`） | 节点数为 0 时 max/min 为 0 |
| T15 | 顶栏视图切换 | `_Nav` | GET | `traceId` 来自 `page["id"]` | 四个链接切换调用链/详情/两种关系图（`Views/Trace/_Nav.cshtml:6-10`；`Views/Trace/Index.cshtml:16-21`） | `traceId` 为空时不渲染 `_Nav`（`Index.cshtml:19-22`） |

Monitors 区 `TraceController` **无** `OnInsert` / `OnUpdate` / `Valid` / `Search` 重写；**无** Cube 标准 CRUD 列表。

## 4. 列表

### Monitors/Trace 搜索页（`Areas/Monitors/Views/Trace/Index.cshtml`）

| 类型 | 内容 |
|------|------|
| 搜索控件 | 单个文本框 `name="id"`，`type="search"`，placeholder「搜索TraceId（支持逗号分隔的多个TraceId）」（`Index.cshtml:15`） |
| 按钮 | 「查询」`type="submit"`（`Index.cshtml:17-19`） |
| 数据列 | 无 |
| 行操作 | 无 |
| 工具栏 | 无 |
| 图表 | 无 |

### 根 `/trace` 调用链（`Views/Trace/_CallChain.cshtml`）

| 列 | 说明 | 证据 |
|----|------|------|
| 应用 | 链 `appDayStat` | `_CallChain.cshtml:16-17、81` |
| 操作名 | 按 `Level` 全角空格缩进；链 `traceDayStat`；Kind 为 db 时 orange，mq/redismq/mqtt/mns/emq 时 mediumpurple，redis 时 palevioletred | `_CallChain.cshtml:17-18、56-66、75-84` |
| 时间轴 | 相对 min/max 的百分比条；失败 palevioletred；Kind db 为 orange；Kind 为 net、rpc、mq、redismq、mqtt、mns、emq 为 mediumpurple；成功默认 lightgreen | `_CallChain.cshtml:18-19、42-54` |
| 数值 | `Value` 格式化 | `_CallChain.cshtml:19、99` |
| 节点 | `TraceData.NodeName` | `_CallChain.cshtml:20、100` |
| 操作 | 「查看」→ sampledata detail | `_CallChain.cshtml:21、102` |

行操作：无独立按钮列以外操作。工具栏：无。图表：无（时间轴为 HTML 条，非 ECharts）。

### 根 `/trace?layout=detail`（`Views/Trace/Detail.cshtml`）

| 列 | 可排序 | 证据 |
|----|--------|------|
| 应用 | 否 | `Detail.cshtml:27、63` |
| 操作名 | 是（`GetSortUrl("Name")`） | `Detail.cshtml:28、64-65` |
| 正常 | 是（Success） | `Detail.cshtml:29、67-68` |
| 开始时间 | 是（StartTime） | `Detail.cshtml:30、70` |
| 耗时 | 是（Cost） | `Detail.cshtml:31、71` |
| 数值 | 是（Value） | `Detail.cshtml:32、72` |
| 内容 | Tag 或 Error | `Detail.cshtml:33、73` |
| 节点 | TraceData.NodeName | `Detail.cshtml:34、74` |
| 操作 | 「查看」 | `Detail.cshtml:35、76` |

搜索控件：无。工具栏：无。图表：无。

### Graph 页（`Views/Trace/Graph.cshtml`）

| 类型 | 内容 |
|------|------|
| 搜索 | 无 |
| 列表列 | 无 |
| 行操作 | 无 |
| 工具栏 | 无 |
| 图表 | ECharts `type: 'graph'`；`layout` 来自 Model（默认 force，可为 circular）；legend 为 categories；节点 label、边箭头、force 参数 repulsion、gravity、edgeLength、layoutAnimation、friction（`Graph.cshtml:59-104`）；数据来自 `GraphViewModel` JSON（`Graph.cshtml:57`） |

Graph 指标/维度：**未在源码确认**业务指标名；节点维度为聚合后的 `Name`/`Category`（Kind 或 App），边为 span 父子 `GraphLink`（`TraceController.cs:164-171`）。

## 5. 表单与副作用

Monitors 搜索页无 POST 表单持久化。

根 `TraceController.Search` 副作用（读路径触发）：

- 主库无数据读 `SampleData2`（`TraceController.cs:243-256`）。
- 可能合并前一天 `SampleData`（`TraceController.cs:262-268`）。
- 可能 `SampleData2.Backup`（`TraceController.cs:271-278`）。
- 可能更新 `TraceItem.TraceId`（`TraceController.cs:283-290`）。

无加密字段、无自动创建关联实体表单。Graph 仅读展示。

## 6. 接口一览

| Action | 控制器 | HTTP | 路径 | 调用方 | 返回 |
|--------|--------|------|------|--------|------|
| Index | Monitors.Trace | GET | `/Monitors/Trace` | 浏览器 | HTML 搜索页 |
| Index | 根 Trace | GET | `/trace` | 浏览器、监控列表重定向 | HTML `Index` 或 `Detail` 视图 + `TraceViewModel` |
| Graph | 根 Trace | GET | `/graph`（`[Route("[action]")]` 与类名 Trace 组合，**未在源码确认**全局 lowercase 规则；`_Nav` 使用 `/graph`） | 浏览器 | HTML `Graph.cshtml` + `GraphViewModel` |

Monitors `TraceController` **无** GetPage / Insert / Update / Delete。

WebApi 同名控制器为标准 `WebEntityController<TraceData>`：GetPage、Get、Insert、Update、Delete 由基类提供，`Search` 重写（`Stardust.WebApi/Areas/Monitors/Controllers/TraceController.cs:28-47`），**未在源码确认**具体路由前缀（通常为 `/api/Monitors/Trace/...`）。

## 7. WebApi 差异

| 项 | MVC（Monitors + 根 Trace 用户路径） | WebApi `Areas/Monitors/TraceController` |
|----|-------------------------------------|----------------------------------------|
| 监控中心 TraceId 搜索页 | 有（`TraceController.cs:14-18` + `Index.cshtml`） | **无**对应 Index 视图 Action |
| TraceData 分页列表 + 高级 Search | Monitors Trace **无** | 有（`WebEntityController<TraceData>` + `Search`，`TraceController.cs:17-47`） |
| GET `/trace` 调用链 SampleData 查询与排序 | 根 `TraceController.Index` + 私有 `Search` | **无**根 `TraceController` 文件（`Stardust.WebApi` 仅 Areas 下同名实体控制器） |
| GET `/graph` 关系图 | 根 `TraceController.Graph` | **缺失** |
| `layout=detail` 日志详情 | 根 `Index` 分支 | **缺失** |
| `SampleData2` 备份回查 / `Backup` / `TraceItem.TraceId` 更新 | 根 `Search` 内 | **缺失** |
| `TraceAnonymous` 登录重定向 | 根 `Index`/`Graph` | **缺失** |
| `LogOnChange`、列表去掉 ID 字段 | Monitors Trace **无**实体列表 | 有（WebApi `TraceController.cs:19-22`） |

WebApi **不存在**与 MVC 根 `Stardust.Web/Controllers/TraceController.cs` 同路径的控制器。

### 2026-11-04 WebApi 补齐记录

- 复核：MVC 本控制器仅 TraceId 搜索入口页（`Index` 渲染搜索框，表单 GET `/trace`），无数据查询 → 视图横切，不补。
- WebApi 同名控制器实为 `TraceData` 实体 CRUD + `Search`（appId/itemId/日期/`Q`），属 WebApi 既有约定（汇总 §2.4「WebApi 独有」），保留不动。
- 前端链路查询入口：新控制台 `/trace/:traceId` 全局路由由 GET `/api/Monitors/SampleData?traceId=` 承载（2026-11-03 F14）；关系图节点边数据新增 GET `/api/trace/graph`（见「调用链详情.md」§7 记录）。

## 8. 新前端必须保留

- [ ] 监控侧栏「链路查询」入口 `/Monitors/Trace`（`TraceController.cs:10`）
- [ ] TraceId 搜索框（支持逗号分隔）提交到 `/trace?id=`（`Areas/Monitors/Views/Trace/Index.cshtml:10-20`）
- [ ] `/trace` 未登录且关闭匿名时跳转登录并带回跳 URL（`TraceController.cs:24-25`）
- [ ] traceParent 四段 id 取第二段作为 traceId（`TraceController.cs:29-31`）
- [ ] 调用链时间轴表：应用/操作名/时间轴/数值/节点/查看（`_CallChain.cshtml:14-104`）
- [ ] 时间轴颜色：失败 palevioletred、db orange、net/rpc/mq/redismq/mqtt/mns/emq mediumpurple、成功 lightgreen（`_CallChain.cshtml:42-54`）
- [ ] 操作名按 Level 缩进（`_CallChain.cshtml:75-84`）
- [ ] `layout=detail` 日志详情表及列排序（`Detail.cshtml:27-77`）
- [ ] 顶栏：调用链、日志详情、关系图、关系环（`_Nav.cshtml:6-10`）
- [ ] `/graph` ECharts 关系图（force 默认、circular 可选）（`Graph.cshtml:59-104`、`TraceController.cs:216`）
- [ ] 关系图节点分类与图标：App、http/api/rps/rpc、db、redis、mq/event、mqtt、modbus、默认 circle（`TraceController.cs:193-203`）
- [ ] 链出：appDayStat、traceDayStat、sampledata detail（`_CallChain.cshtml:68-102`）
- [ ] 主库空则 SampleData2、边界补前一天、Backup、TraceItem 最近 TraceId（`TraceController.cs:243-290`）
- [ ] 其它列表 TraceId 链到 `/trace`（SampleData/SampleData2/TraceData/Stat Trace）

## 9. 证据

- `Stardust.Web/Areas/Monitors/Controllers/TraceController.cs`
- `Stardust.Web/Areas/Monitors/Views/Trace/Index.cshtml`
- `Stardust.Web/Controllers/TraceController.cs`
- `Stardust.Web/Views/Trace/Index.cshtml`
- `Stardust.Web/Views/Trace/Detail.cshtml`
- `Stardust.Web/Views/Trace/Graph.cshtml`
- `Stardust.Web/Views/Trace/_Nav.cshtml`
- `Stardust.Web/Views/Trace/_CallChain.cshtml`
- `Stardust.Web/Views/Trace/_AppChain.cshtml`
- `Stardust.Web/Areas/Monitors/MonitorsArea.cs`
- `Stardust.WebApi/Areas/Monitors/Controllers/TraceController.cs`
- 入链引用：`SampleDataController.cs`、`SampleData2Controller.cs`、`TraceDataController.cs`、`TraceDayStatController.cs`、`TraceHourStatController.cs`、`TraceMinuteStatController.cs`（重定向 `/trace` 行）
