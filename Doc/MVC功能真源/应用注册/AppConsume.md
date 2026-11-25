# 应用消费（Registry/AppConsume）

> 块：应用注册  
> MVC：`Stardust.Web/Areas/Registry/Controllers/AppConsumeController.cs`  
> WebApi：`Stardust.WebApi/Areas/Registry/Controllers/AppConsumeController.cs`  
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

`[Menu(0, false)]`（`Stardust.Web/Areas/Registry/Controllers/AppConsumeController.cs:12`）：不进左侧主菜单。

记录应用作为消费者、调用注册中心里哪些服务及解析结果，用于查看服务消费关系与拓扑。数据由运行时注册/心跳写入为主；管理端以列表查看、筛选和跳转关联页为主。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 证据 |
|------|----------|------|
| 列表（Index / Cube 默认列表页） | `/Registry/AppConsume` | 标准 `RegistryEntityController` 路由；无自定义 Action |
| 带应用上下文列表 | `/Registry/AppConsume?appId={appId}` | `Stardust.Web/Views/Shared/_App_Nav.cshtml:50` |
| 按服务筛选 | `/Registry/AppConsume?serviceId={serviceId}` | `Stardust.Web/Areas/Registry/Controllers/ServiceController.cs:31-33` |
| 按应用 + 客户端筛选 | `/Registry/AppConsume?appId={AppId}&client={Client}` | `Stardust.Web/Areas/Registry/Controllers/AppConsumeController.cs:33-34` |

编辑/新增/删除走 Cube 标准路径（`Edit?Id=`、`Add` 等），本控制器未声明自定义 Action；具体路径与按钮文案未在源码确认（无本页 cshtml）。

### 谁链进来

| 来源 | 文案 | URL | 证据 |
|------|------|-----|------|
| 应用顶栏 `_App_Nav` | 服务消费 | `/Registry/AppConsume?appId={appId}` | `Stardust.Web/Views/Shared/_App_Nav.cshtml:50` |
| 服务列表列 | Consumers（显示名为 `{Consumers}`） | `/Registry/AppConsume?serviceId={Id}` | `Stardust.Web/Areas/Registry/Controllers/ServiceController.cs:31-33` |
| 节点顶栏 `_Node_Nav` | — | 无链到本页 | 已检索，无 `AppConsume` |
| 项目顶栏 `_Project_Nav` | — | 无链到本页 | 已检索，无 `AppConsume` |

有 `appId>0` 时，`WebEntityController` 会挂 `_App_Nav` 并关闭默认 Navbar（`Stardust.Web/Areas/WebEntityController.cs:15-22`）。

### 本页链出去

| 入口 | 目标 | 证据 |
|------|------|------|
| 列表列「服务名」 | `/Registry/Service?name={ServiceName}`，新窗口 | `Stardust.Web/Areas/Registry/Controllers/AppConsumeController.cs:20-23` |
| 列表列「节点」 | `/Nodes/Node?Id={NodeId}`，新窗口 | `Stardust.Web/Areas/Registry/Controllers/AppConsumeController.cs:26-30` |
| 列表列「客户端」 | `/Registry/AppConsume?appId={AppId}&client={Client}`（本页过滤） | `Stardust.Web/Areas/Registry/Controllers/AppConsumeController.cs:33-34` |

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| AC-1 | 打开并分页浏览应用消费列表 | 直达 URL、应用页签「服务消费」、服务列表 Consumers 列、客户端列再次点击 | GET `/Registry/AppConsume`（Cube Index/GetPage） | 查询串：`appId`、`serviceId`、`client`、`enable`、`Q` 传入 `Search`；分页排序由 `Pager` 携带 | 调用 `AppConsume.Search(...)` 返回当前页数据并渲染列表 | 未在源码确认登录/权限失败表现 |
| AC-2 | 标准新增 / 编辑 / 删除 / 查看单条 | Cube 列表工具栏与行操作（具体按钮未在 cshtml 确认） | Cube 标准 `Add` / `Edit` / `Delete` / `Get` | 实体各字段（见实体定义） | 读写 `AppConsume` 表；保存时实体 `Valid` 截断过长 `Address`；`TimeInterceptor`、`IPInterceptor` 参与写库 | `Valid` 不通过时保存失败（细节未在源码确认） |
| AC-3 | 点击服务名进入服务页 | 列表列 ServiceName | GET `/Registry/Service` | `name={ServiceName}` | 新窗口打开服务信息页 | 无 |
| AC-4 | 点击节点名进入节点页 | 列表列 NodeName（表头「节点」） | GET `/Nodes/Node` | `Id={NodeId}` | 新窗口打开节点页 | 无 |
| AC-5 | 点击客户端按实例过滤 | 列表列 Client | GET `/Registry/AppConsume` | `appId={AppId}`、`client={Client}` | 本页列表仅显示该应用下该客户端的消费记录 | 无 |

`Search` 过滤语义（非 cshtml 搜索框，为 URL/请求参数驱动）：`appId>=0` 按应用；`serviceId>0` 按服务；`client` 非空精确匹配客户端；`enable` 可空按启用；`Q` 匹配服务名/客户端/标签包含（`Stardust.Data/Entity/应用消费.Biz.cs:133-143`，控制器 `Stardust.Web/Areas/Registry/Controllers/AppConsumeController.cs:46-51`）。

## 4. 列表

### 视图

无独立视图目录：`Stardust.Web/Areas/Registry/Views/AppConsume/` 下无任何 `.cshtml`，沿用 Cube 默认列表模板（具体模板路径未在本仓库）。

### 搜索控件

无本页自定义 `_List_Search.cshtml` 等片段；**页面上有哪些搜索框、下拉框未在源码确认**。  
仅确认：列表数据过滤可读 URL/请求中的 `appId`、`serviceId`、`client`、`enable`、`Q`（见 AC-1、`AppConsumeController.cs:46-51`）。

### 列

静态配置（`AppConsumeController.cs:15-35`）：

- 隐藏列：`ServiceId`（`RemoveField`，`:17`）
- `ServiceName`：显示 `{ServiceName}`，链到服务页（`:20-23`）
- `NodeName`：表头「节点」，显示 `{NodeName}`，链到节点页（`:26-30`）
- `Client`：链回本页带 `appId`、`client`（`:33-34`）

其余可见列由 Cube 默认 `ListFields` 生成；实体字段含：编号、应用、服务名、客户端、节点、启用、心跳、最低版本、作用域、标签、地址、创建时间、创建地址、更新时间及映射 `AppName`、`NodeName`（`Stardust.Data/Entity/应用消费.cs:27-148、201-216`）。  
当请求带 `appId>0` 时，列表动态去掉 `ProjectName`、`AppName`、`Category`（实体无后两者时无效果）（`Stardust.Web/Areas/WebEntityController.cs:46-47`）。  
**默认列顺序、是否显示编号/扩展字段、行内编辑列未在源码确认。**

### 行操作

未在源码确认（无 cshtml；依赖 Cube 默认，通常含编辑/删除类操作）。

### 工具栏

`PageSetting.EnableAdd = false` 与 `EnableNavbar = false` 在 `Search` 内被注释，未生效（`AppConsumeController.cs:43-44`）。对比同区域 `AppServiceController` 显式关闭新增（`AppServiceController.cs:43`），本页**是否显示「新增」按钮未在源码确认**。

### 图表

无。

## 5. 表单与副作用

- 保存前：`Valid` 对 `Address` 超长截断（`Stardust.Data/Entity/应用消费.Biz.cs:30-32`）。
- 拦截器：`TimeInterceptor`、`IPInterceptor`（`Stardust.Data/Entity/应用消费.Biz.cs:23-25`）。
- 控制器未重写 `OnInsert` / `OnUpdate` / 表单 `FormFields` 定制。
- 无加密、无自动创建关联对象、无隐藏字段/只读配置于本控制器。

## 6. 接口一览

无本控制器声明的自定义 public Action。

标准 Cube / WebApi 实体接口（GetPage、Get、GetFields、Insert、Update、Delete 等）由 `RegistryEntityController` → `WebEntityController` → `EntityController` 提供；本页特殊逻辑仅在 `Search(Pager)` 与静态 `ListFields` 配置。权限模型未在源码确认。

## 7. WebApi 差异

`Stardust.WebApi/Areas/Registry/Controllers/AppConsumeController.cs` 与 MVC 版逐行一致（静态 `ListFields`、`Search` 相同，仅命名空间为 `Stardust.Web.Areas.Registry.Controllers`）。

**无自定义 Action；两端均无额外 Action 缺失。**

### 2026-11-04 WebApi 补齐记录

- 对照结论：WebApi 与 MVC 逐行一致（静态 ListFields、`Search`、注释掉的 EnableAdd/EnableNavbar 均相同），本轮无代码改动。
- 本轮新增/修改 Action 路由：无。

## 8. 新前端必须保留

- [ ] 应用上下文下列出消费记录，并支持 URL 参数 `appId`、`serviceId`、`client`、`enable`、`Q` 与分页（AC-1）
- [ ] 标准 CRUD 或等价只读策略与旧站一致（需产品确认是否允许手工增删；旧站未关闭 Add）（AC-2）
- [ ] 服务名列跳转 `/Registry/Service?name=`，新窗口（AC-3）
- [ ] 节点列跳转 `/Nodes/Node?Id=`，新窗口（AC-4）
- [ ] 客户端列跳转本页 `appId` + `client` 过滤（AC-5）
- [ ] 应用顶栏「服务消费」入口 `/Registry/AppConsume?appId=`（`_App_Nav.cshtml:50`）
- [ ] 服务列表 Consumers 链到 `serviceId` 筛选（`ServiceController.cs:31-33`）
- [ ] 列表不展示 `ServiceId` 列；`NodeName` 列表头为「节点」

## 9. 证据

- `Stardust.Web/Areas/Registry/Controllers/AppConsumeController.cs`
- `Stardust.WebApi/Areas/Registry/Controllers/AppConsumeController.cs`
- `Stardust.Web/Areas/Registry/Controllers/ServiceController.cs`
- `Stardust.Web/Areas/Registry/RegistryArea.cs`
- `Stardust.Web/Areas/WebEntityController.cs`
- `Stardust.Data/Entity/应用消费.cs`
- `Stardust.Data/Entity/应用消费.Biz.cs`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`（已读，无本页链接）
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`（已读，无本页链接）
- `Stardust.Web/Areas/Registry/Views/`（已确认无 `AppConsume` 子目录及 cshtml）
