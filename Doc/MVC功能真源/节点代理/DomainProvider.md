# 域名供应商（Nodes/DomainProvider）

> 块：节点代理  
> MVC：`Stardust.Web/Areas/Nodes/Controllers/DomainProviderController.cs`  
> WebApi：`Stardust.WebApi/Areas/Nodes/Controllers/DomainProviderController.cs`  
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(120, true, Icon = "fa-table")]`（`DomainProviderController.cs:15`，第二参数 `true` 表示进入 Nodes 区域侧栏菜单）；区域为「节点管理」`NodesArea`（`Stardust.Web/Areas/Nodes/NodesArea.cs:8-9`）。类注释与实体描述均为「域名供应商。域名对应的DNS供应商凭据配置」（`DomainProviderController.cs:14`、`Stardust.Data/Nodes/域名供应商.cs:16-22`）。

本页维护各 DNS 供应商（如阿里云、腾讯云、优刻得等）的凭据与根域名：配置 AppKey/AppSecret、API 端点、UCloud 所需的 DNS Zone ID 与地域、是否启用。节点服务端 `DnsService` 会按域名后缀匹配已启用的 `DomainProvider` 记录做 DDNS（`Stardust.Server/Services/DnsService.cs:108-110`），与本 MVC 页的增删改查相互独立。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Nodes/DomainProvider` | Cube 默认 Index；控制器无自定义 Index |
| 新增 | `/Nodes/DomainProvider/Add` | Cube 默认 Add |
| 编辑 | `/Nodes/DomainProvider/Edit?Id={id}` | Cube 默认 Edit |
| 详情 | `/Nodes/DomainProvider/Detail?id={id}` | Cube 默认 Detail |

视图目录 `Stardust.Web/Areas/Nodes/Views/DomainProvider` **不存在**（仓库内该路径下 **0** 个 `.cshtml`）。列表与表单沿用 Cube 默认视图，无 `_List_Search.cshtml`、`_List_Toolbar_Custom.cshtml`、`_Form_*.cshtml`。

### 谁链进来

| 来源 | 说明 | 文件:行号 |
|------|------|-----------|
| Nodes 区域侧栏 | `[Menu(120, true)]` 菜单项「域名供应商」（侧栏文案来自实体/菜单元数据） | `DomainProviderController.cs:15` |
| 应用导航 `_App_Nav.cshtml` | **未**出现 `DomainProvider` 或「域名供应商」链接 | 通读 `Stardust.Web/Views/Shared/_App_Nav.cshtml`，无本页 URL |
| 节点导航 `_Node_Nav.cshtml` | **未**链到本页；页签含节点名、在线、历史、命令、性能、框架推荐等 | `_Node_Nav.cshtml:19-24`，无 `DomainProvider` |
| 项目导航 `_Project_Nav.cshtml` | **未**链到本页；「节点」→ `/Nodes/Node?projectId=` | `_Project_Nav.cshtml:17-18`，无 `DomainProvider` |
| 其它 `Stardust.Web` cshtml | 全文检索 `DomainProvider` **无匹配** | 已检索 `Stardust.Web/**/*.cshtml` |

### 本页链出去

`DomainProviderController` **未**配置 `ListFields` 链接列或自定义行按钮（静态块仅 `RemoveField`、掩码、`SearchFields` 与重写 `Search`，`DomainProviderController.cs:19-72`）。

名称列（实体 `Name` 为 `Master = true`，`域名供应商.cs:47`）是否链到编辑/详情：**未在源码确认**（依赖 Cube 默认主字段链接行为）。

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| DP-01 | 打开域名供应商列表 | Nodes 侧栏 `[Menu(120, true)]` | GET `/Nodes/DomainProvider` | Cube 分页参数 | 渲染 Cube 默认列表页 | 未在源码确认鉴权失败表现 |
| DP-02 | 分页浏览列表 | Cube 默认分页 | GET `/Nodes/DomainProvider` | 分页、排序 | 调用重写 `Search`，返回当前页 `DomainProvider` 集合（`DomainProviderController.cs:63-72`）；列表 `AppKey` 列经 `MaskKey` 掩码展示（`DomainProviderController.cs:27-30`、`43-48`） | 标准 Cube 行为 |
| DP-03 | 带服务端条件的列表查询 | Cube 默认列表刷新（**本页无 cshtml 搜索区，具体控件未在源码确认**） | GET `/Nodes/DomainProvider` | 若请求携带：`domain`、`enable`、`dtStart`、`dtEnd`、`Q`（由 `Search` 读取，`DomainProviderController.cs:65-71`） | 传入 `DomainProvider.Search(domain, enable, start, end, key, p)`（`域名供应商.cs:267-276`）：`domain` 非空则 `Domain` 等值；`enable` 可空则过滤启用；`UpdateTime` 落在 `dtStart`~`dtEnd`；`Q` 非空走 `SearchWhereByKeys` | 日期未填时 `Between` 行为依赖 XCode 默认，**未在源码确认**；`Q` 匹配字段本实体未重写 `SearchWhereByKeys`，**未在源码确认** |
| DP-04 | 新增 DNS 凭据 | Cube 默认「添加」 | GET+POST `/Nodes/DomainProvider/Add` | 表单字段（Cube 默认） | 插入 `DomainProvider`；实体 `Valid` + `UserInterceptor` / `TimeInterceptor` / `IPInterceptor`（`域名供应商.Biz.cs:42-45`、`54-77`） | 验证失败由 Cube/`Valid` 提示，**未在源码确认**文案 |
| DP-05 | 编辑 DNS 凭据 | Cube 默认行操作「编辑」 | GET+POST `/Nodes/DomainProvider/Edit?Id=` | `Id` + 表单 | 同 DP-04 更新 | 无权限时 Cube 授权拦截，**未在源码确认** |
| DP-06 | 查看详情 | Cube 默认行操作「详情」 | GET `/Nodes/DomainProvider/Detail?id=` | `id` | Cube 默认详情页 | **未在源码确认** |
| DP-07 | 删除 DNS 凭据 | Cube 默认行操作「删除」 | POST `/Nodes/DomainProvider/Delete` | `keys` | Cube 默认删除；控制器无 `OnDelete` 重写 | **未在源码确认**是否禁止删除启用项 |

说明：静态块 `SearchFields.AddField` 注册了 `Provider`、`Domain`、`Enable`、`Endpoint`、`Region`（`DomainProviderController.cs:33-37`），但重写 `Search` **未**读取 `Provider`、`Endpoint`、`Region`，实体 `Search` 亦不支持这三项（`域名供应商.cs:267-276`）。若 Cube 默认搜索 UI 提交上述字段，是否参与过滤：**未在源码确认**。`Search` 读取 `p["domain"]`（小写），与 `SearchFields` 字段名 `Domain` 的映射关系：**未在源码确认**。

## 4. 列表

### 搜索控件（以 cshtml 为准）

本页视图目录不存在，**无** `_List_Search.cshtml` 或其它本控制器专属 cshtml。

| 小节 | 内容 |
|------|------|
| 搜索控件 | **无**（无 cshtml 可引用）。`Search` 在后端读取 `domain`、`enable`、`dtStart`、`dtEnd`、`Q`（`DomainProviderController.cs:65-71`），是否在页面上有对应输入框依赖 Cube 默认列表模板，**未在源码确认**。 |
| 元数据搜索字段 | 控制器静态块 `SearchFields`：`Provider`、`Domain`、`Enable`、`Endpoint`、`Region`（`DomainProviderController.cs:33-37`）；与 `Search` 实际过滤字段不完全一致，见 DP-03 说明。 |

### 列

静态构造：`ListFields.RemoveCreateField().RemoveRemarkField()`（`DomainProviderController.cs:21`）；`ListFields.RemoveField("AppSecret", "DNSZoneId")`（`DomainProviderController.cs:24`）。

按同仓库 `NodeLocation.md` 对 Cube 扩展的引用，`RemoveCreateField()` 移除列表列：`CreateUserID`、`CreateUser`、`CreateUserName`、`CreateTime`、`CreateIP`；`RemoveRemarkField()` 移除：`Remark`、`Description`（扩展方法实现位于 NewLife.Cube `FieldCollection`，本仓库未包含源码）。

**列表 `AppKey` 列**：`GetValue` 改为 `MaskKey`：长度大于 8 时显示前 4 位 + `****` + 后 4 位，否则原样（`DomainProviderController.cs:27-30`、`43-48`）。

**未**在控制器 `RemoveField` 的实体字段（默认仍可能出现在列表元数据中，列顺序与格式化 **未在源码确认**）：

| 显示名（`[DisplayName]`） | 字段名 | 说明 |
|---------------------------|--------|------|
| 编号 | Id | `域名供应商.cs:28-32` |
| 供应商 | Provider | 描述含 Aliyun/TencentCloud/UCloud，`域名供应商.cs:35-40` |
| 名称 | Name | 主字段 `Master = true`，`域名供应商.cs:44-48` |
| AppKey | AppKey | 列表掩码见上；表单仍为完整值，**未在源码确认**详情页是否掩码 |
| 域名 | Domain | `域名供应商.cs:67-72` |
| API端点 | Endpoint | `域名供应商.cs:75-80` |
| 地域 | Region | UCloud 默认 cn-bj2，`域名供应商.cs:91-96` |
| 启用 | Enable | `域名供应商.cs:99-104` |
| 更新者 | UpdateUserID | `域名供应商.cs:133-140` |
| 更新时间 | UpdateTime | `域名供应商.cs:143-149` |
| 更新地址 | UpdateIP | `域名供应商.cs:152-158` |

**列表不展示**（`RemoveField`）：`AppSecret`、`DNSZoneId`（`DomainProviderController.cs:24`）。二者在新增/编辑表单中仍为实体字段（`域名供应商.cs:58-88`），表单是否默认展示 **未在源码确认**（无 `_Form_*.cshtml`）。

### 行操作

无 `_List_Toolbar_Custom.cshtml`。除 Cube 默认编辑、删除、详情等外无自定义行按钮；默认按钮文案 **未在源码确认**。

### 工具栏

无 `_List_Toolbar_Batch.cshtml`、无 `_List_Toolbar_Custom.cshtml`。Cube 默认「添加」及注释中提到的导出 Excel、导出 Json、分享页（`DomainProviderController.cs:57-58`）是否出现在工具栏 **未在源码确认**。

### 图表

无。

## 5. 表单与副作用

无 `Views/DomainProvider/_Form_*.cshtml`；新增/编辑为 Cube 默认表单。控制器无 `OnInsert` / `OnUpdate` / `Valid` 重写。

| 项 | 说明 | 证据 |
|----|------|------|
| 敏感字段 | 列表隐藏 `AppSecret`、`DNSZoneId`；列表 `AppKey` 掩码 | `DomainProviderController.cs:24`、`27-30` |
| 保存拦截 | `UserInterceptor`（`AllowEmpty = false`）、`TimeInterceptor`、`IPInterceptor`（`AllowEmpty = false`） | `域名供应商.Biz.cs:42-45` |
| 数据校验 | `Valid` 调用基类，无额外业务修正（注释掉的初始化/时间/IP 填充未启用） | `域名供应商.Biz.cs:54-77` |
| IDnsConfig | 实体实现 `IDnsConfig`，供 `DnsProviderFactory` 等读取 `AppKey`/`AppSecret`/`Domain`/`Endpoint` | `域名供应商.Biz.cs:30`、`120-125` |
| 域名下拉缓存 | `GetDomainList()` 字段缓存供「魔方前台下拉选择」（非本控制器 Action） | `域名供应商.Biz.cs:129-137` |
| DDNS 运行时 | `DnsService` 按域名匹配启用凭据，**不在本页 HTTP Action 内触发** | `Stardust.Server/Services/DnsService.cs:108-110` |

无加密存储、无保存时自动创建关联对象：**未在源码确认**其它副作用。

## 6. 接口一览

| 类型 | 说明 | 权限 | 返回 |
|------|------|------|------|
| 标准 Cube CRUD | Index、GetPage、Get、Add、Edit、Detail、Delete 等（路由前缀与动词以 Cube 约定为准，**未在源码确认**每条路径名） | Cube `[EntityAuthorize]` 默认，**未在源码确认**粒度 | 页面或 JSON |
| 自定义 public Action | **无** | — | — |

受保护重写：`Search`（`DomainProviderController.cs:63-72`），经列表/GetPage 入口触发，不单独暴露路径。

WebApi 侧元数据路由示例：`Nodes/DomainProvider/meta`（`Stardust.WebApiTests/Areas/NodesTests.cs:27`）。

## 7. WebApi 差异

| 项 | MVC（`Stardust.Web/.../DomainProviderController.cs`） | WebApi（`Stardust.WebApi/.../DomainProviderController.cs`） |
|----|------------------------------------------------------|------------------------------------------------------------|
| 基类 | `EntityController<DomainProvider>`（`:17`） | `NodesEntityController<DomainProvider>`（WebApi `:17`；定义于 `Stardust.WebApi/Areas/Nodes/NodesArea.cs:18-19`） |
| `ListFields` | `RemoveCreateField` / `RemoveRemarkField`；移除 `AppSecret`、`DNSZoneId`；`AppKey` 掩码（`:21-30`） | 相同（WebApi `:21-30`） |
| `SearchFields` | `Provider`、`Domain`、`Enable`、`Endpoint`、`Region`（`:33-37`） | 相同（WebApi `:33-37`） |
| `Search` | 有（`:63-72`） | 有（WebApi `:63-72`），逻辑一致 |
| 自定义 public Action | **无** | **无** |

**自定义 Action 在 WebApi 均无缺失**（两侧均无 public 自定义 Action）。

**行为差异（非 Action）**：MVC 与 WebApi 静态配置与 `Search` 一致；仅基类不同（`EntityController` vs `NodesEntityController`）。WebApi 控制器文件 `namespace` 仍为 `Stardust.Web.Areas.Nodes.Controllers`（WebApi 文件 `:12`），HTTP 前缀以 WebApi 项目注册为准，**未在源码确认**与 MVC 6680 端口 URL 是否同路径。


### 2026-11-04 WebApi 补齐记录

- 2026-11-04 复核：MVC/WebApi 逐一 diff 对照（矩阵 `.temp/gap/node.md`），`ListFields` / `SearchFields` / `Search` 一致，无自定义 Action，**无需改动**。
- 基类差异（`EntityController` → `NodesEntityController`）为 WebApi 适配层，无行为差。
## 8. 新前端必须保留

- [ ] Nodes 侧栏 `[Menu(120, true)]`「域名供应商」进入 `/Nodes/DomainProvider`
- [ ] 列表列：展示 §4 所列字段；不展示 `AppSecret`、`DNSZoneId`；不展示 `RemoveCreateField` / `RemoveRemarkField` 隐藏的创建信息、备注
- [ ] 列表 `AppKey` 掩码规则：长度 &gt; 8 时为前 4 + `****` + 后 4（`DomainProviderController.cs:43-48`）
- [ ] 列表查询：与 `Search` 一致，支持 `domain`、`enable`、`dtStart`、`dtEnd`、`Q`；对齐 `DomainProvider.Search` 语义（`域名供应商.cs:267-276`）；旧页无 cshtml 搜索区，勿将未接入后端的 `Provider`/`Endpoint`/`Region` 误当作已生效条件（见 DP-03）
- [ ] 标准新增、编辑、详情、删除
- [ ] 表单字段：供应商、名称、AppKey、AppSecret、域名、API 端点、DNS Zone ID、地域、启用（实体 `域名供应商.cs` 各 `[DisplayName]`）
- [ ] 保存：实体拦截器（用户、时间、IP）与 `Valid` 行为
- [ ] 运行时 DDNS 仍依赖启用且域名匹配的 `DomainProvider` 记录（`DnsService.cs:108-110`），与本页 CRUD 数据一致即可
- [ ] 三条导航（应用/节点/项目）**不**需要链入本页（源码无链接）

## 9. 证据

- `Stardust.Web/Areas/Nodes/Controllers/DomainProviderController.cs`
- `Stardust.WebApi/Areas/Nodes/Controllers/DomainProviderController.cs`
- `Stardust.Web/Areas/Nodes/NodesArea.cs`
- `Stardust.Data/Nodes/域名供应商.cs`
- `Stardust.Data/Nodes/域名供应商.Biz.cs`
- `Stardust.Server/Services/DnsService.cs`（运行时匹配上下文）
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Stardust.WebApiTests/Areas/NodesTests.cs`（`Nodes/DomainProvider/meta`）

（已确认不存在：`Stardust.Web/Areas/Nodes/Views/DomainProvider/` 目录及其中 `.cshtml`。）
