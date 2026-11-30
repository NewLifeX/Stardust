# 节点统计（Nodes/NodeStat）

> 块：节点代理  
> MVC：`Stardust.Web/Areas/Nodes/Controllers/NodeStatController.cs`  
> WebApi：`Stardust.WebApi/Areas/Nodes/Controllers/NodeStatController.cs`  
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(60)]`（`NodeStatController.cs:14`，未写 `false`，按 Cube 惯例进入 Nodes 区域菜单；菜单显示名称与实体描述一致，为「节点统计」，见 `Stardust.Data/Nodes/节点统计.cs:19`）。

按「类别」（如操作系统、产品、城市）与统计日期汇总节点规模与活跃/新增指标，支持从汇总行钻取到单日分布或某一统计项的时间趋势，并通过「明细」列跳转到节点列表做进一步筛选。只读列表，不提供新增或编辑统计记录。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Nodes/NodeStat` | Cube 默认 Index；控制器无自定义 Index |
| 列表（带类别） | `/Nodes/NodeStat?category={category}` | `NodeStatController.cs:94-100`、`_List_Search.cshtml:11` |
| 列表（带类别与统计项，趋势） | `/Nodes/NodeStat?category={category}&key={key}` | `NodeStatController.cs:95`、`115-122`；列链 `NodeStatController.cs:27-28` |
| 列表（带类别与单日） | `/Nodes/NodeStat?category={category}&dtStart={yyyy-MM-dd}&dtEnd={yyyy-MM-dd}` | `NodeStatController.cs:96-97`、`159-160`；列链 `NodeStatController.cs:23-24` |
| 列表（组合） | `/Nodes/NodeStat?category={category}&key={key}&dtStart={yyyy-MM-dd}&dtEnd={yyyy-MM-dd}` | `Search` 同时读取 `category`/`key`/`dtStart`/`dtEnd`（`NodeStatController.cs:94-97`） |

视图目录无 `Index.cshtml`，列表 UI 为 Cube 默认列表；自定义搜索片段为 `_List_Search.cshtml`（`Stardust.Web/Areas/Nodes/Views/NodeStat/_List_Search.cshtml`）。

### 谁链进来

| 页签/入口文案 | 条件 | URL | 文件:行号 |
|---------------|------|-----|-----------|
| Nodes 菜单 | `[Menu(60)]` | `/Nodes/NodeStat` | `NodeStatController.cs:14` |

`_App_Nav.cshtml`、`_Node_Nav.cshtml`、`_Project_Nav.cshtml` 中均无 `NodeStat` 链接（已对三文件全文检索，无 `NodeStat` 匹配）。

### 本页链出去

| 列/按钮文案 | 目标 URL | 打开方式 | 文件:行号 |
|-------------|----------|----------|-----------|
| 类别（`Category` 列） | `/Nodes/NodeStat?category={Category}&dtStart={StatDate}&dtEnd={StatDate}` | 当前页 | `NodeStatController.cs:23-24` |
| 统计项（`Key` 列） | `/Nodes/NodeStat?category={Category}&key={Key}` | 当前页 | `NodeStatController.cs:27-28` |
| 明细（`nodes` 列，展示 `{Total}`） | 见下表「明细 URL 规则」 | `_frame` | `NodeStatController.cs:31-34`、`64-86` |
| 节点列表（明细钻取） | `/Nodes/Node?product={LinkItem}` | `_frame` | `NodeStatController.cs:73` |
| 节点列表 | `/Nodes/Node?version={LinkItem}` | `_frame` | `NodeStatController.cs:74` |
| 节点列表 | `/Nodes/Node?osKind={LinkItem}` | `_frame` | `NodeStatController.cs:75` |
| 节点列表 | `/Nodes/Node?runtime={LinkItem}` | `_frame` | `NodeStatController.cs:76` |
| 节点列表 | `/Nodes/Node?framework={LinkItem}` | `_frame` | `NodeStatController.cs:77` |
| 节点列表 | `/Nodes/Node?areaid={LinkItem}` | `_frame` | `NodeStatController.cs:78` |
| 节点列表 | `/Nodes/Node?arch={LinkItem}` | `_frame` | `NodeStatController.cs:79` |
| 节点列表 | `/Nodes/Node?projectId={LinkItem}` | `_frame` | `NodeStatController.cs:80` |
| 节点列表（默认） | `/Nodes/Node?q={LinkItem}` | `_frame` | `NodeStatController.cs:81` |

明细 URL 仅在 `LinkItem` 非空时由 `MyUrl.Resolve` 生成（`NodeStatController.cs:68-68`）；`LinkItem` 为空时返回 `null`（`NodeStatController.cs:85`），链接是否隐藏由 Cube 列表渲染决定：**未在源码确认**。

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| NST-01 | 打开节点统计列表 | Nodes 菜单 `[Menu(60)]` | GET `/Nodes/NodeStat` | Cube 默认分页 | 展示只读统计列表 | 未在源码确认鉴权失败表现 |
| NST-02 | 按类别筛选 | 搜索区下拉「类别：」 | GET `/Nodes/NodeStat`（列表刷新） | `category`（空选项文案「全部」，见下拉 helper 第 4 参） | 非空时 `Category == category`；空时 `Search` 内默认写入 `操作系统`（`NodeStatController.cs:100`） | 控件：`_List_Search.cshtml:10-11` |
| NST-03 | 按统计日期范围筛选 | 搜索区日期片段 `_DateRange` | GET `/Nodes/NodeStat` | `dtStart`、`dtEnd` | `StatDate` 落在 `[start,end]`（`NodeStatController.cs:96-97`、`Stardust.Data/Nodes/节点统计.Biz.cs:134`） | 引用：`_List_Search.cshtml:13`；输入框 `dtStart`/`dtEnd`：`Cube/NewLife.CubeNC/Views/Shared/_DateRange.cshtml:28`、`43` |
| NST-04 | 快捷填入「今天」 | 日期区日历图标点击 | GET `/Nodes/NodeStat`（需用户再提交搜索） | `dtStart`、`dtEnd` 均为当天 `yyyy-MM-dd` | 脚本写入两个输入框（`_DateRange.cshtml:50-60`） | 仅当起止日期均未填时显示该脚本（`_DateRange.cshtml:46-47`） |
| NST-05 | 日期范围上一段 | 日期区左侧日历链接 | GET `?` + 保留其它查询项 | `dtStart`、`dtEnd` 各减 `step` 天 | `step = (dtEnd-dtStart).天数+1`（`_DateRange.cshtml:10-11`、`19-22`） | 需 `formatStr==yyyy-MM-dd` 且已有有效日期（`_DateRange.cshtml:17-18`） |
| NST-06 | 日期范围下一段 | 日期区「~」链接 | GET `?` + 保留其它查询项 | `dtStart`、`dtEnd` 各加 `step` 天 | 同上 | `_DateRange.cshtml:30-35` |
| NST-07 | 通过 URL 限定统计项 | 点击列表「统计项」列或外链 | GET `/Nodes/NodeStat` | `key` | 非空时 `Key == key`（`节点统计.Biz.cs:133`） | 搜索区无 `key` 控件；`NodeStatController.cs:95` |
| NST-08 | 关键字搜索 | 未在 `_List_Search.cshtml` 画出 | GET `/Nodes/NodeStat` | `Q` | `Remark.Contains(keyWord)`（`节点统计.Biz.cs:136`） | 是否存在 Cube 默认关键字框：**未在源码确认** |
| NST-09 | 仅选类别且无 key、无有效日期 | 直接进入或只选类别搜索 | GET `/Nodes/NodeStat` | `category`（可默认） | 起止日期设为今天；`Sort=ActivesT30`、`Desc=true`、`PageSize=100`（`NodeStatController.cs:103-111`） | `start.Year < 2000` 判定无日期（`NodeStatController.cs:103`） |
| NST-10 | 选类别 + key、无有效日期 | 点击「统计项」列等 | GET `/Nodes/NodeStat` | `category`、`key` | `dtStart` 设为今天前 30 天；`Sort=StatDate`、`Desc=true`、`PageSize=100`（`NodeStatController.cs:115-122`） | 同上 |
| NST-11 | 选类别且有效日期范围 | 选日期或点「类别」列钻取 | GET `/Nodes/NodeStat` | `category`、`dtStart`、`dtEnd` | 若默认 `PageSize==20` 则改为 `100`（`NodeStatController.cs:124-127`） | — |
| NST-12 | 浏览分页列表 | Cube 默认分页 | GET `/Nodes/NodeStat` | 分页、`Sort`、`Desc` | `NodeStat.Search(...)`；`p.RetrieveState = true`（`NodeStatController.cs:129-131`） | 标准 Cube 行为 |
| NST-13 | 点击「类别」钻取到单日分布 | 列表 `Category` 链接 | GET 见 §2 | `category`、`dtStart`、`dtEnd` 均为该行 `StatDate` | 满足「有类别、无 key、单日、有数据」时绘制饼图（`NodeStatController.cs:159-177`） | 无数据时不绘图 |
| NST-14 | 点击「统计项」钻取到趋势 | 列表 `Key` 链接 | GET 见 §2 | `category`、`key` | 满足「有类别、有 key、有数据」时绘制折线图（`NodeStatController.cs:134-157`） | 无数据时不绘图 |
| NST-15 | 点击「明细」打开节点列表 | 列表 `nodes` 列 | GET `/Nodes/Node?…` | 见 §2 明细规则 | 新框架 `_frame` 打开（`NodeStatController.cs:34`） | `LinkItem` 为空无 URL（`NodeStatController.cs:68`） |
| NST-16 | 查看趋势折线图 | 列表上方（Cube `ViewBag.Charts`） | 同列表 GET | 需 `category`、`key` 均有值且 `list.Count>0` | ECharts 折线：X=`StatDate`；左 Y「数值」序列 `Actives`、`ActivesT7`、`ActivesT30`、`News`、`NewsT7`、`NewsT30`；右 Y「总数」序列 `Total`（`NodeStatController.cs:136-156`） | 渲染 partial 在 Cube 包（如 `Cube/NewLife.Cube.Metronic8/Views/Metronic8/_List_Dashboard.cshtml:8`），本仓库 Stardust.Web 无覆盖 |
| NST-17 | 查看单日分布饼图（30 天活跃） | 列表上方 `ViewBag.Charts` | 同列表 GET | 有 `category`、无 `key`、起止同一天且有效、有数据 | 饼图：维度=`Key`（过滤空与 `"0"`），指标=`ActivesT30`（`NodeStatController.cs:163-170`、`176`） | — |
| NST-18 | 查看单日分布饼图（总数） | 列表下方 `ViewBag.Charts2` | 同列表 GET | 同上 | 饼图：维度=`Key`（过滤空与 `"0"`），指标=`Total`（`NodeStatController.cs:163-166`、`177`） | 底部 partial 读 `Charts2`（如 `Cube/NewLife.Cube.Metronic8/Views/Metronic8/_List_FooterCharts.cshtml:8`） |
| NST-19 | 标准只读实体 API | Cube 默认 | GetPage / Get | — | 无 `OnInsert`/`OnUpdate`/`Valid` 重写；继承 `ReadOnlyEntityController<NodeStat>`（`NodeStatController.cs:16`） | Insert/Update/Delete 是否对外暴露：**未在源码确认**（只读基类惯例为禁用写操作） |

说明：`Search` 内曾构造 `NewsT7` 饼图（`chart3`，`NodeStatController.cs:173-174`），但未赋值给 `ViewBag`，页面上**不会**展示该图。

## 4. 列表

### 搜索控件（以 cshtml 为准）

| 控件 | 字段名 | 说明 | 文件:行号 |
|------|--------|------|-----------|
| 下拉「类别：」 | `category` | 选项 `NodeStat.FindAllCategory()`，首项「全部」 | `Stardust.Web/Areas/Nodes/Views/NodeStat/_List_Search.cshtml:10-11` |
| 开始日期 | `dtStart` | `form_datetime`，格式 `yyyy-MM-dd` | `_List_Search.cshtml:13` → `Cube/NewLife.CubeNC/Views/Shared/_DateRange.cshtml:28` |
| 结束日期 | `dtEnd` | 同上 | `_DateRange.cshtml:43` |
| 上一段 / 下一段 / 点图标填今天 | — | 见 NST-04～NST-06 | `_DateRange.cshtml:17-35`、`46-63` |

URL 查询参数（搜索区无控件）：`key`（钻取）、`Q`（若存在 Cube 默认搜索框）。

### 列

**隐藏列**（`ListFields.RemoveField`）：`ID`、`LinkItem`、`CreateTime`、`UpdateTime`、`Remark`（`NodeStatController.cs:20`）。

**可见列**（实体默认列表字段减去上述字段，并追加 `nodes`；显示名来自 `Stardust.Data/Nodes/节点统计.cs`）：

| 顺序 | 字段名 | 列表显示名 | 链接/备注 |
|------|--------|------------|-----------|
| 1 | Category | 类别 | 链到 `/Nodes/NodeStat?category={Category}&dtStart={StatDate}&dtEnd={StatDate}`（`NodeStatController.cs:23-24`） |
| 2 | StatDate | 统计日期 | 无 URL |
| 3 | Key | 统计项 | 链到 `/Nodes/NodeStat?category={Category}&key={Key}`（`NodeStatController.cs:27-28`） |
| 4 | Total | 总数 | 同时作为「明细」列数值来源 |
| 5 | Actives | 活跃数 | — |
| 6 | ActivesT7 | 7天活跃数 | — |
| 7 | ActivesT30 | 30天活跃数 | — |
| 8 | News | 新增数 | — |
| 9 | NewsT7 | 7天新增数 | — |
| 10 | NewsT30 | 30天新增数 | — |
| 11 | nodes | 明细 | 虚拟列，展示 `{Total}`，链到节点列表（`MyUrl`，`NodeStatController.cs:31-34`、`64-86`），`Target=_frame` |

实体字段含义（列表数值语义）：`Total` 为 1 年内活跃过的全部节点数；`Actives` 为最后活跃位于今天；`ActivesT7`/`ActivesT30` 为 7/30 天内活跃；`News`/`NewsT7`/`NewsT30` 为当天/7 天/30 天创建（`节点统计.cs:67-120`）。

### 行操作

无 `_List_Toolbar_Custom.cshtml`、无 `_List_Toolbar_Batch.cshtml`；除链接列外是否有 Cube 默认行内按钮：**未在源码确认**。

### 工具栏

无自定义 `_List_Toolbar_*.cshtml`。

### 图表

#### 折线图（`category` + `key` 均有值且 `list.Count > 0`）

| 项目 | 内容 | 文件:行号 |
|------|------|-----------|
| 容器 | `ViewBag.Charts`，高度 400 | `NodeStatController.cs:137-137`、`156` |
| X 轴维度 | `StatDate`（按升序 `OrderBy`） | `NodeStatController.cs:136-138` |
| 左 Y 轴 | 名称「数值」，`type=value` | `NodeStatController.cs:139-140` |
| 右 Y 轴 | 名称「总数」，`type=value` | `NodeStatController.cs:141` |
| 序列（左轴） | `Actives` | `NodeStatController.cs:148` |
| 序列（左轴） | `ActivesT7` | `NodeStatController.cs:149` |
| 序列（左轴） | `ActivesT30` | `NodeStatController.cs:150` |
| 序列（左轴） | `News` | `NodeStatController.cs:151` |
| 序列（左轴） | `NewsT7` | `NodeStatController.cs:152` |
| 序列（左轴） | `NewsT30` | `NodeStatController.cs:153` |
| 序列（右轴） | `Total` 折线，`YAxisIndex=1` | `NodeStatController.cs:145-146` |
| 交互 | `AddDataZoom`、Tooltip | `NodeStatController.cs:143`、`154` |

#### 饼图（有 `category`、无 `key`、`dtStart` 与 `dtEnd` 同一天且有效、`list.Count > 0`）

| 图表 | 容器 | 维度 | 指标 | 数据过滤 | 文件:行号 |
|------|------|------|------|----------|-----------|
| 30 天活跃分布 | `ViewBag.Charts` | `Key` | `ActivesT30` | 去掉 `Key` 为空或 `"0"` | `NodeStatController.cs:163-170`、`176` |
| 总数分布 | `ViewBag.Charts2` | `Key` | `Total` | 同上 | `NodeStatController.cs:163-166`、`177` |

控制器内另建 `NewsT7` 饼图未绑定 ViewBag（`NodeStatController.cs:173-174`），用户不可见。

## 5. 表单与副作用

无 `_Form_*.cshtml`；控制器无 `OnInsert`/`OnUpdate`/`Valid` 重写。

实体层：`Valid` 截断超长 `Key`（`节点统计.Biz.cs:29-30`）；`TimeInterceptor`（`节点统计.Biz.cs:22`）。统计数据由后台 `NodeStatService` 写入（`Stardust.Web/Startup.cs:98`），本页只读展示。

无加密字段、无保存时连带写其它表：**本页无表单保存路径**。

## 6. 接口一览

无 `[HttpGet]`/`[HttpPost]` 等**公开自定义 Action**；行为通过 Cube 标准路由 + 保护成员 `Search` 完成。

| 类型 | 说明 |
|------|------|
| 列表 Index / GetPage | GET，路径前缀 `/Nodes/NodeStat`（GetPage 后缀 **未在源码确认**）；查询由重写 `Search` 完成（`NodeStatController.cs:92-181`） |
| Get | Cube 标准只读详情；本控制器无额外钩子 |
| Insert / Update / Delete | 继承 `ReadOnlyEntityController<NodeStat>`；本控制器无重写 |

## 7. WebApi 差异

| 项 | MVC | WebApi | 文件:行号 |
|----|-----|--------|-----------|
| `Search` 查询与默认分页/排序 | 有 | 相同 | MVC `92-131`；WebApi `39-78` |
| `ListFields` 列与 Category/Key URL | 有 | 相同 | MVC `18-35`；WebApi `17-33` |
| `MyUrl`「明细」动态 URL | 有 `AddService(new MyUrl())` | **无** `MyUrl` 类与服务 | MVC `33`、`64-86`；WebApi 静态构造仅 `AddListField`（`29-32`） |
| ECharts `ViewBag.Charts` / `Charts2` | 折线 + 双饼图 | **无**（注释「原 MVC 图表(ECharts)已删除」） | MVC `133-177`；WebApi `80-80` |
| 公开自定义 Action | 无 | 无 | — |

备注：WebApi 文件物理路径在 `Stardust.WebApi`，命名空间仍为 `Stardust.Web.Areas.Nodes.Controllers`（`Stardust.WebApi/Areas/Nodes/Controllers/NodeStatController.cs:10`）。


### 2026-11-04 WebApi 补齐记录

- 2026-11-04 复核：`Search`（默认类别/日期/分页规则）与 `ListFields` 逐一 diff 对照，逻辑一致，无自定义 Action，**无需改动**。
- 原有差异属有意不补：`MyUrl`「明细」动态 URL（列表元数据横切，明细参数映射由前端复刻）、ECharts 折线+双饼图（前端自绘）。
## 8. 新前端必须保留

- [ ] Nodes 菜单入口 `[Menu(60)]` → `/Nodes/NodeStat`（`NodeStatController.cs:14`）
- [ ] 搜索：类别下拉 `category`（`_List_Search.cshtml:10-11`）
- [ ] 搜索：日期范围 `dtStart`/`dtEnd`（`_List_Search.cshtml:13`、`_DateRange.cshtml`）
- [ ] 默认类别「操作系统」、仅类别时默认今天并按 `ActivesT30` 降序 100 条（`NodeStatController.cs:100-111`）
- [ ] 类别 + 统计项且无日期时默认近 30 天、`StatDate` 降序 100 条（`NodeStatController.cs:115-122`）
- [ ] 有日期范围时 pageSize 20→100（`NodeStatController.cs:124-127`）
- [ ] 列表列：隐藏 ID/LinkItem/CreateTime/UpdateTime/Remark（`NodeStatController.cs:20`）
- [ ] 列链：类别 → 单日钻取；统计项 → 带 key 趋势（`NodeStatController.cs:23-28`）
- [ ] 明细列：按类别映射到 `/Nodes/Node` 查询参数（产品/版本/操作系统/运行时/最高框架/城市/芯片架构/项目/默认 q）（`NodeStatController.cs:71-81`），`_frame` 打开（`NodeStatController.cs:34`）
- [ ] 趋势图：X=`StatDate`；指标 `Actives`、`ActivesT7`、`ActivesT30`、`News`、`NewsT7`、`NewsT30` + 右轴 `Total`（`NodeStatController.cs:136-156`）
- [ ] 单日分布：饼图维度 `Key`，指标 `ActivesT30` 与 `Total`，过滤空 key 与 `"0"`（`NodeStatController.cs:159-177`）
- [ ] API 消费：GetPage 参数与 MVC `Search` 一致；图表需前端自建（WebApi 不返回 ECharts）
- [ ] API 消费：若依赖「明细」链接，需复刻 `MyUrl` 规则（WebApi 列表元数据无此扩展）

## 9. 证据

- `Stardust.Web/Areas/Nodes/Controllers/NodeStatController.cs`
- `Stardust.WebApi/Areas/Nodes/Controllers/NodeStatController.cs`
- `Stardust.Web/Areas/Nodes/Views/NodeStat/_List_Search.cshtml`
- `Cube/NewLife.CubeNC/Views/Shared/_DateRange.cshtml`
- `Cube/NewLife.Cube.Metronic8/Views/Metronic8/_List_Dashboard.cshtml`
- `Cube/NewLife.Cube.Metronic8/Views/Metronic8/_List_FooterCharts.cshtml`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Stardust.Data/Nodes/节点统计.cs`
- `Stardust.Data/Nodes/节点统计.Biz.cs`
- `Stardust.Web/Areas/Nodes/NodesArea.cs`
- `Doc/MVC功能真源/节点代理/Node.md`（节点列表与明细钻取参数对照）
