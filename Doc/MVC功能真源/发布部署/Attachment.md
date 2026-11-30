# 附件（Deployment/Attachment）

> 块：发布部署  
> MVC：`Stardust.Web/Areas/Deployment/Controllers/AttachmentController.cs`  
> WebApi：`Stardust.WebApi/Areas/Deployment/Controllers/AttachmentController.cs`（2026-11-04 对照：与 MVC 逐行一致）
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(50, true, Icon = "fa-table")]`（`Stardust.Web/Areas/Deployment/Controllers/AttachmentController.cs:15`），`true` 表示进入发布中心区域菜单；区域显示名为「发布中心」（`Stardust.Web/Areas/Deployment/DeploymentArea.cs:8`）。实体说明为「附件。用于记录各系统模块使用的文件，可以是Local/NAS/OSS等，对应魔方附件表」（`Stardust.Data/Deployment/附件.cs:16-19`）。

本页在魔方标准列表中查看与管理部署域附件元数据（业务分类、路径、哈希、启用状态、下载统计等），供运维核对各模块上传或登记的文件记录。控制器无自定义 Action，仅重写 `Search` 以支持多条件查询；列表隐藏创建信息列与备注列，并为 `TraceId` 配置追踪链接。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Deployment/Attachment` | Cube 标准 Index；控制器无自定义 Index |
| 新增 | `/Deployment/Attachment/Add` | Cube 标准 Add；控制器未设置 `EnableAdd = false` |
| 编辑 | `/Deployment/Attachment/Edit?Id={Id}` | Cube 标准 Edit |
| 详情 | `/Deployment/Attachment/Detail?Id={Id}` | Cube 标准 Detail（是否暴露入口：未在源码确认） |

视图目录 `Stardust.Web/Areas/Deployment/Views/Attachment` **不存在**，无 `Index.cshtml`、`_List_Search.cshtml`、`_Form_*.cshtml`；列表与表单 UI 为 Cube 默认视图。

### 谁链进来

| 来源 | 页签/文案 | URL | 文件:行号 |
|------|-----------|-----|-----------|
| 发布中心菜单 | `[Menu(50, true)]` 对应实体菜单项 | `/Deployment/Attachment` | `AttachmentController.cs:15` |
| `_App_Nav.cshtml` | — | 未链到本页（已读全文，无 `Attachment` 字样） | `Stardust.Web/Views/Shared/_App_Nav.cshtml` |
| `_Node_Nav.cshtml` | — | 未链到本页（已读全文，无 `Attachment` 字样） | `Stardust.Web/Views/Shared/_Node_Nav.cshtml` |
| `_Project_Nav.cshtml` | — | 未链到本页（已读全文，无 `Attachment` 字样） | `Stardust.Web/Views/Shared/_Project_Nav.cshtml` |

仓库内其它 MVC 文件未检索到指向 `/Deployment/Attachment` 的链接（已对 `Stardust.Web` 全文检索 `Attachment` 控制器路径）。

### 本页链出去

| 列/按钮文案 | 目标 URL | 打开方式 | 文件:行号 |
|-------------|----------|----------|-----------|
| 追踪（`TraceId` 列，`ListFields.TraceUrl("TraceId")`） | 未在源码确认（`TraceUrl` 扩展实现不在本仓库 Stardust 子树） | 未在源码确认 | `AttachmentController.cs:42` |
| 网址（`Url` 字段列，若列表展示为普通字段） | 字段值本身是否为外链：未在源码确认 | 未在源码确认 | 实体 `Url` 定义见 `Stardust.Data/Deployment/附件.cs:123-129`；控制器未配置列链接 |

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| F01 | 打开发布中心「附件」列表 | 菜单 `[Menu(50, true)]` | GET `/Deployment/Attachment` | Cube 默认分页 Query | 渲染 Cube 默认列表 | 未在源码确认鉴权失败表现 |
| F02 | 浏览分页列表 | Cube 默认分页 | GET `/Deployment/Attachment`（及 GetList 等 API） | `pageIndex`、`pageSize`、排序等 | 返回当前页 `Attachment.Search(...)` 结果 | 标准 Cube 行为 |
| F03 | 标准 Cube 增删改查与导出 | Cube 默认工具栏/行操作 | Index / GetPage / Get / Add / Edit / Delete / ExportExcel / ExportJson 等 | 实体表单字段或主键 | 读写 `Attachment` 表；列表查询走 `Search` 重写（`AttachmentController.cs:58-68`） | 无 `OnInsert` / `OnUpdate` / `Valid` / `OnActionExecuting` 重写；保存时实体 `Valid` 截断过长 `FileName`/`Title`（`Stardust.Data/Deployment/附件.Biz.cs:48-62`） |
| F04 | 带 Query 条件刷新列表数据 | Cube 列表查询（是否有对应搜索 UI：见 §4） | GET `/Deployment/Attachment` / GetList | `category`、`extension`、`filePath`、`enable`、`dtStart`、`dtEnd`、`Q` 及分页 | 调用 `Attachment.Search(category, extension, filePath, enable, start, end, key, page)`（`AttachmentController.cs:60-68`、`Stardust.Data/Deployment/附件.cs:335-346`）：非空 `category`/`extension`/`filePath` 等值相等过滤；`enable` 可空布尔；`dtStart`/`dtEnd` 转为时间后用于 `Id` 雪花区间 `Between`（`:343`）；`Q` 非空时 `SearchWhereByKeys(key)`（`:344`，具体匹配字段未在本实体重写，未在源码确认） | 本页无 `_List_Search.cshtml`，用户是否能在页面上填写上述参数：未在源码确认 |
| F05 | 打开追踪（TraceId 列） | 列表 TraceId 链接列 | 未在源码确认 | `TraceId` | MVC 由 `ListFields.TraceUrl("TraceId")` 配置（`AttachmentController.cs:42`） | URL 模板不在本仓库 |

## 4. 列表

### 搜索控件（以 cshtml 为准）

无。视图目录 `Stardust.Web/Areas/Deployment/Views/Attachment` 不存在，无 `_List_Search.cshtml` 或其它本控制器视图片段。

`Search` 在控制器侧读取的 Query 参数（是否在页面上有控件未确认）：`category`、`extension`、`filePath`、`enable`、`dtStart`、`dtEnd`、`Q`（`AttachmentController.cs:60-68`）。

### 列

**显式从列表移除**

| 移除方式 | 字段名 | 说明 | 文件:行号 |
|----------|--------|------|-----------|
| `RemoveCreateField()` | `CreateUserID`、`CreateUser`、`CreateUserName`、`CreateTime`、`CreateIP` | 扩展定义见 `Cube/NewLife.Cube/ViewModels/FieldCollection.cs:344-347` | `AttachmentController.cs:24` |
| `RemoveRemarkField()` | `Remark`、`Description` | 同上 `:362-366` | `AttachmentController.cs:24` |

**显式增加或改写的列**

| 列名/表头 | 字段 | 展示与链接 | 文件:行号 |
|-----------|------|------------|-----------|
| 追踪 | `TraceId` | `ListFields.TraceUrl("TraceId")` | `AttachmentController.cs:42` |

**实体其余字段（未在 `RemoveField` 中移除，默认参与 Cube 列表元数据）**

编号（Id）、业务分类（Category）、业务主键（Key）、标题（Title）、文件名（FileName）、扩展名（Extension）、文件大小（Size）、内容类型（ContentType）、路径（FilePath）、哈希（Hash）、启用（Enable）、上传时间（UploadTime）、网址（Url）、来源（Source）、下载次数（Downloads）、最后下载（LastDownload）、更新者（UpdateUser）、更新用户（UpdateUserID）、更新地址（UpdateIP）、更新时间（UpdateTime）——中文名见 `Stardust.Data/Deployment/附件.cs` 各 `[DisplayName]`。

列在页面上的**完整顺序**与是否隐藏 Id 等：依赖 Cube GetPage 下发，本页无自定义 `Index.cshtml`，**未在源码确认**。

### 行操作

无 `_List_Toolbar_Custom.cshtml` 或行内自定义按钮；除 TraceId 链接列外是否有 Cube 默认「编辑/删除/详情」：**未在源码确认**。

### 工具栏

无本控制器自定义 `_List_Toolbar_*.cshtml`；是否展示 Cube 默认「新增/导出/刷新」等：**未在源码确认**。列表已 `RemoveCreateField()` 仅影响**列**，不等价于禁用新增（对比 `AppOnline` 的 `EnableAdd = false`，本控制器无此设置）。

### 图表

无。

## 5. 表单与副作用

无 `_Form_*.cshtml`；控制器无 `OnInsert` / `OnUpdate` / `Valid` 重写。

实体层 `Attachment.Valid` 在保存时若 `FileName`/`Title` 超长则截断（`Stardust.Data/Deployment/附件.Biz.cs:56-60`）。静态构造注册拦截器 `UserInterceptor`、`TimeInterceptor`、`IPInterceptor`（`:40-43`），创建/更新用户与时间等由拦截器写入：**未在源码确认**与本页表单的字段只读关系。

`Stardust.Data.Deployment.Attachment` 未重写 `OnDelete` 同步删物理文件（与 `NewLife.Cube.Entity.Attachment` 不同）；本页删除记录是否仅删库表行：**未在源码确认**是否另有文件清理任务。

## 6. 接口一览

| 接口 | 说明 | 权限 | 返回 |
|------|------|------|------|
| 标准 Cube 列表与 CRUD | Index / GetPage / GetList / Get / Add / Edit / Delete / Export 等 | 未在源码确认 | 分页 JSON、视图或标准 Cube 响应 |
| `Search`（protected 重写） | 列表、导出、分享页等共用的数据查询 | 继承 `EntityController` | `IEnumerable<Attachment>`（`AttachmentController.cs:58-68`） |

无 `public` 自定义 Action 方法。

## 7. WebApi 差异

| 项 | MVC | WebApi |
|----|-----|--------|
| 控制器正文 | `Stardust.Web/Areas/Deployment/Controllers/AttachmentController.cs` | `Stardust.WebApi/Areas/Deployment/Controllers/AttachmentController.cs` 与 MVC **逐行一致**（含 `Search`、`ListFields` 静态配置） |
| 命名空间 | `Stardust.Web.Areas.Deployment.Controllers` | 文件内仍为 `Stardust.Web.Areas.Deployment.Controllers`（`:12`），与 WebApi 项目路径不一致，属复制遗留 |
| `ListFields.TraceUrl("TraceId")` | 依赖 MVC 侧 Cube 完整 `TraceUrl` 扩展 | API 版为 shim，仅 `GetField("TraceId")`（`Stardust.WebApi/Compatibility/WebApiCompatExtensions.cs:17-18`），追踪列跳转 URL 与 MVC 可能不一致 |

**无缺失自定义 Action**（二者均无 public 自定义 Action）。差异仅为 TraceUrl 行为与 WebApi 文件命名空间标注。

### 2026-11-04 WebApi 补齐记录

- 对照：控制器与 MVC 逐行一致（`Search` 的 category/extension/filePath/enable/时间雪花区间/Q；`RemoveCreateField().RemoveRemarkField()`）。
- 结论：无缺失 Action，无需修改。
- 不补（横切）：MVC `LocalizedTraceUrl("TraceId")` 在 WebApi 为 `TraceUrl` shim（追踪列无服务端跳转 Url）。
- 验证：`dotnet build Stardust.WebApi/Stardust.WebApi.csproj -c Release --no-restore` **0 错误**（2026-11-04）。
- 差距矩阵全文：`.temp/gap/deploy.md`

## 8. 新前端必须保留

- [ ] 发布中心菜单 `[Menu(50, true)]` 进入 `/Deployment/Attachment`
- [ ] 列表列：隐藏创建信息列（CreateUserID、CreateUser、CreateTime、CreateIP 等，等价 `RemoveCreateField`）
- [ ] 列表列：隐藏备注（Remark，等价 `RemoveRemarkField`）
- [ ] 列表列：TraceId 追踪链接（与 MVC `TraceUrl("TraceId")` 行为对齐）
- [ ] 列表查询：`category`、`extension`、`filePath`、`enable`、`dtStart`、`dtEnd`、`Q` 与 `Attachment.Search` 语义一致（`dtStart`/`dtEnd` 为 Id 雪花区间，非 UploadTime）
- [ ] 标准 CRUD 与导出（Cube 默认能力；本控制器未禁新增）
- [ ] 保存时实体 Valid 对 FileName/Title 的长度截断

## 9. 证据

- `Stardust.Web/Areas/Deployment/Controllers/AttachmentController.cs`
- `Stardust.WebApi/Areas/Deployment/Controllers/AttachmentController.cs`
- `Stardust.Web/Areas/Deployment/DeploymentArea.cs`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Stardust.Data/Deployment/附件.cs`
- `Stardust.Data/Deployment/附件.Biz.cs`
- `Cube/NewLife.Cube/ViewModels/FieldCollection.cs`
- `Stardust.WebApi/Compatibility/WebApiCompatExtensions.cs`
