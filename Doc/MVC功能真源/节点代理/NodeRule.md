# 节点规则（Nodes/NodeRule）

> 块：节点代理  
> MVC：`Stardust.Web/Areas/Nodes/Controllers/NodeRuleController.cs`  
> WebApi：`Stardust.WebApi/Areas/Nodes/Controllers/NodeRuleController.cs`  
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(10)]`（`NodeRuleController.cs:9`，未写 `false`，默认进入 Nodes 区域侧栏）；区域为「节点管理」`NodesArea`（`NodesArea.cs:8-9`）。类注释为「节点规则。为节点配置自定义规则（告警阈值、部署策略），支持按条件匹配」（`NodeRuleController.cs:8`）；实体表描述为「节点规则。根据IP规则，自动识别匹配节点名称」（`Stardust.Data/Nodes/节点规则.cs:16-20`）。

本页维护 **IP 匹配规则库**：为每条规则配置匹配模式（支持 `*`）、匹配后节点应使用的名称与分类、启用、优先级、以及「新节点」是否在匹配 IP 且无节点时自动建节点（`节点规则.cs:32-78`）。后台 `NodeResolver.Match` / `Matchs` 与 `TraceItemController.FixDisplay` 等会读取启用规则做 IP 匹配或修正显示名（`Stardust.Data/NodeResolver.cs:50-87`；`Stardust.Web/Areas/Monitors/Controllers/TraceItemController.cs:102-123`），与本 MVC 页的增删改查相互独立。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Nodes/NodeRule` | Cube 默认 Index；控制器无自定义 Index |
| 新增 | `/Nodes/NodeRule/Add` | Cube 默认 Add |
| 编辑 | `/Nodes/NodeRule/Edit?Id={id}` | Cube 默认 Edit |
| 详情 | `/Nodes/NodeRule/Detail?id={id}` | Cube 默认 Detail |

视图目录 `Stardust.Web/Areas/Nodes/Views/NodeRule` **不存在**（仓库内无该路径下任何 `.cshtml`）。列表与表单沿用 Cube 默认视图，无 `_List_Search.cshtml`、`_List_Toolbar_Custom.cshtml`、`_Form_*.cshtml`。

### 谁链进来

| 来源 | 说明 | 文件:行号 |
|------|------|-----------|
| Nodes 区域侧栏 | `[Menu(10)]` 菜单项「节点规则」（E2E 侧栏快照含「节点规则」文案，`Stardust.Web.Vue/e2e/screenshots/_sidebar/menu-report.txt:24`） | `NodeRuleController.cs:9` |
| 应用导航 `_App_Nav.cshtml` | **未**出现 `NodeRule` 或「节点规则」链接 | 通读 `Stardust.Web/Views/Shared/_App_Nav.cshtml:43-87`，无本页 URL |
| 节点导航 `_Node_Nav.cshtml` | **未**链到本页；页签含节点名、在线、历史、命令、性能、框架推荐；StarAgent 产品时另有应用在线、应用发布 | `_Node_Nav.cshtml:18-30`，无 `NodeRule` |
| 项目导航 `_Project_Nav.cshtml` | **未**链到本页；「节点」→ `/Nodes/Node?projectId=` | `_Project_Nav.cshtml:16-24`，无 `NodeRule` |
| 其它 `Stardust.Web` cshtml | 全文检索 `NodeRule` / `/Nodes/NodeRule` **无匹配** | 已检索 `Stardust.Web/**/*.cshtml` |

### 本页链出去

| 入口 | 目标 | 依据 |
|------|------|------|
| 列「审计日志」（Log） | `/Admin/Log?category=节点规则&linkId={Id}`，`_frame` | `NodeRuleController.cs:20-24` |

名称列（实体 `Name` 为 `Master = true`，`节点规则.cs:45`）是否链到编辑/详情：**未在源码确认**（依赖 Cube 默认主字段链接行为）。

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| R01 | 打开节点规则列表 | Nodes 侧栏 `[Menu(10)]` | GET `/Nodes/NodeRule` | Cube 分页参数 | 渲染 Cube 默认列表页 | 未在源码确认鉴权失败表现 |
| R02 | 分页浏览列表 | Cube 默认分页 | GET `/Nodes/NodeRule` | 分页、排序 | 调用重写 `Search`，返回当前页 `NodeRule` 集合（`NodeRuleController.cs:31-38`） | 标准 Cube 行为 |
| R03 | 带服务端条件的列表查询 | Cube 默认列表刷新（**本页无 cshtml 搜索区，具体控件未在源码确认**） | GET `/Nodes/NodeRule` | 若请求携带：`dtStart`、`dtEnd`、`Q`（由 `Search` 读取，`NodeRuleController.cs:35-38`） | 控制器调用 `NodeRule.Search(start, end, p["Q"], p)`（`NodeRuleController.cs:38`）。实体层 `Search(Boolean? newNode, Boolean? enable, DateTime start, DateTime end, String key, PageParameter page)` 在 `newNode`/`enable` 非空时过滤，并按 `UpdateTime` 区间与 `SearchWhereByKeys(key)` 过滤（`节点规则.cs:207-216`）；**控制器未从 `Pager` 读取 `newNode`/`enable`** | 日期未填时 `Between` 行为依赖 XCode 默认，**未在源码确认**；`Q` 匹配哪些字段依赖基类 `SearchWhereByKeys`，**未在源码确认**；四参数 `Search` 调用与六参数实体签名在静态类型上是否一致，**未在源码确认** |
| R04 | 新增规则 | Cube 默认「添加」 | GET+POST `/Nodes/NodeRule/Add` | 表单字段（Cube 默认） | 插入 `NodeRule`；`LogOnChange = true` 记录变更（`NodeRuleController.cs:15`）；实体 `Valid` + 拦截器（`节点规则.Biz.cs:21-34`） | 验证失败由 Cube/`Valid` 提示，**未在源码确认**文案 |
| R05 | 编辑规则 | Cube 默认行操作「编辑」 | GET+POST `/Nodes/NodeRule/Edit?Id=` | `Id` + 表单 | 同 R04 更新；`LogOnChange` 同上 | 无权限时 Cube 授权拦截，**未在源码确认** |
| R06 | 查看详情 | Cube 默认行操作「详情」 | GET `/Nodes/NodeRule/Detail?id=` | `id` | Cube 默认详情页 | **未在源码确认** |
| R07 | 删除规则 | Cube 默认行操作「删除」 | POST `/Nodes/NodeRule/Delete` | `keys` | Cube 默认删除；控制器无 `OnDelete` 重写 | **未在源码确认**是否禁止删除启用项 |
| R08 | 打开审计日志 | 列表列「审计日志」 | GET `/Admin/Log?category=节点规则&linkId={Id}` | `linkId` | 内嵌 `_frame` 打开管理端日志 | 未在源码确认 Log 页权限 |

说明：静态块中 `//var appId = p["appId"].ToInt(-1);` **已注释**，列表不按 `appId` 过滤（`NodeRuleController.cs:33`）。

## 4. 列表

### 搜索控件（以 cshtml 为准）

本页视图目录不存在，**无** `_List_Search.cshtml` 或其它本控制器专属 cshtml。

| 小节 | 内容 |
|------|------|
| 搜索控件 | **无**（无 cshtml 可引用）。`Search` 在后端读取 `dtStart`、`dtEnd`、`Q`（`NodeRuleController.cs:35-38`），是否在页面上有对应输入框依赖 Cube 默认列表模板，**未在源码确认**。 |

### 列

静态构造：`ListFields.RemoveField("Remark")`（`NodeRuleController.cs:17`）；**未**调用 `RemoveCreateField()` / `RemoveRemarkField()` 扩展（与 `NodeLocationController` 等不同）。

新增虚拟列：

| 列/显示名 | 字段或虚拟列 | 行为 |
|-----------|--------------|------|
| 审计日志 | Log（锚在 `CreateUserID` 位置） | 链 `/Admin/Log?category=节点规则&linkId={Id}`，`_frame`（`NodeRuleController.cs:20-24`） |

**未**在控制器 `RemoveField` 的实体字段（默认仍可能出现在列表元数据中，列顺序与格式化 **未在源码确认**）：

| 显示名（`[DisplayName]`） | 字段名 | 说明 |
|---------------------------|--------|------|
| 编号 | Id | `节点规则.cs:25-30` |
| 规则 | Rule | 支持 `*` 模糊匹配，`节点规则.cs:32-38` |
| 名称 | Name | 主字段 `Master = true`，`节点规则.cs:40-46` |
| 分类 | Category | `节点规则.cs:48-54` |
| 启用 | Enable | `节点规则.cs:56-62` |
| 优先级 | Priority | 数字越大越高，`节点规则.cs:64-70` |
| 新节点 | NewNode | 匹配 IP 无节点时是否新建，`节点规则.cs:72-78` |
| 创建者 | CreateUserID | `Category("扩展")`，`节点规则.cs:80-87` |
| 创建时间 | CreateTime | `节点规则.cs:89-96` |
| 创建地址 | CreateIP | `节点规则.cs:98-105` |
| 更新者 | UpdateUserID | `节点规则.cs:107-114` |
| 更新时间 | UpdateTime | `节点规则.cs:116-123` |
| 更新地址 | UpdateIP | `节点规则.cs:125-132` |

列表 **不** 展示：备注 `Remark`（`RemoveField`，`NodeRuleController.cs:17`）。

### 行操作

无 `_List_Toolbar_Custom.cshtml`。除 Cube 默认编辑、删除、详情等外无自定义行按钮；默认按钮文案 **未在源码确认**。

### 工具栏

无 `_List_Toolbar_Batch.cshtml`、无 `_List_Toolbar_Custom.cshtml`。Cube 默认「添加」等工具栏 **未在源码确认**。

### 图表

无。

## 5. 表单与副作用

无 `Views/NodeRule/_Form_*.cshtml`；新增/编辑为 Cube 默认表单。列表隐藏的 `Remark` 仍可能在表单中展示（**未在源码确认** Cube 是否同步隐藏）。

| 项 | 说明 | 证据 |
|----|------|------|
| 变更审计 | `LogOnChange = true` | `NodeRuleController.cs:15` |
| 保存拦截 | `UserInterceptor`、`TimeInterceptor`、`IPInterceptor` | `节点规则.Biz.cs:21-23` |
| 数据校验 | `Valid` 调用基类，无额外业务修正（注释掉的用户/时间/IP 填充未启用） | `节点规则.Biz.cs:28-48` |
| IP 匹配副作用 | `NodeResolver.Match` / `Matchs` 读取启用规则按 IP 匹配；节点同步等逻辑 **不在本页 HTTP Action 内触发** | `NodeResolver.cs:50-87` |
| 埋点显示名修正 | `TraceItemController.FixDisplay` 批量读取启用 `NodeRule` 修正 `TraceItem.DisplayName` | `TraceItemController.cs:102-123`（Action 在 Monitors 区，非本控制器） |

## 6. 接口一览

| 类型 | 说明 | 权限 | 返回 |
|------|------|------|------|
| 标准 Cube CRUD | Index、GetPage、Get、Add、Edit、Detail、Delete 等（路由前缀与动词以 Cube 约定为准，**未在源码确认**每条路径名） | Cube `[EntityAuthorize]` 默认，**未在源码确认**粒度 | 页面或 JSON |
| 自定义 public Action | **无** | — | — |

受保护重写：`Search`（`NodeRuleController.cs:31-38`），经列表/GetPage 入口触发，不单独暴露路径。

WebApi 侧元数据路由示例：`Nodes/NodeRule/meta`（`Stardust.WebApiTests/Areas/NodesTests.cs:22`）。

## 7. WebApi 差异

| 项 | MVC（`Stardust.Web/.../NodeRuleController.cs`） | WebApi（`Stardust.WebApi/.../NodeRuleController.cs`） |
|----|--------------------------------------------------|--------------------------------------------------------|
| 基类 | `EntityController<NodeRule>`（`:11`） | `NodesEntityController<NodeRule>`（WebApi `:11`；定义于 `NodesArea.cs:17-18`） |
| `LogOnChange` | `true`（`:15`） | `true`（WebApi `:15`） |
| `ListFields` | 移除 `Remark`；审计列 Log（`:17-25`） | 相同（WebApi `:17-25`） |
| `Search` | 有（`:31-38`） | 有（WebApi `:31-38`），逻辑一致 |

**自定义 Action 在 WebApi 均无缺失**（两侧均无 public 自定义 Action）。

**行为差异（非 Action）**：静态块与 `Search` 一致；WebApi 控制器文件 `namespace` 仍为 `Stardust.Web.Areas.Nodes.Controllers`（WebApi 文件 `:6`），HTTP 前缀以 WebApi 项目注册为准，**未在源码确认**与 MVC 6680 端口 URL 是否同路径。


### 2026-11-04 WebApi 补齐记录

- 2026-11-04 复核：无自定义 Action，`Search` / `ListFields` / `LogOnChange` 一致，**无需改动**。
- 基类差异（`EntityController` → `NodesEntityController`）为 WebApi 适配层，无行为差。
## 8. 新前端必须保留

- [ ] Nodes 侧栏 `[Menu(10)]`「节点规则」进入 `/Nodes/NodeRule`
- [ ] 列表列：展示 §4 所列字段；不展示备注 `Remark`；含「审计日志」→ `/Admin/Log?category=节点规则&linkId={Id}`，内嵌 `_frame`
- [ ] 列表查询：与 `Search` 一致，支持 `dtStart`、`dtEnd`、`Q`（旧页无 cshtml 搜索区，新前端需对齐后端语义；实体层另支持 `newNode`/`enable` 过滤但 MVC 控制器未读对应参数）
- [ ] 标准新增、编辑、详情、删除
- [ ] 保存：实体拦截器与 `Valid`；变更审计（`LogOnChange`）
- [ ] 规则字段：规则（IP/`*`）、名称、分类、启用、优先级、新节点
- [ ] 后台 IP 匹配与 `NodeResolver` / 启用规则数据一致
- [ ] 三条导航（应用/节点/项目）**不**需要链入本页（源码无链接）

## 9. 证据

- `Stardust.Web/Areas/Nodes/Controllers/NodeRuleController.cs`
- `Stardust.WebApi/Areas/Nodes/Controllers/NodeRuleController.cs`
- `Stardust.Web/Areas/Nodes/NodesArea.cs`
- `Stardust.Data/Nodes/节点规则.cs`
- `Stardust.Data/Nodes/节点规则.Biz.cs`
- `Stardust.Data/NodeResolver.cs`
- `Stardust.Web/Areas/Monitors/Controllers/TraceItemController.cs`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Stardust.WebApiTests/Areas/NodesTests.cs`
- `Stardust.Web.Vue/e2e/screenshots/_sidebar/menu-report.txt`

（已确认不存在：`Stardust.Web/Areas/Nodes/Views/NodeRule/` 目录及其中 `.cshtml`。）
