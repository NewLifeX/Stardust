# 应用服务（Registry/AppService）

> 块：应用注册  
> MVC：`Stardust.Web/Areas/Registry/Controllers/AppServiceController.cs`  
> WebApi：`Stardust.WebApi/Areas/Registry/Controllers/AppServiceController.cs`  
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

`[Menu(0, false)]`（`Stardust.Web/Areas/Registry/Controllers/AppServiceController.cs:12`）：不进 Cube 侧栏菜单，主要从应用页签或其它注册页链接进入。

管理应用实例在注册中心**发布的服务实例**（客户端地址、节点、启用状态、健康与地址信息等），用于查看「谁在提供哪个服务、跑在哪台节点/哪个 Client 上」。数据主要由运行时注册写入；MVC 列表侧关闭「新增」（见 Search 钩子）。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Registry/AppService` | 标准 `EntityController` Index；控制器无自定义 Action |
| 列表（按应用） | `/Registry/AppService?appId={appId}` | `Stardust.Web/Views/Shared/_App_Nav.cshtml:49` |
| 列表（按服务） | `/Registry/AppService?serviceId={serviceId}` | `Stardust.Web/Areas/Registry/Controllers/ServiceController.cs:28` |
| 列表（按应用+客户端） | `/Registry/AppService?appId={AppId}&client={Client}` | `Stardust.Web/Areas/Registry/Controllers/AppServiceController.cs:34` |
| 编辑 | `/Registry/AppService/Edit?Id={Id}` | 未在源码确认（无独立视图；沿用 Cube 标准编辑路由） |

Query 在 `Search` 中参与过滤的还有 `enable`、`Q`（`Stardust.Web/Areas/Registry/Controllers/AppServiceController.cs:46-50`），是否对应页面上可见控件见第 4 节。

### 谁链进来

| 来源 | 文案 | URL | 文件:行号 |
|------|------|-----|-----------|
| 应用页签 | 注册中心 | `/Registry/AppService?appId=` + appId | `Stardust.Web/Views/Shared/_App_Nav.cshtml:49` |
| 服务列表链接列 | `{Providers}`（显示名为实体字段 Providers） | `/Registry/AppService?serviceId={Id}` | `Stardust.Web/Areas/Registry/Controllers/ServiceController.cs:26-28` |
| 本列表链接列 | `{Client}` | `/Registry/AppService?appId={AppId}&client={Client}` | `Stardust.Web/Areas/Registry/Controllers/AppServiceController.cs:33-34` |

`_Node_Nav.cshtml`、`_Project_Nav.cshtml` **未**直接链接本页（`Stardust.Web/Views/Shared/_Node_Nav.cshtml` 全文；`Stardust.Web/Views/Shared/_Project_Nav.cshtml` 全文）。若请求带 `nodeId` / `projectId`，基类仍会切换导航视图（见功能 APP-SVC-03、APP-SVC-04）。

### 本页链出去

| 列/位置 | 文案 | 目标 | 文件:行号 |
|---------|------|------|-----------|
| 服务名 | `{ServiceName}` | `/Registry/Service?name={ServiceName}`，新窗口 `_blank` | `Stardust.Web/Areas/Registry/Controllers/AppServiceController.cs:20-23` |
| 节点 | 表头「节点」，`{NodeName}` | `/Nodes/Node?Id={NodeId}`，新窗口 `_blank` | `Stardust.Web/Areas/Registry/Controllers/AppServiceController.cs:26-30` |
| 客户端 | `{Client}` | 本控制器列表（见上表） | `Stardust.Web/Areas/Registry/Controllers/AppServiceController.cs:33-34` |

同应用上下文下，页签「服务消费」指向 `/Registry/AppConsume?appId=`（`Stardust.Web/Views/Shared/_App_Nav.cshtml:50`），与本页并列，非本页内链。

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| APP-SVC-01 | 打开应用服务列表 | 直接 URL、应用页签「注册中心」、服务列表 Providers 列、本页 Client 列 | GET `/Registry/AppService`（及 Index 分页） | Query：`appId`、`serviceId`、`client`、`enable`、`Q` 等经 `Pager` 传入 `Search`（`AppServiceController.cs:46-50`） | 渲染 Cube 标准列表；数据来自 `AppService.Search(...)`（`AppServiceController.cs:51`） | 未在源码确认（权限与 Cube 默认鉴权） |
| APP-SVC-02 | 在应用上下文下切换页签 | `appId>0` 的任意同上下文请求 | 同上 | `appId` | `WebEntityController` 设置 `NavView=_App_Nav`、关闭默认 Navbar（`Stardust.Web/Areas/WebEntityController.cs:15-22`）；页签含「注册中心」链到本页（`_App_Nav.cshtml:49`） | `appId` 无效时页签不出现（`_App_Nav.cshtml:89` 仅 `appId>0` 渲染） |
| APP-SVC-03 | 在项目上下文下看列表 | 带 `projectId` 的请求 | GET `/Registry/AppService` | `projectId` | 显示 `_Project_Nav`（`WebEntityController.cs:25-29`）；列表去掉 `ProjectName` 列（`WebEntityController.cs:49-50`） | 未在源码确认 |
| APP-SVC-04 | 在节点上下文下看列表 | 带 `nodeId` 的请求 | GET `/Registry/AppService` | `nodeId` | 显示 `_Node_Nav`（`WebEntityController.cs:32-36`）；列表去掉 `NodeName` 列（`WebEntityController.cs:58-59`） | 未在源码确认 |
| APP-SVC-05 | 分页/排序浏览 | 列表内分页控件 | GET `/Registry/AppService`（Cube 分页参数） | `appId`、`serviceId`、`client`、`enable`、`Q` + 分页排序 | `AppService.Search` 过滤：`appId>=0` 按应用；`serviceId>0` 按服务；`client` 非空精确匹配；`enable` 可空按启用；`Q` 非空匹配服务名/客户端/地址/标签（`Stardust.Data/Entity/应用服务.Biz.cs:137-150`） | 未在源码确认 |
| APP-SVC-06 | 列表上不可用「新增」 | 打开列表（MVC） | GET `/Registry/AppService` | — | MVC 在 `Search` 内设 `PageSetting.EnableAdd = false`（`AppServiceController.cs:43`） | WebApi 同名控制器 **未**设置（`Stardust.WebApi/Areas/Registry/Controllers/AppServiceController.cs:41-50`） |
| APP-SVC-07 | 点击服务名 | 列表列 | GET（链接） | `name={ServiceName}` | 打开服务信息页新窗口 | 服务不存在时未在源码确认 |
| APP-SVC-08 | 点击节点名 | 列表列 | GET（链接） | `Id={NodeId}` | 打开节点页新窗口 | 未在源码确认 |
| APP-SVC-09 | 点击客户端 | 列表列 | GET `/Registry/AppService` | `appId`、`client` | 同页列表按应用+客户端过滤（`Search` + `应用服务.Biz.cs:143`） | 未在源码确认 |
| APP-SVC-10 | 标准查看/编辑/删除 | Cube 行操作与表单（无控制器级 `OnInsert`/`OnUpdate`/`Valid` 重写） | GET/POST 标准 `EntityController` 路由（路径未在 MVC 视图目录显式定义） | 实体字段 | 读写 `AppService` 表；保存走实体 `Valid`（见第 5 节） | 列表禁用新增（APP-SVC-06）；删除/编辑是否展示未在 cshtml 确认 |
| APP-SVC-11 | 导出/分享等 Cube 列表附带能力 | 未在控制器禁用 | 未在源码确认 | 未在源码确认 | 未在源码确认 | 未在源码确认 |

## 4. 列表

**独立视图**：`Stardust.Web/Areas/Registry/Views/AppService/` 下**无任何** `.cshtml`，列表与搜索 UI 沿用 Cube 默认 Razor（包内视图，本仓库未包含）。

### 搜索控件

无 `_List_Search.cshtml` 等自定义片段；**页面上可见的搜索控件未在源码确认**。  
下列 Query 仅在后端 `Search` / 链入 URL 中使用，**不能**当作已画出的搜索框：`appId`（`AppServiceController.cs:46`）、`serviceId`（`:48`）、`client`（`:47`）、`enable`（`:49`）、关键字 `Q`（`:50`）。

### 列

- 列表**不显示** `ServiceId`（`AppServiceController.cs:17`）。
- 带 `appId>0` 时额外去掉 `ProjectName`、`AppName`、`Category`（`Stardust.Web/Areas/WebEntityController.cs:46-47`）。
- 带 `projectId>0` 时去掉 `ProjectName`（`:49-50`）。
- 带 `nodeId>0` 时去掉 `NodeName`（`:58-59`）。
- 下列三列在静态构造中配置了链接（见第 2 节）：`ServiceName`、`NodeName`（表头「节点」）、`Client`（`AppServiceController.cs:19-35`）。
- **完整列顺序与其余列名**未在 MVC 视图或控制器中枚举，**未在源码确认**（依赖 Cube 默认 `ListFields` 与实体元数据）。

### 行操作

未在源码确认（无 `_List_Data_Action.cshtml` 等；控制器未改 `ListFields` 行操作配置）。

### 工具栏

MVC 列表加载时关闭「新增」（APP-SVC-06）。其余批量按钮、自定义工具栏：**未在源码确认**（无 `_List_Toolbar_*.cshtml`）。

### 图表

无。

## 5. 表单与副作用

控制器无表单重写。实体层：

- 保存前 `Valid` 对 `Address`、`OriginAddress`、`CheckResult`、`ExternalAddress` 做超长截断（`Stardust.Data/Entity/应用服务.Biz.cs:32-39`）。
- 元数据拦截器：`TimeInterceptor`、`IPInterceptor`（`应用服务.Biz.cs:26-28`），写入时间/IP 类字段（具体字段未在本控制器展开）。

无加密、无自动创建关联对象的控制器逻辑。隐藏字段/只读：未在源码确认（无 `_Form_*.cshtml`）。

## 6. 接口一览

| 类型 | 说明 |
|------|------|
| 自定义 Action | **无**（控制器未声明 public 非继承 Action） |
| `Search` 钩子 | 列表/导出等共用；MVC 额外 `EnableAdd=false`（`AppServiceController.cs:41-51`） |
| 标准 CRUD | `Index`/`Edit`/`Add`/`Delete` 等由 `RegistryEntityController<AppService>` → `WebEntityController` → Cube `EntityController` 提供；WebApi 同结构（`Stardust.WebApi/Areas/Registry/RegistryArea.cs:19-22`） |

## 7. WebApi 差异

| 项 | MVC | WebApi |
|----|-----|--------|
| `Search` 内 `PageSetting.EnableAdd = false` | 有（`Stardust.Web/.../AppServiceController.cs:43`） | **缺失**（`Stardust.WebApi/.../AppServiceController.cs:41-50` 无此行） |
| `ListFields` 链接列、`Search` 参数与 `AppService.Search` 调用 | 与 WebApi 一致 | 与 MVC 一致 |
| 自定义 Action | 无 | 无 |

WebApi 控制器文件命名空间仍为 `Stardust.Web.Areas.Registry.Controllers`（`Stardust.WebApi/Areas/Registry/Controllers/AppServiceController.cs:8`），与 MVC 源码同构；差异以上表为准。

### 2026-11-04 WebApi 补齐记录

- 已补：`Search` 开头补 `PageSetting.EnableAdd = false`（对齐 MVC `AppServiceController.cs:43`，列表禁新增——汇总 §2.3 点名的已知差异）；该值经 `/api/Registry/AppService/meta` 的 `setting.EnableAdd` 下发，SPA 据此隐藏「新增」。
- 其余（ListFields 链接列、`Search` 参数与 `AppService.Search` 调用）与 MVC 一致，未改动。
- 本轮新增/修改 Action 路由：无新增 Action；仅 `Search(Pager)` 行为对齐。

## 8. 新前端必须保留

- [ ] `[Menu(0,false)]`：不进旧侧栏，保留应用页签「注册中心」及 Service Providers、Client 列等入口。
- [ ] 列表查询：`appId`、`serviceId`、`client`、`enable`、`Q` 与 `AppService.Search` 语义一致（`应用服务.Biz.cs:137-150`）。
- [ ] MVC 列表禁用「新增」（`EnableAdd=false`）；WebApi 应对齐 MVC 行为而非仅复制 WebApi 源码。
- [ ] 列：隐藏 `ServiceId`；`appId`/`projectId`/`nodeId` 上下文下列裁剪（`WebEntityController.cs:44-59`）。
- [ ] 链接列：ServiceName → Service（新窗口）；NodeName → Node（新窗口）；Client → 本列表带 `appId+client`。
- [ ] 保存截断与 Time/IP 拦截器副作用（实体 `Valid`、Meta Interceptors）。
- [ ] 标准 CRUD 字段与只读/隐藏：以运行时 meta/GetPage 为准补齐（MVC 无独立 cshtml 佐证）。

## 9. 证据

- `Stardust.Web/Areas/Registry/Controllers/AppServiceController.cs`
- `Stardust.Web/Areas/Registry/Controllers/ServiceController.cs`（链入 `serviceId`）
- `Stardust.Web/Areas/WebEntityController.cs`
- `Stardust.Web/Areas/Registry/RegistryArea.cs`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Stardust.Data/Entity/应用服务.cs`
- `Stardust.Data/Entity/应用服务.Biz.cs`
- `Stardust.WebApi/Areas/Registry/Controllers/AppServiceController.cs`
- `Stardust.WebApi/Areas/WebEntityController.cs`（`WebEntityCompat.ApplyNav` / `TrimFields`）
- 视图目录已核对：`Stardust.Web/Areas/Registry/Views/AppService/`（空，无 `.cshtml`）
