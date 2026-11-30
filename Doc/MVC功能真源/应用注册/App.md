# 应用系统（Registry/App）

> 块：应用注册
> MVC：`Stardust.Web/Areas/Registry/Controllers/AppController.cs`
> WebApi：`Stardust.WebApi/Areas/Registry/Controllers/AppController.cs`
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(99)]`（`AppController.cs:14`），未写 `false`，默认进侧栏；所属区域为「应用中心」`RegistryArea`（`RegistryArea.cs:10-11`）。实体描述为「应用系统。服务提供者和消费者」（`Stardust.Data/Entity/应用系统.cs:19`）。

在注册中心维护星尘接入的应用：登记名称与项目归属、启用与安全策略、查看版本与在线相关入口。列表可批量开关「下线告警」，保存时会同步关联部署集字段并记审计日志。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL |
|------|-----|
| 列表 | `/Registry/App` |
| 列表（按项目） | `/Registry/App?projectId={projectId}` |
| 列表（单条，按 Id） | `/Registry/App?Id={id}` |
| 新增 | `/Registry/App/Add` |
| 编辑 | `/Registry/App/Edit?Id={id}` |
| 详情 | `/Registry/App/Detail?id={id}` |
| Lov 搜索 | `/Registry/App/AppSearch?projectId={projectId}&category={category}&key={key}` |
| 批量告警 | `/Registry/App/SetAlarm?enable={true\|false}`（POST，带选中 keys） |

视图目录无 `Index.cshtml` / `Edit.cshtml`，列表与表单沿用 Cube 默认视图；自定义片段仅 `_List_Search.cshtml`、`_List_Toolbar_Batch.cshtml`（`Stardust.Web/Areas/Registry/Views/App/`）。

### 谁链进来

| 来源 | 页签/文案 | URL |
|------|-----------|-----|
| 项目导航 | 应用 | `/Registry/App?projectId={projectId}`（`_Project_Nav.cshtml:20`） |
| 应用历史列表 | 应用名列 | `/Registry/App?Id={AppId}`（`AppHistoryController.cs:30-31`） |
| 应用导航 | 当前应用名（编辑） | `/Registry/App/Edit?Id={appId}`（`_App_Nav.cshtml:44`；在其它带 `appId` 的注册/配置/发布/监控页出现） |
| 应用导航 | 路径为 `/Registry/App` 且 query 带 `Id` 时解析 `appId` | `_App_Nav.cshtml:14-16` |

`_Node_Nav.cshtml` 无指向 `/Registry/App` 的链接（节点侧仅有「应用在线」「应用发布」，`_Node_Nav.cshtml:28-29`）。

### 本页链出去

| 入口 | 目标 |
|------|------|
| 列「项目」（ProjectName） | `/Platform/GalaxyProject?projectId={ProjectId}`，`_frame`（`AppController.cs:26-28`） |
| 列「名称」（Name） | `/Registry/App/Detail?id={Id}`，新窗口（`AppController.cs:31-33`） |
| 列「应用日志」（AppLog） | `/Registry/AppLog?appId={Id}`（`AppController.cs:36-38`） |
| 列「审计日志」（Log） | `/Admin/Log?category=应用系统&linkId={Id}`，`_frame`（`AppController.cs:41-44`） |
| 编辑/详情页顶栏 `_App_Nav` | 实例、历史、命令、性能、注册中心、服务消费、配置中心、发布中心、监控中心等（`_App_Nav.cshtml:45-86`） |

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| A01 | 打开应用列表 | 侧栏 `[Menu(99)]` | GET `/Registry/App` | 分页 `PageSetting` | 渲染 Cube 默认列表 + 自定义搜索/批量工具栏 | 未在源码确认权限粒度 |
| A02 | 按项目看应用 | 项目导航「应用」 | GET `/Registry/App?projectId=` | `projectId` | `Search` 传入 `App.Search` 过滤项目（`AppController.cs:72-79`） | `projectId` 无效时等价于不过滤项目（`应用系统.Biz.cs:259` 中 `projectId >= 0`） |
| A03 | 从历史定位单应用 | AppHistory 应用名列 | GET `/Registry/App?Id=` | `Id` | 仅返回该 Id 对应一条（`AppController.cs:65-69`） | Id 无效时返回空列表 |
| A04 | 条件查询列表 | 搜索区 + 查询按钮 | GET `/Registry/App` | 见 §4 搜索控件；`Search` 另读 `projectId`、`Id`、`enable`、`Q`（`AppController.cs:72-79`） | 按 `App.Search(projectId, category, enable, start, end, Q, page)` 分页（`应用系统.Biz.cs:255-265`） | 日期、`enable`、`Q` 无 cshtml 控件时依赖 URL 或 Cube 默认行为，见 §4 |
| A05 | 新增应用 | 列表工具栏「添加」 | POST `/Registry/App/Add` | 表单字段（Cube 默认） | 写入 `StarApp`；`App.Valid`：名称必填、空密钥自动生成、`AutoActive` 默认 true、`Period` 默认 60（`应用系统.Biz.cs:45-65`）；`LogOnChange=true` 记变更日志（`AppController.cs:19`） | 名称为空抛错（`应用系统.Biz.cs:51`） |
| A06 | 编辑应用 | 行操作/应用导航应用名 | GET+POST `/Registry/App/Edit?Id=` | `Id` + 表单 | 保存触发 `Valid`；`OnUpdate` 同步该应用下所有 `AppDeploy` 的 Name、Category、ProjectId（`应用系统.Biz.cs:112-157`）；变更日志 | 无 Update 权限时 Cube 授权拦截，未在源码确认文案 |
| A07 | 查看详情 | 名称列链接 | GET `/Registry/App/Detail?id=` | `id` | Cube 默认详情页 | 未在源码确认 |
| A08 | 删除应用 | 列表行删除 | POST `/Registry/App/Delete` | `keys` | Cube 标准删除 | 未在源码确认是否禁用删除 |
| A09 | 批量启用下线告警 | 批量「启用告警」 | POST `/Registry/App/SetAlarm?enable=true` | `keys`（选中行 Id） | 每条 `AlarmOnOffline=true` 并 `Save`（`AppController.cs:108-117`） | 需 Update 权限（`AppController.cs:107`）；未选行时按钮 `disabled`（`_List_Toolbar_Batch.cshtml:8-9`） |
| A10 | 批量禁用下线告警 | 批量「禁用告警」 | POST `/Registry/App/SetAlarm?enable=false` | `keys` | 每条 `AlarmOnOffline=false` 并保存（`AppController.cs:108-117`） | 同 A09（`_List_Toolbar_Batch.cshtml:11-12`） |
| A11 | Lov 远程搜索应用 | 其它表单 Lov 调用 | GET `/Registry/App/AppSearch` | `projectId`、`category`、`key` | JSON：`Id`、`Name`、`DisplayName`、`Category`（`AppController.cs:86-101`）；固定 `enable=true`、无日期（`AppController.cs:93`） | 未在源码确认调用方 |
| A12 | 编辑/详情页应用顶栏 | 进入 Edit/Detail 且 `Id>0` | MVC 过滤器 | `Id` | `PageSetting.NavView=_App_Nav`，`EnableNavbar=false`（`AppController.cs:48-57`） | 列表页 `Id` 无效时不挂载 |

## 4. 列表

### 搜索控件（以 cshtml 为准）

| 控件 | 字段名 | 证据 |
|------|--------|------|
| 类别下拉（含「全部」） | `category` | `_List_Search.cshtml:12-13` |
| 日期范围（Partial `_DateRange`） | 未在源码确认具体 input 名；后端使用 `dtStart`、`dtEnd` | `_List_Search.cshtml:16`；`AppController.cs:76-77` |

仓库内未找到 `_DateRange.cshtml`，日期控件标签与格式**未在源码确认**。

以下参数在 `Search` 中使用，但**本页 `_List_Search.cshtml` 未画出对应控件**：`enable`、`Q`（关键字）、`projectId`（通常由入口 URL 带入）、`Id`（单条过滤）。

### 列

静态构造移除列表字段：`ProjectId`、`Secret`、`WebHook`、`AllowControlNodes`、`Remark`，以及创建/更新元数据列（`AppController.cs:21-23`）。其余实体字段按 Cube 默认列表顺序展示；扩展列与链接如下（显示名以实体 `[DisplayName]` 或控制器设置为准）：

| 列/显示名 | 字段或虚拟列 | 行为 |
|-----------|--------------|------|
| 编号 | Id | 默认 |
| 项目 | ProjectName | 链 `/Platform/GalaxyProject?projectId={ProjectId}`（`AppController.cs:26-28`） |
| 名称 | Name | 链 `/Registry/App/Detail?id={Id}` 新窗口（`AppController.cs:31-33`） |
| 显示名 | DisplayName | 默认 |
| 类别 | Category | 默认 |
| 启用 | Enable | 默认 |
| 自动激活 | AutoActive | 默认 |
| 版本 | Version | 默认 |
| 应用日志 | AppLog（锚在 Version 后） | 链 `/Registry/AppLog?appId={Id}`（`AppController.cs:36-38`） |
| 编译时间 | Compile | 默认 |
| 采样周期 | Period | 默认 |
| 单例 | Singleton | 默认 |
| IP白名单 | WhiteIPs | 默认 |
| IP黑名单 | BlackIPs | 默认 |
| 下线告警 | AlarmOnOffline | 默认 |
| 最后登录 | LastLogin | 默认 |
| 最后IP | LastIP | 默认 |
| 重注册模式 | ReRegister | 默认 |
| 审计日志 | Log（锚在 CreateUser 位置，CreateUser 列已移除） | 链 `/Admin/Log?category=应用系统&linkId={Id}`（`AppController.cs:41-44`） |

### 行操作

Cube 默认行操作（编辑、删除等）**未在源码确认**具体按钮文案；本目录无 `_List_Data` 定制。

### 工具栏

| 按钮 | 证据 |
|------|------|
| 启用告警 | `_List_Toolbar_Batch.cshtml:8-9` |
| 禁用告警 | `_List_Toolbar_Batch.cshtml:11-12` |

批量按钮仅在 `PageSetting.EnableSelect` 为 true 时渲染（`_List_Toolbar_Batch.cshtml:6-7`）。Cube 默认「添加」等工具栏**未在源码确认**。

### 图表

无。

## 5. 表单与副作用

无 `_Form_*.cshtml` 定制，新增/编辑为 Cube 默认表单（实体全字段，列表隐藏的字段仍在表单中，除非 Cube 按类型隐藏）。

| 副作用 | 说明 | 证据 |
|--------|------|------|
| 密钥 | 保存时若 `Secret` 为空则自动生成 16 位随机串 | `应用系统.Biz.cs:53-54` |
| 新建默认 | 新建且未改 `AutoActive` 时设为 `true`；`Period` 为 0 时设为 60 | `应用系统.Biz.cs:56-57` |
| 编译时间 | 有 `Version` 且 `Compile` 无效时尝试从程序集解析编译时间 | `应用系统.Biz.cs:59-63` |
| 部署同步 | 更新应用后，对该 `AppId` 下每个 `AppDeploy` 同步 Name、Category、ProjectId | `应用系统.Biz.cs:112-157` |
| 审计 | 控制器 `LogOnChange = true` | `AppController.cs:19` |
| 名称 | 必填 | `应用系统.Biz.cs:51` |

## 6. 接口一览

| 类型 | 动词 | 路径 | 权限 | 返回 |
|------|------|------|------|------|
| 标准 CRUD | GET/POST | `/Registry/App`、`/Add`、`/Edit`、`/Detail`、`/Delete` 等 | Cube `[EntityAuthorize]` 默认 | 页面或 JSON |
| AppSearch | GET | `/Registry/App/AppSearch` | 未在源码确认；WebApi 带 `[LovList]`（`Stardust.WebApi/.../AppController.cs:73`） | JSON 数组 |
| SetAlarm | POST | `/Registry/App/SetAlarm` | `[EntityAuthorize(PermissionFlags.Update)]`（`AppController.cs:107`） | `JsonRefresh("操作成功！")` |

## 7. WebApi 差异

| 项 | MVC | WebApi |
|----|-----|--------|
| AppSearch | 无 `[LovList]`（`AppController.cs:86`） | `[LovList]`（`Stardust.WebApi/Areas/Registry/Controllers/AppController.cs:73`） |
| SetAlarm | 有（`AppController.cs:108-120`） | 有（`Stardust.WebApi/.../AppController.cs:96-108`） |
| Search 重写 | 有 | 有（逻辑一致） |
| ListFields 链接 | 有 | 有（静态块一致） |
| OnActionExecuting / `_App_Nav` | `Id>0` 时挂载（`AppController.cs:48-57`） | **无**对应代码（WebApi 文件至 110 行） |

**自定义 Action**：`AppSearch`、`SetAlarm` 在 WebApi 均有对应；**缺失的 HTTP Action：无**。

**行为差异（非 Action）**：WebApi 不提供 MVC 编辑/详情页的 `_App_Nav` 与 `EnableNavbar=false` 设置。

### 2026-11-04 WebApi 补齐记录

- 对照结论：`AppSearch`、`SetAlarm`、`Search` 重写、ListFields 静态块在 WebApi 均与 MVC 一致，本轮无代码改动。
- `OnActionExecuting`（`Id>0` → `NavView=_App_Nav` + `EnableNavbar=false`，MVC `AppController.cs:49-59`）：**不补**——`_App_Nav` 导航 Partial 属视图横切，SPA 自建应用顶栏；WebApi 基类 `WebEntityCompat.ApplyNav` 已按 `appId` 等参数等价关闭默认 Navbar。
- 本轮新增/修改 Action 路由：无。

## 8. 新前端必须保留

- [ ] 侧栏「应用系统」列表入口（`[Menu(99)]`）
- [ ] 列表：类别搜索 + 日期范围搜索（字段名与 `_DateRange` 行为需对照运行态或补读 Cube 视图）
- [ ] 列表：项目上下文 `projectId`、单条 `Id` 过滤
- [ ] 列表列：项目、名称、应用日志、审计日志链接目标与打开方式（`_frame` / 新窗口）
- [ ] 列表列全集（§4）与隐藏敏感列（Secret、WebHook 等不在列表）
- [ ] 标准新增/编辑/详情/删除
- [ ] 保存规则：名称必填、密钥自动生成、AutoActive/Period 默认、编译时间推导
- [ ] 更新后同步 AppDeploy 的 Name、Category、ProjectId
- [ ] 变更审计（LogOnChange）
- [ ] 批量启用/禁用下线告警（需勾选行 + Update 权限）
- [ ] Lov：`AppSearch` 返回字段与固定 `enable=true` 语义
- [ ] 编辑/详情上下文：应用顶栏（等价 `_App_Nav`）及从 `/Registry/App?Id=` 解析 appId
- [ ] 项目导航「应用」、AppHistory 应用名链入列表

## 9. 证据

- `Stardust.Web/Areas/Registry/Controllers/AppController.cs`
- `Stardust.WebApi/Areas/Registry/Controllers/AppController.cs`
- `Stardust.Web/Areas/Registry/Views/App/_List_Search.cshtml`
- `Stardust.Web/Areas/Registry/Views/App/_List_Toolbar_Batch.cshtml`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Stardust.Web/Areas/Registry/RegistryArea.cs`
- `Stardust.Web/Areas/Registry/Controllers/AppHistoryController.cs`（链入）
- `Stardust.Data/Entity/应用系统.cs`
- `Stardust.Data/Entity/应用系统.Biz.cs`
