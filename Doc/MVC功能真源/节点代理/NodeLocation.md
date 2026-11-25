# 节点定位（Nodes/NodeLocation）

> 块：节点代理  
> MVC：`Stardust.Web/Areas/Nodes/Controllers/NodeLocationController.cs`  
> WebApi：`Stardust.WebApi/Areas/Nodes/Controllers/NodeLocationController.cs`  
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(10, true, Icon = "fa-table")]`（`NodeLocationController.cs:16`，第二参数 `true` 表示进入 Nodes 区域侧栏菜单）；区域为「节点管理」`NodesArea`（`NodesArea.cs:8-9`）。类注释与实体描述均为「节点定位。根据网关IP和MAC规则，自动匹配节点所在地理位置」（`NodeLocationController.cs:15`、`Stardust.Data/Nodes/节点定位.cs:16-22`）。

本页维护**节点定位规则库**：为每条规则配置名称、局域网 IP / MAC / 公网 IP 匹配模式（支持 `*`）、是否启用、省市区与地址/位置信息。节点上报网关信息时，后台 `NodeLocation.Match` 会按启用规则自动匹配地理位置（`Stardust.Data/Nodes/节点定位.Biz.cs:159-172`；节点侧调用见 `Stardust.Data/Nodes/节点.Biz.cs:653-660`），与本 MVC 页的增删改查相互独立。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Nodes/NodeLocation` | Cube 默认 Index；控制器无自定义 Index |
| 新增 | `/Nodes/NodeLocation/Add` | Cube 默认 Add |
| 编辑 | `/Nodes/NodeLocation/Edit?Id={id}` | Cube 默认 Edit |
| 详情 | `/Nodes/NodeLocation/Detail?id={id}` | Cube 默认 Detail |

视图目录 `Stardust.Web/Areas/Nodes/Views/NodeLocation` **不存在**（仓库内无该路径下任何 `.cshtml`）。列表与表单沿用 Cube 默认视图，无 `_List_Search.cshtml`、`_List_Toolbar_Custom.cshtml`、`_Form_*.cshtml`。

### 谁链进来

| 来源 | 说明 | 文件:行号 |
|------|------|-----------|
| Nodes 区域侧栏 | `[Menu(10, true)]` 菜单项「节点定位」（侧栏文案来自实体/菜单元数据，E2E 快照见 `Stardust.Web.Vue/e2e/screenshots/_sidebar/menu-report.txt` 中「节点定位」） | `NodeLocationController.cs:16` |
| 应用导航 `_App_Nav.cshtml` | **未**出现 `NodeLocation` 或「节点定位」链接 | 通读 `Stardust.Web/Views/Shared/_App_Nav.cshtml:43-87`，无本页 URL |
| 节点导航 `_Node_Nav.cshtml` | **未**链到本页；页签含节点名、在线、历史、命令、性能、框架推荐；StarAgent 产品时另有应用在线、应用发布 | `_Node_Nav.cshtml:18-30`，无 `NodeLocation` |
| 项目导航 `_Project_Nav.cshtml` | **未**链到本页；「节点」→ `/Nodes/Node?projectId=` | `_Project_Nav.cshtml:16-24`，无 `NodeLocation` |
| 其它 `Stardust.Web` cshtml | 全文检索 `NodeLocation` **无匹配** | 已检索 `Stardust.Web/**/*.cshtml` |

### 本页链出去

`NodeLocationController` **未**配置 `ListFields` 链接列或自定义行按钮（静态块仅 `RemoveCreateField` / `RemoveRemarkField` 与表单 `AreaId` 视图，`NodeLocationController.cs:25-38`）。

名称列（实体 `Name` 为 `Master = true`，`节点定位.cs:39`）是否链到编辑/详情：**未在源码确认**（依赖 Cube 默认主键/主字段链接行为）。

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| L01 | 打开节点定位列表 | Nodes 侧栏 `[Menu(10, true)]` | GET `/Nodes/NodeLocation` | Cube 分页参数 | 渲染 Cube 默认列表页 | 未在源码确认鉴权失败表现 |
| L02 | 分页浏览列表 | Cube 默认分页 | GET `/Nodes/NodeLocation` | 分页、排序 | 调用重写 `Search`，返回当前页 `NodeLocation` 集合（`NodeLocationController.cs:51-65`） | 标准 Cube 行为 |
| L03 | 带服务端条件的列表查询 | Cube 默认列表刷新（**本页无 cshtml 搜索区，具体控件未在源码确认**） | GET `/Nodes/NodeLocation` | 若请求携带：`name`、`enable`、`areaId`、`dtStart`、`dtEnd`、`Q`（由 `Search` 读取，`NodeLocationController.cs:53-65`） | 传入 `NodeLocation.Search(name, areaId, enable, start, end, key, p)`（`节点定位.Biz.cs:134-144`）：`name` 精确匹配名称；`areaId >= 0` 过滤地区；`enable` 可空过滤启用；`UpdateTime` 落在 `dtStart`~`dtEnd`；`Q` 走 `SearchWhereByKeys` | 日期未填时 `Between` 行为依赖 XCode 默认，**未在源码确认**；`Q` 匹配哪些字段依赖基类 `SearchWhereByKeys`，**未在源码确认** |
| L04 | 新增定位规则 | Cube 默认「添加」 | GET+POST `/Nodes/NodeLocation/Add` | 表单字段（Cube 默认） | 插入 `NodeLocation`；实体 `Valid` + `UserInterceptor` / `TimeInterceptor` / `IPInterceptor`（`节点定位.Biz.cs:32-41`、`50-73`） | 验证失败由 Cube/`Valid` 提示，**未在源码确认**文案 |
| L05 | 编辑定位规则 | Cube 默认行操作「编辑」 | GET+POST `/Nodes/NodeLocation/Edit?Id=` | `Id` + 表单 | 同 L04 更新；地区字段表单使用 `ItemView = "_Area3"`（`NodeLocationController.cs:35-37`） | 无权限时 Cube 授权拦截，**未在源码确认** |
| L06 | 查看详情 | Cube 默认行操作「详情」 | GET `/Nodes/NodeLocation/Detail?id=` | `id` | Cube 默认详情页 | **未在源码确认** |
| L07 | 删除定位规则 | Cube 默认行操作「删除」 | POST `/Nodes/NodeLocation/Delete` | `keys` | Cube 默认删除；控制器无 `OnDelete` 重写 | **未在源码确认**是否禁止删除启用项 |

说明：静态块中 `SearchFields.AddDataField("AreaId")` 与 `View = "_Area3"` **已注释**，未启用（`NodeLocationController.cs:27-30`）。控制器内 `Valid` 重写（含 `areaId` 路径拆分）**整段注释**（`NodeLocationController.cs:68-84`），当前不生效。

## 4. 列表

### 搜索控件（以 cshtml 为准）

本页视图目录不存在，**无** `_List_Search.cshtml` 或其它本控制器专属 cshtml。

| 小节 | 内容 |
|------|------|
| 搜索控件 | **无**（无 cshtml 可引用）。`Search` 在后端读取 `name`、`enable`、`areaId`、`dtStart`、`dtEnd`、`Q`（`NodeLocationController.cs:53-65`），是否在页面上有对应输入框依赖 Cube 默认列表模板，**未在源码确认**。 |
| 注释掉的配置 | 控制器静态块中地区高级搜索 `_Area3` **未**加入 `SearchFields`（`NodeLocationController.cs:27-30`）。 |

### 列

静态构造：`ListFields.RemoveCreateField().RemoveRemarkField()`（`NodeLocationController.cs:25`）。

按同仓库 `NodeVersion.md` 对 Cube 扩展的引用，`RemoveCreateField()` 移除列表列：`CreateUserID`、`CreateUser`、`CreateUserName`、`CreateTime`、`CreateIP`；`RemoveRemarkField()` 移除：`Remark`、`Description`（扩展方法实现位于 NewLife.Cube `FieldCollection`，本仓库未包含源码）。

**未**在控制器 `RemoveField` 的实体字段（默认仍可能出现在列表元数据中，列顺序与格式化 **未在源码确认**）：

| 显示名（`[DisplayName]`） | 字段名 | 说明 |
|---------------------------|--------|------|
| 编号 | Id | `节点定位.cs:28-32` |
| 名称 | Name | 主字段 `Master = true`，`节点定位.cs:35-40` |
| 局域网IP | LanIPRule | `节点定位.cs:44-48` |
| MAC规则 | MacRule | `节点定位.cs:52-56` |
| 公网IP | WanIPRule | `节点定位.cs:60-64` |
| 启用 | Enable | `节点定位.cs:68-72` |
| 地区 | AreaId | `ItemType = "area3"`，`节点定位.cs:76-80` |
| 地址 | Address | `节点定位.cs:84-88` |
| 位置 | Location | `节点定位.cs:92-96` |
| 更新者 | UpdateUserID | `节点定位.cs:134-141` |
| 更新时间 | UpdateTime | `DataScale = "time"`，`节点定位.cs:143-150` |
| 更新地址 | UpdateIP | `节点定位.cs:152-159` |

扩展映射列 **地区名** `AreaName`（`Map(__.AreaId)`，`节点定位.Biz.cs:119-121`）是否出现在 GetPage 列表：**未在源码确认**。

### 行操作

无 `_List_Toolbar_Custom.cshtml`。除 Cube 默认编辑、删除、详情等外无自定义行按钮；默认按钮文案 **未在源码确认**。

### 工具栏

无 `_List_Toolbar_Batch.cshtml`、无 `_List_Toolbar_Custom.cshtml`。Cube 默认「添加」等工具栏 **未在源码确认**。

### 图表

无。

## 5. 表单与副作用

无 `Views/NodeLocation/_Form_*.cshtml`；新增/编辑为 Cube 默认表单。

| 项 | 说明 | 证据 |
|----|------|------|
| 地区三级联动 | 新增/编辑表单字段 `AreaId` 的 `ItemView = "_Area3"` | `NodeLocationController.cs:31-37` |
| `_Area3` 片段 | 本仓库 `Stardust.Web` 内 **未**检索到 `_Area3.cshtml`；具体 DOM 与提交字段名 **未在源码确认**（可能来自 NewLife.Cube 共享视图） | 已检索 `Stardust.Web/**/*.cshtml`，无 `_Area3` |
| 实体地区类型 | 列定义 `ItemType = "area3"` | `节点定位.cs:79` |
| 保存拦截 | `UserInterceptor`（`AllowEmpty = false`）、`TimeInterceptor`、`IPInterceptor`（`AllowEmpty = false`） | `节点定位.Biz.cs:38-41` |
| 数据校验 | `Valid` 调用基类，无额外业务修正（注释掉的初始化/时间/IP 填充未启用） | `节点定位.Biz.cs:50-73` |
| 注释掉的 `Valid` | MVC 控制器内 post 时拆分 `areaId` 路径、非 post 时回填 `page["AreaId"]` **未启用** | `NodeLocationController.cs:68-84` |
| 规则匹配副作用 | `Match` / `IsMatch` 供节点同步位置使用，**不在本页 HTTP Action 内触发** | `节点定位.Biz.cs:159-182`；`节点.Biz.cs:653-660` |

## 6. 接口一览

| 类型 | 说明 | 权限 | 返回 |
|------|------|------|------|
| 标准 Cube CRUD | Index、GetPage、Get、Add、Edit、Detail、Delete 等（路由前缀与动词以 Cube 约定为准，**未在源码确认**每条路径名） | Cube `[EntityAuthorize]` 默认，**未在源码确认**粒度 | 页面或 JSON |
| 自定义 public Action | **无** | — | — |

受保护重写：`Search`（`NodeLocationController.cs:51-65`），经列表/GetPage 入口触发，不单独暴露路径。

WebApi 侧元数据路由示例：`Nodes/NodeLocation/meta`（`Stardust.WebApiTests/Areas/NodesTests.cs:21`）。

## 7. WebApi 差异

| 项 | MVC（`Stardust.Web/.../NodeLocationController.cs`） | WebApi（`Stardust.WebApi/.../NodeLocationController.cs`） |
|----|------------------------------------------------------|------------------------------------------------------------|
| 基类 | `EntityController<NodeLocation>`（`:18`） | `NodesEntityController<NodeLocation>`（WebApi `:18`；定义于 `NodesArea.cs:18-19`） |
| `ListFields` | `RemoveCreateField().RemoveRemarkField()`（`:25`） | 相同（WebApi `:25`） |
| 表单 `AreaId` | `AddFormFields` / `EditFormFields` 设 `ItemView = "_Area3"`（`:31-37`） | **无**对应静态配置（WebApi 静态块 `:20-26` 仅 `RemoveCreateField` / `RemoveRemarkField`） |
| `Search` | 有（`:51-65`） | 有（WebApi `:38-47`），逻辑一致（WebApi 未读注释掉的 `areaId` 拆分代码） |
| 自定义 public Action | **无** | **无** |

**自定义 Action 在 WebApi 均无缺失**（两侧均无 public 自定义 Action）。

**行为差异（非 Action）**：MVC 表单地区控件 `_Area3` 仅 MVC 静态块配置；WebApi `meta`/GetPage 是否仍下发 `area3` 类型字段依赖实体元数据，与 MVC 表单项视图 **未在源码确认**是否等价。WebApi 控制器文件 `namespace` 仍为 `Stardust.Web.Areas.Nodes.Controllers`（WebApi 文件 `:13`），HTTP 前缀以 WebApi 项目注册为准，**未在源码确认**与 MVC 6680 端口 URL 是否同路径。


### 2026-11-04 WebApi 补齐记录

- 2026-11-04 复核：无自定义 Action，`Search` / `ListFields` 一致，**无需改动**。
- 原有差异属有意不补：表单 `AreaId` 的 `ItemView="_Area3"`（表单视图横切，`area3` 类型由实体元数据经 meta 下发，Lov/选择器由 SPA 自做）。
## 8. 新前端必须保留

- [ ] Nodes 侧栏 `[Menu(10, true)]`「节点定位」进入 `/Nodes/NodeLocation`
- [ ] 列表列：展示 §4 所列字段；不展示 `RemoveCreateField` / `RemoveRemarkField` 隐藏的创建者、创建时间、创建地址、备注
- [ ] 列表查询：与 `Search` 一致，支持 `name`、`enable`、`areaId`、`dtStart`、`dtEnd`、`Q`（旧页无 cshtml 搜索区，新前端需对齐后端语义而非臆造控件）
- [ ] 标准新增、编辑、详情、删除
- [ ] 新增/编辑：地区 `AreaId` 使用省市区三级选择（对齐 MVC `ItemView = "_Area3"` / 实体 `area3`）
- [ ] 保存：实体拦截器（用户、时间、IP）与 `Valid` 行为
- [ ] 规则字段：名称、局域网 IP 规则、MAC 规则、公网 IP 规则（支持 `*`）、启用、地址、位置
- [ ] 节点侧自动匹配仍依赖 `NodeLocation.Match` 与启用规则（`节点定位.Biz.cs:159-172`），与本页 CRUD 数据一致即可
- [ ] 三条导航（应用/节点/项目）**不**需要链入本页（源码无链接）

## 9. 证据

- `Stardust.Web/Areas/Nodes/Controllers/NodeLocationController.cs`
- `Stardust.WebApi/Areas/Nodes/Controllers/NodeLocationController.cs`
- `Stardust.Web/Areas/Nodes/NodesArea.cs`
- `Stardust.Data/Nodes/节点定位.cs`
- `Stardust.Data/Nodes/节点定位.Biz.cs`
- `Stardust.Data/Nodes/节点.Biz.cs`（`NodeLocation.Match` 调用上下文）
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Stardust.WebApiTests/Areas/NodesTests.cs`（`Nodes/NodeLocation/meta`）

（已确认不存在：`Stardust.Web/Areas/Nodes/Views/NodeLocation/` 目录及其中 `.cshtml`。）
