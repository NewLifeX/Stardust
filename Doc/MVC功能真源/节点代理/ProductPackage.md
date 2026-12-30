# 产品发布包（Nodes/ProductPackage）

> 块：节点代理
> MVC：`Stardust.Web/Areas/Nodes/Controllers/ProductPackageController.cs`
> WebApi：`Stardust.WebApi/Areas/Nodes/Controllers/ProductPackageController.cs`
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(20, true, Icon = "fa-table")]`（`Stardust.Web/Areas/Nodes/Controllers/ProductPackageController.cs:15`），第二个参数 `true` 表示进入区域侧栏菜单；区域显示名为「节点管理」（`Stardust.Web/Areas/Nodes/NodesArea.cs:8-9`）。类注释为「产品发布包。隶属于发布版本的安装包，面向不同.NET运行时目标」（`ProductPackageController.cs:14`）。

维护某一「产品版本」下、面向不同操作系统、CPU 架构与 .NET（或原生 Agent）运行时的安装包记录：文件名、升级源 zip、文件大小、文件哈希、预安装命令、执行命令。列表通常从产品版本页的「发布包」列以 iframe 打开并带上 `releaseId` 限定所属版本；也可从侧栏菜单进入全量列表。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Nodes/ProductPackage` | Cube 标准 Index；控制器无自定义 Index |
| 列表（限定发布版本） | `/Nodes/ProductPackage?releaseId={releaseId}` | `ProductPackageController.cs:60-65`；链入见下表 |
| 新增 | `/Nodes/ProductPackage/Add` | Cube 标准 Add；控制器未设置 `EnableAdd = false` |
| 编辑 | `/Nodes/ProductPackage/Edit?Id={Id}` | Cube 标准 Edit |
| 详情 | `/Nodes/ProductPackage/Detail?Id={Id}` | Cube 标准 Detail（是否暴露入口：**未在源码确认**） |

视图目录 `Stardust.Web/Areas/Nodes/Views/ProductPackage` **不存在**（本机 `Test-Path` 为 False；仓库内 0 个 `.cshtml`）。无 `Index.cshtml`、`_List_Search.cshtml`、`_List_Toolbar_Custom.cshtml`、`_Form_*.cshtml`；列表与表单 UI 为 Cube 默认视图。

### 谁链进来

| 来源 | 页签/文案 | URL | 文件:行号 |
|------|-----------|-----|-----------|
| 节点管理菜单 | `[Menu(20, true)]` 对应实体菜单项（菜单显示文案由 Cube 菜单元数据生成，**未在源码确认**具体汉字） | `/Nodes/ProductPackage` | `ProductPackageController.cs:15` |
| 产品版本列表列 | 「发布包」（虚拟列 `Packages`） | `ProductPackage?releaseId={Id}` | `Stardust.Web/Areas/Nodes/Controllers/ProductReleaseController.cs:32-36` |
| `_App_Nav.cshtml` | — | **无**指向 `ProductPackage` 的链接（`Stardust.Web/Views/Shared` 下无 `ProductPackage` 字符串） | `Stardust.Web/Views/Shared/_App_Nav.cshtml`（全文已检索） |
| `_Node_Nav.cshtml` | — | **无**（页签含节点名、在线、历史、命令、性能、框架推荐、应用在线、应用发布） | `Stardust.Web/Views/Shared/_Node_Nav.cshtml:19-30` |
| `_Project_Nav.cshtml` | — | **无**（页签含节点、节点在线、Redis 节点、应用、应用在线、监控、配置、发布） | `Stardust.Web/Views/Shared/_Project_Nav.cshtml:16-24` |

产品版本列打开方式为 `_frame`（`ProductReleaseController.cs:36`）。

### 本页链出去

静态构造中曾配置 `Code` 外链、`devices`→`Device?groupId={Id}`、`Kind` 十六进制展示、`TraceUrl("TraceId")`，**均已注释**，当前列表**无**控制器配置的出站链接列（`ProductPackageController.cs:26-42`）。

Cube 默认是否将 `Source`（`ItemType=file-zip`，`Stardust.Data/Nodes/产品发布包.cs:73-78`）渲染为下载链接：**未在源码确认**。

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| PP01 | 打开产品发布包列表 | 侧栏 `[Menu(20, true)]` | GET `/Nodes/ProductPackage` | Cube 默认分页 Query | 渲染 Cube 默认列表（无本控制器定制 cshtml） | 未在源码确认鉴权失败表现 |
| PP02 | 从「产品版本」钻取发布包 | 产品版本列表列「发布包」 | GET `ProductPackage?releaseId={Id}`（相对 Nodes 区域） | `releaseId` | `Search` 传入 `releaseId >= 0` 时按 `ReleaseId` 过滤（`Stardust.Data/Nodes/产品发布包.cs:254-255`） | `releaseId` 无效时行为依赖传入值；iframe 内权限 **未在源码确认** |
| PP03 | 条件查询列表 | Cube 默认列表请求（无本页搜索 cshtml） | GET `/Nodes/ProductPackage` | 若 URL/分页携带则生效：`releaseId`、`dtStart`、`dtEnd`、`Q`（`ProductPackageController.cs:60-65`） | 调用 `ProductPackage.Search(releaseId, start, end, key, p)`：`CreateTime` 落在 `[start,end]`（`产品发布包.cs:255`）；`Q` 非空时 `SearchWhereByKeys(key)`（`产品发布包.cs:256`） | 无对应 UI 控件时用户通常仅能通过钻取 URL 传 `releaseId`；日期/`Q` 是否出现在 Cube 默认搜索区：**未在源码确认** |
| PP04 | 新增发布包 | 列表工具栏「添加」（Cube 默认，**未在源码确认**文案） | GET+POST `/Nodes/ProductPackage/Add` | 表单字段（Cube 默认，见 §5） | 写入 `ProductPackage`；实体 `Valid` 走基类与拦截器（`Stardust.Data/Nodes/产品发布包.Biz.cs:53-74`）；控制器**无** `LogOnChange`（`ProductPackageController.cs:21` 为注释） | 验证失败抛错（Cube/`Valid`） |
| PP05 | 编辑发布包 | 行操作编辑（Cube 默认） | GET+POST `/Nodes/ProductPackage/Edit?Id=` | `Id` + 表单 | 同 PP04；上传走控制器 `SaveFile` 重写（MVC `ProductPackageController.cs:71-84`，WebApi 已补同构实现） | 无 Update 权限时 Cube 授权拦截，**未在源码确认**文案 |
| PP06 | 查看详情 | 行操作详情（Cube 默认） | GET `/Nodes/ProductPackage/Detail?id=` | `id` | Cube 默认详情页 | **未在源码确认** |
| PP07 | 删除发布包 | 行操作删除（Cube 默认） | POST `/Nodes/ProductPackage/Delete` | `keys` | Cube 标准删除；本控制器**无** `OnDelete` 重写 | 删除产品版本时由 `ProductReleaseController.OnDelete` 级联删包（`ProductReleaseController.cs:67-74`），与本页单条删除独立 |

## 4. 列表

### 搜索控件（以 cshtml 为准）

无。视图目录 `Stardust.Web/Areas/Nodes/Views/ProductPackage` **不存在**，未画出任何定制搜索控件。

`ProductPackageController.Search` 读取的 Query 参数（页面上是否有同名控件**未在源码确认**）：`releaseId`、`dtStart`、`dtEnd`、`Q`（`ProductPackageController.cs:60-65`）。

### 列

**显式从列表移除**

| 移除方式 | 字段名 | 说明 | 文件:行号 |
|----------|--------|------|-----------|
| `RemoveCreateField()` | `CreateUserID`、`CreateUser`、`CreateUserName`、`CreateTime`、`CreateIP` | 扩展定义 | `ProductPackageController.cs:24`；`Cube/NewLife.Cube/ViewModels/FieldCollection.cs:344-348` |
| `RemoveRemarkField()` | `Remark`、`Description` | 扩展定义 | `ProductPackageController.cs:24`；`Cube/NewLife.Cube/ViewModels/FieldCollection.cs:362-366` |

**未在 `RemoveField` 中移除的实体字段（默认参与 Cube 列表元数据）**

| 字段名 | 列表显示名（`DisplayName`） | 备注 |
|--------|------------------------------|------|
| Id | 编号 | `产品发布包.cs:27-31` |
| ReleaseId | 发布版本 | `产品发布包.cs:35-39` |
| OSKind | 操作系统 | 枚举 `Stardust.Models.OSKind`，`产品发布包.cs:43-47` |
| Architecture | CPU架构 | 枚举 `Stardust.Models.CpuArch`，`产品发布包.cs:49-55` |
| TargetRuntime | 目标运行时 | `产品发布包.cs:57-63` |
| FileName | 文件名 | `产品发布包.cs:65-71` |
| Source | 升级源 | `ItemType=file-zip`，`产品发布包.cs:73-79` |
| Size | 文件大小 | `ItemType=GMK`，`产品发布包.cs:81-87` |
| FileHash | 文件哈希 | `产品发布包.cs:89-95` |
| Preinstall | 预安装命令 | `产品发布包.cs:97-103` |
| Executor | 执行命令 | `产品发布包.cs:105-111` |

映射扩展属性 `ReleaseVersion`（`Map(nameof(ReleaseId), ...)`，`产品发布包.cs:205-207`）是否出现在列表：**未在源码确认**。

列在页面上的完整顺序与是否隐藏 Id 及其他列：依赖 Cube GetPage 下发，本页无自定义 `Index.cshtml`，**未在源码确认**。

### 行操作

无 `_List_Data`、`_List_Toolbar_Custom.cshtml` 定制。Cube 默认行操作（编辑、删除、详情，具体集合 **未在源码确认**）按钮文案 **未在源码确认**。

### 工具栏

无本控制器 `_List_Toolbar_*.cshtml`。是否展示 Cube 默认「新增、导出、刷新」（**未在源码确认**）。`RemoveCreateField()` 仅影响**列**，不等价于禁用新增。

### 图表

无。

## 5. 表单与副作用

无 `_Form_*.cshtml`；控制器无 `OnInsert` / `OnUpdate` / `Valid` 重写；`SaveFile` 上传重写两侧均有（MVC 2026-11-02 `ff63355c` 新增，WebApi 2026-11-04 复核补齐）。

| 副作用 | 说明 | 证据 |
|--------|------|------|
| 保存校验 | `Valid` 调用基类，无额外业务修正 | `产品发布包.Biz.cs:53-74` |
| 拦截器 | 实体静态注册 `UserInterceptor`、`TimeInterceptor`、`IPInterceptor` | `产品发布包.Biz.cs:42-44` |
| 升级源上传 | 字段 `Source` 为 `file-zip`；MVC/WebApi 均有 `SaveFile` 重写：上传后自动写 `FileHash`=附件哈希、`Size`=附件大小、`Source`=`/cube/file?id={附件Id}{扩展名}`（数据库只存相对地址），并返回 null 阻止 Cube 用物理路径覆盖 `Source`（MVC `ProductPackageController.cs:71-84`；WebApi 同构实现，与 `DotNetPackageController.SaveFile` 一致） |
| 关联版本 | 表单需填写 `ReleaseId`；从钻取进入时 URL 带 `releaseId` 是否预填表单：**未在源码确认** |
| 级联删除 | 删除「产品版本」时删除其下全部发布包 | `ProductReleaseController.cs:67-74` |

无加密字段、无控制器级自动创建关联对象逻辑。

表单可编辑字段以 Cube 默认 `FormFields` 为准（本控制器未定制）；实体绑定字段含：`ReleaseId`、`OSKind`、`Architecture`、`TargetRuntime`、`FileName`、`Source`、`Size`、`FileHash`、`Preinstall`、`Executor`、`CreateUserID`、`CreateTime`、`CreateIP`、`Remark`（`产品发布包.cs:33-147`）。列表已移除的创建列与 `Remark` 是否仍出现在表单：**未在源码确认**。

## 6. 接口一览

| 类型 | 动词 | 路径 | 权限 | 返回 |
|------|------|------|------|------|
| 标准 CRUD / 列表 | GET、POST | `/Nodes/ProductPackage`、`/Nodes/ProductPackage/Index`、`/Nodes/ProductPackage/Add`、`/Nodes/ProductPackage/Edit`、`/Nodes/ProductPackage/Detail`、`/Nodes/ProductPackage/Delete`，以及 Cube 内置 `GetPage`、`Get`、`ExportExcel`、`ExportJson` | Cube `[EntityAuthorize]` 默认 | 页面或 JSON |
| 自定义 Action | — | **无** public 自定义 Action 方法 | — | — |

`Search` 为 `protected override`，经标准列表/GetPage/导出入口触发（`ProductPackageController.cs:58-66`），不单独暴露路径。

WebApi 侧标准 meta 路径：`Nodes/ProductPackage/meta`（`Stardust.WebApiTests/Areas/NodesTests.cs:29`）。

## 7. WebApi 差异

| 项 | MVC | WebApi |
|----|-----|--------|
| 基类 | `EntityController<ProductPackage>`（`ProductPackageController.cs:17`） | `NodesEntityController<ProductPackage>`（`Stardust.WebApi/Areas/Nodes/Controllers/ProductPackageController.cs:17`） |
| `ListFields` | `RemoveCreateField().RemoveRemarkField()` | 相同（`Stardust.WebApi/Areas/Nodes/Controllers/ProductPackageController.cs:24`） |
| `Search` | `releaseId`、`dtStart`、`dtEnd`、`Q` → `ProductPackage.Search` | 逻辑一致（`Stardust.WebApi/Areas/Nodes/Controllers/ProductPackageController.cs:40-47`） |
| `LogOnChange` | 未设置（注释 `//LogOnChange = true`，`ProductPackageController.cs:21`） | 同左（`Stardust.WebApi/Areas/Nodes/Controllers/ProductPackageController.cs:21`） |
| 注释中的列表链接列 | MVC 静态块含已注释的 Code、devices、Kind、TraceId 配置（`ProductPackageController.cs:26-42`） | WebApi 静态块**无**对应注释段（`Stardust.WebApi/Areas/Nodes/Controllers/ProductPackageController.cs:19-25`） |
| `SaveFile` 上传副作用 | MVC 有（`ProductPackageController.cs:71-84`，2026-11-02 `ff63355c` 新增） | **2026-11-04 复核发现缺失并已补齐**：同构实现（写 `FileHash`/`Size`、`Source` 相对地址、返回 null 防物理路径覆盖） |

**自定义 Action**：MVC 与 WebApi 均无 public 自定义 Action。

**结论**：`Search` 在 WebApi 有对应重写，**无缺失 Action**。行为差异主要为 MVC/WebApi 基类不同；WebApi 控制器文件 `namespace` 仍为 `Stardust.Web.Areas.Nodes.Controllers`（`Stardust.WebApi/Areas/Nodes/Controllers/ProductPackageController.cs:12`），路由前缀以 WebApi 项目注册为准，**未在源码确认**与 MVC URL 是否同路径。


### 2026-11-04 WebApi 补齐记录

- 2026-11-04 复核：无自定义 Action，`Search`（releaseId/日期/Q）/ `ListFields` 一致，**无需改动**。
- MVC 静态块注释代码（Code/devices/Kind/TraceId 列）未启用，无对应行为，WebApi 不回补注释。
- **2026-11-04 二次复核（lead）**：发现 MVC `SaveFile` 上传副作用（`ff63355c` 于盘点日 2026-11-02 新增）未同步 WebApi——首次盘点后 MVC 侧演进、两边未跟上。已在 WebApi 补同构实现（写 `FileHash`/`Size`、`Source=/cube/file?id=…` 相对地址，返回 null 防物理路径覆盖）；本文 §3/§5/§7 相应过时表述已更正。验证=build Release 0 错误 + 6681 重启后上传冒烟（见状态总表 §5）。
## 8. 新前端必须保留

- [ ] 侧栏「产品发布包」列表入口（`[Menu(20, true)]`，区域「节点管理」）
- [ ] 产品版本列表列「发布包」→ `/Nodes/ProductPackage?releaseId={Id}`，内嵌 `_frame`
- [ ] 列表列：§4 所列字段；不在列表展示创建信息列与 `Remark`/`Description`
- [ ] 列表查询：后端支持 `releaseId`、`dtStart`、`dtEnd`、`Q`（`ProductPackageController.cs:58-65`）；旧 MVC 无定制搜索 cshtml，新前端需设计等价筛选或确认 Cube 默认行为
- [ ] 标准新增、编辑、详情、删除
- [ ] 表单字段全集（含 `ReleaseId`、OS/架构/运行时、文件名、升级源 zip、大小、哈希、预安装、执行命令）；保存走实体 `Valid` 与拦截器
- [ ] 删除产品版本时级联删除其发布包（在 ProductRelease 流程保留，非本页独有）
- [ ] 三条导航（应用、节点、项目）**不**需要链入本页（源码无链接）；侧栏与产品版本列为主要入口

## 9. 证据

- `Stardust.Web/Areas/Nodes/Controllers/ProductPackageController.cs`
- `Stardust.WebApi/Areas/Nodes/Controllers/ProductPackageController.cs`
- `Stardust.Web/Areas/Nodes/Controllers/ProductReleaseController.cs`
- `Stardust.Web/Areas/Nodes/NodesArea.cs`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Cube/NewLife.Cube/ViewModels/FieldCollection.cs`
- `Stardust.Data/Nodes/产品发布包.cs`
- `Stardust.Data/Nodes/产品发布包.Biz.cs`
- `Stardust.WebApiTests/Areas/NodesTests.cs`

（已确认：`Stardust.Web/Areas/Nodes/Views/ProductPackage` 目录不存在，无 `.cshtml` 文件。）

### 2026-12-30 入口与列表调整

- 侧栏不再展示「产品发布包」：MVC/WebApi 控制器菜单改为 `[Menu(20, false, Searchable = false, LastUpdate = "20261230")]`，原有菜单记录会在启动扫描时隐藏；入口统一为产品版本列表的「发布包」列（已前移到版本号后），仍以 `_frame` 打开 `ProductPackage?releaseId={Id}`。
- 列表隐藏升级源（`Source`）与文件哈希（`FileHash`），表单保留上传与生成逻辑。
- 目标运行时仍存内部匹配码，列表改用与发布中心一致的小写短名称：`net4.5`、`net4.6.2`、`net4.8.1`（按包名还原）、`netcoreapp3.1`、`net10.0`、`net11.0` 等。
- 总包识别时，无平台后缀的 StarAgent `tar.gz` 归为 Linux 通用架构，`zip` 保持通用；显式 OS/RID 后缀优先。后台修复服务会把旧规则登记的 StarAgent `tar.gz` 通用记录更新为 Linux。
