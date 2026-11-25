# 应用依赖（Configs/AppQuote）

> 块：配置中心  
> **状态：❌ 功能已按用户决策彻底移除（2026-11-04 21:10 拍板，当晚执行）**——本文保留为历史盘点记录，现状见文末「移除记录」  
> MVC：`Stardust.Web/Areas/Configs/Controllers/AppQuoteController.cs`（**已删除**——曾于 `20a7caf3` 删除、`aad356e3` 恢复、2026-11-04 再次移除）  
> WebApi：`Stardust.WebApi/Areas/Configs/Controllers/AppQuoteController.cs`（**已删除**——BE-1 曾建超集）  
> 盘点：2026-11-02

**盘点说明**：指定路径下 MVC 控制器、视图目录 `Views/AppQuote`、WebApi 同名控制器在**当前工作区均无法通读**。下表行为依据删除前 Git 最后一版 `Stardust.Web/Areas/Configs/Controllers/AppQuoteController.cs`（`git show 20a7caf3^:Stardust.Web/Areas/Configs/Controllers/AppQuoteController.cs`），实体与导航以**现仓库** `Stardust.Data`、`Stardust.Web/Views/Shared` 为准。工作区另存在备份提交 `e4685fde` 中的同名控制器（含 `[Menu(30)]`、生效的 `Search` 等），**不在用户指定路径现物中**，不写入功能清单。

**【2026-11-04 更正（lead 复核）】**：上文「工作区不存在/无法通读」已过时——MVC 控制器与实体均已随 `aad356e3` 恢复（控制器含 `[Menu(30,true)]` 与生效的 `Search`；`Stardust.Data.csproj` 已无应用依赖 `Compile Remove`），`Stardust.WebApi/Areas/Configs/Controllers/AppQuoteController.cs` 同在，两侧可直接对源，标准 CRUD 全部可用。本文其余「已删除/无法编译」表述均为 2026-11-02 盘点时的历史状态。

## 1. 用户用它做什么

删除前 MVC 控制器**无** `[Menu(...)]`（`AppQuoteController.cs:9-10`，仅 `[ConfigsArea]`），是否出现在配置中心侧栏**未在源码确认**。实体 `[Description("应用依赖。应用可以引用依赖另一个应用")]`（`Stardust.Data/Configs/应用依赖.cs:19-22`）。

本页意图是维护「应用 → 目标应用」的依赖关系（字段 `AppId`、`TargetAppId`，`应用依赖.cs:34-48`），供配置中心场景记录某应用依赖哪些其它应用；运行时消费逻辑**未在本 MVC 控制器中体现**。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Configs/AppQuote` | Area `Configs`（`ConfigsArea.cs:12`）+ 控制器名 `AppQuote` |
| 新增 | `/Configs/AppQuote/Add` | Cube 标准 `EntityController` 路由；删除前控制器无自定义 Action |
| 编辑 | `/Configs/AppQuote/Edit?Id={Id}` | 同上 |
| 删除 | `/Configs/AppQuote/Delete` | 同上（POST；具体表单字段**未在 AppQuote 视图 cshtml 确认**） |

删除前控制器继承 `EntityController<AppQuote>`，**非** `ConfigsEntityController<AppQuote>`（`AppQuoteController.cs:10`），故**不**经过 `WebEntityController` 的 `appId` / `projectId` / `nodeId` 导航挂载（对比 `Stardust.Web/Areas/WebEntityController.cs:13-39`）。

### 谁链进来

- **`_App_Nav.cshtml`**：无 `/Configs/AppQuote` 或 `AppQuote` 字符串；「配置中心」指向 `/Configs/AppConfig?appId=…&configId=…`（`_App_Nav.cshtml:58`）；`path2` 解析 `appId` 的路径列表含 `/Configs/AppConfig`、`ConfigData`、`ConfigHistory`，**不含** `/Configs/AppQuote`（`_App_Nav.cshtml:18`）。
- **`_Node_Nav.cshtml`**：无本页链接（通读该文件，无 `AppQuote`）。
- **`_Project_Nav.cshtml`**：「配置」指向 `/Configs/AppConfig?projectId=…`（`_Project_Nav.cshtml:23`），无 `AppQuote`。
- **仓库内其它 cshtml / 控制器**：检索 `Stardust.Web` 下 `AppQuote` / `应用依赖` / `/Configs/AppQuote`，**无**链入本页的链接（控制器文件已删，视图目录从未存在）。

侧栏 `[Menu]`：**未在删除前控制器源码确认**（无 `[Menu]` 特性）。

### 本页链出去

删除前控制器静态块与实例方法中**无** `ListFields` 链接列、无自定义跳转 Action（`AppQuoteController.cs:11-21` 仅注释）→ **无控制器级外链**。

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| AQ-1 | 打开应用依赖列表 | **未在源码确认**（无 `[Menu]`、无导航链接） | GET `/Configs/AppQuote` | 分页 `PageSetting`；筛选 Query **未在 AppQuote 视图 cshtml 确认** | Cube 默认列表（无本控制器视图目录） | 权限与错误页：**未在删除前 AppQuote 控制器源码确认** |
| AQ-2 | 新增、编辑、删除依赖记录 | Cube 默认列表/表单工具栏与行操作（**具体按钮文案未在 cshtml 确认**） | GET/POST `/Configs/AppQuote/Add`、`/Edit`、`/Delete` 等标准 CRUD | 表单字段见实体：`AppId`、`TargetAppId` 及扩展字段（`应用依赖.cs:34-75`）；`Id` 为主键（`:26-32`） | 持久化到 `AppQuote` 表；实体拦截器写入创建者/时间/IP（`应用依赖.Biz.cs:39-42`）；删除前控制器**无** `LogOnChange`、**无** `Valid` / `OnInsert` / `OnUpdate` 重写 | 校验失败、无权限：**未在删除前 AppQuote 控制器源码确认** |

**未启用的设计（注释，不计入上表行为）**：注释中的 `Search` 重写误用 `AppRule.Search` 与 `AppRule` 类型（`AppQuoteController.cs:12-20`），且整段为注释，**不生效**。实体层 `AppQuote.Search(appId, targetAppId, start, end, key, page)` 仍存在于 `应用依赖.Biz.cs:153-162`，**未接入**删除前 MVC 控制器。

## 4. 列表

**视图**：`Stardust.Web/Areas/Configs/Views/AppQuote` **无独立视图**（当前 `Views` 下仅有 `AppConfig`、`ConfigData`、`ConfigHistory` 及 `_ViewImports.cshtml`；Git 历史 `20a7caf3^` 亦**无** `Views/AppQuote` 下任何 `.cshtml`）。

**搜索控件**：无 cshtml 自定义搜索片段 → **以 cshtml 为准：本页未在源码中画出任何搜索控件**。注释中的 `appId`、`dtStart`、`dtEnd`、`Q` 未接入（`AppQuoteController.cs:12-20`）。是否仍显示 Cube 框架默认关键字框：**未在源码确认**。

**列**（删除前控制器未定制 `ListFields`，推断为实体默认列）

| 列名（用户可见） | 说明 | 依据 |
|------------------|------|------|
| 编号 | 实体 `Id` | `应用依赖.cs:26-32` |
| 应用 | 实体 `AppId` | `应用依赖.cs:34-40` |
| 目标应用 | 实体 `TargetAppId` | `应用依赖.cs:42-48` |
| 创建者 | 实体 `CreateUserID` | `应用依赖.cs:50-57` |
| 创建时间 | 实体 `CreateTime` | `应用依赖.cs:59-66` |
| 创建地址 | 实体 `CreateIP` | `应用依赖.cs:68-75` |

**列顺序、是否隐藏扩展字段、是否显示行内编辑**：删除前控制器未调用 `ListFields.RemoveField` / `AddListField` → **未在源码确认**。

**行操作**：无 `_List_Toolbar_Custom.cshtml`、无自定义 Action → 行级「编辑 / 删除」等 **未在 cshtml 确认**，推断为 Cube 默认。

**工具栏**：无 `_List_Toolbar_Batch.cshtml`、无 `_List_Toolbar_Custom.cshtml` → 批量操作 **无**；「添加 / 刷新」等默认工具栏 **未在 cshtml 确认**。

**图表**：无。

## 5. 表单与副作用

**表单字段（实体层，无 `_Form_*.cshtml`）**：`AppId`、`TargetAppId` 及标准主键 `Id`、扩展审计字段（`应用依赖.cs:26-75`）。加密、只读、隐藏字段：**AppQuote 删除前控制器与视图均未定制**，**未在源码确认** Cube 默认表单布局。

**保存副作用**

- `UserInterceptor`、`TimeInterceptor`、`IPInterceptor` 自动维护创建人、时间、IP（`应用依赖.Biz.cs:39-42`）。
- `Valid` 内业务修正均为注释，实际仅 `base.Valid(isNew)`（`应用依赖.Biz.cs:47-64`）。
- 删除前控制器**未**设置 `LogOnChange` → Admin 变更日志行为 **未在删除前 AppQuote 控制器源码确认**。

**构建说明**：（2026-11-04 更正）`Stardust.Data.csproj` 对应用依赖的 `Compile Remove` 已随 `aad356e3` 移除（现仅排除 `配置在线`/`部署在线` 等），实体正常参与编译；MVC 控制器亦已恢复，本页两侧均可编译运行。盘点时（2026-11-02）该实体确处于 `Compile Remove` 状态（原 35-36 行），历史以 Git 为准。

## 6. 接口一览

**自定义 Action**：删除前 `AppQuoteController` 内 **无** 公开实例方法；类体仅注释块（`AppQuoteController.cs:11-21`）。

**标准 Cube CRUD / 元数据**（无 AppQuote 级钩子重写）：`Index`、`Add`、`Edit`、`Delete`、`GetFields`、`meta` 等由 `EntityController<AppQuote>` 提供。**（2026-11-04 更正）**现 MVC 控制器已恢复（带 `[Menu(30,true)]` 与生效 `Search`）；WebApi 侧 `Stardust.WebApi/Areas/Configs/Controllers/AppQuoteController.cs` 存在，`/api/Configs/AppQuote/*` 路由可用（详见 §7 补齐记录）。

## 7. WebApi 差异

**（2026-11-04 更正）**WebApi 同名控制器已存在：`Stardust.WebApi/Areas/Configs/Controllers/AppQuoteController.cs`（`ConfigsEntityController<AppQuote>`）；MVC 侧亦已随 `aad356e3` 恢复。下方「缺失」小节为 2026-11-02 盘点时的历史状态，保留备查。

相对删除前 MVC（仅标准 CRUD、无自定义 Action），WebApi **缺失**：

- 整条 `Configs/AppQuote` 资源的标准 CRUD 与 `meta`（与 MVC 侧 `Index` / `Add` / `Edit` / `Delete` / `GetFields` 等等价能力均不存在）。


### 2026-11-04 WebApi 补齐记录（be-config）

`Stardust.WebApi/Areas/Configs/Controllers/AppQuoteController.cs` 已由成员 BE-1 新建（上表「当前工作区不存在」为 2026-11-02 盘点时状态，头部 WebApi 行已同步现状）。对照删除前 MVC（`git show 20a7caf3^`，仅标准 CRUD、无自定义 Action、无钩子、无 `[Menu]`）核对：

| 能力 | 路由（区域路由 `api/{area}/{controller}/{action}`） | 结论 |
|------|------------------------------------------------------|------|
| 标准 CRUD（Index/Add/Edit/Delete 及分页） | `/api/Configs/AppQuote/*` | 有对等（`ConfigsEntityController<AppQuote>`） |
| Search（appId/targetAppId/dtStart/dtEnd/Q → `AppQuote.Search`） | `GET /api/Configs/AppQuote` | WebApi 增强：接入实体已有 Search（删除前 MVC 未接入），保留 |
| 列表定制（RemoveCreateField/RemoveRemarkField/TraceUrl） | — | WebApi 增强，保留 |
| `[Menu(30, true)]` | — | BE-1 为新前端入口补菜单；删除前 MVC 无 `[Menu]`，差异由 BE-1 决策，本块未改 |

本块核对后**无重复新建、无代码改动**。

### 2026-11-04 补充：删除/恢复考古（git 实锤）+ 超集去留拍板

- **删除链**：① 07-05 20:39 大石头 `20a7caf3`「大规模清理冗余代码，优化项目结构」**删除了 MVC AppQuoteController**（大清理的一部分）；② 07-29 大石头 `e1e028c6`「revert: 移除资源包管理功能，简化发布系统」+ `949bf06e`「cleanup: 彻底删除资源相关实体文件和残留引用」把「应用依赖」实体**排除出编译**（csproj 加两条 Compile Remove）。
- **恢复**：11-02 17:21 何炳宏（Co-authored-by: Cursor）`aad356e3`「feat: 恢复应用依赖实体并补上应用引用页」——csproj 移除两条排除、实体精简重写（146 行）、重建 MVC 控制器（65 行，`[Menu(30,true)]`+Search）。**与本仓库 11-02 的 WebApi 对齐同日**：白天 BE-1 按「删除前」基线建 WebApi 超集，傍晚何炳宏恢复 MVC，故早期盘点文档写「控制器已删除」（已更正）。
- **超集去留（2026-11-04 用户拍板）**：**维持 WebApi 超集**（Search 筛选/列裁剪/TraceUrl/菜单为增强保留），不收窄对齐恢复版 MVC。

### 2026-11-04 移除记录（最终态）

用户追问「功能到底有没有用、当时恢复」，经取证（git 历史/前端消费方/数据库行数）后仍拍板**彻底移除**。取证结论存档：应用依赖是 11-02 17:21 用户（何炳宏+Cursor）随新控制台工作包恢复的底座、11-03 04:35 按《APP-1 应用功能补齐计划》F15 交付前端（配置中心区块+工作台上下游面板，含全套单测/CT/e2e），但库中始终 0 行数据、无任何运行时服务消费，概览星图依赖边为另一套待接入的服务拓扑。移除清单（当晚全部执行完毕）：

- **后端**：删 `Stardust.Web/Areas/Configs/Controllers/AppQuoteController.cs`（回 07-05 上游态）、`Stardust.WebApi/Areas/Configs/Controllers/AppQuoteController.cs`、`Stardust.Data/Configs/应用依赖.cs`+`应用依赖.Biz.cs`；`Model.xml` 删 AppQuote 表段（App 表 `CanBeQuoted`/`ApolloNameSpace` 列属别的表，保留）；旁路编译 WebApi 0 错、MVC 真源 0 错；`Bin/Data/Membership.db` Menu 表删残留行 ID=131（AppQuote/应用依赖，备份 Membership.bak-appquote-*.db）。SQLite 的 AppQuote 空表不删（XCode 自动迁移产物，无害）。
- **前端**：Configs.vue 拆 F15 区块（load 联动/状态/函数/模板/imports），App.vue 拆工作台上下游面板；删 8 文件：AppQuoteTable.vue/.story.ts/.ct.spec.ts、AppQuoteDrawer.vue/.story.ts、AppDepsPanel.vue/.story.ts/.ct.spec.ts；configCenter.logic.ts 删 F15 段（toAppQuoteRows/validateAppQuoteForm/appQuoteBody/fetchAppQuotes/createAppQuote/saveAppQuote/deleteAppQuote，`bool` 助手有他人保留）；config.logic.test.ts 删 F15 用；ct/stories.ts 3 注册；e2e 两脚本删 F15 断言。
- **门禁**：`pnpm run check` 0 错误；`test:unit` 45 文件/1209 用例全过（1215−6）；`test:ct` 273 全过（279−6）——数量精确对账。
- **未提交**；恢复历史见 git `aad356e3`（已推送远端，本移除为新提交）。

## 8. 新前端必须保留

- [ ] 若恢复该能力：维护应用依赖关系（`AppId` → `TargetAppId`，`应用依赖.cs:34-48`）
- [ ] 列表展示实体字段并支持标准新增、编辑、删除（§3 AQ-2；路由模板 §2）
- [ ] 保存时保留创建者/时间/IP 自动填充（`应用依赖.Biz.cs:39-42`）
- [ ] 侧栏或配置中心内可达入口：**删除前 MVC 未在源码确认**（无 `[Menu]`、三条共享导航均无链接）；新前端若需要入口需产品确认
- [ ] 若启用高级筛选：实体 `AppQuote.Search` 支持 `appId`、`targetAppId`、创建时间区间、`key`（匹配 `CreateIP`，`应用依赖.Biz.cs:153-162`）；删除前 MVC **未接入**，须单独设计搜索 UI（**无 cshtml 真源**）
- [x] WebApi 需补齐 `Configs/AppQuote` 标准 CRUD —— **已完成**（`AppQuoteController.cs` 已建、`/api/Configs/AppQuote/*` 可用，2026-11-04 复核实证，见 §7 补齐记录））

## 9. 证据

- `Stardust.Web/Areas/Configs/Controllers/AppQuoteController.cs`（2026-11-04 起工作区存在，随 `aad356e3` 恢复；删除期内容来自 `git show 20a7caf3^:Stardust.Web/Areas/Configs/Controllers/AppQuoteController.cs`）
- `Stardust.Web/Areas/Configs/ConfigsArea.cs`
- `Stardust.Web/Areas/WebEntityController.cs`（对比：AppQuote 未继承 `ConfigsEntityController`）
- `Stardust.Data/Configs/应用依赖.cs`
- `Stardust.Data/Configs/应用依赖.Biz.cs`
- `Stardust.Data/Stardust.Data.csproj`（`Compile Remove` 应用依赖）
- `Stardust.Data/Configs/Model.xml`（`AppQuote` 表定义，`:97-110`）
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Stardust.Web/Areas/Configs/Views/`（确认无 `AppQuote/` 子目录）
- `Stardust.WebApi/Areas/Configs/Controllers/`（2026-11-02 盘点时无 `AppQuoteController.cs`；现已由 BE-1 新建并经复核实证可用）
- Git：`20a7caf3` 删除 `AppQuoteController.cs`；备份提交 `e4685fde` 含不同版本同名文件（**未作为功能真源**）
