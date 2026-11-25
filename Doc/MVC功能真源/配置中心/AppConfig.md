# 应用配置（Configs/AppConfig）

> 块：配置中心
> MVC：`Stardust.Web/Areas/Configs/Controllers/AppConfigController.cs`
> WebApi：`Stardust.WebApi/Areas/Configs/Controllers/AppConfigController.cs`
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(58)]`（`Stardust.Web/Areas/Configs/Controllers/AppConfigController.cs:16`），未写 `false`，进系统菜单；所属区域显示名为「配置中心」（`Stardust.Web/Areas/Configs/ConfigsArea.cs:8`）。实体说明为「应用配置。需要管理配置的应用系统列表，每个应用以命令对形式管理配置数据，支持版本发布」（`Stardust.Data/Configs/应用配置.cs:16-19`）。

本页维护「哪些应用纳入配置中心」及其元数据（类别、启用、版本、依赖、阿波罗开关等），并从列表跳转到配置数据、发布、历史、预览与审计。带 `appId` / `projectId` 进入时用于在应用或项目上下文中筛配置。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Configs/AppConfig` | Cube 标准 Index |
| 列表（带筛选） | `/Configs/AppConfig?projectId={projectId}` | `Stardust.Web/Views/Shared/_Project_Nav.cshtml:23`；`Search` 读 `projectId`（`AppConfigController.cs:143-150`） |
| 列表（应用上下文） | `/Configs/AppConfig?appId={appId}&configId={configId}` | `Stardust.Web/Views/Shared/_App_Nav.cshtml:58`；`Search` 读 `appId`、`configId`/`id`（`AppConfigController.cs:115-121`） |
| 编辑 | `/Configs/AppConfig/Edit?Id={Id}` | Cube 标准 Edit |
| 新增 | `/Configs/AppConfig/Add` | Cube 标准 Add；列表已 `RemoveCreateField`（`AppConfigController.cs:24`），列表上是否仍有「新增」入口未在源码确认 |
| 发布 | `/Configs/AppConfig/Publish?configId={Id}` | `AppConfigController.cs:45-47`、`174-178` |
| 同步应用 | `/Configs/AppConfig/SyncApp` | `_List_Toolbar_Custom.cshtml:4-5`、`AppConfigController.cs:181-187` |

无独立 `Index.cshtml`；列表沿用 Cube 默认列表，自定义片段为 `_List_Search.cshtml`、`_List_Toolbar_Custom.cshtml`。

### 谁链进来

| 来源 | 页签/文案 | URL |
|------|-----------|-----|
| 应用导航 | 配置中心 | `/Configs/AppConfig?appId={appId}&configId={config?.Id}` | `Stardust.Web/Views/Shared/_App_Nav.cshtml:58` |
| 项目导航 | 配置 | `/Configs/AppConfig?projectId={projectId}` | `Stardust.Web/Views/Shared/_Project_Nav.cshtml:23` |
| 节点导航 `_Node_Nav.cshtml` | — | 未链到本页（已读全文，无 `AppConfig` 字样） |

### 本页链出去

| 列表列/按钮文案 | 目标 URL | 依据 |
|-----------------|----------|------|
| 项目（`ProjectName` 列） | `/Platform/GalaxyProject?Id={ProjectId}`，`_frame` | `AppConfigController.cs:28-30` |
| 管理配置 | `/Configs/ConfigData?configId={Id}`，`_frame` | `AppConfigController.cs:33-38` |
| 发布 | `/Configs/AppConfig/Publish?configId={Id}`，`data-action` | `AppConfigController.cs:42-47` |
| 历史 | `/Configs/ConfigHistory?configId={Id}`，`_frame` | `AppConfigController.cs:51-56` |
| 预览 | `/config/getall?appId={Name}&secret={appSecret}`，新窗口 | `AppConfigController.cs:60-65`；`appSecret` 为扩展属性 `AppSecret`（`Stardust.Data/Configs/应用配置.Biz.cs:72-74`） |
| 审计日志 | `/Admin/Log?category=应用配置&linkId={Id}`，`_frame` | `AppConfigController.cs:78-82` |

注释掉的「在线实例」链 `/registry/AppOnline?appId={AppId}` 未启用（`AppConfigController.cs:68-75`）。

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| F01 | 打开应用配置列表 | 菜单 `[Menu(58)]`、项目页签「配置」、应用页签「配置中心」 | GET `/Configs/AppConfig` | 可选 Query：`projectId`、`appId`、`configId`/`id` | 渲染 Cube 默认列表 + 自定义搜索与工具栏 | 未在源码确认 |
| F02 | 按类别筛选 | 搜索区「类别」下拉 | GET `/Configs/AppConfig`（表单提交） | `category`（含「全部」） | 调用 `Search`，`AppConfig.Search(..., category, ...)` | `Stardust.Web/Areas/Configs/Views/AppConfig/_List_Search.cshtml:12-13`；`AppConfigController.cs:144-150` |
| F03 | 按更新时间范围筛选 | 搜索区 `@await Html.PartialAsync("_DateRange")` | GET `/Configs/AppConfig` | `dtStart`、`dtEnd` | `Search` 传入 `AppConfig.Search` 的 start/end | `_List_Search.cshtml:15`；`AppConfigController.cs:147-150`；`_DateRange` 视图文件不在本仓库，控件标签文案未在源码确认 |
| F04 | 按 URL 定位单条配置 | 带 `configId` 或 `id` 打开列表 | GET `/Configs/AppConfig` | `configId` 或 `id` | 仅返回该 Id 对应一条（若存在） | `AppConfigController.cs:115-121` |
| F05 | 按应用打开且尚无配置记录 | 应用页签等带 `appId` | GET `/Configs/AppConfig` | `appId` | 若 `FindAllByAppId` 为空且 `App` 存在，自动 `Insert` 一条（Name/ProjectId/Category 来自 App）再继续查询 | `AppConfigController.cs:122-140` |
| F06 | 编辑应用配置 | 列表行标准编辑 | GET/POST `/Configs/AppConfig/Edit` | `Id` 及表单字段 | 标准 Cube 更新；`LogOnChange = true` 记变更日志 | `AppConfigController.cs:22`；无 `OnUpdate` 重写 |
| F07 | 新增应用配置 | 标准 Add（若可访问） | GET/POST `/Configs/AppConfig/Add` | 表单字段 | 标准 Cube 插入 | 列表 `RemoveCreateField`（`AppConfigController.cs:24`）；列表是否隐藏新增未在源码确认 |
| F08 | 删除应用配置 | 列表行标准删除 | POST `/Configs/AppConfig/Delete` | `Id` | 标准 Cube 删除 | 未在源码确认权限与校验 |
| F09 | 打开项目详情 | 列表「项目」列链接 | GET `/Platform/GalaxyProject?Id={ProjectId}` | `Id` | 在项目框架内打开项目页 | `AppConfigController.cs:28-30` |
| F10 | 管理该应用配置数据 | 列表「管理配置」 | GET `/Configs/ConfigData?configId={Id}` | `configId` | 进入配置数据页 | `AppConfigController.cs:33-38` |
| F11 | 发布配置版本 | 列表「发布」（`Version` 列） | 请求 `/Configs/AppConfig/Publish?configId={Id}`（`data-action`） | `configId` | `ConfigService.Publish`；`JsonRefresh` 提示「发布成功！共通知{rs}个应用」，3 秒后刷新 | 仅当 `Version < NextVersion` 显示（`AppConfigController.cs:47`）；失败细节在 `ConfigService` 内，未在源码确认 |
| F12 | 查看配置历史 | 列表「历史」 | GET `/Configs/ConfigHistory?configId={Id}` | `configId` | 打开配置历史列表 | `AppConfigController.cs:51-56` |
| F13 | 预览客户端拉取结果 | 列表「预览」 | GET `/config/getall?appId={Name}&secret={appSecret}` | `appId`=配置 Name，`secret`=关联 App 的 Secret | 新窗口打开配置聚合接口 | `AppConfigController.cs:60-65`；无 Secret 时行为未在源码确认 |
| F14 | 查看审计日志 | 列表「审计日志」 | GET `/Admin/Log?category=应用配置&linkId={Id}` | `category`、`linkId` | 打开日志列表 | `AppConfigController.cs:78-82` |
| F15 | 同步应用（补全配置与应用关系） | 工具栏「同步应用」 | 请求 `/Configs/AppConfig/SyncApp`（`data-action`） | 无 | `AppConfig.Sync()`；`JsonRefresh`「成功同步[{rs}]个应用！」 | 需 `[EntityAuthorize(PermissionFlags.Update)]`（`AppConfigController.cs:181-186`） |
| F16 | 保存时按名称关联应用 Id | 新增/编辑表单提交 | POST Add/Edit | 表单含 `Name`、`AppId` 等 | POST 时若 `AppId==0`，按 `App.FindByName(entity.Name)` 写入 `AppId` | `AppConfigController.cs:153-171` |
| F17 | 编辑「依赖应用」 | 新增/编辑表单 | POST Add/Edit | `Quotes` | 下拉数据源为 `CanBeQuoted==true` 的配置 Id→Name | `AppConfigController.cs:85-93` |

## 4. 列表

### 搜索控件（以 cshtml 为准）

| 控件 | 参数名 | 文件:行号 |
|------|--------|-----------|
| 类别下拉（含「全部」） | `category` | `Stardust.Web/Areas/Configs/Views/AppConfig/_List_Search.cshtml:12-13` |
| 日期范围（Partial `_DateRange`） | `dtStart`、`dtEnd`（控制器侧） | `_List_Search.cshtml:15`；`AppConfigController.cs:147-148` |

`Search` 另支持 Query 中的 `projectId`、`appId`、`configId`/`id`、`enable`、`Q`（`AppConfigController.cs:115-150`），但**未**在本页 `_List_Search.cshtml` 画出 `enable`、关键字等控件。

### 列与行内链接

列表字段在静态构造中调整（`AppConfigController.cs:24-83`）：

**已从列表移除的字段名**：`AppId`、`AppName`、`PublishTime`、`Quotes`、`QuoteNames`、`EnableApollo`、`ApolloMetaServer`、`ApolloAppId`、`ApolloNameSpace`、`Remark`（`AppConfigController.cs:25`）。`RemoveCreateField`（`:24`）移除创建者相关列表列（具体列名未在本控制器展开，未在源码确认是否含 CreateUserID/CreateTime/CreateIP）。

**保留并带链接或附加操作的列**（DisplayName 以实体/Header 为准）：

| 列/Header | 字段或锚点 | 行为 |
|-----------|------------|------|
| 项目 | `ProjectName` | 链 `/Platform/GalaxyProject?Id={ProjectId}`（`:28-30`） |
| 启用 | `Enable` | 同行附加链接列「管理配置」→ ConfigData（`:33-38`） |
| 版本 | `Version` | 同行「发布」（条件显示）、「历史」、「预览」（`:42-65`） |
| 更新者 | `UpdateUserID` | 同行「审计日志」（`:78-82`） |

**未在 `RemoveField` 中移除的实体字段**（默认仍可能在列表展示，顺序未在源码确认）：编号 `Id`、项目 Id `ProjectId`、类别 `Category`、名称 `Name`、显示名 `DisplayName`、下一版本 `NextVersion`、可被依赖 `CanBeQuoted`、全局 `IsGlobal`、只读 `Readonly`、雪花标识 `EnableWorkerId`、已使用 `UsedKeys`、缺失键 `MissedKeys`、更新时间 `UpdateTime`、更新地址 `UpdateIP` 等（字段定义见 `Stardust.Data/Configs/应用配置.cs:27-262`）。

标准行操作（编辑、删除等）由 Cube 默认列表提供，本控制器未显式移除，具体按钮文案未在源码确认。

### 工具栏

| 按钮 | 行为 | 文件:行号 |
|------|------|-----------|
| 同步应用 | `data-action` → `SyncApp` | `Stardust.Web/Areas/Configs/Views/AppConfig/_List_Toolbar_Custom.cshtml:4-5` |

### 图表

无。

## 5. 表单与副作用

| 项 | 说明 | 依据 |
|----|------|------|
| 依赖应用 `Quotes` | 新增/编辑表单在 `IsGlobal` 后增加数据字段，下拉为可依赖配置 | `AppConfigController.cs:85-93` |
| 保存时关联 `AppId` | POST 新增/更新时按 `Name` 匹配 `App` | `AppConfigController.cs:153-171` |
| 实体 Valid | 版本默认、`Quotes` 去重排序 | `Stardust.Data/Configs/应用配置.Biz.cs:34-46` |
| 变更日志 | `LogOnChange = true` | `AppConfigController.cs:22` |
| 按 appId 进列表自动 Insert | 见 F05 | `AppConfigController.cs:122-140` |

无字段加密、无本控制器内隐藏字段/只读配置；阿波罗相关字段在实体中存在但已从列表移除，表单是否展示未在独立 `_Form_*.cshtml` 中定制，**未在源码确认** Add/Edit 默认表单完整字段集。

## 6. 接口一览

| 类型 | 动词 | 路径 | 权限 | 返回 |
|------|------|------|------|------|
| 自定义 | 未在源码确认（Cube `data-action` 惯例多为 GET/POST） | `/Configs/AppConfig/Publish` | 未标注 `EntityAuthorize` | `JsonRefresh` 成功文案（`AppConfigController.cs:174-178`） |
| 自定义 | 未在源码确认 | `/Configs/AppConfig/SyncApp` | `PermissionFlags.Update` | `JsonRefresh`（`AppConfigController.cs:181-187`） |
| 标准 CRUD | GET/POST | `/Configs/AppConfig`、`/Add`、`/Edit`、`/Delete` 及 Cube 分页 API | Cube 实体默认 | `Search`/`Valid` 有上述扩展，其余走 `ConfigsEntityController` / `WebEntityController` 默认 |

## 7. WebApi 差异

| 对比项 | 说明 |
|--------|------|
| MVC 自定义 Action | `Publish`、`SyncApp` 在 WebApi 同名控制器中实现一致（`Stardust.WebApi/Areas/Configs/Controllers/AppConfigController.cs:175-197`） |
| WebApi 独有 | `GET Categories`：返回 `AppConfig.GetCategoryList()` JSON，供 SPA 搜索栏（`:182-188`）；MVC 在 `_List_Search.cshtml` 服务端直接渲染类别下拉，无此 Action |
| WebApi 缺失 | **无**（相对 MVC，无缺少的自定义 Action） |

静态字段、列表链接、`Search`/`Valid` 与 MVC 同源（WebApi 文件 `:20-173` 与 MVC 对齐）。


### 2026-11-04 WebApi 补齐记录（be-config）

逐 Action 对照 `Stardust.Web/Areas/Configs/Controllers/AppConfigController.cs` 与 WebApi 同名文件（差距矩阵 `.temp/gap/config.md`）：

| Action | 路由（区域路由 `api/{area}/{controller}/{action}`） | 结论 |
|--------|------------------------------------------------------|------|
| Search（含 configId/id 定位、appId 自动建配置、projectId/category/enable/dtStart/dtEnd/Q） | `GET /api/Configs/AppConfig` | 与 MVC 逐行一致 |
| Valid（AppId==0 按 Name 补全） | Add/Edit 内部 | 与 MVC 一致 |
| Publish | `GET|POST /api/Configs/AppConfig/Publish?configId=` | 与 MVC 一致（JsonRefresh） |
| Categories | `GET /api/Configs/AppConfig/Categories` | WebApi 独有增强，保留（对齐 MVC `_List_Search` 类别下拉的数据源） |
| SyncApp | `GET|POST /api/Configs/AppConfig/SyncApp`（需 Update 权限） | 与 MVC 一致 |

本次**无代码改动**（WebApi 已与 MVC 同源）。列表「预览」列 `/config/getall` 所需的根目录 `ConfigController` 见 `其他/Config.md` §7 补齐记录（同日新建 `Stardust.WebApi/ConfigController.cs`）。

## 8. 新前端必须保留

- [ ] 菜单/路由：应用配置列表（对应 `[Menu(58)]`）
- [ ] 列表搜索：类别下拉 + 日期范围（`dtStart`/`dtEnd`）
- [ ] URL 上下文：`projectId`、`appId`、`configId`/`id` 筛选与单条定位
- [ ] `appId` 无配置时自动创建一条 AppConfig（与 MVC `Search` 一致）
- [ ] 列表列：项目链到 GalaxyProject；移除 MVC 已 Remove 的列
- [ ] 行内：管理配置 → ConfigData；发布（仅 `Version < NextVersion`）；历史；预览（`/config/getall`）；审计日志
- [ ] 工具栏：同步应用（需 Update 权限）
- [ ] 发布：调用 Publish，成功提示含通知应用数
- [ ] 表单：依赖应用多选/下拉（`CanBeQuoted` 数据源）；保存时按 Name 补全 AppId
- [ ] 变更审计：`LogOnChange` 行为对等
- [ ] 应用页签「配置中心」、项目页签「配置」入口 URL 参数约定

## 9. 证据

- `Stardust.Web/Areas/Configs/Controllers/AppConfigController.cs`
- `Stardust.Web/Areas/Configs/Views/AppConfig/_List_Search.cshtml`
- `Stardust.Web/Areas/Configs/Views/AppConfig/_List_Toolbar_Custom.cshtml`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Areas/Configs/ConfigsArea.cs`
- `Stardust.Data/Configs/应用配置.cs`
- `Stardust.Data/Configs/应用配置.Biz.cs`
- `Stardust.WebApi/Areas/Configs/Controllers/AppConfigController.cs`
