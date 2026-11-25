# 节点版本（Nodes/NodeVersion）

> 块：节点代理
> MVC：`Stardust.Web/Areas/Nodes/Controllers/NodeVersionController.cs`
> WebApi：`Stardust.WebApi/Areas/Nodes/Controllers/NodeVersionController.cs`
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(40)]`（`NodeVersionController.cs:14`），未写 `false`，默认进侧栏；所属区域为「节点管理」`NodesArea`（`NodesArea.cs:8-9`）。类注释为「节点版本。追踪各组件在节点上的版本信息，管理组件升级包上传与分发」（`NodeVersionController.cs:13`）。

维护节点组件（StarAgent、CrazyCoder、dotNet 等）的升级策略与安装包：配置版本号、产品、启用/强制、通道、匹配策略，上传 zip 升级源；列表按启用状态与更新时间筛选，可跳转审计日志。删除记录时会连带删除 Cube 附件文件。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL |
|------|-----|
| 列表 | `/Nodes/NodeVersion` |
| 新增 | `/Nodes/NodeVersion/Add` |
| 编辑 | `/Nodes/NodeVersion/Edit?Id={id}` |
| 详情 | `/Nodes/NodeVersion/Detail?id={id}` |

视图目录无 `Index.cshtml`、`Edit.cshtml`、`_List_Toolbar_Custom.cshtml`、`_Form_*.cshtml`；列表与表单沿用 Cube 默认视图。自定义片段仅 `_List_Search.cshtml`（`Stardust.Web/Areas/Nodes/Views/NodeVersion/`）。

### 谁链进来

| 来源 | 页签/文案 | URL |
|------|-----------|-----|
| 应用导航 `_App_Nav.cshtml` | — | **无**指向 `/Nodes/NodeVersion` 的链接（全文检索 `NodeVersion` 无匹配，`_App_Nav.cshtml:1-122`） |
| 节点导航 `_Node_Nav.cshtml` | — | **无**（页签含在线、历史、命令、性能、框架推荐、应用在线、应用发布，`_Node_Nav.cshtml:19-30`，无节点版本） |
| 项目导航 `_Project_Nav.cshtml` | — | **无**（页签含节点、节点在线、Redis节点、应用、应用在线、监控、配置、发布，`_Project_Nav.cshtml:16-24`，无节点版本） |

侧栏 `[Menu(40)]` 为**未在源码确认**的其他入口；仓库内 `Stardust.Web` 除本控制器外无硬编码链到 `/Nodes/NodeVersion` 的引用。

### 本页链出去

| 入口 | 目标 |
|------|------|
| 列「审计日志」（Log） | `/Admin/Log?category=节点版本&linkId={ID}`，`_frame`（`NodeVersionController.cs:37-41`） |

列表中对「升级源」Source 的下载列配置在静态构造中**已注释**，当前列表不链出 Source（`NodeVersionController.cs:25-34`）。

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| V01 | 打开节点版本列表 | 侧栏 `[Menu(40)]` | GET `/Nodes/NodeVersion` | Cube 分页 | 渲染 Cube 默认列表 + `_List_Search` | 未在源码确认权限粒度 |
| V02 | 条件查询列表 | 搜索区 + 查询 | GET `/Nodes/NodeVersion` | `enable`（`_Enable`）、`dtStart`、`dtEnd`（`_DateRange`）；`Search` 另读 `q`（`NodeVersionController.cs:50-53`） | `NodeVersion.Search(start, end, enable, key, p)` 按 `UpdateTime` 区间、`Enable`、关键字过滤（`节点版本.Biz.cs:205-212`） | 日期未填时 `Between` 行为依赖 XCode 默认，未在源码确认 |
| V03 | 新增节点版本 | 列表工具栏「添加」 | GET+POST `/Nodes/NodeVersion/Add` | 表单字段（Cube 默认） | 写入 `NodeVersion`；`Valid` 聚合 `Rules`→`Strategy`、非法 `Channel` 默认 `Release`（`节点版本.Biz.cs:45-65`）；`LogOnChange=true`（`NodeVersionController.cs:20`） | 验证失败抛错（Cube/`Valid`） |
| V04 | 编辑节点版本 | 行操作编辑 | GET+POST `/Nodes/NodeVersion/Edit?Id=` | `Id` + 表单 | 同 V03 保存规则；可上传 zip 触发 `SaveFile`（V07） | 无 Update 权限时 Cube 授权拦截，未在源码确认文案 |
| V05 | 查看详情 | 行操作详情 | GET `/Nodes/NodeVersion/Detail?id=` | `id` | Cube 默认详情页 | 未在源码确认 |
| V06 | 删除节点版本 | 行操作删除 | POST `/Nodes/NodeVersion/Delete` | `keys` | 若 `Source` 非空：解析 `/cube/file?id=` 附件 Id，删磁盘文件并 `Attachment.DeleteAsync`，再 `base.OnDelete`（`NodeVersionController.cs:58-79`） | 附件不存在时仍删实体；未在源码确认是否禁止删除启用项 |
| V07 | 上传升级包（zip） | 新增/编辑表单「升级源」 | POST 保存时 multipart | `Source` 字段 `ItemType=file-zip`（`节点版本.cs:86-87`） | `SaveFile`：写附件后设 `FileHash`、`Size`、`Source=/cube/file?id={Id}{Extension}` 并 `Update`；返回 `null` 避免上层覆盖 Url（`NodeVersionController.cs:82-98`） | 未选文件则不走 `SaveFile`；`PublishNewFileAsync` 在 MVC 中**已注释**（`NodeVersionController.cs:94-95`） |
| V08 | 打开审计日志 | 列表列「审计日志」 | GET `/Admin/Log?category=节点版本&linkId={ID}` | `linkId` | 内嵌 `_frame` 打开管理端日志 | 未在源码确认 Log 页权限 |

## 4. 列表

### 搜索控件（以本页 cshtml 为准）

| 控件 | 字段名 | 证据 |
|------|--------|------|
| 状态下拉（启用/禁用/全部） | `enable` | `_List_Search.cshtml:7` → `Cube/NewLife.CubeNC/Views/Shared/_Enable.cshtml:10-31` |
| 日期范围开始 | `dtStart` | `_List_Search.cshtml:8` → `Cube/NewLife.CubeNC/Views/Shared/_DateRange.cshtml:28` |
| 日期范围结束 | `dtEnd` | `_List_Search.cshtml:8` → `Cube/NewLife.CubeNC/Views/Shared/_DateRange.cshtml:43` |

`NodeVersionController.Search` 读取 `p["q"]`（`NodeVersionController.cs:53`），**本页 `_List_Search.cshtml` 未画出关键字控件**；是否在 Cube 默认工具栏出现关键字框**未在源码确认**。

### 列

静态构造移除列表字段：`Source`、`Size`、`FileHash`、`Preinstall`、`Executor`（`NodeVersionController.cs:22`）；`RemoveCreateField()` 移除 `CreateUserID`、`CreateUser`、`CreateUserName`、`CreateTime`、`CreateIP`（`NodeVersionController.cs:23`；`Cube/NewLife.Cube/ViewModels/FieldCollection.cs:344-348`）；`RemoveRemarkField()` 移除 `Remark`、`Description`（`NodeVersionController.cs:23`；`FieldCollection.cs:362-366`）。

| 列/显示名 | 字段或虚拟列 | 行为 |
|-----------|--------------|------|
| 编号 | ID | 默认 |
| 版本号 | Version | 默认 |
| 产品 | ProductCode | 默认 |
| 启用 | Enable | 默认 |
| 强制 | Force | 默认 |
| 升级通道 | Channel | 默认（枚举 Release/Beta/Develop，`节点版本.Biz.cs:15-24`） |
| 策略 | Strategy | 默认 |
| 更新者 | UpdateUserID | 默认（创建列已移除，更新列仍保留） |
| 更新时间 | UpdateTime | 默认 |
| 更新地址 | UpdateIP | 默认 |
| 审计日志 | Log（锚在 `CreateUserID` 位置） | 链 `/Admin/Log?category=节点版本&linkId={ID}`，`_frame`（`NodeVersionController.cs:37-41`） |

### 行操作

Cube 默认行操作（编辑、删除、详情等）**未在源码确认**具体按钮文案；本目录无 `_List_Data` 定制。

### 工具栏

本目录无 `_List_Toolbar_Custom.cshtml`、`_List_Toolbar_Batch.cshtml`。Cube 默认「添加」等工具栏**未在源码确认**。

### 图表

无。

## 5. 表单与副作用

无 `_Form_*.cshtml` 定制，新增/编辑为 Cube 默认表单。列表隐藏的字段（`Source`、`Size`、`FileHash`、`Preinstall`、`Executor`）仍在表单中展示（除非 Cube 按类型另有隐藏规则，**未在源码确认**）。

| 副作用 | 说明 | 证据 |
|--------|------|------|
| 策略聚合 | 保存时若 `Strategy` 未脏且存在 `Rules`，序列化为 `key=value1,value2;...` 写入 `Strategy` | `节点版本.Biz.cs:50-59` |
| 升级通道默认 | `Channel` 不在 Release~Develop 范围内时设为 `Release` | `节点版本.Biz.cs:62-63` |
| 规则解析 | 加载后 `Strategy` 解析为 `Rules` 字典（供匹配逻辑使用，表单是否绑定 Rules **未在源码确认** UI） | `节点版本.Biz.cs:68-75` |
| 上传写回 | 见 V07：`FileHash`、`Size`、`Source` 与附件 Id 绑定 | `NodeVersionController.cs:82-98` |
| 删除附件 | 见 V06 | `NodeVersionController.cs:58-75` |
| 审计 | `LogOnChange = true` | `NodeVersionController.cs:20` |
| 拦截器 | 实体静态注册 `UserInterceptor`、`TimeInterceptor`、`IPInterceptor` | `节点版本.Biz.cs:37-40` |

## 6. 接口一览

| 类型 | 动词 | 路径 | 权限 | 返回 |
|------|------|------|------|------|
| 标准 CRUD | GET/POST | `/Nodes/NodeVersion`、`/Add`、`/Edit`、`/Detail`、`/Delete` 等 | Cube `[EntityAuthorize]` 默认 | 页面或 JSON |
| 自定义 Action | — | **无** public 自定义 Action 方法 | — | — |

`Search`、`OnDelete`、`SaveFile` 为受保护重写，经标准 CRUD/列表/保存入口触发，不单独暴露路径。

## 7. WebApi 差异

| 项 | MVC | WebApi |
|----|-----|--------|
| 基类 | `EntityController<NodeVersion>`（`NodeVersionController.cs:16`） | `NodesEntityController<NodeVersion>`（`Stardust.WebApi/Areas/Nodes/Controllers/NodeVersionController.cs:16`） |
| `ListFields` / 审计列 | 有 | 有（静态块一致，`WebApi` 文件 `22-35`） |
| `Search` | 有 | 有（逻辑一致，`41-48`） |
| `OnDelete` 删附件 | 有 | 有（`51-72`） |
| `SaveFile` 写哈希与 Source | 有 | 有（`75-88`） |
| `IFileStorage` | 注入；`PublishNewFileAsync` **已注释**（`NodeVersionController.cs:94-95`） | 注入 `_fileStorage` 但**无引用**（`18-20`，全文件无使用） |
| Source 下载列 | 静态块**已注释**（`NodeVersionController.cs:25-34`） | 无对应注释块 |
| `SaveFiles` 重写 | **已注释**（`NodeVersionController.cs:101-116`） | 无 |

**自定义 Action**：无；WebApi **无缺失的 HTTP Action**。

**行为差异（非 Action）**：MVC 与 WebApi 在运行钩子上一致；MVC 多段注释代码（Source 列表下载列、`PublishNewFileAsync`、`SaveFiles`）未启用。WebApi 控制器文件 `namespace` 仍为 `Stardust.Web.Areas.Nodes.Controllers`（`Stardust.WebApi/Areas/Nodes/Controllers/NodeVersionController.cs:11`），路由前缀以 WebApi 项目注册为准，**未在源码确认**与 MVC URL 是否同路径。


### 2026-11-04 WebApi 补齐记录

- 2026-11-04 复核：`Search` / `OnDelete`（级联删附件）/ `SaveFile`（写哈希与 Source）逐一 diff 对照，逻辑一致，无自定义 Action，**无需改动**。
- MVC 多段注释代码（Source 下载列、`PublishNewFileAsync`、`SaveFiles`）未启用，无对应行为，WebApi 不回补注释。
## 8. 新前端必须保留

- [ ] 侧栏「节点版本」列表入口（`[Menu(40)]`，区域「节点管理」）
- [ ] 列表搜索：启用状态下拉 + 更新时间日期范围（`enable`、`dtStart`、`dtEnd`）
- [ ] 列表列全集（§4）及隐藏列：不在列表展示 `Source`、`Size`、`FileHash`、`Preinstall`、`Executor`、创建信息、描述
- [ ] 列表列「审计日志」→ `/Admin/Log?category=节点版本&linkId={ID}`，内嵌 `_frame`
- [ ] 标准新增/编辑/详情/删除
- [ ] 保存：`Valid` 策略聚合与 `Channel` 默认；变更审计（LogOnChange）
- [ ] 表单「升级源」zip 上传：保存后写入 `FileHash`、`Size`、`Source=/cube/file?id=...`
- [ ] 删除：有 `Source` 时删除对应 Attachment 磁盘文件与记录
- [ ] 三条导航（应用/节点/项目）**不**需要链入本页（源码无链接）；侧栏菜单为独立入口

## 9. 证据

- `Stardust.Web/Areas/Nodes/Controllers/NodeVersionController.cs`
- `Stardust.WebApi/Areas/Nodes/Controllers/NodeVersionController.cs`
- `Stardust.Web/Areas/Nodes/Views/NodeVersion/_List_Search.cshtml`
- `Stardust.Web/Areas/Nodes/NodesArea.cs`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Cube/NewLife.CubeNC/Views/Shared/_Enable.cshtml`
- `Cube/NewLife.CubeNC/Views/Shared/_DateRange.cshtml`
- `Cube/NewLife.Cube/ViewModels/FieldCollection.cs`
- `Stardust.Data/Nodes/节点版本.cs`
- `Stardust.Data/Nodes/节点版本.Biz.cs`
