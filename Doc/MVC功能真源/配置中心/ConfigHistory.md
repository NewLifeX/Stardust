# 配置历史（Configs/ConfigHistory）

> 块：配置中心
> MVC：`Stardust.Web/Areas/Configs/Controllers/ConfigHistoryController.cs`
> WebApi：`Stardust.WebApi/Areas/Configs/Controllers/ConfigHistoryController.cs`
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(0, false)]`（`Stardust.Web/Areas/Configs/Controllers/ConfigHistoryController.cs:10`），**不进**系统菜单；所属区域显示名为「配置中心」（`Stardust.Web/Areas/Configs/ConfigsArea.cs:8`）。类注释：记录配置的变更历史，支持版本追溯和回滚检查（`:8-9`）。

本页以只读审计视角展示某条应用配置（AppConfig）的操作流水（发布、回滚、配置数据增删改等写入的历史行），支持按类别、成功状态、时间与关键字筛选。应用顶栏导航**没有**单独「配置历史」页签（见 `Doc/MVC功能真源/README.md`），主要从应用配置列表的「历史」链入。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Configs/ConfigHistory` | Cube 标准 Index |
| 列表（按配置） | `/Configs/ConfigHistory?configId={configId}` | `AppConfigController.cs:51-56`；`Search` 读 `configId`（`ConfigHistoryController.cs:33-40`） |
| 编辑 | `/Configs/ConfigHistory/Edit?Id={Id}` | Cube 标准 Edit |
| 新增 | `/Configs/ConfigHistory/Add` | Cube 标准 Add |
| 详情 | `/Configs/ConfigHistory/Detail?Id={Id}` | Cube 标准 Detail |

无独立 `Index.cshtml`；视图目录仅含 `_List_Search.cshtml`，列表沿用 Cube 默认列表。

### 谁链进来

| 来源 | 页签/文案 | URL |
|------|-----------|-----|
| 应用配置列表 | 列「历史」 | `/Configs/ConfigHistory?configId={Id}`，`_frame` | `Stardust.Web/Areas/Configs/Controllers/AppConfigController.cs:51-56` |
| 应用导航 `_App_Nav.cshtml` | — | **无**指向本页的页签链接；仅当 URL 路径为 `/Configs/ConfigHistory` 时用 Query 的 `configId` 反查 `appId` 以渲染其它页签上下文（`:18-22`） |
| 节点导航 `_Node_Nav.cshtml` | — | 未链到本页（全文无 `ConfigHistory`） |
| 项目导航 `_Project_Nav.cshtml` | — | 未链到本页（全文无 `ConfigHistory`） |

带 `configId`（或经 `WebEntityController` 解析出的 `appId`）时，列表会隐藏 `ConfigName` 列（`Stardust.Web/Areas/WebEntityController.cs:57-58`），并可能显示 `_App_Nav`（`:17-25`）。

### 本页链出去

| 列/控件 | 目标 | 依据 |
|---------|------|------|
| 「追踪」列（`TraceId` 非空时显示） | 星尘 Web 调用链地址（`CubeSetting.Current.StarWeb` + `trace?id={TraceId}` 或模板替换） | `ListFields.TraceUrl()`（`ConfigHistoryController.cs:25`）；解析逻辑 `Cube/NewLife.CubeNC/Extensions/StarHelper.cs:44-69` |
| 标准行操作「编辑/查看/删除」 | `/Configs/ConfigHistory/Edit`、`Detail`、`Delete` | Cube 默认 `_List_Data_Action`；本控制器未改 `PageSetting.IsReadOnly` |

本页列表**未**配置链回 `AppConfig` 或其它配置页的列链接（对比 `AppHistoryController` 对 `AppName`/`Action` 的 Url 定制，本控制器无对应代码）。

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| F01 | 打开配置历史列表 | 应用配置「历史」列、直接访问 Index | GET `/Configs/ConfigHistory` | 可选 Query：`configId`、`appId`（用于导航上下文） | 渲染 Cube 默认列表 + 自定义搜索区 | 未在源码确认权限 |
| F02 | 按操作类别筛选 | 搜索「类别」下拉 | GET `/Configs/ConfigHistory`（表单提交） | `action`（含「全部」） | `Search` → `ConfigHistory.Search(..., action, ...)` | `Stardust.Web/Areas/Configs/Views/ConfigHistory/_List_Search.cshtml:14-16`；`ConfigHistoryController.cs:34-40` |
| F03 | 按成功/失败筛选 | 搜索「状态」下拉 | GET `/Configs/ConfigHistory` | `success`：`1` 成功 / `0` 失败 / 空为全部 | 同上 | `_List_Search.cshtml:18-20`；`配置历史.Biz.cs:85` |
| F04 | 按创建时间范围筛选 | 搜索区 `@await Html.PartialAsync("_DateRange")` | GET `/Configs/ConfigHistory` | `dtStart`、`dtEnd` | `Search` 传入 start/end | `_List_Search.cshtml:22`；`ConfigHistoryController.cs:37-38`；`_DateRange` 控件定义见 `Cube/NewLife.CubeNC/Views/Shared/_DateRange.cshtml:28-43` |
| F05 | 关键字搜索 | 工具栏关键字框（Cube 共享 `_List_Toolbar_Search`） | GET `/Configs/ConfigHistory` | `q`（提交）；控制器读 `p["Q"]` | 匹配 `Remark` 或 `CreateIP` 包含关键字 | `Cube/NewLife.CubeNC/Views/Shared/_List_Toolbar_Search.cshtml:6-8`；`ConfigHistoryController.cs:40`；`配置历史.Biz.cs:87`；是否显示关键字框取决于 `PageSetting.EnableKey`，本控制器未设置，**未在源码确认** |
| F06 | 仅看某一应用配置的历史 | 从 AppConfig 带 `configId` 进入 | GET `/Configs/ConfigHistory?configId={id}` | `configId` | `configId >= 0` 时过滤 `ConfigId`；列表隐藏 `ConfigName` | `配置历史.Biz.cs:83-84`；`WebEntityController.cs:57-58` |
| F07 | 打开调用链追踪 | 列表「追踪」链接 | GET 外链（星尘 StarWeb） | `TraceId` | 新窗口打开 APM 追踪页 | `TraceId` 为空时单元格隐藏（`StarHelper.cs:56-57`）；`StarWeb` 未配置时 Url **未在源码确认** |
| F08 | 标准 Cube CRUD | 列表工具栏/行操作（若权限与 PageSetting 允许） | GET/POST `/Configs/ConfigHistory/Add`、`Edit`、`Delete`、`Detail` 及 Cube 分页 API | 实体字段 | 走 `ConfigsEntityController` / `WebEntityController` 默认；保存时实体 `Valid` 要求 `Action` 非空、可自动填 `TraceId` | 本控制器无 `OnInsert`/`OnUpdate`/`OnDelete` 重写；`配置历史.Biz.cs:33-44`；业务侧历史多由 `ConfigHistory.Add` 写入（`配置历史.Biz.cs:110-124`），手工 Add 是否常用 **未在源码确认** |

## 4. 列表

### 搜索控件（以本页 cshtml + 列表工具栏共享片段为准）

| 控件 | 参数名 | 文件:行号 |
|------|--------|-----------|
| 类别下拉（选项来自 `ConfigHistory.FindAllActions()`，含「全部」） | `action` | `Stardust.Web/Areas/Configs/Views/ConfigHistory/_List_Search.cshtml:14-16` |
| 状态下拉（成功/失败，含「全部」） | `success` | `_List_Search.cshtml:18-20` |
| 日期范围 | `dtStart`、`dtEnd` | `_List_Search.cshtml:22` |
| 关键字 | `q` | `Cube/NewLife.CubeNC/Views/Shared/_List_Toolbar_Search.cshtml:6-8`（经 `_List_Toolbar.cshtml:45-46` 引入） |

`Search` 另读 Query/表单中的 `configId`、`Q`（`ConfigHistoryController.cs:33-40`），其中 **`configId` 无搜索区控件**，由 URL 带入（如 AppConfig「历史」链）。

### 列与行操作

静态构造（`ConfigHistoryController.cs:14-26`）：

| 项 | 说明 | 依据 |
|----|------|------|
| `AddDataField("Remark", null, "TraceId")` | 将「内容」列插入到 `TraceId` 列之后 | `:17`；`FieldCollection.AddDataField` 语义 `Cube/NewLife.CubeNC/ViewModels/FieldCollection.cs:379-385` |
| `ListFields.TraceUrl()` | 配置 `TraceId` 列为「追踪」外链，非空才显示 | `:25`；`StarHelper.cs:44-58` |
| 注释掉的 TraceId 自定义 Url | 未启用 | `ConfigHistoryController.cs:19-24` |

**未**调用 `RemoveCreateField` / `RemoveField`，实体字段默认参与列表（顺序以 Cube 元数据生成为准，**未在源码确认**精确列序）。字段显示名见实体：

| 字段 | 列表 DisplayName | 备注 |
|------|------------------|------|
| `Id` | 编号 | `Stardust.Data/Configs/配置历史.cs:27-30` |
| `ConfigId` | 应用 | `:35-38` |
| `ConfigName` | 应用（映射） | `:146-147`；`configId>0` 时移除列 `WebEntityController.cs:57-58` |
| `Action` | 操作 | `配置历史.cs:43-46` |
| `Success` | 成功 | `:51-54` |
| `Remark` | 内容 | `:59-62` |
| `TraceId` | 追踪（TraceUrl 表头文案为「追踪」） | `:68-71`；`StarHelper.cs:49-50` |
| `CreateUserID` | 创建者 | `配置历史.cs:77-80` |
| `CreateTime` | 创建时间 | `:86-89` |
| `CreateIP` | 创建地址 | `:95-98` |

标准行操作：编辑、查看、删除（权限满足时），由 Cube 默认列表提供（`Cube/NewLife.CubeNC/Views/Shared/_List_Data_Action.cshtml:10-40`）；本控制器未禁用。

### 工具栏

无 `_List_Toolbar_Custom.cshtml`；除 Cube 默认「新增」（若 `EnableAdd` 且非只读且有 Insert 权限）与 F05 搜索按钮外，**无**本页自定义工具栏按钮。

### 图表

无。

## 5. 表单与副作用

| 项 | 说明 | 依据 |
|----|------|------|
| 实体 `Valid` | `Action` 不能为空；脏数据时若 `TraceId` 为空则取 `DefaultSpan.Current?.TraceId` | `Stardust.Data/Configs/配置历史.Biz.cs:33-44` |
| 业务写入 | 发布/回滚/配置数据 CRUD 等由其它模块调用 `ConfigHistory.Add(...)` 插入历史 | `配置历史.Biz.cs:110-124`；`Stardust.Data/Configs/应用配置.Biz.cs:271`；`Stardust.Data/Configs/配置数据.Biz.cs:92-110` |

无独立 `_Form_*.cshtml`；无控制器层加密、隐藏字段或保存连带写其它表的逻辑。无特殊副作用（相对标准 Cube 表单）之外，即上述实体校验与外部 `Add` 写入。

## 6. 接口一览

| 类型 | 动词 | 路径 | 权限 | 返回 |
|------|------|------|------|------|
| 标准 CRUD + 分页列表 | GET/POST | `/Configs/ConfigHistory`、`/Add`、`/Edit`、`/Delete`、`/Detail` 及 Cube `GetPage` 等 | Cube 实体默认 | `Search` 重写（`ConfigHistoryController.cs:31-41`）；其余走 `ConfigsEntityController` 默认 |

MVC 控制器**无**对外公开的自定义 Action（无 `Publish`/`Diff`/`Rollback` 等 public 方法）。

## 7. WebApi 差异

| 对比项 | 说明 |
|--------|------|
| `Search` | 与 MVC 一致（`Stardust.WebApi/Areas/Configs/Controllers/ConfigHistoryController.cs:36-46`） |
| 列表 `TraceUrl` | MVC 调用 `ListFields.TraceUrl()`（`ConfigHistoryController.cs:25`）；WebApi 静态构造中**未**调用，注释说明 API 版无 `StarUrlExtend`（WebApi 文件 `:29-30`） |
| WebApi 独有 | `Diff`：GET/POST `/Configs/ConfigHistory/Diff?id={id}`，返回本条与上一 Publish 历史的 JSON 差异（`:51-73`） |
| WebApi 独有 | `Rollback`：`/Configs/ConfigHistory/Rollback?id={id}`，仅 `Action=Publish` 可回滚并重发布（`:77-99`） |
| WebApi 缺失 | **无**（相对 MVC，MVC 无额外 public 自定义 Action；TraceUrl 为列表元数据差异，见上） |


### 2026-11-04 WebApi 补齐记录（be-config）

逐 Action 对照 MVC 与 WebApi 同名控制器（差距矩阵 `.temp/gap/config.md` §4）：`Search`（configId/action/success/dtStart/dtEnd/Q）与 MVC 一致。`ListFields.TraceUrl()` 追踪外链为纯视图横切（红线③），WebApi 以 `WebApiCompatExtensions.TraceUrl` 降级（仅取字段，不生成 Url），新前端自建 `/trace?id=` 链，不补。`Diff`（`GET|POST /api/Configs/ConfigHistory/Diff?id=`）与 `Rollback`（`/api/Configs/ConfigHistory/Rollback?id=`）为 WebApi 独有增强，保留。本次**无代码改动**。

## 8. 新前端必须保留

- [ ] 路由：配置历史列表（对应 `[Menu(0, false)]` 隐藏菜单页）
- [ ] 入口：AppConfig 列表「历史」→ `configId` 过滤
- [ ] 搜索：类别（`action`）、状态（`success`）、日期范围（`dtStart`/`dtEnd`）、关键字（`Remark`/`CreateIP`）
- [ ] URL：`configId` 过滤；带应用上下文时隐藏「应用名」列、展示应用顶栏（与 `WebEntityController` 一致）
- [ ] 列表列：编号、应用/ConfigId、操作、成功、内容、追踪（有 TraceId 时链 StarWeb）、创建者、创建时间、创建地址
- [ ] 追踪列：空 TraceId 不展示；外链 StarWeb 规则与 MVC `TraceUrl` 一致
- [ ] 标准 CRUD 与实体 `Valid`（Action 必填、TraceId 自动）若仍暴露给管理员
- [ ] 不在应用/项目/节点顶栏增加菜单项（与 MVC 导航一致）

WebApi 已有 `Diff`/`Rollback` 时，新前端若要做版本对比与回滚，应对接 WebApi 而非 MVC（MVC 控制器未实现）。

## 9. 证据

- `Stardust.Web/Areas/Configs/Controllers/ConfigHistoryController.cs`
- `Stardust.Web/Areas/Configs/Views/ConfigHistory/_List_Search.cshtml`
- `Stardust.Web/Areas/Configs/Controllers/AppConfigController.cs`
- `Stardust.Web/Areas/WebEntityController.cs`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Stardust.Web/Areas/Configs/ConfigsArea.cs`
- `Stardust.Data/Configs/配置历史.cs`
- `Stardust.Data/Configs/配置历史.Biz.cs`
- `Stardust.Data/Configs/Model.xml`（ConfigHistory 表）
- `Stardust.WebApi/Areas/Configs/Controllers/ConfigHistoryController.cs`
- `Cube/NewLife.CubeNC/Extensions/StarHelper.cs`
- `Cube/NewLife.CubeNC/Views/Shared/_DateRange.cshtml`
- `Cube/NewLife.CubeNC/Views/Shared/_List_Toolbar_Search.cshtml`
- `Cube/NewLife.CubeNC/Views/Shared/_List_Toolbar.cshtml`
- `Cube/NewLife.CubeNC/Views/Shared/_List_Data_Action.cshtml`
