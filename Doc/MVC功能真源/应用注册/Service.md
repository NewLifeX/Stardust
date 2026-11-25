# 服务信息（Registry/Service）

> 块：应用注册  
> MVC：`Stardust.Web/Areas/Registry/Controllers/ServiceController.cs`  
> WebApi：`Stardust.WebApi/Areas/Registry/Controllers/ServiceController.cs`  
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(40, true, Icon = "fa-table")]`（`Stardust.Web/Areas/Registry/Controllers/ServiceController.cs:11`），进入 Registry 区域侧栏菜单。

页面维护注册中心里的**服务信息**（服务名、显示名、启用/外网/单例/作用域、地址模版、健康监测等），并汇总每个服务下的**提供者数量**与**消费者数量**，可跳转到应用服务、应用消费列表查看绑定关系。服务实体描述见 `Stardust.Data/Entity/服务信息.cs:16-22`。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Registry/Service`、`/Registry/Service/Index` | Cube 标准实体路由；控制器无自定义 Action |
| 新增 | `/Registry/Service/Add` | 标准 Cube CRUD（控制器无重写） |
| 编辑 | `/Registry/Service/Edit?Id={Id}` | 标准 Cube CRUD |
| 带服务名过滤的列表 | `/Registry/Service?name={ServiceName}` | `Search` 读取 `p["name"]`（`ServiceController.cs:46-51`） |

查询串 `projectId`、`appId`、`nodeId` 等：若存在，`WebEntityController` 会切换顶栏导航片段并影响列表列显隐（`Stardust.Web/Areas/WebEntityController.cs:17-39`、`51-52`）；**本控制器 `Search` 未读取 `projectId`**，不会因 `projectId` 过滤数据（`ServiceController.cs:43-51`）。

### 谁链进来

| 来源 | 文案/列 | URL | 文件:行号 |
|------|---------|-----|-----------|
| 侧栏菜单 | 服务信息（菜单序 40，`Icon = "fa-table"`） | `/Registry/Service` | `ServiceController.cs:11` |
| 应用服务列表 | 服务名列 `{ServiceName}` | `/Registry/Service?name={ServiceName}`（`Target = "_blank"`） | `AppServiceController.cs:20-23` |
| 应用消费列表 | 服务名列 `{ServiceName}` | `/Registry/Service?name={ServiceName}`（`Target = "_blank"`） | `AppConsumeController.cs:20-23` |
| 应用顶栏 `_App_Nav.cshtml` | **无**指向 `/Registry/Service` 的页签（「注册中心」进 `/Registry/AppService?appId=`） | — | `_App_Nav.cshtml:49` |
| 节点顶栏 `_Node_Nav.cshtml` | **无** | — | 通读 `_Node_Nav.cshtml:18-30` |
| 项目顶栏 `_Project_Nav.cshtml` | **无**直接链到 Service（「应用」进 `/Registry/App?projectId=`） | — | `_Project_Nav.cshtml:20` |

### 本页链出去

| 列表列/展示 | 目标 URL | 文件:行号 |
|-------------|----------|-----------|
| 提供者（单元格文案 `{Providers}`） | `/Registry/AppService?serviceId={Id}` | `ServiceController.cs:26-28` |
| 消费者（单元格文案 `{Consumers}`） | `/Registry/AppConsume?serviceId={Id}` | `ServiceController.cs:31-33` |

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| F1 | 从菜单打开服务信息列表 | Registry 侧栏菜单 | GET `/Registry/Service`（Index） | 分页/排序 query | 渲染 Cube 默认列表页 | 权限与登录细节未在源码确认 |
| F2 | 列表查询、分页、排序 | 列表页（搜索区/刷新；具体控件见 §4） | GET `/Registry/Service/Index` 或 GET `/Registry/Service` | `name`、`dtStart`、`dtEnd`、`Q` 及分页参数 | 调用 `Service.Search(name, start, end, p["Q"], p)`（`ServiceController.cs:46-51`）；`name` 非空时名称精确匹配；`UpdateTime` 始终落在 `dtStart`–`dtEnd` 区间；`Q` 匹配显示名/类别/备注/创建者/创建 IP/更新者/更新 IP（`Stardust.Data/Entity/服务信息.Biz.cs:111-119`） | 日期解析失败等行为未在源码确认 |
| F3 | 新增、编辑、删除服务 | Cube 默认工具栏与行操作（具体按钮未在 cshtml 确认） | 标准 Add / Edit / Delete | 实体字段 | 标准 Insert/Update/Delete；保存时实体 `Valid` 要求 `Name` 非空（`服务信息.Biz.cs:33-42`） | `Name` 为空抛 `ArgumentNullException`（`服务信息.Biz.cs:39`） |
| F4 | 导出 Excel、导出 Json、分享页 | Search 方法注释提及（`ServiceController.cs:37-38`） | 未在 cshtml 确认 | 同列表查询 | 未在源码确认 | 未在源码确认 |
| F5 | 查看某服务的提供者绑定 | 列表列「提供者」 | GET `/Registry/AppService?serviceId={Id}` | `serviceId` | 进入应用服务列表 | 未在源码确认 |
| F6 | 查看某服务的消费者绑定 | 列表列「消费者」 | GET `/Registry/AppConsume?serviceId={Id}` | `serviceId` | 进入应用消费列表 | 未在源码确认 |
| F7 | 从应用服务/消费页跳转查看单个服务 | 对方列表「服务名」链接 | GET `/Registry/Service?name={ServiceName}` | `name` | 新窗口打开列表并按服务名精确过滤（F2） | 无匹配数据时列表为空（未在源码确认提示文案） |
| F8 | 记录数据变更日志 | 保存/删除等写操作（Cube `LogOnChange`） | 随标准写操作 | — | `LogOnChange = true`（`ServiceController.cs:17`） | 未在源码确认 |

## 4. 列表

**独立视图**：`Stardust.Web/Areas/Registry/Views/Service` 目录下**无**任何 `.cshtml`，列表与搜索区沿用 Cube 默认模板（未在本目录定制）。

### 搜索控件

未在源码确认（视图目录无 `.cshtml`，无法以 cshtml 控件为准）。  
后端列表查询实际使用的请求参数见 F2（`ServiceController.cs:46-51`），**不得**据此推断页面上存在哪些搜索框。

### 列

静态配置从列表元数据移除（`ServiceController.cs:18-23`）：

- 字段：`Secret`、`HealthAddress`（`ServiceController.cs:20`）
- `RemoveCreateField`：`CreateUserID`、`CreateUser`、`CreateUserName`、`CreateTime`、`CreateIP`（`Cube/NewLife.Cube/ViewModels/FieldCollection.cs:344-347`，调用见 `ServiceController.cs:18、21`）
- `RemoveUpdateField`：`UpdateUserID`、`UpdateUser`、`UpdateUserName`、`UpdateTime`、`UpdateIP`（`FieldCollection.cs:353-356`，调用见 `ServiceController.cs:22`）
- `RemoveRemarkField`：`Remark`、`Description`（`FieldCollection.cs:362-365`，调用见 `ServiceController.cs:23`）

链接列（`ServiceController.cs:25-34`）：

| 列字段 | 列头/展示 | 跳转 |
|--------|-----------|------|
| `Providers` | `{Providers}` | `/Registry/AppService?serviceId={Id}` |
| `Consumers` | `{Consumers}` | `/Registry/AppConsume?serviceId={Id}` |

其余列表列来自实体字段，典型包括：`Id`、`ProjectId`、`ProjectName`、`Name`、`DisplayName`、`Category`、`Enable`、`Extranet`、`Singleton`、`UseScope`、`Address`、`HealthCheck`（定义见 `Stardust.Data/Entity/服务信息.cs:26-112`）。  
当请求带 `projectId>0` 时，运行时从列表移除 `ProjectName`（`WebEntityController.cs:51-52`）。  
当请求带 `appId>0` 时，运行时从列表移除 `ProjectName`、`AppName`、`Category`（`WebEntityController.cs:48-49`；`Service` 实体无 `AppName` 字段，移除调用仍存在于基类）。  
**列顺序**未在 Service 控制器中逐字段写死，完整顺序未在源码确认。

### 行操作

未在源码确认（无独立视图；沿用 Cube 默认，通常含编辑、删除）。

### 工具栏

未在源码确认（无独立视图；Cube 默认通常含新增及导出类按钮，本页控制器未改 `PageSetting`）。

### 图表

无（控制器与实体无图表配置）。

## 5. 表单与副作用

| 项 | 行为 | 文件:行号 |
|----|------|-----------|
| 保存校验 | `Name` 不能为空 | `Stardust.Data/Entity/服务信息.Biz.cs:39` |
| 编辑表单默认值 | `CreateInstance(forEdit: true)` 时 `Singleton = true` | `服务信息.Biz.cs:45-51` |
| 审计拦截器 | `UserInterceptor`、`TimeInterceptor`、`IPInterceptor` | `服务信息.Biz.cs:21-23` |
| 列表隐藏 ≠ 表单隐藏 | 列表移除 `HealthAddress`；表单是否仍展示该字段未在 Service 控制器配置，未在 cshtml 确认 | `ServiceController.cs:20` |
| 加密、自动创建关联对象 | 控制器无 `OnInsert`/`OnUpdate`；实体 Biz 无额外写表逻辑 | `ServiceController.cs` 全文；`服务信息.Biz.cs:133-134` |

## 6. 接口一览

| 类型 | 说明 |
|------|------|
| 自定义 Action | **无**（`ServiceController` 仅静态字段配置与 `Search` 重写） |
| 标准 API | Cube/WebApi 实体接口：`GetPage`、`GetFields`、`Get`、`Insert`、`Update`、`Delete` 等；本控制器无额外钩子，行为以基类为准 |
| 列表数据 | GET 列表/Index 走重写 `Search`（`ServiceController.cs:43-51`） |

## 7. WebApi 差异

`Stardust.WebApi/Areas/Registry/Controllers/ServiceController.cs` 与 MVC 同名文件**逐行一致**（含 `[Menu]`、`ListFields`、`Search` 实现）。  
**自定义 Action：无**；**WebApi 相对 MVC 缺失 Action：无**。

### 2026-11-04 WebApi 补齐记录

- 对照结论：WebApi 与 MVC 逐行一致（`[Menu]`、`LogOnChange`、ListFields Remove/链接列、`Search`），本轮无代码改动。
- 本轮新增/修改 Action 路由：无。

## 8. 新前端必须保留

- [ ] Registry 菜单项进入服务信息列表（菜单序 40，`fa-table`）
- [ ] 列表查询：`name`、`dtStart`、`dtEnd`、`Q` 与分页排序（与 `Service.Search` 语义一致）
- [ ] 标准新增、编辑、删除；保存时 `Name` 必填
- [ ] 列表列：隐藏 Secret、HealthAddress 及创建/更新/备注扩展列；保留核心业务列与 Providers、Consumers
- [ ] Providers 列跳转 `/Registry/AppService?serviceId={Id}`
- [ ] Consumers 列跳转 `/Registry/AppConsume?serviceId={Id}`
- [ ] 支持 `/Registry/Service?name={ServiceName}` 精确按服务名打开（含来自 AppService/AppConsume 的新窗口链接）
- [ ] `projectId` / `appId` 请求下隐藏对应列表列（与 `WebEntityController.OnGetFields` 一致）
- [ ] 写操作变更日志（`LogOnChange`）
- [ ] 编辑表单打开时单例默认勾选（`Singleton = true`）
- [ ] 导出 Excel、导出 Json、分享页：MVC 仅在 Search 注释提及，新前端是否保留待产品确认

## 9. 证据

- `Stardust.Web/Areas/Registry/Controllers/ServiceController.cs`
- `Stardust.WebApi/Areas/Registry/Controllers/ServiceController.cs`
- `Stardust.Web/Areas/Registry/RegistryArea.cs`
- `Stardust.Web/Areas/WebEntityController.cs`
- `Stardust.Web/Areas/Registry/Controllers/AppServiceController.cs`
- `Stardust.Web/Areas/Registry/Controllers/AppConsumeController.cs`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Stardust.Data/Entity/服务信息.cs`
- `Stardust.Data/Entity/服务信息.Biz.cs`
- `Cube/NewLife.Cube/ViewModels/FieldCollection.cs`（RemoveCreateField / RemoveUpdateField / RemoveRemarkField）
- `Stardust.Web/Areas/Registry/Views/Service/`（目录存在，0 个 `.cshtml`）
