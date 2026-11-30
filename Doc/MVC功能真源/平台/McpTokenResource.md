# MCP令牌资源授权（Platform/McpTokenResource）

> 块：平台  
> MVC：`Stardust.Web/Areas/Platform/Controllers/McpTokenResourceController.cs`  
> WebApi：`Stardust.WebApi/Areas/Platform/Controllers/McpTokenResourceController.cs`（2026-11-04 复核：Search 一致；OnInsert IsAll=false 为有意安全收窄，保留）  
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(20, true, Icon = "fa-table")]`（`Stardust.Web/Areas/Platform/Controllers/McpTokenResourceController.cs:15`），第二参数为 `true`，进平台侧栏；所属区域显示名「平台管理」（`Stardust.Web/Areas/Platform/PlatformArea.cs:7-8`）。控制器与实体描述均为「MCP令牌资源授权。Token与项目/节点/应用的授权关系」（`Stardust.Web/Areas/Platform/Controllers/McpTokenResourceController.cs:14`、`Stardust.Data/Platform/MCP令牌资源授权.cs:16-19`）。

管理员在此维护 MCP 访问令牌与项目/节点/应用之间的授权关系：每条记录绑定 `TokenId`、资源类型（`Project`/`Node`/`App`）、具体资源编号或「全部资源」标记，以及启用状态。列表侧重查看与逐条维护；批量授权也可经「MCP令牌」表单同步写入本表（见 §5，非本控制器 Action）。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Platform/McpTokenResource` | Cube 默认 Index；控制器无自定义 Index |
| 新增 | `/Platform/McpTokenResource/Add` | Cube 默认 |
| 编辑 | `/Platform/McpTokenResource/Edit?Id={id}` 或 `Edit?id={id}` | Cube 默认 |
| 详情 | `/Platform/McpTokenResource/Detail?id={id}` | Cube 默认 |
| 删除 | POST `/Platform/McpTokenResource/Delete` | Cube 默认 |

视图目录 `Stardust.Web/Areas/Platform/Views/McpTokenResource/` **不存在或无任何 `.cshtml` 文件**（盘点时对该路径 Glob 匹配 0 条）；列表与表单沿用 Cube 默认视图，无 `Index.cshtml`、无 `_List_Search.cshtml`、无 `_List_Toolbar_Custom.cshtml`、无 `_Form_*.cshtml`。

### 谁链进来

| 页签/入口文案 | URL | 文件:行号 |
|---------------|-----|-----------|
| 平台侧栏 MCP 令牌资源授权（菜单排序 20） | `/Platform/McpTokenResource` | `Stardust.Web/Areas/Platform/Controllers/McpTokenResourceController.cs:15` |

`Stardust.Web/Views/Shared/_App_Nav.cshtml`、`Stardust.Web/Views/Shared/_Node_Nav.cshtml`、`Stardust.Web/Views/Shared/_Project_Nav.cshtml` 全文未出现 `/Platform/McpTokenResource` 或 `McpTokenResource`（已检索 `Stardust.Web/Views/Shared`，无匹配）。

`Stardust.Web/Areas/Platform/Views/McpToken/_Form_Body.cshtml` 在令牌新增/编辑表单内读取 `McpTokenResource.FindAllByToken` 用于勾选预选（`:11-18`），**未在源码确认**指向本列表页的 URL 链接。

全仓库 `Stardust.Web` 内除本控制器 `[Menu]` 外，**未在源码确认**其它 MVC 页面链向 `/Platform/McpTokenResource` 的列表或编辑 URL。

### 本页链出去

本控制器静态块**未**配置 `ListFields.AddLinkField` 或自定义链接列（`Stardust.Web/Areas/Platform/Controllers/McpTokenResourceController.cs:19-24`）。

Cube 默认行操作（编辑、删除、详情）目标 URL 为同控制器默认 Action；按钮文案：**未在源码确认**（本目录无 `_List_Data.cshtml`）。

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| R01 | 打开 MCP 令牌资源授权列表 | 侧栏 `[Menu(20, true)]` | GET `/Platform/McpTokenResource` | Cube 分页参数 | 渲染 Cube 默认列表 + 静态 `ListFields` 配置（`Stardust.Web/Areas/Platform/Controllers/McpTokenResourceController.cs:19-24`） | 未在源码确认鉴权失败表现 |
| R02 | 列表高级查询 / 导出 Excel / 导出 Json / 分享页 | Cube 列表查询与标准导出（`Search` 注释，`Stardust.Web/Areas/Platform/Controllers/McpTokenResourceController.cs:26`） | GET `/Platform/McpTokenResource` 及 Cube 列表/GetPage/导出等价路径 | `tokenId`、`resourceType`、`resourceId`、`isAll`、`enable`、`dtStart`、`dtEnd`、`Q`（`Stardust.Web/Areas/Platform/Controllers/McpTokenResourceController.cs:31-40`） | 调用 `McpTokenResource.Search(tokenId, resourceType, resourceId, isAll, enable, start, end, Q, p)`（`Stardust.Web/Areas/Platform/Controllers/McpTokenResourceController.cs:40`）；实体层：`tokenId>=0` 按令牌过滤（`Stardust.Data/Platform/MCP令牌资源授权.cs:246`）；`resourceType` 非空时精确匹配（`:247`）；`resourceId>=0` 时精确匹配（`:248`）；`isAll` 非 null 时布尔匹配（`:249`）；`enable` 非 null 时布尔匹配（`:250`）；`CreateTime` 落在 `dtStart`～`dtEnd`（`:251`）；`Q` 非空时 `SearchWhereByKeys`（`:252`） | `tokenId`/`resourceId` 为 `-1` 或缺省时对应条件不参与（`:246-248`）；`SearchWhereByKeys` 命中哪些字段：**未在源码确认**（本实体无本地重写，实现位于 XCode 基类） |
| R03 | 标准新增 | Cube 默认「添加」 | GET+POST `/Platform/McpTokenResource/Add` | 表单字段：`TokenId`、`ResourceType`、`ResourceId`、`IsAll`、`Enable`、`Remark`（`Stardust.Data/Platform/MCP令牌资源授权.cs:35-100`） | MVC 控制器**无** `OnInsert` 重写：提交的 `IsAll` **原样入库**（含一步提交 `IsAll=true`）；`Valid` 有脏数据且 `ResourceType` 为空时抛参数异常（`Stardust.Data/Platform/MCP令牌资源授权.Biz.cs:56-59`）；`TimeInterceptor`、`IPInterceptor`（`AllowEmpty = false`）写入时间与 IP（`MCP令牌资源授权.Biz.cs:42-43`）；唯一索引 `TokenId+ResourceType+ResourceId`（`MCP令牌资源授权.cs:20`） | 违反唯一索引或 `Valid` 失败：**未在源码确认** Cube 错误文案 |
| R04 | 标准编辑 | Cube 行操作编辑 | GET+POST `/Platform/McpTokenResource/Edit?Id=` | `Id` + 同 R03 表单字段 | MVC **无** `OnUpdate` 重写：可修改 `IsAll`、`Enable`、`ResourceId`、`ResourceType`、`TokenId`、`Remark`；同样走 `Valid` 与拦截器（`MCP令牌资源授权.Biz.cs:52-71`） | 同 R03 |
| R05 | 查看详情 | Cube 行操作详情 | GET `/Platform/McpTokenResource/Detail?id=` | `id` | Cube 默认详情 | 未在源码确认 |
| R06 | 删除授权记录 | Cube 行操作删除 | POST `/Platform/McpTokenResource/Delete` | `keys` | Cube 标准删除 | 未在源码确认是否影响 `McpToken` 表单侧授权勾选展示 |

## 4. 列表

### 搜索控件（以 cshtml 为准）

本控制器视图目录**无**任何 `.cshtml`，**未在 cshtml 画出**搜索控件。

以下参数仅在 `Search(Pager p)` 中读取，是否由 Cube 默认 UI、URL 或导出请求携带：**未在源码确认**：

| 参数名 | 含义 | 证据 |
|--------|------|------|
| `tokenId` | 令牌 Id（`ToInt(-1)`，默认不过滤） | `Stardust.Web/Areas/Platform/Controllers/McpTokenResourceController.cs:31`、`Stardust.Data/Platform/MCP令牌资源授权.cs:246` |
| `resourceType` | 资源类型字符串 | `McpTokenResourceController.cs:32`、`MCP令牌资源授权.cs:247` |
| `resourceId` | 资源编号（`ToInt(-1)`） | `McpTokenResourceController.cs:33`、`MCP令牌资源授权.cs:248` |
| `isAll` | 是否全部资源 | `McpTokenResourceController.cs:34`、`MCP令牌资源授权.cs:249` |
| `enable` | 启用 | `McpTokenResourceController.cs:35`、`MCP令牌资源授权.cs:250` |
| `dtStart` | 授权时间区间起点 | `McpTokenResourceController.cs:37`、`MCP令牌资源授权.cs:251` |
| `dtEnd` | 授权时间区间终点 | `McpTokenResourceController.cs:38`、`MCP令牌资源授权.cs:251` |
| `Q` | 关键字 | `McpTokenResourceController.cs:40`、`MCP令牌资源授权.cs:252` |

是否存在 Cube 默认关键字框：**未在源码确认**。

### 列

静态构造（`Stardust.Web/Areas/Platform/Controllers/McpTokenResourceController.cs:19-24`）：

- **移除列表字段**：`Remark`、`CreateIP`（`:22`）
- **移除创建元数据列**：`RemoveCreateField()`（`:23`），移除列名为 `CreateUserID`、`CreateUser`、`CreateUserName`、`CreateTime`、`CreateIP`（`Cube/NewLife.Cube/ViewModels/FieldCollection.cs:344-348`）

| 列/显示名 | 字段 | 列表是否展示 |
|-----------|------|--------------|
| 编号 | Id | 是（`MCP令牌资源授权.cs:27-33`） |
| 令牌 | TokenId | 是（`:35-41`）；关联显示名 `TokenName` 映射自 `McpToken`（`:147-148`） |
| 资源类型 | ResourceType | 是（`:43-49`） |
| 资源编号 | ResourceId | 是（`:51-57`） |
| 全部资源 | IsAll | 是（`:59-65`） |
| 启用 | Enable | 是（`:67-73`） |
| 授权时间 | CreateTime | **否**（`RemoveCreateField`，`FieldCollection.cs:346`） |
| 授权地址 | CreateIP | **否**（`RemoveField` + `RemoveCreateField`，`McpTokenResourceController.cs:22-23`、`FieldCollection.cs:346`） |
| 备注 | Remark | **否**（`RemoveField`，`McpTokenResourceController.cs:22`） |

**未**配置自定义链接列、Trace 列、图表列。

### 行操作

Cube 默认行操作（编辑、删除、详情）按钮文案：**未在源码确认**；本目录无 `_List_Data.cshtml`、无 `_List_Toolbar_Custom.cshtml`。

### 工具栏

无自定义 `_List_Toolbar_*.cshtml`。Cube 默认「添加」、导出 Excel、导出 Json、分享页是否展示：**未在源码确认**；`RemoveCreateField()` 仅影响**列**，不等价于禁用新增（同仓库 `Doc/MVC功能真源/节点代理/ProductPackage.md` 对 Cube 惯例的引用）。

### 图表

无。

## 5. 表单与副作用

无 `_Form_*.cshtml` 定制；新增/编辑为 Cube 默认表单（字段集为实体元数据；列表隐藏的 `Remark`、`CreateIP`、`CreateTime` **仍可能在表单中出现**，**未在源码确认** Cube 是否按 `ListFields` 同步隐藏表单项）。

| 副作用 | MVC（6680） | WebApi | 证据 |
|--------|-------------|--------|------|
| **`IsAll` 新增强制** | **无**：本页新增可一步提交 `IsAll=true`，服务端不改写 | **有**：`OnInsert` 在入库前执行 `entity.IsAll = false`，注释「不能一步开全量资源授权，只能通过后续编辑逐条收窄」 | MVC 全文无 `OnInsert`（`Stardust.Web/Areas/Platform/Controllers/McpTokenResourceController.cs:17-42`）；WebApi `Stardust.WebApi/Areas/Platform/Controllers/McpTokenResourceController.cs:42-47` |
| **`IsAll` 编辑** | 可 POST 修改为 `true` 或 `false` | 同左（WebApi 无 `OnUpdate` 重写） | MVC/WebApi 均无 `OnUpdate` |
| 验证 | 有脏数据且 `ResourceType` 为空时抛 `ArgumentNullException`；否则 `base.Valid` | 同左 | `MCP令牌资源授权.Biz.cs:56-62` |
| 时间 / IP 拦截 | `TimeInterceptor`；`IPInterceptor` 且 `AllowEmpty = false` | 同左 | `MCP令牌资源授权.Biz.cs:42-43` |
| 唯一约束 | 库表唯一索引 `TokenId, ResourceType, ResourceId` | 同左 | `MCP令牌资源授权.cs:20` |
| 变更日志 | 控制器**未**设置 `LogOnChange` | 同左 | 两控制器全文无 `LogOnChange` |
| 经 MCP 令牌表单写入 | 非本控制器：`McpTokenController` 在 `OnInsert`/`OnUpdate` 成功后若 `ParseResourcesFromForm()` 非空则 `McpTokenResource.SyncByToken`，可插入 `IsAll=true` 行（`Stardust.Web/Areas/Platform/Controllers/McpTokenController.cs:65-73`、`91-93`、`135-139`）；`SyncByToken` 先删该 `TokenId` 旧记录再逐条 `Insert`（`MCP令牌资源授权.Biz.cs:166-179`） | WebApi 侧 `McpTokenController` 行为**未在本任务范围盘点** | 见左列 |

无加密字段、无控制器级只读/隐藏字段配置。

## 6. 接口一览

| 类型 | 动词 | 路径 | 权限 | 返回 |
|------|------|------|------|------|
| 标准列表 | GET | `/Platform/McpTokenResource` | Cube `[EntityAuthorize]` 默认 | Razor 列表页 |
| 标准分页 JSON | GET | `/Platform/McpTokenResource/GetPage` | 默认 | JSON |
| 标准新增 | GET、POST | `/Platform/McpTokenResource/Add` | 默认 | 页面或 JSON |
| 标准编辑 | GET、POST | `/Platform/McpTokenResource/Edit` | 默认 | 页面或 JSON |
| 标准详情 | GET | `/Platform/McpTokenResource/Detail` | 默认 | 页面或 JSON |
| 标准删除 | POST | `/Platform/McpTokenResource/Delete` | 默认 | JSON 或重定向 |
| Search 重写 | GET（列表、GetPage、导出 Excel、导出 Json、分享页） | 与列表同源 | 默认 | 使用 `Search(Pager)`（`Stardust.Web/Areas/Platform/Controllers/McpTokenResourceController.cs:29-41`） |

WebApi 侧为 `WebEntityController<McpTokenResource>` 标准 REST 路由（测试用例含 `Platform/McpTokenResource/meta`，`Stardust.WebApiTests/Areas/PlatformTests.cs:20`）；各动词精确路径模板：**未在源码确认**（Cube 基类定义在本仓库 `Cube/NewLife.Cube`，未逐条核对）。

**无**控制器内声明的 public 自定义 Action（无额外 `[HttpGet]`/`[HttpPost]` 业务方法；`Search` 为 `protected override`）。

## 7. WebApi 差异

| 项 | MVC（`Stardust.Web/Areas/Platform/Controllers/McpTokenResourceController.cs`） | WebApi（`Stardust.WebApi/Areas/Platform/Controllers/McpTokenResourceController.cs`） |
|----|----------------------------------------------------------------------------------|----------------------------------------------------------------------------------------|
| 基类 | `EntityController<McpTokenResource>`（`:17`） | `WebEntityController<McpTokenResource>`（`:16`） |
| `[Menu]` / 区域 | `[Menu(20, true, Icon = "fa-table")]`、`[PlatformArea]`（`:15-16`） | 相同（`:14-15`） |
| 静态 `ListFields` | `RemoveField("Remark","CreateIP")`、`RemoveCreateField()`（`:21-23`） | 相同（`:21-23`） |
| `Search(Pager)` | `tokenId`、`resourceType`、`resourceId`、`isAll`、`enable`、`dtStart`、`dtEnd`、`Q` → `McpTokenResource.Search`（`:29-40`） | 相同（`:28-39`） |
| `OnInsert` | **无** | **有**：强制 `entity.IsAll = false`（`:42-47`） |

**自定义 Action**：MVC 与 WebApi **均无** public 自定义 Action 名称。

**WebApi 缺失的 HTTP Action：无**（MVC 侧亦无额外自定义 Action 可供 WebApi 对齐）。

**行为差异（非 Action 名）**：经 WebApi `Insert` 新增时不能一步写入 `IsAll=true`；经 MVC `/Platform/McpTokenResource/Add` 可以。WebApi 不提供 MVC 6680 端 Razor 列表/表单页。

### 2026-11-04 WebApi 补齐记录

- 核验：MVC 与 WebApi 的 McpTokenResourceController.cs 逐行 diff（忽略行尾），基线 HEAD 89c6a95f；对照本文 §3/§5/§6。
- 结论：ListFields、Search 逐行一致。唯一钩子差异：WebApi OnInsert 强制 IsAll=false（MVC 可一步提交 IsAll=true）——有意安全收窄，本次复核保留不回补；经 McpToken 表单 SyncByToken 写入 IsAll=true 的路径两侧一致、不受影响。
- 处理：新增 Action 0 个、修改 0 处。差距矩阵：.temp/gap/platform.md；构建 0 错误。

## 8. 新前端必须保留

- [ ] 侧栏 MCP 令牌资源授权入口（`[Menu(20, true, Icon = "fa-table")]`，`Stardust.Web/Areas/Platform/Controllers/McpTokenResourceController.cs:15`）
- [ ] 列表列：展示 Id、TokenId（及 TokenName 映射若 meta 下发）、ResourceType、ResourceId、IsAll、Enable；不展示 Remark、CreateIP、CreateTime（与 `McpTokenResourceController.cs:21-23`、`FieldCollection.cs:344-348` 一致）
- [ ] 列表查询语义：`tokenId`、`resourceType`、`resourceId`、`isAll`、`enable`、`CreateTime` 区间（`dtStart`/`dtEnd`）、关键字 `Q`（无 cshtml 搜索控件时的 API/URL 契约，`McpTokenResourceController.cs:31-40`）
- [ ] 列表查询与导出 Excel、导出 Json、分享页共用同一 `Search` 逻辑（`McpTokenResourceController.cs:26` 注释）
- [ ] 标准新增、编辑、详情、删除
- [ ] 保存：`ResourceType` 必填（`MCP令牌资源授权.Biz.cs:59`）；时间 / IP 拦截器（`MCP令牌资源授权.Biz.cs:42-43`）
- [ ] **产品决策**：MVC 允许本页新增时 `IsAll=true`；WebApi Insert 强制 `IsAll=false` 后仅能通过编辑改为 `true`（`Stardust.WebApi/Areas/Platform/Controllers/McpTokenResourceController.cs:42-47`）。新前端若走 WebApi，需与上述语义一致或显式统一策略
- [ ] 令牌表单侧 `SyncByToken` 仍可写入 `IsAll=true`（`McpTokenController.cs:135-139`、`MCP令牌资源授权.Biz.cs:166-179`），与本列表页并存

## 9. 证据

- `Stardust.Web/Areas/Platform/Controllers/McpTokenResourceController.cs`
- `Stardust.WebApi/Areas/Platform/Controllers/McpTokenResourceController.cs`
- `Stardust.Web/Areas/Platform/PlatformArea.cs`
- `Stardust.Data/Platform/MCP令牌资源授权.cs`
- `Stardust.Data/Platform/MCP令牌资源授权.Biz.cs`
- `Cube/NewLife.Cube/ViewModels/FieldCollection.cs`（`RemoveCreateField`）
- `Stardust.Web/Areas/Platform/Controllers/McpTokenController.cs`（`SyncByToken`、表单资源解析）
- `Stardust.Web/Areas/Platform/Views/McpToken/_Form_Body.cshtml`（读取授权，非本列表视图）
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`（无 McpTokenResource 链，检索）
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`（无 McpTokenResource 链，检索）
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`（无 McpTokenResource 链，检索）
- `Stardust.WebApiTests/Areas/PlatformTests.cs`（`Platform/McpTokenResource/meta`）

视图目录 `Stardust.Web/Areas/Platform/Views/McpTokenResource/`：盘点时无 `.cshtml` 可读文件。
