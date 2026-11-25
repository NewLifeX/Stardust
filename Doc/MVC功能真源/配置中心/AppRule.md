# 应用规则（Configs/AppRule）

> 块：配置中心  
> MVC：`Stardust.Web/Areas/Configs/Controllers/AppRuleController.cs`  
> WebApi：`Stardust.WebApi/Areas/Configs/Controllers/AppRuleController.cs`  
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单：`[Menu(30)]`（`Stardust.Web/Areas/Configs/Controllers/AppRuleController.cs:7`），控制器说明为「应用规则。控制应用可访问的配置范围」（同文件 `:6`）。所属区域为配置中心（`Stardust.Web/Areas/Configs/ConfigsArea.cs:8-9` 的 `[DisplayName("配置中心")]`、`[Menu(666, true, ...)]`）。

应用规则用于维护 IP / LocalIP 等匹配条件与 `Scope=` 结果（实体说明见 `Stardust.Data/Configs/应用规则.cs:16-19`），运行时由 `AppRule.CheckScope` 计算作用域（`Stardust.Data/Configs/应用规则.Biz.cs:112-136`），供配置拉取等链路使用；本页是后台 CRUD 与审计入口，不包含 `CheckScope` 的调试界面。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Configs/AppRule` | Area 名 `Configs`（`ConfigsArea.cs:12`）+ 控制器名 `AppRule` |
| 新增 | `/Configs/AppRule/Add` | Cube 标准 `EntityController` 路由；控制器无自定义 Action |
| 编辑 | `/Configs/AppRule/Edit?Id={Id}` | 同上 |
| 删除 | `/Configs/AppRule/Delete` | 同上（POST；具体表单字段未在 AppRule 源码确认） |

带上下文 Query 时（非 AppRule 专属，为星尘列表通用行为）：`appId`、`configId`、`deployId`、`monitorId` 会挂载 `_App_Nav`；`projectId` 挂载 `_Project_Nav`；`nodeId` 挂载 `_Node_Nav`（`Stardust.Web/Areas/WebEntityController.cs:15-37`）。

### 谁链进来

- **配置中心菜单**：`[Menu(30)]` 注册菜单项（`AppRuleController.cs:7`）；菜单显示文案未在 AppRule 目录 cshtml 确认，实体 `[Description("应用规则。...")]` 见 `应用规则.cs:19`。
- **`_App_Nav.cshtml`**：无 `/Configs/AppRule` 或 `AppRule` 链接；「配置中心」指向 `/Configs/AppConfig?appId=…&configId=…`（`Stardust.Web/Views/Shared/_App_Nav.cshtml:58`）。
- **`_Node_Nav.cshtml`**：无本页链接（通读该文件，无 `AppRule`）。
- **`_Project_Nav.cshtml`**：「配置」指向 `/Configs/AppConfig?projectId=…`（`Stardust.Web/Views/Shared/_Project_Nav.cshtml:23`），无 `AppRule`。
- **仓库内其它 cshtml / 控制器**：未检出指向 `/Configs/AppRule` 的链接（检索 `Stardust.Web` 下 `AppRule` / `应用规则`）。

### 本页链出去

| 入口文案 | 目标 URL | 依据 |
|----------|----------|------|
| 审计日志（列表列） | `/Admin/Log?category=应用规则&linkId={Id}`，`Target=_frame` | `AppRuleController.cs:16-20` |

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| AR-1 | 打开应用规则列表 | 配置中心侧栏 `[Menu(30)]` | GET `/Configs/AppRule` | Query：`appId` / `projectId` / `nodeId` 等可选，用于导航条（`WebEntityController.cs:15-37`）；列表筛选 Query **未在 AppRule 视图 cshtml 确认** | 渲染 Cube 默认列表（无本控制器视图目录） | 权限与错误页：未在 AppRule 源码确认 |
| AR-2 | 新增、编辑、删除规则 | Cube 默认列表/表单工具栏与行操作（**具体按钮文案未在 cshtml 确认**） | GET/POST `/Configs/AppRule/Add`、`/Edit`、`/Delete` 等标准 CRUD | 表单字段见实体：`Rule`、`Result`、`Priority`、`Enable`、`Remark` 等（`应用规则.cs:32-125`）；`Id` 为主键（`:24-30`） | 持久化到 `AppRule` 表；`LogOnChange = true` 记录变更日志（`AppRuleController.cs:13`）；实体拦截器写入创建者/时间/IP、更新者/时间/IP（`应用规则.Biz.cs:22-25`） | 校验失败、无权限：**未在 AppRule 控制器源码确认**（无 `Valid` / `OnInsert` / `OnUpdate` 重写） |
| AR-3 | 查看某条规则的审计日志 | 列表列「审计日志」 | GET `/Admin/Log?category=应用规则&linkId={Id}` | `linkId` = 当前行 `Id` | 在 `_frame` 中打开管理端日志页 | 日志页权限与空数据：**未在 AppRule 源码确认** |

**未启用的设计（注释，不计入上表行为）**：`Search` 重写若启用将使用 `appId`、`dtStart`、`dtEnd`、`Q` 并调用 `AppRule.Search(...)`（`AppRuleController.cs:24-31`），当前为注释状态，**不生效**。

## 4. 列表

**视图**：`Stardust.Web/Areas/Configs/Views/AppRule` **无独立视图**（目录下无 `.cshtml`；同 Area 其它控制器有 `_List_Search.cshtml` 等，本控制器没有）。

**搜索控件**：无 cshtml 自定义搜索片段 → **以 cshtml 为准：本页未在源码中画出任何搜索控件**。注释中的 `appId` / `dtStart` / `dtEnd` / `Q` 未接入（`AppRuleController.cs:24-31`）。是否仍显示 Cube 框架默认关键字框：**未在源码确认**。

**列**

| 列名（用户可见） | 说明 | 依据 |
|------------------|------|------|
| 审计日志 | 链接列，非实体字段 | `AppRuleController.cs:16-20` |
| 编号 | 实体 `Id` | `应用规则.cs:24-30` |
| 规则 | 实体 `Rule` | `应用规则.cs:32-38` |
| 结果 | 实体 `Result` | `应用规则.cs:40-46` |
| 优先级 | 实体 `Priority` | `应用规则.cs:48-54` |
| 启用 | 实体 `Enable` | `应用规则.cs:56-62` |
| 创建者、创建时间、创建地址、更新者、更新时间、更新地址、备注 | 实体扩展类字段 | `应用规则.cs:64-125`（带 `[Category("扩展")]` 的字段） |

**列顺序、是否默认隐藏扩展字段、是否显示行内编辑**：控制器未调用 `ListFields.RemoveField` / `AddListField`（除「审计日志」外）→ **未在源码确认**。

**行操作**：无 `_List_Toolbar_Custom.cshtml`、无自定义 Action → 行级「编辑 / 删除」等 **未在 cshtml 确认**，推断为 Cube 默认。

**工具栏**：无 `_List_Toolbar_Batch.cshtml`、无 `_List_Toolbar_Custom.cshtml` → 批量操作 **无**；「添加 / 刷新」等默认工具栏 **未在 cshtml 确认**。

**图表**：无。

## 5. 表单与副作用

**表单字段（实体层，无 `_Form_*.cshtml`）**：`Rule`、`Result`、`Priority`、`Enable`、`Remark` 及标准主键 `Id`（`应用规则.cs:24-125`）。加密、只读、隐藏字段：**AppRule 控制器与视图均未定制**，**未在源码确认** Cube 默认表单布局。

**保存副作用**

- `UserInterceptor`、`TimeInterceptor`、`IPInterceptor` 自动维护创建/更新人与时间、IP（`应用规则.Biz.cs:22-25`）。
- `LogOnChange = true`：增删改写 Admin 变更日志（`AppRuleController.cs:13`；机制细节在 Cube 基类，**本仓库 AppRule 文件内未展开**）。

**与运行时规则引擎**：`CheckScope` / `Match`（`应用规则.Biz.cs:112-158`）在服务端消费规则，**不在本 MVC 页触发**。

**库表首次空数据**：`InitData` 插入默认规则样例（`应用规则.Biz.cs:30-74`），非用户点击行为。

## 6. 接口一览

**自定义 Action**：`AppRuleController` 内 **无** 公开实例方法；仅静态构造函数配置（`AppRuleController.cs:11-22`）。

**标准 Cube CRUD / 元数据**（无 AppRule 级钩子重写）：`Index`、`Add`、`Edit`、`Delete`、`GetFields`、`meta` 等由 `ConfigsEntityController<AppRule>` → `WebEntityController<T>` → `EntityController<T>` 提供（`ConfigsArea.cs:17-19`，`WebEntityController.cs:9`）。WebApi 测试覆盖 `Configs/AppRule/meta`（`Stardust.WebApiTests/Areas/ConfigsTests.cs:18`）。

## 7. WebApi 差异

MVC 与 WebApi 的 `AppRuleController.cs` 静态块一致：`LogOnChange`、`ListFields`「审计日志」列、注释掉的 `Search`（`Stardust.WebApi/Areas/Configs/Controllers/AppRuleController.cs:11-31` 与 MVC 同文）。

**WebApi 缺失的自定义 Action**：无（两侧均无自定义 Action）。

**说明**：WebApi 文件物理路径在 `Stardust.WebApi`，但 `namespace` 仍为 `Stardust.Web.Areas.Configs.Controllers`（WebApi 文件 `:4`），与 MVC 同名类配置对齐。


### 2026-11-04 WebApi 补齐记录（be-config）

逐 Action 对照 MVC 与 WebApi 同名控制器（差距矩阵 `.temp/gap/config.md` §2）：静态块（`LogOnChange`、审计日志链接列）与注释掉的 `Search` 两侧同文；两侧均无自定义 Action。标准 CRUD 走区域路由 `/api/Configs/AppRule`。本次**无代码改动**。

## 8. 新前端必须保留

- [ ] 配置中心菜单可进入应用规则列表（`[Menu(30)]`，`AppRuleController.cs:7`）
- [ ] 列表展示规则核心字段并支持标准新增、编辑、删除（实体字段 `应用规则.cs:32-62`；CRUD 路由见 §2）
- [ ] 列表「审计日志」链到 `/Admin/Log?category=应用规则&linkId={Id}`，`_frame` 打开（`AppRuleController.cs:16-20`）
- [ ] 变更写 Admin 审计（`LogOnChange = true`，`AppRuleController.cs:13`）
- [ ] 保存时保留创建/更新人、时间、IP 自动填充行为（`应用规则.Biz.cs:22-25`）
- [ ] 可选 Query 上下文下展示应用/项目/节点导航条（`WebEntityController.cs:15-37`）；导航条本身 **不包含** AppRule 页签（`_App_Nav.cshtml`、`_Project_Nav.cshtml`、`_Node_Nav.cshtml` 无本页链接）

## 9. 证据

- `Stardust.Web/Areas/Configs/Controllers/AppRuleController.cs`
- `Stardust.WebApi/Areas/Configs/Controllers/AppRuleController.cs`
- `Stardust.Web/Areas/Configs/ConfigsArea.cs`
- `Stardust.Web/Areas/WebEntityController.cs`
- `Stardust.Data/Configs/应用规则.cs`
- `Stardust.Data/Configs/应用规则.Biz.cs`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Stardust.Web/Areas/Configs/Views/`（确认无 `AppRule/` 子目录及 cshtml）
- `Stardust.WebApiTests/Areas/ConfigsTests.cs`
