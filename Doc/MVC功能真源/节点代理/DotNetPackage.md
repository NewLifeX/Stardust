# dotNet 安装包（Nodes/DotNetPackage）

> 块：节点代理
> MVC：`Stardust.Web/Areas/Nodes/Controllers/DotNetPackageController.cs`
> WebApi：`Stardust.WebApi/Areas/Nodes/Controllers/DotNetPackageController.cs`
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(44)]`（`DotNetPackageController.cs:14`），未写 `false`，默认进侧栏；所属区域为「节点管理」`NodesArea`（`NodesArea.cs:8-9`）。类注释为「dotNet安装包管理。管理面向不同操作系统和 CPU 架构的 .NET 运行时安装包」（`DotNetPackageController.cs:13`）。

维护各版本、安装类型、操作系统与 CPU 架构对应的 .NET 安装包记录：可启用/停用、配置升级通道与是否强制安装，上传 zip 作为下载源；列表可跳转审计日志。安装包数据供节点框架批量安装、框架推荐等场景通过 `DotNetPackage.ResolveForPush` 解析使用（本控制器不实现推送，仅维护表数据）。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL |
|------|-----|
| 列表 | `/Nodes/DotNetPackage` |
| 新增 | `/Nodes/DotNetPackage/Add` |
| 编辑 | `/Nodes/DotNetPackage/Edit?Id={id}` |
| 详情 | `/Nodes/DotNetPackage/Detail?id={id}` |

视图目录 `Stardust.Web/Areas/Nodes/Views/DotNetPackage/` **不存在**（仓库内 0 个 `.cshtml`）；列表与表单沿用 Cube 默认视图，无 `_List_Search.cshtml`、`_List_Toolbar_Custom.cshtml`、`_Form_*.cshtml` 等定制片段。

### 谁链进来

| 来源 | 页签/文案 | URL |
|------|-----------|-----|
| 应用导航 `_App_Nav.cshtml` | — | **无**指向 `/Nodes/DotNetPackage` 的链接（全文无 `DotNetPackage`，`_App_Nav.cshtml:1-122`） |
| 节点导航 `_Node_Nav.cshtml` | — | **无**（页签含节点名、在线、历史、命令、性能、框架推荐、应用在线、应用发布，`_Node_Nav.cshtml:19-30`，无 dotNet 安装包） |
| 项目导航 `_Project_Nav.cshtml` | — | **无**（页签含节点、节点在线、Redis 节点、应用、应用在线、监控、配置、发布，`_Project_Nav.cshtml:16-24`，无 dotNet 安装包） |

侧栏 `[Menu(44)]` 为**未在源码确认**文案的其他入口；`Stardust.Web` 内除本控制器外无硬编码链到 `/Nodes/DotNetPackage` 的引用。节点框架页批量安装下拉数据来自 `DotNetPackage.GetVersionList()` / `GetKindList()`（`NodeFramework/_List_Toolbar_Batch.cshtml:13-15`），**不**链入本 CRUD 列表。

### 本页链出去

| 入口 | 目标 |
|------|------|
| 列「审计日志」（Log） | `/Admin/Log?category=dotNet安装包&linkId={Id}`，`_frame`（`DotNetPackageController.cs:26-30`） |

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| D01 | 打开 dotNet 安装包列表 | 侧栏 `[Menu(44)]` | GET `/Nodes/DotNetPackage` | Cube 分页 | 渲染 Cube 默认列表（无本控制器定制 cshtml） | 未在源码确认权限粒度 |
| D02 | 条件查询列表 | Cube 默认列表请求（无本页搜索 cshtml） | GET `/Nodes/DotNetPackage` | 若 URL/分页携带则生效：`version`、`kind`、`osKind`、`architecture`、`force`、`channel`、`enable`、`dtStart`、`dtEnd`、`q`（`DotNetPackageController.cs:39-48`） | 调用 `DotNetPackage.Search(...)`，按版本、类型、OS、架构、强制、通道、启用、更新时间区间、关键字过滤（`dotNet安装包.cs:278-292`） | 无对应 UI 控件时用户通常无法填全上述参数；日期未填时 `Between` 行为依赖 XCode 默认，**未在源码确认** |
| D03 | 新增安装包 | 列表工具栏「添加」（Cube 默认，**未在源码确认**文案） | GET+POST `/Nodes/DotNetPackage/Add` | 表单字段（Cube 默认，见 §5） | 写入 `DotNetPackage`；实体 `Valid` 走基类与拦截器（`dotNet安装包.Biz.cs:54-77`）；`LogOnChange=true`（`DotNetPackageController.cs:20`） | 验证失败抛错（Cube/`Valid`） |
| D04 | 编辑安装包 | 行操作编辑（Cube 默认） | GET+POST `/Nodes/DotNetPackage/Edit?Id=` | `Id` + 表单 | 同 D03；可上传 zip 触发 `SaveFile`（D07） | 无 Update 权限时 Cube 授权拦截，**未在源码确认**文案 |
| D05 | 查看详情 | 行操作详情（Cube 默认） | GET `/Nodes/DotNetPackage/Detail?id=` | `id` | Cube 默认详情页 | **未在源码确认** |
| D06 | 删除安装包 | 行操作删除（Cube 默认） | POST `/Nodes/DotNetPackage/Delete` | `keys` | Cube 标准删除；本控制器**无** `OnDelete` 重写，**未在源码确认**是否删附件 | **未在源码确认** |
| D07 | 上传安装包（zip） | 新增/编辑表单「下载源」 | POST 保存时 multipart | `Source` 字段 `ItemType=file-zip`（`dotNet安装包.cs:73-78`） | `SaveFile`：写附件后设 `FileHash`、`Size`、`Source=/cube/file?id={Id}{Extension}` 并 `entity.Update()`；返回 `null` 避免 Cube 用物理路径覆盖 `Source`（`DotNetPackageController.cs:54-66`） | 未选文件则不走 `SaveFile` |
| D08 | 打开审计日志 | 列表列「审计日志」 | GET `/Admin/Log?category=dotNet安装包&linkId={Id}` | `linkId` | 内嵌 `_frame` 打开管理端日志 | **未在源码确认** Log 页权限 |

## 4. 列表

### 搜索控件（以本页 cshtml 为准）

视图目录不存在，**未画出**任何定制搜索控件。

`DotNetPackageController.Search` 读取 `version`、`kind`、`osKind`、`architecture`、`force`、`channel`、`enable`、`dtStart`、`dtEnd`、`q`（`DotNetPackageController.cs:39-48`），但无本控制器视图目录内 cshtml 作为 UI 证据。Cube 默认列表是否带关键字框、日期范围或其他与上述参数同名的控件，**未在源码确认**。

### 列

静态构造移除列表字段：`Source`、`Size`、`FileHash`、`Remark`、`CreateIP`、`UpdateIP`（`DotNetPackageController.cs:22`）；`RemoveCreateField()` 移除 `CreateUserID`、`CreateUser`、`CreateUserName`、`CreateTime`、`CreateIP`（`DotNetPackageController.cs:23`；`Cube/NewLife.Cube/ViewModels/FieldCollection.cs:344-348`）；`RemoveRemarkField()` 移除 `Remark`、`Description`（`DotNetPackageController.cs:23`；`FieldCollection.cs:362-366`）。

| 列/显示名 | 字段或虚拟列 | 行为 |
|-----------|--------------|------|
| 编号 | Id | 默认 |
| 版本号 | Version | 默认 |
| 安装类型 | Kind | 默认 |
| 操作系统 | OSKind | 默认（枚举 `Stardust.Models.OSKind`） |
| CPU 架构 | Architecture | 默认（枚举 `Stardust.Models.CpuArch`） |
| 文件名 | FileName | 默认 |
| 启用 | Enable | 默认 |
| 强制 | Force | 默认 |
| 升级通道 | Channel | 默认（枚举 `NodeChannels`） |
| 更新者 | UpdateUserID | 默认（创建列已移除） |
| 更新时间 | UpdateTime | 默认 |
| 审计日志 | Log（锚在 `UpdateTime` 位置） | 链 `/Admin/Log?category=dotNet安装包&linkId={Id}`，`_frame`（`DotNetPackageController.cs:26-30`） |

列表**不展示**：`Source`、`Size`、`FileHash`、`Remark`、`CreateIP`、`UpdateIP` 及全部创建信息列。

### 行操作

本目录无 `_List_Data` 定制。Cube 默认行操作（编辑、删除、详情等）**未在源码确认**具体按钮文案。

### 工具栏

本目录无 `_List_Toolbar_Custom.cshtml`、`_List_Toolbar_Batch.cshtml`。Cube 默认「添加」等工具栏**未在源码确认**。

### 图表

无。

## 5. 表单与副作用

无 `_Form_*.cshtml` 定制，新增/编辑为 Cube 默认表单。列表隐藏的字段（`Source`、`Size`、`FileHash`、`Remark` 等）仍在表单中展示（除非 Cube 按类型另有隐藏规则，**未在源码确认**）。

| 副作用 | 说明 | 证据 |
|--------|------|------|
| 上传写回 | 见 D07：`FileHash`、`Size`、`Source` 与附件 Id 绑定 | `DotNetPackageController.cs:54-66` |
| 审计 | `LogOnChange = true` | `DotNetPackageController.cs:20` |
| 拦截器 | 实体静态注册 `UserInterceptor`、`TimeInterceptor`、`IPInterceptor` | `dotNet安装包.Biz.cs:42-45` |
| 保存校验 | `Valid` 仅调用基类，无额外业务修正 | `dotNet安装包.Biz.cs:54-77` |

无删除附件、无加密字段、无自动创建关联对象的控制器级逻辑。

## 6. 接口一览

| 类型 | 动词 | 路径 | 权限 | 返回 |
|------|------|------|------|------|
| 标准 CRUD | GET/POST | `/Nodes/DotNetPackage`、`/Add`、`/Edit`、`/Detail`、`/Delete` 等 | Cube `[EntityAuthorize]` 默认 | 页面或 JSON |
| 自定义 Action | — | **无** public 自定义 Action 方法 | — | — |

`Search`、`SaveFile` 为受保护重写，经标准列表/保存入口触发，不单独暴露路径。

WebApi 侧标准 meta：`Nodes/DotNetPackage/meta`（`Stardust.WebApiTests/Areas/NodesTests.cs:28`）。

## 7. WebApi 差异

| 项 | MVC | WebApi |
|----|-----|--------|
| 基类 | `EntityController<DotNetPackage>`（`DotNetPackageController.cs:16`） | `NodesEntityController<DotNetPackage>`（`Stardust.WebApi/Areas/Nodes/Controllers/DotNetPackageController.cs:16`） |
| `ListFields` / 审计列 | 有 | 有（静态块一致，`WebApi` 文件 `18-31`） |
| `Search` | 有 | 有（逻辑一致，`37-50`） |
| `SaveFile` | 有 | 有（逻辑一致，`54-66`） |
| `LogOnChange` | `true` | `true`（`20`） |

**自定义 Action**：无。

**结论**：自定义 Action 无；`Search`、`SaveFile` 在 WebApi 均有对应重写，**无缺失 Action**。行为差异仅为 MVC/WebApi 基类不同；WebApi 控制器文件 `namespace` 仍为 `Stardust.Web.Areas.Nodes.Controllers`（`Stardust.WebApi/Areas/Nodes/Controllers/DotNetPackageController.cs:11`），路由前缀以 WebApi 项目注册为准，**未在源码确认**与 MVC URL 是否同路径。


### 2026-11-04 WebApi 补齐记录

- 2026-11-04 复核：`Search` / `SaveFile` / `LogOnChange` 逐一 diff 对照，逻辑一致，无自定义 Action，**无需改动**。
- `GetRecommendations` / `ResolveForPush` 等消费方在 `Node/FrameworkRecommend` 与 `NodeFramework/InstallFramework`（见 `Node.md` §7 补齐记录），本表数据侧无缺口。
## 8. 新前端必须保留

- [ ] 侧栏 dotNet 安装包列表入口（`[Menu(44)]`，区域「节点管理」）
- [ ] 列表列全集（§4）及不在列表展示 `Source`、`Size`、`FileHash`、`Remark`、创建信息、`CreateIP`、`UpdateIP`
- [ ] 列表列「审计日志」→ `/Admin/Log?category=dotNet安装包&linkId={Id}`，内嵌 `_frame`
- [ ] 标准新增/编辑/详情/删除
- [ ] 列表查询：后端支持 `version`、`kind`、`osKind`、`architecture`、`force`、`channel`、`enable`、`dtStart`、`dtEnd`、`q`（`DotNetPackageController.cs:39-50`）；旧 MVC 无定制搜索 cshtml，新前端需自行设计等价筛选 UI 或确认是否沿用 Cube 默认
- [ ] 保存：变更审计（LogOnChange）；实体拦截器行为
- [ ] 表单「下载源」zip 上传：保存后写入 `FileHash`、`Size`、`Source=/cube/file?id=...`
- [ ] 三条导航（应用/节点/项目）**不**需要链入本页（源码无链接）；侧栏菜单为独立入口

## 9. 证据

- `Stardust.Web/Areas/Nodes/Controllers/DotNetPackageController.cs`
- `Stardust.WebApi/Areas/Nodes/Controllers/DotNetPackageController.cs`
- `Stardust.Web/Areas/Nodes/NodesArea.cs`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Cube/NewLife.Cube/ViewModels/FieldCollection.cs`
- `Stardust.Data/Nodes/dotNet安装包.cs`
- `Stardust.Data/Nodes/dotNet安装包.Biz.cs`
- `Stardust.WebApiTests/Areas/NodesTests.cs`

（已确认：`Stardust.Web/Areas/Nodes/Views/DotNetPackage/` 目录下无 `.cshtml` 文件。）
