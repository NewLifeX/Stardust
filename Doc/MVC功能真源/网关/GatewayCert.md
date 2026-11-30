# 网关证书（Gateway/GatewayCert）

> 块：网关  
> MVC：`Stardust.Web/Areas/Gateway/Controllers/GatewayCertController.cs`  
> WebApi：`Stardust.WebApi/Areas/Gateway/Controllers/GatewayCertController.cs`（2026-11-04 复核：与 MVC 逐字节一致，无缺失 Action）  
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(10, true, Icon = "fa-lock")]`（`Stardust.Web/Areas/Gateway/Controllers/GatewayCertController.cs:12`），`true` 表示进入侧栏菜单；所属区域显示名「网关管理」（`Stardust.Web/Areas/Gateway/GatewayArea.cs:7-8`）。控制器摘要：「网关证书。SSL证书配置，统一使用星尘部署中心的 SslCertificate 管理」（`GatewayCertController.cs:11`）。

在 **网关管理** 入口维护 HTTPS 证书记录（实体 `SslCertificate`，表 `SslCertificate`，`Stardust.Data/Deployment/SSL证书.cs:22-23`）：域名、启用开关、PFX/CRT/KEY/PEM 文件路径等。列表刻意隐藏颁发者、有效期、自动续期等字段，与 **Deployment/SslCertificate** 共用同一张表但菜单与搜索配置不同。启用证书（`Enable==true`）由 `SslCertificate.FindAllEnabled()` 供网关侧加载（`Stardust.Data/Deployment/SSL证书.Biz.cs:37`）。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Gateway/GatewayCert`、`/Gateway/GatewayCert/Index` | Cube 标准实体路由；控制器无自定义 Action |
| 新增 | `/Gateway/GatewayCert/Add` | 标准 Cube CRUD |
| 编辑 | `/Gateway/GatewayCert/Edit?Id={Id}` | 标准 Cube CRUD |
| 删除 | `/Gateway/GatewayCert/Delete` | 标准 Cube CRUD（HTTP 动词由框架表单/链接决定，视图目录不存在未在 cshtml 确认） |

视图目录 **`Stardust.Web/Areas/Gateway/Views/GatewayCert` 不存在**（0 个 `.cshtml`）；列表、搜索、表单沿用 Cube 默认模板。

### 谁链进来

| 来源 | 页签/文案 | URL | 文件:行号 |
|------|-----------|-----|-----------|
| 网关管理侧栏菜单 | 菜单序 10，`Icon = "fa-lock"`（显示名由 Cube 菜单解析，未在控制器写 DisplayName） | `/Gateway/GatewayCert` | `GatewayCertController.cs:12` |
| 应用顶栏 | **无** | — | `Stardust.Web/Views/Shared/_App_Nav.cshtml:43-87` 字典项无 `Gateway` / `GatewayCert` |
| 节点顶栏 | **无** | — | `Stardust.Web/Views/Shared/_Node_Nav.cshtml:18-30` 无本页链接 |
| 项目顶栏 | **无** | — | `Stardust.Web/Views/Shared/_Project_Nav.cshtml:15-24` 无本页链接 |
| 其它 MVC 控制器 / cshtml | **无** | — | `Stardust.Web` 内检索仅本控制器定义（`GatewayCertController.cs:14`） |

同表另有 **Deployment** 入口 `/Deployment/SslCertificate`（`Stardust.Web/Areas/Deployment/Controllers/SslCertificateController.cs:15-17`），独立菜单，未在三条共享导航中链入本页。

### 本页链出去

未配置 `ListFields` 链接列或自定义工具栏 URL（`GatewayCertController.cs:18-21`）。行级 **编辑**、**删除** 与工具栏 **新增** 为 Cube 默认（按钮文案未在视图目录确认）。无本页定制列跳转。

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| GC-01 | 从菜单打开网关证书列表 | Gateway 侧栏 `[Menu(10, true)]` | GET `/Gateway/GatewayCert`（Index） | 分页、排序 query | 渲染 Cube 默认列表页 | 登录与权限粒度未在源码确认 |
| GC-02 | 条件查询、分页、排序、关键字 | 列表搜索区（无自定义 cshtml，见 §4） | GET `/Gateway/GatewayCert` / Index | `Search` 读取：`domain`（`GatewayCertController.cs:36`）、`enable`（`:37`）、`dtStart` / `dtEnd`（`:39-40`）、`Q`（`:42`）及分页参数 | 调用 `SslCertificate.Search(null, enable, start, end, p["Q"], p)`（`:42`）；`enable` 非 null 时 `Enable` 精确匹配（`SSL证书.cs:329`）；`dtStart`–`dtEnd` 过滤 **NotAfter**（`:330`）；第一参 `autoRenew` 固定 `null`（`:42`）；`Q` 非空时 `SearchWhereByKeys`（`:331`，本实体未重写，匹配字段未在源码确认） | **`domain` 被读取但未传入 `SslCertificate.Search`，域名条件不参与过滤**（`:36-42`）；`SearchFields` 含 `CreateTime`（`:28`）而 `Search` 用 `dtStart`/`dtEnd` 过滤 **NotAfter**（`:39-42`、`SSL证书.cs:330`）；日期解析失败等行为未在源码确认 |
| GC-03 | 新增、编辑、删除证书 | Cube 默认工具栏与行操作 | Add / Edit / Delete | 表单字段见 §5 | Insert / Update / Delete；保存前实体 `Valid` 要求 `Domain` 非空（`SSL证书.Biz.cs:64`）；`UserInterceptor`、`TimeInterceptor`、`IPInterceptor`（`:46-48`） | `Domain` 为空抛 `ArgumentNullException`（`:64`）；权限未在源码确认 |

## 4. 列表

**独立视图**：`Stardust.Web/Areas/Gateway/Views/GatewayCert` **不存在**，0 个 `.cshtml`。

### 搜索控件

**未在 cshtml 中确认**（视图目录不存在，无法以 cshtml 控件为唯一依据）。

Cube 默认搜索元数据（`SearchFields`）：`Domain`、`Enable`、`CreateTime`（`GatewayCertController.cs:26-28`）。

`Search` 实际使用的请求参数：`enable`、`dtStart`、`dtEnd`、`Q`（`GatewayCertController.cs:37-42`）；另读取 **`domain` 但不参与查询**（`:36`）。`CreateTime` 注册在 `SearchFields`，但 `dtStart`/`dtEnd` 在实体层作用于 **NotAfter**（`SSL证书.cs:319-330`），与字段显示名「创建时间」语义不一致。

### 列

静态配置（`GatewayCertController.cs:18-21`）：

- `RemoveCreateField()`：移除创建者/创建时间/创建 IP 相关列表列（Cube `FieldCollection`，具体字段名同框架约定）
- `RemoveUpdateField()`：移除更新者/更新时间/更新 IP 相关列表列
- `RemoveRemarkField()`：移除 `Remark`、`Description`
- `RemoveField`：`PfxPassword`、`Issuer`、`Subject`、`NotBefore`、`NotAfter`、`Thumbprint`、`AutoRenew`、`Provider`、`RenewDays`、`LastRenew`、`CreateUserId`、`CreateIP`、`UpdateUserId`、`UpdateIP`

无链接列、无虚拟列、无图表列。

列表仍展示的实体字段（定义 `SSL证书.cs:26-88`）：

| 列（DisplayName） | 字段名 | 定义行号 |
|-------------------|--------|----------|
| 编号 | Id | `SSL证书.cs:26-32` |
| 域名 | Domain | `:34-40` |
| 启用 | Enable | `:42-48` |
| PFX文件 | PfxFile | `:50-56` |
| 证书文件 | CrtFile | `:66-72` |
| 私钥文件 | KeyFile | `:74-80` |
| PEM文件 | PemFile | `:82-88` |

**列顺序**未在控制器逐字段指定，完整顺序未在源码确认。

### 行操作

未在视图目录定制。沿用 Cube 实体列表默认 **编辑**、**删除**（是否含 **详情**：未在源码确认）。

### 工具栏

未在视图目录定制。沿用 Cube 默认 **新增** 及框架自带操作（导出 Excel/Json 是否展示：本控制器未像 Deployment 同名控制器那样在 `Search` 注释中声明导出场景，未在源码确认）。

### 图表

无。

## 5. 表单与副作用

### 新增表单（`AddFormFields`）

仅移除：`Id`（`GatewayCertController.cs:23`）。可编辑字段：`Domain`、`Enable`、`PfxFile`、`PfxPassword`、`CrtFile`、`KeyFile`、`PemFile`、`Issuer`、`Subject`、`NotBefore`、`NotAfter`、`Thumbprint`、`AutoRenew`、`Provider`、`RenewDays`、`LastRenew`、`CreateUserId`、`CreateTime`、`CreateIP`、`UpdateUserId`、`UpdateTime`、`UpdateIP`、`Remark`（`SSL证书.cs:34-223`）。文件型字段：`PfxFile`、`CrtFile`、`KeyFile`、`PemFile`（`ItemType = "file"`，`SSL证书.cs:55-87`）。

### 编辑表单（`EditFormFields`）

仅移除：`Id`（`GatewayCertController.cs:24`）。字段集合与新增相同。

### 校验（实体 `Valid`）

- `Domain` 为空 → `ArgumentNullException(nameof(Domain))`（`SSL证书.Biz.cs:64`）

### 连带写入

`UserInterceptor`、`TimeInterceptor`、`IPInterceptor` 在 Insert/Update 时维护用户、时间戳、IP（`SSL证书.Biz.cs:46-48`）。控制器无 `OnInsert` / `OnUpdate` / `Valid` 重写；无自动创建关联对象。

### 加密

`PfxPassword` 描述为「加密存储」（`SSL证书.cs:59-63`）；本实体 Biz 与控制器无额外加密实现，落库方式未在源码确认。

## 6. 接口一览

| 类型 | 说明 |
|------|------|
| 自定义 Action | **无**（`GatewayCertController.cs` 全文无 public 自定义方法） |
| 标准端点 | Cube 实体：`Index`、`GetPage`、`Get`、`Add`、`Edit`、`Delete`；列表数据经重写 `Search`（`GatewayCertController.cs:34-43`） |

## 7. WebApi 差异

`Stardust.WebApi/Areas/Gateway/Controllers/GatewayCertController.cs` 与 MVC 同名文件内容一致（`ListFields`、`SearchFields`、`Search` 实现相同；两文件命名空间均为 `Stardust.Web.Areas.Gateway.Controllers`）。

**自定义 Action：无**。**WebApi 相对 MVC 缺失 Action：无**。

WebApi **Deployment** 区域另有 `SslCertificateController`（`Stardust.WebApi/Areas/Deployment/Controllers/SslCertificateController.cs`），`Search` 传入 `autoRenew` 且列表字段配置不同，属另一控制器，非本页差异。

### 2026-11-04 WebApi 补齐记录

- 核验：MVC 与 WebApi 的 GatewayCertController.cs 逐行 diff（忽略行尾），基线 HEAD 89c6a95f；对照本文 §3/§5/§6。
- 结论：两文件逐字节一致（含 Search 的 enable、dtStart/dtEnd 过滤 NotAfter、Q；domain 读取但不参与过滤的既有语义）。
- 处理：新增 Action 0 个、修改 0 处；不补项：无。
- 差距矩阵：.temp/gap/platform.md；构建：dotnet build Stardust.WebApi -c Release --no-restore 0 错误（15 个既有警告，均位于未改动文件）。

## 8. 新前端必须保留

- [ ] Gateway 侧栏菜单项（序 10，`fa-lock`）进入 `/Gateway/GatewayCert`
- [ ] 列表查询与 `GatewayCertController.Search` 一致：`enable`、`dtStart`/`dtEnd` 过滤 **NotAfter**、`Q`、分页排序；`autoRenew` 不参与；**不按 `domain` 过滤**（与现 MVC 一致）
- [ ] 若展示「域名」搜索：明确现 MVC 提交 `domain` 无效，或在新前端改为按 `Domain` 过滤
- [ ] 若展示 `SearchFields` 中的 `CreateTime` 搜索：明确现 MVC 实际用 `dtStart`/`dtEnd` 过滤 **NotAfter**，或改为按 `CreateTime` 过滤
- [ ] 标准新增、编辑、删除；保存时 `Domain` 必填（`SSL证书.Biz.cs:64`）
- [ ] 列表隐藏 §4 所列字段；展示 Id、Domain、Enable、PfxFile、CrtFile、KeyFile、PemFile
- [ ] 表单含除 Id 外全部实体字段（含列表隐藏的 PfxPassword、Issuer、Subject、NotBefore、NotAfter、Thumbprint、AutoRenew、Provider、RenewDays、LastRenew、Remark）；证书路径字段支持文件上传
- [ ] 无应用/节点/项目顶栏入口时，仍可通过 Gateway 侧栏直达
- [ ] 启用证书可被网关加载（`SSL证书.Biz.cs:37`；消费方示例 `StarGateway/Proxy/HttpReverseProxy.cs:117-118`）

## 9. 证据

- `Stardust.Web/Areas/Gateway/Controllers/GatewayCertController.cs`
- `Stardust.WebApi/Areas/Gateway/Controllers/GatewayCertController.cs`
- `Stardust.Web/Areas/Gateway/GatewayArea.cs`
- `Stardust.Data/Deployment/SSL证书.cs`
- `Stardust.Data/Deployment/SSL证书.Biz.cs`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Stardust.Web/Areas/Gateway/Views/GatewayCert/`（**不存在**）
- `Stardust.Web/Areas/Deployment/Controllers/SslCertificateController.cs`（同表另一入口，对照 `Search` 与列表配置）
- `StarGateway/Proxy/HttpReverseProxy.cs`（启用证书消费）
