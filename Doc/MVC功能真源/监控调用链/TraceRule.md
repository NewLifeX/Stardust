# 跟踪规则（Monitors/TraceRule）

> 块：监控调用链
> MVC：`Stardust.Web/Areas/Monitors/Controllers/TraceRuleController.cs`
> WebApi：`Stardust.WebApi/Areas/Monitors/Controllers/TraceRuleController.cs`
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

**视图目录说明**：`Stardust.Web/Areas/Monitors/Views/TraceRule` **不存在**（仓库内无该路径下任何 `.cshtml`）。列表与表单沿用 Cube 默认壳；搜索控件以 cshtml 为准则 **未提供**（见第 4 节）。

## 1. 用户用它做什么

菜单特性：`[Menu(50, true, Icon = "fa-table")]`（`Stardust.Web/Areas/Monitors/Controllers/TraceRuleController.cs:10`），第二参数为 `true`，**进入**监控中心侧栏；区域为「监控中心」`MonitorsArea`（`Stardust.Web/Areas/Monitors/MonitorsArea.cs:9-10`）。控制器与实体描述均为「跟踪规则。全局黑白名单，白名单放行，黑名单拦截」（`TraceRuleController.cs:9`；`Stardust.Data/Monitors/跟踪规则.cs:16-19`）。

运维在监控中心维护 **全局** 跟踪规则：每条规则配置匹配串（支持 `*` 模糊或正则）、是否白名单/黑名单、是否正则、启用与优先级。服务端上报链路数据时，`TraceRule.Match` 按优先级匹配操作名：命中 **黑名单** 则丢弃该 Span（`Stardust.Server/Controllers/TraceController.cs:239-245`）；命中白名单时还可影响后续 `GetOrAddItem` 的 `white` 参数（`TraceController.cs:275`）。本 MVC 页负责规则的增删改查与变更审计，不包含匹配调试界面。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | GET `/Monitors/TraceRule` 或 `/Monitors/TraceRule/Index` | Cube 标准 Index；`EntityController<TraceRule>`（`TraceRuleController.cs:12`）；Area 路由 `Monitors`（`MonitorsArea.cs:13`） |
| 新增 | GET/POST `/Monitors/TraceRule/Add` | Cube 标准 CRUD，控制器未覆盖 `Add` |
| 编辑 | GET/POST `/Monitors/TraceRule/Edit?Id={id}` | Cube 标准 |
| 删除 | POST `/Monitors/TraceRule/Delete` | Cube 标准，控制器未覆盖 `Delete` |
| 详情（若 Cube 默认提供） | GET `/Monitors/TraceRule/Detail?id={id}` | Cube 标准，控制器未覆盖 `Detail` |

### 谁链进来

| 来源 | 文案 | URL | 证据 |
|------|------|-----|------|
| 监控中心侧栏 | 实体显示名「跟踪规则」（Menu 顺序 50，图标 `fa-table`） | GET `/Monitors/TraceRule` | `TraceRuleController.cs:10-12` |
| 应用顶栏 `_App_Nav.cshtml` | — | **未**链到本页 | `Stardust.Web/Views/Shared/_App_Nav.cshtml:83-87` 监控相关仅「监控中心」「监控大屏」→ `AppTracer` / `AppDayStat`，全文无 `TraceRule` |
| 节点顶栏 `_Node_Nav.cshtml` | — | **未**链到本页 | `Stardust.Web/Views/Shared/_Node_Nav.cshtml:18-30` 字典项为节点编辑、在线、历史、命令、性能、框架推荐、应用在线、应用发布，无 `TraceRule` |
| 项目顶栏 `_Project_Nav.cshtml` | 「监控」 | `/Monitors/AppTracer?projectId={projectId}`（**非**跟踪规则列表） | `Stardust.Web/Views/Shared/_Project_Nav.cshtml:22` |
| 其它 MVC 控制器 / 视图 | — | 全仓库 `Stardust.Web` 下 cshtml 与控制器 **无** `/Monitors/TraceRule` 外链 | `Stardust.Web` 内检索 `TraceRule` 仅命中本控制器；`Stardust.Web/Views` 下无 `TraceRule` 字符串 |

### 本页链出去

| 入口 | 目标 | 证据 |
|------|------|------|
| — | 控制器 **未** 配置 `ListFields` 链接列；静态块中 Code/设备/Kind/TraceId 相关配置 **均为注释** | `TraceRuleController.cs:21-35` |

标准 Cube 行操作（编辑、删除、详情）目标 URL **未在本控制器视图目录确认**（无 cshtml）。

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| TR-01 | 打开跟踪规则列表 | 监控中心侧栏 `[Menu(50, true)]` | GET `/Monitors/TraceRule` | Cube 分页参数 | 渲染 Cube 默认列表；`ListFields.RemoveCreateField()`（`TraceRuleController.cs:19`） | 权限沿用 Cube / 区域默认：**未在控制器内单独声明** |
| TR-02 | 分页浏览列表 | Cube 默认分页 | GET `/Monitors/TraceRule` | 分页、排序 | 调用重写 `Search`，返回当前页 `TraceRule` 集合（`TraceRuleController.cs:41-48`） | 标准 Cube 行为 |
| TR-03 | 带服务端条件的列表查询 | Cube 默认列表刷新（**本页无 cshtml 搜索区，具体控件未在源码确认**） | GET `/Monitors/TraceRule` | 控制器从 `Pager` 读取：`dtStart`、`dtEnd`、`Q`（`TraceRuleController.cs:45-47`） | 调用 `TraceRule.Search(start, end, p["Q"], p)`（`:48`）。实体层 `Search(Boolean? isWhite, Boolean? isRegex, Boolean? enable, DateTime start, DateTime end, String key, PageParameter page)`（`Stardust.Data/Monitors/跟踪规则.cs:199-209`）：`isWhite`/`isRegex`/`enable` 非 null 时过滤（`:203-205`）；`UpdateTime` 落在 `start`–`end`（`:206`）；`key` 非空时 `SearchWhereByKeys(key)`（`:207`）；**控制器未从 `Pager` 读取 `isWhite`/`isRegex`/`enable`** | 日期未填时 `Between` 行为依赖 XCode 默认，**未在源码确认**；`Q` 匹配字段本实体未重写 `SearchWhereByKeys`，**未在源码确认**；控制器四实参与实体七参数 `Search` 签名不一致，**未在源码确认**实际编译绑定与运行时过滤语义 |
| TR-04 | 新增规则 | Cube 默认「添加」 | GET+POST `/Monitors/TraceRule/Add` | 表单字段见第 5 节 | 插入 `TraceRule`；`LogOnChange = true` 记录变更（`TraceRuleController.cs:16`）；实体 `Valid` 与拦截器（`Stardust.Data/Monitors/跟踪规则.Biz.cs:23-25`、`30-48`） | 验证失败由 Cube/`Valid` 提示，**未在源码确认**文案 |
| TR-05 | 编辑规则 | Cube 默认行操作「编辑」 | GET+POST `/Monitors/TraceRule/Edit?Id=` | `Id` + 表单 | 同 TR-04 更新；`LogOnChange` 同上 | 无权限时 Cube 授权拦截，**未在源码确认** |
| TR-06 | 删除规则 | Cube 默认行操作「删除」 | POST `/Monitors/TraceRule/Delete` | `keys` 或 `Id`（Cube 约定） | Cube 默认删除；控制器无 `OnDelete` 重写 | **未在源码确认** |
| TR-07 | 查看详情（若 Cube 默认提供） | Cube 默认行操作 | GET `/Monitors/TraceRule/Detail?id=` | `id` | Cube 默认详情页 | **未在源码确认**是否展示 |

说明：静态块中 `//var deviceId = p["deviceId"].ToInt(-1);` **已注释**，列表不按 `deviceId` 过滤（`TraceRuleController.cs:43`）。

## 4. 列表

### 搜索控件

无。视图目录 `Stardust.Web/Areas/Monitors/Views/TraceRule` **不存在**，**无** `Index.cshtml`、**无** `_List_Search.cshtml`、**无** `_List_Toolbar_Custom.cshtml`、**无** `_List_Toolbar_Batch.cshtml`、**无** `_Form_*.cshtml`。

`Search` 仍读取 `dtStart`、`dtEnd`、`Q`（`TraceRuleController.cs:45-47`）；实体 `Search` 还支持 `isWhite`、`isRegex`、`enable`（`跟踪规则.cs:191-205`），**控制器未接入 `Pager` 对应键**。若 URL 或外层框架带入上述 query，会参与过滤；**本页视图目录未提供对应控件**。Cube 默认是否渲染关键字框 `Q`：**未在源码确认**。

### 列

控制器静态构造仅 `ListFields.RemoveCreateField()`（`TraceRuleController.cs:19`），**未** `AddListField`、**未** `RemoveField`（注释块 `TraceRuleController.cs:18`、`21-35` 不生效）。

按 Cube 惯例，`RemoveCreateField()` 隐藏创建者/创建时间类列（实现位于 NewLife.Cube，**本仓库外**）。实体表字段（`Stardust.Data/Monitors/Model.xml:123-137`、`跟踪规则.cs:24-134`），经 Cube 默认 List 展示，**未**在视图目录确认列顺序与扩展字段默认是否隐藏：

| 列名（DisplayName） | 字段 | 证据 |
|---------------------|------|------|
| 编号 | Id | `跟踪规则.cs:24-30` |
| 规则 | Rule | `跟踪规则.cs:32-38` |
| 启用 | Enable | `跟踪规则.cs:40-46` |
| 白名单 | IsWhite | `跟踪规则.cs:48-54` |
| 正则 | IsRegex | `跟踪规则.cs:56-62` |
| 优先级 | Priority | `跟踪规则.cs:64-71` |
| 创建地址 | CreateIP | `跟踪规则.cs:73-80` |
| 创建时间 | CreateTime | `跟踪规则.cs:82-89` |
| 更新者 | UpdateUser | `跟踪规则.cs:91-98` |
| 更新人 | UpdateUserID | `跟踪规则.cs:100-107` |
| 更新时间 | UpdateTime | `跟踪规则.cs:109-116` |
| 更新地址 | UpdateIP | `跟踪规则.cs:118-125` |
| 备注 | Remark | `跟踪规则.cs:127-134` |

`CreateIP`、`CreateTime` 是否因 `RemoveCreateField()` 从列表隐藏：**未在 Stardust 源码确认**。

### 行操作

未在 `Views/TraceRule` 自定义。沿用 Cube 实体列表默认 **编辑**、**删除**、**详情**（按钮文案与是否含「详情」：**未在源码确认**）。

### 工具栏

未在 `Views/TraceRule` 自定义。沿用 Cube 默认 **新增**、刷新及框架自带能力（是否展示批量启用/导出：**未在源码确认**）。

### 图表

无。

## 5. 表单与副作用

### 表单字段

控制器未配置 `AddFormFields` / `EditFormFields` 移除项。无 `_Form_*.cshtml`，推断新增/编辑表单包含实体可写字段：**Rule**、**Enable**、**IsWhite**、**IsRegex**、**Priority**、**Remark**，主键 **Id**（`跟踪规则.cs:24-134`）。Cube 默认是否展示扩展只读字段（UpdateUser、UpdateTime 等）：**未在视图目录确认**。

### 校验

实体 `Valid` 有脏数据时调用 `base.Valid`（`跟踪规则.Biz.cs:30-36`），**无**额外业务校验逻辑（`跟踪规则.Biz.cs:38-48` 均为注释）。

### 连带写入

- 实体拦截器：`UserInterceptor`、`TimeInterceptor`、`IPInterceptor`（`跟踪规则.Biz.cs:23-25`）。
- 控制器 `LogOnChange = true`（`TraceRuleController.cs:16`），变更写入管理端审计日志；**无**列表「审计日志」链列。
- 首次空表时 `InitData` 插入 3 条默认白名单规则（`^/Admin/[A-Z]\w+`、`^/Cube/[A-Z]\w+`、`/Sso/*`）（`跟踪规则.Biz.cs:60-84`），由实体首次 DB 操作触发，**非**本页用户动作。

### 加密

无（本控制器与实体未涉及）。

### 运行时消费（非本页 HTTP）

`TraceRule.GetValids()` 取启用且规则非空的记录，按 `Priority` 降序（`跟踪规则.Biz.cs:127`）；`Match` 对操作名逐条 `IsMatch`（`跟踪规则.Biz.cs:155-169`）。上报链路在 `TraceController.ProcessData` 中调用（`Stardust.Server/Controllers/TraceController.cs:239-245`）。

## 6. 接口一览

| 类型 | 动词 | 路径 | 权限 / 说明 | 返回 |
|------|------|------|-------------|------|
| 标准 | GET | `/Monitors/TraceRule`、`/Index` | Cube `EntityController` | HTML 列表 |
| 标准 | GET/POST | `/Monitors/TraceRule/Add`、`/Edit` | Cube 标准 | HTML 或框架约定 |
| 标准 | POST | `/Monitors/TraceRule/Delete` | Cube 标准 | JSON/HTML 约定 |
| 标准 | GET | `/Monitors/TraceRule/Detail` | Cube 标准（若启用） | HTML |
| 标准 | — | GetPage / Get / Insert / Update / Delete（WebApi） | `WebEntityController<TraceRule>` | API 约定；`Monitors/TraceRule/meta` 有测试引用（`Stardust.WebApiTests/Areas/MonitorsTests.cs:31`） |

**无**控制器级自定义 Action（无 `[ActionName]`、无公开 `public ActionResult` / `JsonResult` 除基类）。

## 7. WebApi 差异

| 对比项 | MVC | WebApi |
|--------|-----|--------|
| 基类 | `EntityController<TraceRule>`（`TraceRuleController.cs:12`） | `WebEntityController<TraceRule>`（`Stardust.WebApi/Areas/Monitors/Controllers/TraceRuleController.cs:13`） |
| `LogOnChange` | `true`（`TraceRuleController.cs:16`） | `true`（`Stardust.WebApi/Areas/Monitors/Controllers/TraceRuleController.cs:17`） |
| `ListFields` | 仅 `RemoveCreateField()`（`TraceRuleController.cs:19`） | 与 MVC 一致（`Stardust.WebApi/Areas/Monitors/Controllers/TraceRuleController.cs:20`） |
| `Search` | `dtStart`、`dtEnd`、`Q` → `TraceRule.Search(...)`（`TraceRuleController.cs:45-48`） | 与 MVC 一致（`Stardust.WebApi/Areas/Monitors/Controllers/TraceRuleController.cs:49-52`） |
| XML 注释 | 单组 `<summary>`（`TraceRuleController.cs:38-40`） | `Search` 上 **重复** 两组 `<summary>`（`Stardust.WebApi/Areas/Monitors/Controllers/TraceRuleController.cs:39-44`），**不影响运行时** |

**WebApi 缺失的自定义 Action：无**（MVC 亦无自定义 Action，仅标准 CRUD + 重写 `Search`）。

### 2026-11-04 WebApi 补齐记录

- 复核：MVC 与 WebApi 逐行 diff，仅基类与注释差异；`Search`（dtStart/dtEnd/Q）与标准 CRUD 一致，**无需修改**。规则匹配运行时（黑名单丢弃/白名单放行）在 Stardust.Server 上报链路，与后台 CRUD 无关。

## 8. 新前端必须保留

- [ ] 监控中心菜单进入跟踪规则列表（Menu 顺序 50，`fa-table`）
- [ ] 列表分页与排序（Cube 默认行为）
- [ ] 列表查询与 MVC `Search` 一致：`dtStart`、`dtEnd`、`Q`；并知悉实体层还支持 `isWhite`、`isRegex`、`enable` 过滤但 **MVC 控制器未从请求读取**（`跟踪规则.cs:203-205`）
- [ ] 列表列：Id、Rule、Enable、IsWhite、IsRegex、Priority、CreateIP、CreateTime、UpdateUser、UpdateUserID、UpdateTime、UpdateIP、Remark；隐藏创建类列与 MVC `RemoveCreateField` 对齐
- [ ] 新增/编辑/删除标准 CRUD；保存走用户/时间/IP 拦截器与 `LogOnChange` 变更审计
- [ ] 规则语义：白名单放行、黑名单拦截；匹配支持 `*` 与正则（`Rule`、`IsRegex` 字段说明见 `跟踪规则.cs:33-35`、`56-58`）
- [ ] 优先级越大越先匹配（`Priority`；运行时 `GetValids` 降序 `跟踪规则.Biz.cs:127`）
- [ ] 服务端上报仍依赖 `TraceRule.Match` 黑名单丢弃与白名单标记（`TraceController.cs:239-245`、`275`），与后台规则数据一致

## 9. 证据

- `Stardust.Web/Areas/Monitors/Controllers/TraceRuleController.cs`
- `Stardust.WebApi/Areas/Monitors/Controllers/TraceRuleController.cs`
- `Stardust.Web/Areas/Monitors/MonitorsArea.cs`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Stardust.Data/Monitors/跟踪规则.cs`
- `Stardust.Data/Monitors/跟踪规则.Biz.cs`
- `Stardust.Data/Monitors/Model.xml`（TraceRule 表 `123-137`）
- `Stardust.Server/Controllers/TraceController.cs`（`TraceRule.Match` 消费）
- `Stardust.WebApiTests/Areas/MonitorsTests.cs`
