# SSL证书（Deployment/SslCertificate）

> 块：发布部署
> MVC：`Stardust.Web/Areas/Deployment/Controllers/SslCertificateController.cs`
> WebApi：`Stardust.WebApi/Areas/Deployment/Controllers/SslCertificateController.cs`（2026-11-04 对照：与 MVC 逐字节一致）
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(10, true, Icon = "fa-table")]`（`Stardust.Web/Areas/Deployment/Controllers/SslCertificateController.cs:15`），第二参数 `true` 表示进系统菜单；所属区域显示名为「发布中心」（`Stardust.Web/Areas/Deployment/DeploymentArea.cs:8`）。实体说明为「SSL证书。HTTPS证书管理，支持多域名、自动续期、多格式导出」（`Stardust.Data/Deployment/SSL证书.cs:16-19`）。

本页维护 HTTPS 证书元数据与多格式证书文件（PFX/CRT/KEY/PEM），配置域名匹配、启用、自动续期与过期时间等，供部署与网关侧按域名选用证书。控制器无自定义 Action，列表与表单沿用 Cube 默认；无独立视图目录。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Deployment/SslCertificate` | Cube 标准 Index；区域路由前缀 `Deployment`（`DeploymentArea.cs:12`） |
| 新增 | `/Deployment/SslCertificate/Add` | Cube 标准 Add |
| 编辑 | `/Deployment/SslCertificate/Edit` | Cube 标准 Edit（常见 Query `Id`） |
| 删除 | `/Deployment/SslCertificate/Delete` | Cube 标准 Delete |

无自定义 Action URL。

### 谁链进来

| 来源 | 页签/文案 | URL | 证据 |
|------|-----------|-----|------|
| 系统菜单 | SSL证书（区域「发布中心」下，`[Menu(10, true)]`） | `/Deployment/SslCertificate` | `SslCertificateController.cs:15-16` |
| `_App_Nav.cshtml` | — | 未链到本页 | 全文件无 `SslCertificate`；发布相关为 `AppDeploy`、`AppDeployVersion`、`AppDeployNode`（如 `:70-74`） |
| `_Node_Nav.cshtml` | — | 未链到本页 | 全文件无 `SslCertificate`；`:29` 为 `AppDeployNode` |
| `_Project_Nav.cshtml` | — | 未链到本页 | 全文件无 `SslCertificate`；`:24` 为 `AppDeploy` |

### 本页链出去

控制器静态构造中列表自定义链接均为注释，未启用（`SslCertificateController.cs:26-42`）。列表行是否链到 Edit、是否有列级外链：未在源码确认（无独立 cshtml，无 `ListFields` 活跃 Url 配置）。

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| SC-01 | 打开 SSL 证书列表 | 菜单「发布中心」下本页 | GET `/Deployment/SslCertificate`（Cube Index / GetPage） | 分页排序及可选 Query（见 SC-02） | 渲染 Cube 默认列表；数据来自 `Search` | Cube 全局鉴权：未在源码确认 |
| SC-02 | 列表高级查询 | 搜索提交或 URL 带参（搜索区控件见 §4） | GET `/Deployment/SslCertificate` | `autoRenew`、`enable`、`dtStart`、`dtEnd`、`Q`（`SslCertificateController.cs:60-66`） | 调用 `SslCertificate.Search(autoRenew, enable, start, end, key, p)`：按自动续期、启用、`NotAfter` 区间、关键字过滤（`Stardust.Data/Deployment/SSL证书.cs:324-333`） | `dtStart`/`dtEnd` 未填时 `Between` 实际效果：未在源码确认 |
| SC-03 | 新增证书 | Cube 列表工具栏「新增」或 Add 路由 | GET/POST `/Deployment/SslCertificate/Add` | 表单字段（见 §5） | 标准 Cube 插入；实体 `Valid`、Interceptor 见 SC-07、SC-08 | `Domain` 为空时校验失败（SC-07） |
| SC-04 | 编辑证书 | Cube 行操作「编辑」 | GET/POST `/Deployment/SslCertificate/Edit` | `Id` 及表单字段 | 标准 Cube 更新 | 同 SC-07 |
| SC-05 | 删除证书 | Cube 行操作「删除」 | POST `/Deployment/SslCertificate/Delete` | `Id` | 标准 Cube 删除 | 未在源码确认级联与权限 |
| SC-06 | 导出 Excel / Json、分享页等 | Cube 列表标准能力（若 UI 展示） | 由 Cube 框架发起，数据仍走 `Search` | 同 SC-02 查询参数 | 注释说明 `Search` 供「列表页查询、导出Excel、导出Json、分享页等使用」（`SslCertificateController.cs:52-57`） | 本页无 cshtml，导出按钮是否出现：未在源码确认 |
| SC-07 | 保存时校验域名 | 新增/编辑 POST | POST Add/Edit | 表单 `Domain` | `Domain` 为空抛 `ArgumentNullException(nameof(Domain))` | `Stardust.Data/Deployment/SSL证书.Biz.cs:64` |
| SC-08 | 保存时自动写入用户/时间/IP | 新增/编辑/删除落库 | POST Add/Edit/Delete | — | 实体 Meta 注册 `UserInterceptor`、`TimeInterceptor`、`IPInterceptor`（`SSL证书.Biz.cs:46-48`） | 未登录时 Interceptor 行为：未在源码确认 |

## 4. 列表

### 视图与壳

`Stardust.Web/Areas/Deployment/Views/SslCertificate` **不存在**（仓库内无该目录）。无 `Index.cshtml`、无 `_List_Search.cshtml`、无 `_List_Toolbar_Custom.cshtml`、无 `_List_Data*.cshtml`。列表壳、默认搜索区、工具栏、行操作文案均 **未在 cshtml 确认**，沿用 Cube 默认列表。

### 搜索控件（以 cshtml 为准）

无本控制器专用搜索片段。**未在 cshtml 确认** 任何搜索控件名称与布局。

`Search` 在控制器侧读取的参数（仅说明后端行为，**不代表**页面上已有对应控件）：`autoRenew`、`enable`、`dtStart`、`dtEnd`、`Q`（`SslCertificateController.cs:60-66`）。其中 `dtStart`/`dtEnd` 用于 `NotAfter` 区间（`SSL证书.cs:330`）；`Q` 非空时走 `SearchWhereByKeys(key)`（`:331`），SslCertificate 未重写该方法，关键字匹配字段：**未在源码确认**。

### 列

静态构造：`ListFields.RemoveCreateField().RemoveRemarkField()`（`SslCertificateController.cs:24`）。创建者/创建时间/创建地址及备注是否从列表移除、是否仍可在表单编辑：**未在源码确认** `RemoveCreateField`/`RemoveRemarkField` 的精确字段名（扩展方法定义不在本仓库）。

无其他 `RemoveField` / `AddListField` / 列 Url 的活跃配置（`:23-42` 均为注释）。

下列为实体字段 DisplayName，默认列表**可能**展示的列（顺序与是否隐藏敏感列：**未在源码确认**）：

| 列名（DisplayName） | 字段 | 证据 |
|---------------------|------|------|
| 编号 | Id | `Stardust.Data/Deployment/SSL证书.cs:28-32` |
| 域名 | Domain | `:35-40`（Master） |
| 启用 | Enable | `:43-48` |
| PFX文件 | PfxFile | `:51-56` |
| PFX密码 | PfxPassword | `:59-64` |
| 证书文件 | CrtFile | `:67-72` |
| 私钥文件 | KeyFile | `:75-80` |
| PEM文件 | PemFile | `:83-88` |
| 颁发者 | Issuer | `:91-96` |
| 使用者 | Subject | `:99-104` |
| 生效时间 | NotBefore | `:107-112` |
| 过期时间 | NotAfter | `:115-120` |
| 指纹 | Thumbprint | `:123-128` |
| 自动续期 | AutoRenew | `:131-136` |
| 证书提供商 | Provider | `:139-144` |
| 续期提前天数 | RenewDays | `:147-152` |
| 最后续期时间 | LastRenew | `:155-160` |
| 更新者 | UpdateUserId | `:189-196` |
| 更新时间 | UpdateTime | `:198-205` |
| 更新地址 | UpdateIP | `:207-214` |

### 行操作

无 `_List_Data_Action.cshtml`。标准 Cube 行操作（编辑、删除等）是否展示及文案：**未在源码确认**。

### 工具栏

无 `_List_Toolbar_Custom.cshtml`、无 `_List_Toolbar_Batch.cshtml`。自定义批量按钮：**无**。标准新增/导出等：**未在 cshtml 确认**。

### 图表

无。

## 5. 表单与副作用

| 项 | 说明 | 依据 |
|----|------|------|
| 文件字段 | `PfxFile`、`CrtFile`、`KeyFile`、`PemFile` 为 `ItemType = "file"` | `SSL证书.cs:55-87` |
| PFX 密码 | 列描述为「加密存储」 | `SSL证书.cs:59-63`；`SSL证书.Biz.cs` 与控制器内无加密实现：**未在源码确认** 是否另有框架层加密 |
| 域名必填 | 见 SC-07 | `SSL证书.Biz.cs:64` |
| 默认值 | `RenewDays` 默认 30 | `SSL证书.cs:151` |
| Interceptor | 创建/更新用户、时间、IP | `SSL证书.Biz.cs:46-48` |
| 控制器钩子 | 无 `OnInsert`/`OnUpdate`/`OnDelete`/`Valid` 重写；`LogOnChange` 注释关闭 | `SslCertificateController.cs:21` |
| 备注 | 列表 `RemoveRemarkField`；表单是否仍含备注：**未在源码确认** |

无隐藏字段、只读字段、保存时连带写其他表的逻辑（在本控制器与 `SSL证书.Biz.cs` 活跃代码中）。

## 6. 接口一览

| 类型 | 说明 |
|------|------|
| 自定义 Action | **无**（控制器内无 `public ActionResult` / API 方法除 Cube 基类） |
| 标准 CRUD | GET/POST `/Deployment/SslCertificate`、`/Add`、`/Edit`、`/Delete` 及 Cube 分页/元数据 API；`Search` 重写见 `SslCertificateController.cs:58-67`，其余走 `EntityController<SslCertificate>` 默认 |

WebApi 同名控制器与 MVC 文件二进制一致（`fc` 对比无差异）。

## 7. WebApi 差异

| 对比项 | 说明 |
|--------|------|
| 自定义 Action | MVC 与 WebApi 均无；**仅标准 CRUD + `Search` 重写** |
| 静态 `ListFields`、`Search` 实现 | 与 MVC 同源（两文件内容一致） |
| WebApi 缺失 | **无**（相对 MVC，无缺少的 Action） |

说明：网关侧另有 `GatewayCertController` 操作同一实体 `SslCertificate`，搜索参数与列表配置不同（`autoRenew` 固定为 `null`），**不属于**本页 `Deployment/SslCertificate` 盘点范围。

### 2026-11-04 WebApi 补齐记录

- 对照：控制器与 MVC **逐字节一致**（`Search` 的 autoRenew/enable/NotAfter 区间/Q；`RemoveCreateField().RemoveRemarkField()`）。
- 结论：无缺失 Action，无需修改。
- 不补：无（本控制器无 TraceUrl/GroupView 涉及）。
- 验证：`dotnet build Stardust.WebApi/Stardust.WebApi.csproj -c Release --no-restore` **0 错误**（2026-11-04）。
- 差距矩阵全文：`.temp/gap/deploy.md`

## 8. 新前端必须保留

- [ ] 菜单/路由：发布中心下 SSL 证书列表（`[Menu(10, true)]`，URL `/Deployment/SslCertificate`）
- [ ] 列表查询：`autoRenew`、`enable`、`NotAfter` 区间（`dtStart`/`dtEnd`）、关键字 `Q` 与 `SslCertificate.Search` 语义一致
- [ ] 列表列：移除 MVC 已通过 `RemoveCreateField`/`RemoveRemarkField` 隐式去掉的创建三列与备注（精确字段名实现时对照 Cube meta）
- [ ] 标准新增、编辑、删除
- [ ] 表单：域名必填；文件上传字段 PFX/CRT/KEY/PEM；`RenewDays` 默认 30
- [ ] 保存审计：用户/时间/IP Interceptor 行为对等
- [ ] 导出/分享若产品需要：与 MVC 注释中「导出 Excel/Json、分享页」一致的数据源（`Search`）
- [ ] 不在 `_App_Nav` / `_Node_Nav` / `_Project_Nav` 强加链（与现 MVC 一致，入口以菜单为主）

## 9. 证据

- `Stardust.Web/Areas/Deployment/Controllers/SslCertificateController.cs`
- `Stardust.WebApi/Areas/Deployment/Controllers/SslCertificateController.cs`
- `Stardust.Web/Areas/Deployment/DeploymentArea.cs`
- `Stardust.Data/Deployment/SSL证书.cs`
- `Stardust.Data/Deployment/SSL证书.Biz.cs`
- `Stardust.Data/Deployment/Model.xml`（SslCertificate 表定义，约 `:246-277`）
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- （已确认不存在）`Stardust.Web/Areas/Deployment/Views/SslCertificate/`
