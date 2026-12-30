# 产品版本（Nodes/ProductRelease）

> 块：节点代理
> MVC：`Stardust.Web/Areas/Nodes/Controllers/ProductReleaseController.cs`
> WebApi：`Stardust.WebApi/Areas/Nodes/Controllers/ProductReleaseController.cs`
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(42)]`（`ProductReleaseController.cs:13`），未写 `false`，默认进侧栏；所属区域为「节点管理」`NodesArea`（`NodesArea.cs:8-9`）。类注释为「产品版本管理。产品发布版本，一个版本包含多个面向不同.NET运行时的包」（`ProductReleaseController.cs:12`）。

维护产品发布版本（版本号、产品编码、启用/强制、升级通道、预安装与执行命令等）：一个版本下挂多条 `ProductPackage`（面向不同运行时与平台的安装包）；列表可跳转该版本的发布包列表与审计日志。删除版本时会连带删除其下全部发布包。变更写入审计（`LogOnChange`）。服务端升级路径通过 `ProductRelease.GetValids` / `MatchPackage` 与 `NodeOnline.UpgradeTo` 等使用本表数据（本控制器仅 CRUD，不实现下发升级）。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL |
|------|-----|
| 列表 | `/Nodes/ProductRelease` |
| 新增 | `/Nodes/ProductRelease/Add` |
| 编辑 | `/Nodes/ProductRelease/Edit?Id={id}` |
| 详情 | `/Nodes/ProductRelease/Detail?id={id}` |

视图目录 `Stardust.Web/Areas/Nodes/Views/ProductRelease/` 现有 `_List_Toolbar_Custom.cshtml`（上传发布总包入口）与 `UploadBundle.cshtml`（自定义上传页）；列表与常规新增/编辑仍沿用 Cube 默认视图，无 `_List_Search.cshtml`、`_Form_*.cshtml` 等定制片段。

### 谁链进来

| 来源 | 页签/文案 | URL |
|------|-----------|-----|
| 应用导航 `_App_Nav.cshtml` | — | **无**指向 `/Nodes/ProductRelease` 的链接（全文无 `ProductRelease`，`_App_Nav.cshtml:1-122`） |
| 节点导航 `_Node_Nav.cshtml` | — | **无**（页签含节点名、在线、历史、命令、性能、框架推荐、应用在线、应用发布，`_Node_Nav.cshtml:19-30`，无产品版本） |
| 项目导航 `_Project_Nav.cshtml` | — | **无**（页签含节点、节点在线、Redis 节点、应用、应用在线、监控、配置、发布，`_Project_Nav.cshtml:16-24`，无产品版本） |

侧栏 `[Menu(42)]` 为**未在源码确认**文案的其他入口；`Stardust.Web` 内除本控制器列表链出项外，无硬编码链到 `/Nodes/ProductRelease` 的引用。

### 本页链出去

| 入口 | 目标 |
|------|------|
| 列「发布包」（Packages） | `/Nodes/ProductPackage?releaseId={Id}`，`_frame`（`ProductReleaseController.cs:32-36`） |
| 列「审计日志」（Log） | `/Admin/Log?category=产品版本&linkId={Id}`，`_frame`（`ProductReleaseController.cs:40-44`） |

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| R01 | 打开产品版本列表 | 侧栏 `[Menu(42)]` | GET `/Nodes/ProductRelease` | Cube 分页 | 渲染 Cube 默认列表（无本控制器定制 cshtml） | 未在源码确认权限粒度 |
| R02 | 条件查询列表 | Cube 默认列表请求（无本页搜索 cshtml） | GET `/Nodes/ProductRelease` | 若 URL/分页携带则生效：`productCode`、`enable`、`force`、`channel`、`dtStart`、`dtEnd`、`q`（`ProductReleaseController.cs:54-60`）；`Search` 另读 `version` 但未传入 `ProductRelease.Search`（`ProductReleaseController.cs:53`、`64`） | `channel <= 0` 时改为 `-1`（不按通道过滤，`ProductReleaseController.cs:62`）；调用 `ProductRelease.Search(productCode, force, channel, enable, start, end, key, p)`（`ProductReleaseController.cs:64`；`产品版本.cs:265-276`） | 无对应 UI 控件时用户通常无法填全上述参数；日期未填时 `Between` 行为依赖 XCode 默认，**未在源码确认** |
| R03 | 新增产品版本 | 列表工具栏「添加」（Cube 默认，**未在源码确认**文案） | GET+POST `/Nodes/ProductRelease/Add` | 表单字段（Cube 默认，见 §5） | 写入 `ProductRelease`；实体 `Valid` 走基类与拦截器（`产品版本.Biz.cs:54-80`）；`LogOnChange=true`（`ProductReleaseController.cs:19`） | 验证失败抛错（Cube/`Valid`）；`Version` 有唯一索引 `IU_ProductRelease_Version`（`产品版本.cs:20`），重复版本号插入失败，**未在源码确认**错误文案 |
| R04 | 编辑产品版本 | 行操作编辑（Cube 默认） | GET+POST `/Nodes/ProductRelease/Edit?Id=` | `Id` + 表单 | 同 R03 | 无 Update 权限时 Cube 授权拦截，**未在源码确认**文案 |
| R05 | 查看详情 | 行操作详情（Cube 默认） | GET `/Nodes/ProductRelease/Detail?id=` | `id` | Cube 默认详情页 | **未在源码确认** |
| R06 | 删除产品版本 | 行操作删除（Cube 默认） | POST `/Nodes/ProductRelease/Delete` | `keys` | `OnDelete`：`ProductPackage.FindAllByReleaseId` 逐条 `Delete`，再 `base.OnDelete`（`ProductReleaseController.cs:67-76`） | **未在源码确认**是否禁止删除仍有关联在线升级任务的版本 |
| R07 | 打开发布包列表 | 列表列「发布包」 | GET `/Nodes/ProductPackage?releaseId={Id}` | `releaseId` | 内嵌 `_frame` 打开 `ProductPackage` 列表；该控制器 `Search` 按 `releaseId` 过滤（`ProductPackageController.cs:60-65`） | **未在源码确认** ProductPackage 页权限 |
| R08 | 打开审计日志 | 列表列「审计日志」 | GET `/Admin/Log?category=产品版本&linkId={Id}` | `linkId` | 内嵌 `_frame` 打开管理端日志 | **未在源码确认** Log 页权限 |

## 4. 列表

### 搜索控件（以本页 cshtml 为准）

视图目录未提供定制搜索视图，**未画出**任何定制搜索控件。

`ProductReleaseController.Search` 读取 `version`、`productCode`、`enable`、`force`、`channel`、`dtStart`、`dtEnd`、`q`（`ProductReleaseController.cs:53-60`），但无本控制器视图目录内 cshtml 作为 UI 证据；其中 `version` 读取后**未**参与 `ProductRelease.Search` 调用（`ProductReleaseController.cs:53`、`64`）。Cube 默认列表是否带与上述参数同名的控件，**未在源码确认**。

### 列

静态构造：`ListFields.Clear()` 后按白名单重建（`ProductReleaseController.cs:23-29`）；`RemoveCreateField()` 移除 `CreateUserID`、`CreateUser`、`CreateUserName`、`CreateTime`、`CreateIP`（`ProductReleaseController.cs:21`；`Cube/NewLife.Cube/ViewModels/FieldCollection.cs:344-348`）；`RemoveRemarkField()` 移除默认 `Remark`、`Description` 后又在白名单中加回 `Remark`（`ProductReleaseController.cs:21`、`25`；`FieldCollection.cs:362-366`）。

| 列/显示名 | 字段或虚拟列 | 行为 |
|-----------|--------------|------|
| 编号 | Id | 默认 |
| 版本号 | Version | 默认 |
| 产品编码 | ProductCode | 默认 |
| 启用 | Enable | 默认 |
| 强制 | Force | 默认 |
| 升级通道 | Channel | 默认（枚举 `NodeChannels`：Release=1、Beta=2、Develop=3，`节点版本.Biz.cs:15-24`） |
| 备注 | Remark | 默认 |
| 创建时间 | CreateTime | 默认（创建者等创建列已移除，仍展示 `CreateTime`） |
| 更新时间 | UpdateTime | 默认 |
| 发布包 | Packages（锚在 `Remark` 位置） | 链 `ProductPackage?releaseId={Id}`，`_frame`（`ProductReleaseController.cs:32-36`） |
| 审计日志 | Log（锚在 `UpdateTime` 位置） | 链 `/Admin/Log?category=产品版本&linkId={Id}`，`_frame`（`ProductReleaseController.cs:40-44`） |

列表**不展示**：`Preinstall`、`Executor`、`CreateUserID`、`CreateIP`、`UpdateUserID`、`UpdateIP` 及创建者姓名等已移除列。

### 行操作

本目录无 `_List_Data` 定制。Cube 默认行操作（编辑、删除、详情等）**未在源码确认**具体按钮文案。

### 工具栏

本目录现有 `_List_Toolbar_Custom.cshtml`，仅提供「上传发布总包」入口；无 `_List_Toolbar_Batch.cshtml`。Cube 默认「添加」等工具栏**未在源码确认**。

### 图表

无。

## 5. 表单与副作用

无 `_Form_*.cshtml` 定制，新增/编辑为 Cube 默认表单。列表未展示的 `Preinstall`、`Executor` 等字段仍在实体上，表单是否展示依赖 Cube 默认（**未在源码确认**是否隐藏扩展类字段）。

| 副作用 | 说明 | 证据 |
|--------|------|------|
| 删除级联 | 删除版本前删除全部 `ProductPackage`（同 `ReleaseId`） | `ProductReleaseController.cs:69-74` |
| 审计 | `LogOnChange = true` | `ProductReleaseController.cs:19` |
| 拦截器 | 实体静态注册 `UserInterceptor`、`TimeInterceptor`、`IPInterceptor` | `产品版本.Biz.cs:43-45` |
| 保存校验 | `Valid` 主要调用基类，无额外业务修正 | `产品版本.Biz.cs:54-80` |
| 产品编码下拉 | 实体提供 `GetProductCodeList()` 字段缓存，供 Cube 前台下拉，**未在源码确认**本表单是否绑定 | `产品版本.Biz.cs:124-131` |

无上传附件、无加密字段、无保存时自动创建其他表记录的控制器级逻辑。

## 6. 接口一览

| 类型 | 动词 | 路径 | 权限 | 返回 |
|------|------|------|------|------|
| 标准 CRUD | GET/POST | `/Nodes/ProductRelease`、`/Add`、`/Edit`、`/Detail`、`/Delete` 等 | Cube `[EntityAuthorize]` 默认 | 页面或 JSON |
| 自定义 Action | GET/POST | `/Nodes/ProductRelease/UploadBundle` | 需新增权限，POST 带防伪令牌 | 上传页或导入结果页；详见 §10 |

`Search`、`OnDelete` 为受保护重写，经标准列表/删除入口触发，不单独暴露路径。

WebApi 侧标准 meta：`Nodes/ProductRelease/meta`（`Stardust.WebApiTests/Areas/NodesTests.cs:30`）。

## 7. WebApi 差异

| 项 | MVC | WebApi |
|----|-----|--------|
| 基类 | `EntityController<ProductRelease>`（`ProductReleaseController.cs:15`） | `NodesEntityController<ProductRelease>`（`Stardust.WebApi/Areas/Nodes/Controllers/ProductReleaseController.cs:15`） |
| `ListFields` / 发布包列 / 审计列 | 有 | 有（静态块一致，`WebApi` 文件 `17-45`） |
| `LogOnChange` | `true` | `true`（`WebApi` 文件 `19`） |
| `Search` | 有 | 有（逻辑一致，`WebApi` 文件 `51-64`） |
| `OnDelete` 删发布包 | 有 | 有（`WebApi` 文件 `67-76`） |

**自定义 Action**：无。

**结论**：自定义 Action 无；`Search`、`OnDelete` 在 WebApi 均有对应重写，**无缺失 Action**。行为差异仅为 MVC/WebApi 基类不同；WebApi 控制器文件 `namespace` 仍为 `Stardust.Web.Areas.Nodes.Controllers`（`Stardust.WebApi/Areas/Nodes/Controllers/ProductReleaseController.cs:10`），路由前缀以 WebApi 项目注册为准，**未在源码确认**与 MVC URL 是否同路径。


### 2026-11-04 WebApi 补齐记录

- 2026-11-04 复核：`Search` / `OnDelete`（级联删发布包）/ `LogOnChange` 逐一 diff 对照，逻辑一致，无自定义 Action，**无需改动**。
- 基类差异（`EntityController` → `NodesEntityController`）为 WebApi 适配层，无行为差。
## 8. 新前端必须保留

- [ ] 侧栏产品版本列表入口（`[Menu(42)]`，区域「节点管理」）
- [ ] 列表列全集（§4）及不在列表展示 `Preinstall`、`Executor`、创建者信息与 `CreateIP`、`UpdateUserID`、`UpdateIP`
- [ ] 列表列「发布包」→ `/Nodes/ProductPackage?releaseId={Id}`，内嵌 `_frame`
- [ ] 列表列「审计日志」→ `/Admin/Log?category=产品版本&linkId={Id}`，内嵌 `_frame`
- [ ] 标准新增/编辑/详情/删除
- [ ] 删除版本时连带删除其下全部 `ProductPackage`
- [ ] 列表查询：后端支持 `productCode`、`enable`、`force`、`channel`、`dtStart`、`dtEnd`、`q`（`ProductReleaseController.cs:54-64`）；旧 MVC 无定制搜索 cshtml；`version` 参数当前**不生效**于查询，新前端若提供版本号筛选需对齐后端或扩展 `Search`
- [ ] 保存：变更审计（LogOnChange）；实体拦截器行为；`Version` 唯一约束
- [ ] 三条导航（应用/节点/项目）**不**需要链入本页（源码无链接）；侧栏菜单为独立入口

## 9. 证据

- `Stardust.Web/Areas/Nodes/Controllers/ProductReleaseController.cs`
- `Stardust.WebApi/Areas/Nodes/Controllers/ProductReleaseController.cs`
- `Stardust.Web/Areas/Nodes/Controllers/ProductPackageController.cs`
- `Stardust.Web/Areas/Nodes/NodesArea.cs`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Cube/NewLife.Cube/ViewModels/FieldCollection.cs`
- `Stardust.Data/Nodes/产品版本.cs`
- `Stardust.Data/Nodes/产品版本.Biz.cs`
- `Stardust.Data/Nodes/节点版本.Biz.cs`（`NodeChannels` 枚举）
- `Stardust.WebApiTests/Areas/NodesTests.cs`

（视图目录现有 `_List_Toolbar_Custom.cshtml` 与 `UploadBundle.cshtml`，见 §10。）

## 10. 2026-12-30 发布总包上传

- 列表工具栏新增「上传发布总包」，进入 `GET /Nodes/ProductRelease/UploadBundle`；表单提交 `POST /Nodes/ProductRelease/UploadBundle`（需新增权限，带防伪令牌）。
- 表单填写升级通道、启用、强制升级、备注并上传外层 `.zip`；版本号不再手填，由 `ProductPackageBundle.ParseReleaseVersion` 从外层文件名读取（如 `StarAgent_v2.0.2026.1230.zip` → `v2.0.2026.1230`）。一个总包创建一个新 `ProductRelease`；版本已存在时由 `NextVersion` 自动追加 `B`、`C`、`D`…（`Z` 后 `AA`、`AB`…），不覆盖旧版本或旧发布包。
- 平台用 `ProductPackageBundle.Parse` 识别内部 `staragent*.zip` / `staragent*.tar.gz`：支持 `staragent10.zip`、`staragent80.tar.gz` 等通用包、`staragent10-win-x64-aot.zip` 等 RID 包，以及 `staragent-go-linux-amd64.zip` 等原生包；产品编码按内部包自动识别（`StarAgent`/`StarAgent-Go`/`StarAgent-Rust`/`StarAgent-Cpp`），混放多个产品族时拒绝。直接包含 `StarAgent.dll` 等程序文件的 zip 会被识别为单个产品包，提示到「产品发布包」页上传；忽略说明文件与 macOS 元数据，重名、空包、无法识别时在写库前拒绝。
- 每个内部包保存为 Cube 附件并生成一条新的 `ProductPackage`（同一 `ReleaseId`）；写库中途失败时回滚本次版本、发布包与附件。附件统一经 `/cube/file?id=...` 与安装页短链 `/d/{下载码}` 签发短时令牌下载。
- 本次上传动作先只在 MVC 后台提供，WebApi 尚未同步。
