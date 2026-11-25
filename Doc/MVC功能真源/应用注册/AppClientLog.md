# 应用日志（Registry/AppClientLog）

> 块：应用注册
> MVC：`Stardust.Web/Areas/Registry/Controllers/AppClientLogController.cs`
> WebApi：`Stardust.WebApi/Areas/Registry/Controllers/AppClientLogController.cs`
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(10, true, Icon = "fa-table")]`（`Stardust.Web/Areas/Registry/Controllers/AppClientLogController.cs:10`），第二参数为 `true`，进系统菜单；控制器所在区域为「应用中心」（`Stardust.Web/Areas/Registry/RegistryArea.cs:9-11`，MVC 通过 `[RegistryArea]` 标注）。实体说明为「应用日志」（`Stardust.Data/Entity/应用日志.cs:16-19`）。

本页用于按时间窗、应用、线程与关键字检索客户端上报的应用日志（只读查询为主）；日志写入由服务端 `AppClientLog.Create` 等路径产生（`Stardust.Data/Entity/应用日志.Biz.cs:157-186`），非本页表单职责。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Registry/AppClientLog` | Cube 标准 Index |
| 编辑 | `/Registry/AppClientLog/Edit?Id={Id}` | Cube 标准 Edit |
| 新增 | `/Registry/AppClientLog/Add` | Cube 标准 Add；列表是否仍暴露「新增」入口未在源码确认 |
| 删除 | POST `/Registry/AppClientLog/Delete` | Cube 标准 Delete |

**无独立视图目录**：`Stardust.Web/Areas/Registry/Views/AppClientLog` 不存在，列表与表单沿用 Cube 默认模板，无 `_List_Search.cshtml`、`_List_Toolbar_Custom.cshtml`、`_Form_*.cshtml`。

同区域另有 `AppLog` 视图目录（含 `_List_Search.cshtml`），对应路由为 `/Registry/AppLog`，与 `AppClientLog` 控制器无同名视图关联（`Stardust.Web/Areas/Registry/Views/AppLog/_List_Search.cshtml` 存在；`AppClientLog` 无对应文件）。

### 谁链进来

| 来源 | 页签/文案 | URL |
|------|-----------|-----|
| `_App_Nav.cshtml` | — | 未链到本页（已读全文，无 `AppClientLog` 字样） |
| `_Node_Nav.cshtml` | — | 未链到本页（已读全文，无 `AppClientLog` 字样） |
| `_Project_Nav.cshtml` | — | 未链到本页（已读全文，无 `AppClientLog` 字样） |
| 系统菜单 | 菜单项文案未在 `[Menu]` 中显式指定 | GET `/Registry/AppClientLog`；显示名取自控制器摘要「应用日志」（`AppClientLogController.cs:9`） |

`App` 列表「AppLog」列链到 `/Registry/AppLog?appId={Id}`，**不是** `/Registry/AppClientLog`（`Stardust.Web/Areas/Registry/Controllers/AppController.cs:36-39`）。

### 本页链出去

列表字段自定义 URL 均在静态构造中注释掉，**无**启用的列链接或按钮跳转（`AppClientLogController.cs:21-35`）。

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| F01 | 打开应用日志列表 | 系统菜单（`[Menu(10, true)]`） | GET `/Registry/AppClientLog` | 可选 Query 见 F02 | 渲染 Cube 默认列表 | 权限与登录态走 Cube 默认，未在源码确认 |
| F02 | 按条件分页查询列表 | 列表加载、分页、排序、Cube 搜索区提交（若有） | GET `/Registry/AppClientLog` | `appId`、`threadId`、`dtStart`、`dtEnd`、`Q` 及分页排序参数 | `Search` 调用 `AppClientLog.Search(threadId, appId, start, end, p["Q"], p)`（`AppClientLogController.cs:44-61`；实体查询 `Stardust.Data/Entity/应用日志.cs:172-181`） | `dtStart`/`dtEnd` 年份均小于 2000 时，重写为当天并写回 `p`（`:52-59`）；`threadId` 非空则等值过滤；`appId >= 0` 则按应用过滤；时间窗通过雪花 `Id.Between(start, end, ...)`；`Q` 非空走 `SearchWhereByKeys`（`:179`） |
| F03 | 查看/编辑单条日志 | 列表行标准编辑 | GET/POST `/Registry/AppClientLog/Edit` | `Id` 及表单字段 | 标准 Cube 更新；控制器无 `OnUpdate`/`Valid` 重写 | 实体 `Valid` 仅基类与脏检查（`应用日志.Biz.cs:42-53`） |
| F04 | 删除单条日志 | 列表行标准删除 | POST `/Registry/AppClientLog/Delete` | `Id` | 标准 Cube 删除 | 未在源码确认权限与业务禁止删除规则 |
| F05 | 新增单条（若 UI 仍提供） | 标准 Add | GET/POST `/Registry/AppClientLog/Add` | 表单字段 | 标准 Cube 插入 | 列表已 `RemoveCreateField`（`:19`）仅影响列表列，未禁用 Add Action；是否与业务预期一致未在源码确认 |
| F06 | 导出 Excel / 导出 Json / 分享页数据 | Cube 列表标准导出/分享（`Search` 注释说明与列表查询共用条件） | 未在本控制器声明路径，走 Cube 框架约定 | 与 F02 相同查询参数 | 使用同一 `Search` 结果集 | `AppClientLogController.cs:38-39` 注释；具体 URL 与按钮文案未在 cshtml 确认 |

## 4. 列表

### 搜索控件（以 cshtml 为准）

**无**本控制器专属 `_List_Search.cshtml`（视图目录不存在）。列表页上可见的搜索控件**未在 cshtml 确认**。

`Search` 在服务端读取的 Query/表单参数（**不代表**页面上一定有对应控件）：`appId`、`threadId`、`dtStart`、`dtEnd`、`Q`（`AppClientLogController.cs:46-61`）。同区域 `AppLog/_List_Search.cshtml` 含「应用」下拉与 `_DateRange`，**不适用于** `AppClientLog` 页。

### 列与行操作

静态构造仅 `ListFields.RemoveCreateField()`（`AppClientLogController.cs:19`），按 Cube 定义移除列表中的 `CreateUserID`、`CreateUser`、`CreateUserName`、`CreateTime`、`CreateIP` 字段名（`Cube/NewLife.Cube/ViewModels/FieldCollection.cs:344-347`）。本实体业务字段含 `CreateTime`、`CreateIP`（`Stardust.Data/Entity/应用日志.cs:90-106`），故列表上**不展示**这两列。

**未** `RemoveField` 的实体字段（默认仍可能在列表展示，顺序与是否含导航属性列未在源码确认）：编号 `Id`、应用 `AppId`、映射列 `AppName`（`应用日志.cs:154-156`）、客户端 `ClientId`、时间 `Time`、线程 `ThreadId`、类型 `Kind`、名称 `Name`、内容 `Message`。

**行内链接**：注释掉的 `Code`、`devices`、`Kind` 格式化、`TraceUrl` 均未启用（`AppClientLogController.cs:21-35`）。

**行操作**：编辑、删除等由 Cube 默认列表提供，按钮文案未在 cshtml 确认。

### 工具栏

无 `_List_Toolbar_Custom.cshtml`；无本控制器自定义批量或工具栏 Action。

### 图表

无。

## 5. 表单与副作用

无控制器级 `OnInsert` / `OnUpdate` / 表单字段定制；无独立 `_Form_*.cshtml`。

实体侧：分表策略 `TimeShardPolicy`（`应用日志.Biz.cs:20-25`）、`TimeInterceptor`/`IPInterceptor`（`:31-33`）；`Create` 业务方法供服务端写入（`:157-186`），与本页手动新增是否一致未在源码确认。

**无特殊副作用**（无加密、无保存时自动创建关联对象、无本控制器隐藏字段配置）。

## 6. 接口一览

| 类型 | 动词 | 路径 | 权限 | 返回 |
|------|------|------|------|------|
| 标准 CRUD / 分页 | GET/POST | `/Registry/AppClientLog`、`/Add`、`/Edit`、`/Delete` 及 Cube `GetPage` 等 | Cube 实体默认 | 列表数据经重写 `Search`（`AppClientLogController.cs:44-61`）；其余走 `EntityController<AppClientLog>` 默认 |

**无**本控制器内声明的自定义 Action 方法。

## 7. WebApi 差异

| 对比项 | 说明 |
|--------|------|
| 基类 | WebApi 为 `RegistryEntityController<AppClientLog>`（`Stardust.WebApi/Areas/Registry/Controllers/AppClientLogController.cs:12`），MVC 为 `EntityController<AppClientLog>`（MVC `:12`） |
| `Search` 参数 | WebApi **不**读取 `appId`、`threadId`（WebApi `:44-51`）；MVC 读取（MVC `:46-47`） |
| 默认日期 | MVC 在 `dtStart`/`dtEnd` 无效时默认为当天（MVC `:52-59`）；WebApi **无**此逻辑 |
| 实体查询调用 | MVC：`AppClientLog.Search(threadId, appId, start, end, p["Q"], p)`（MVC `:61`，签名见 `应用日志.cs:172`） |
| 实体查询调用 | WebApi：`AppClientLog.Search(start, end, p["Q"], p)`（WebApi `:51`）；在 `Stardust.Data/Entity/应用日志.cs` 与 `应用日志.Biz.cs` 中**未找到**该四参数 `Search` 重载，与 MVC 调用的六参数方法不一致 |
| 列表字段静态配置 | `RemoveCreateField` 与 MVC 相同（WebApi `:19`）；注释块与 MVC 一致 |
| 自定义 Action | MVC 与 WebApi 均无自定义 Action 方法 |

**WebApi 相对 MVC 无缺失的自定义 Action 名称**（两边皆无）。差异集中在 **`Search` 行为与实体方法签名**。

### 2026-11-04 WebApi 补齐记录

- 对照结论：2026-11-03 BE-1 已重写 WebApi `Search`（appId/clientId/threadId/kind、默认当天、`SearchSafe` 分表感知兜底），本轮逐行对照确认，未重复实现。
- 与 MVC 的残余差异（有意保留）：MVC 默认当天时把 `dtStart`/`dtEnd` 双写回 Pager（MVC `AppClientLogController.cs:52-59`），WebApi 只置 start、由 `SearchSafe` 保证时间窗（WebApi `:57`）；WebApi 额外支持 `clientId`/`kind` 过滤（前端 F17 依赖），属行为超集。
- 本轮新增/修改 Action 路由：无。

## 8. 新前端必须保留

- [ ] 菜单/路由：应用日志列表（对应 `[Menu(10, true)]`，区域「应用中心」）
- [ ] 列表查询：`appId`、`threadId`、`dtStart`、`dtEnd`、`Q` 与分页排序，语义对齐 MVC `Search`（含无效日期时默认当天）
- [ ] 列表列：不展示被 `RemoveCreateField` 隐藏的 `CreateTime`/`CreateIP` 列表列；展示 Id、AppId、AppName、ClientId、Time、ThreadId、Kind、Name、Message（顺序可与 GetFields 对齐）
- [ ] 标准查看/编辑/删除（及若产品仍需则 Add）；无列链接跳转
- [ ] 导出 Excel / Json / 分享与列表同条件（与 MVC `Search` 注释一致）
- [ ] 不与 `_App_Nav` / `_Node_Nav` / `_Project_Nav` 假造入口（源码未链本页）；`App` 列表「AppLog」仍指向 `/Registry/AppLog`，与本控制器路由区分
- [ ] 对接 WebApi 时需单独处理：WebApi `Search` 不传 `appId`/`threadId`、无默认日期、实体 API 与 MVC 不一致（见第 7 节）

## 9. 证据

- `Stardust.Web/Areas/Registry/Controllers/AppClientLogController.cs`
- `Stardust.WebApi/Areas/Registry/Controllers/AppClientLogController.cs`
- `Stardust.Web/Areas/Registry/RegistryArea.cs`
- `Stardust.Data/Entity/应用日志.cs`
- `Stardust.Data/Entity/应用日志.Biz.cs`
- `Stardust.Data/Entity/Model.xml`（AppClientLog 表定义）
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Stardust.Web/Areas/Registry/Controllers/AppController.cs`（AppLog 列链接）
- `Stardust.Web/Areas/Registry/Views/AppLog/_List_Search.cshtml`（对照：非本页视图）
- `Cube/NewLife.Cube/ViewModels/FieldCollection.cs`（`RemoveCreateField`）
