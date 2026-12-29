# 节点框架（Nodes/NodeFramework）

> 块：节点代理  
> MVC：`Stardust.Web/Areas/Nodes/Controllers/NodeFrameworkController.cs`  
> WebApi：`Stardust.WebApi/Areas/Nodes/Controllers/NodeFrameworkController.cs`  
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[DisplayName("节点框架")]`、`[Menu(70)]`（`NodeFrameworkController.cs:17-18`，未写 `false`，按 Cube 惯例进入 Nodes 区域菜单）。

节点框架页在节点列表基础上筛选节点，并对选中节点批量**安装**或**卸载**各节点上的 **.NET 运行时/框架**（向节点下发 `framework/install`、`framework/uninstall` 远程指令，由节点在线时执行）。安装时可指定版本与安装包类型，版本留空或选「自动（最新）」时服务端为每个节点按 OS/架构解析匹配的安装包并校验 GLIBC 等兼容性；卸载时必须指定要卸的版本字符串。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 列表 | `/Nodes/NodeFramework` | Cube 默认 Index；控制器无自定义 Index |
| 列表（带项目） | `/Nodes/NodeFramework?projectId={projectId}` | `NodeFrameworkController.cs:38`、`Search` 使用 `projectId` |
| 安装框架 | `/Nodes/NodeFramework/InstallFramework` | `_List_Toolbar_Batch.cshtml:17-18`；`Node/_Node_FrameworkRec.cshtml:47` |
| 卸载框架 | `/Nodes/NodeFramework/UninstallFramework` | `_List_Toolbar_Batch.cshtml:20-21` |

视图目录无 `Index.cshtml`，列表 UI 为 Cube 默认列表，自定义片段为 `_List_Search.cshtml`、`_List_Toolbar_Batch.cshtml`。

### 谁链进来

| 来源 | 说明 | 文件:行号 |
|------|------|-----------|
| Nodes 区域菜单 | `[Menu(70)]`「节点框架」 | `NodeFrameworkController.cs:17-18` |
| 应用导航 `_App_Nav.cshtml` | **未**出现 `NodeFramework` 或「节点框架」链接 | 通读 `Stardust.Web/Views/Shared/_App_Nav.cshtml:43-87`，无本页 URL |
| 节点导航 `_Node_Nav.cshtml` | **未**链到本列表；仅有「框架推荐」→ `/Nodes/Node/FrameworkRecommend?id=` | `_Node_Nav.cshtml:24`（非本控制器） |
| 项目导航 `_Project_Nav.cshtml` | **未**链到本页；「节点」→ `/Nodes/Node?projectId=` | `_Project_Nav.cshtml:17` |
| 框架推荐面板「安装」 | POST 到 `NodeFramework/InstallFramework`，hidden `keys`/`ver`/`kind` | `Stardust.Web/Areas/Nodes/Views/Node/_Node_FrameworkRec.cshtml:47-52` |

### 本页链出去

`NodeFrameworkController` 未配置 `ListFields` 链接列（对比 `NodeController.cs:28-80`）。列表列是否带名称→详情等跳转：**未在源码确认**（依赖 Cube 默认 `Node` 元数据，本控制器无 `AddListField`/`RemoveField`）。

批量操作成功后为 `JsonRefresh` 刷新当前页，无跳转到其它 URL（`NodeFrameworkController.cs:119`、`158`）。

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| F01 | 打开节点框架列表 | Nodes 菜单 `[Menu(70)]` | GET `/Nodes/NodeFramework` | Cube 分页参数 | 展示 `Node` 实体列表 | 未在源码确认鉴权失败表现 |
| F02 | 按项目限定列表 | URL 查询 `projectId`（项目导航链到的是 `/Nodes/Node`，非本页；参数仍被 `Search` 读取） | GET `/Nodes/NodeFramework?projectId={projectId}` | `projectId` | 传入 `Node.Search(..., projectId, ...)`（`NodeFrameworkController.cs:38-57`） | `projectId` 默认 `-1` 时不加项目条件：未在 `Node.Search` 实现内确认，见 `NodeFrameworkController.cs:38` |
| F03 | 按分类筛选 | 搜索区「类别：」 | GET `/Nodes/NodeFramework`（列表刷新） | `category` | 传入 `Node.Search` 的 `category`（`NodeFrameworkController.cs:39-57`） | 控件：`_List_Search.cshtml:11-12` |
| F04 | 按产品筛选 | 搜索区「产品：」 | GET `/Nodes/NodeFramework` | `product` | 传入 `Node.Search` 的 `product`（`NodeFrameworkController.cs:40-57`） | 控件：`_List_Search.cshtml:15-16` |
| F05 | 按节点版本筛选 | 搜索区「版本：」 | GET `/Nodes/NodeFramework` | `version` | 传入 `Node.Search` 的 `version`（`NodeFrameworkController.cs:42-57`） | 选项 `Node.FindAllVersion()`；`_List_Search.cshtml:19-20` |
| F06 | 按系统种类筛选 | 搜索区「系统：」 | GET `/Nodes/NodeFramework` | `osKind` | 解析为 `OSKinds` 枚举或整型后传入 `Node.Search`（`NodeFrameworkController.cs:41-57`） | 控件：`_List_Search.cshtml:23-24` |
| F07 | 按更新时间范围筛选 | 搜索区 `@await Html.PartialAsync("_DateRange")` | GET `/Nodes/NodeFramework` | `dtStart`、`dtEnd` | 传入 `Node.Search` 的 `start`、`end`（`NodeFrameworkController.cs:48-49、57`） | `_DateRange` 片段 cshtml 不在本仓库，具体控件 DOM：**未在源码确认**；参数名由 `Search` 确认 |
| F08 | 浏览分页列表 | Cube 默认分页 | GET `/Nodes/NodeFramework` | 分页 | 返回当前页 `Node.Search(...)` 结果 | 标准 Cube 行为 |
| F09 | 勾选一行或多行 | Cube 列表复选框 | — | `keys`（选中主键） | 供批量安装/卸载提交 | 批量区包在 `@if (set.EnableSelect)`（`_List_Toolbar_Batch.cshtml:9-23`）；本控制器未赋值 `EnableSelect`，默认是否开启：**未在源码确认** |
| F10 | **安装 .NET 框架/运行时** | 批量「安装框架」；或框架推荐行内「安装」 | 未在源码确认 HTTP 动词；路径 `/Nodes/NodeFramework/InstallFramework` | `keys`；`ver`（安装包版本，下拉首项文案「自动（最新）」）；`kind`（安装类型，首项「全部」）（`_List_Toolbar_Batch.cshtml:13-18`；推荐页 hidden：`ver`=`pkg.Version`，`kind`=`pkg.Kind`，`_Node_FrameworkRec.cshtml:49-51`） | 对每个选中节点：`DotNetPackage.ResolveForPush(node, ver, kind)` 解析安装包（空版本或 auto 时匹配最新启用包，并检查 OS/GLIBC，`NodeFrameworkController.cs:79-81`）；构造 `FrameworkModel`（`Version`=`{pkg.Version}-{pkg.Kind}`，`BaseUrl` 为包源目录，`Force=true`，`NodeFrameworkController.cs:92-97`）；`_starFactory.SendNodeCommandAsync(node.Code, "framework/install", json, 超时 30×24×3600 秒, ...)`（`NodeFrameworkController.cs:99`）；全部任务结束后 `JsonRefresh` 汇总下发数、响应数、超时数、各节点 `reply.Data` 及跳过原因（`NodeFrameworkController.cs:108-119`） | `[EntityAuthorize((PermissionFlags)16)]`（`NodeFrameworkController.cs:61`）；`keys` 为空抛 `ArgumentNullException`（`NodeFrameworkController.cs:64`）；节点无 `Code` 跳过（`NodeFrameworkController.cs:77`）；无匹配安装包则记入 `skips`，若无可推送节点返回「没有可推送的节点！」或「没有找到匹配的安装包，请检查版本和安装类型」（`NodeFrameworkController.cs:82-106`） |
| F11 | **卸载 .NET 框架/运行时** | 批量「卸载框架」 | 未在源码确认 HTTP 动词；路径 `/Nodes/NodeFramework/UninstallFramework` | `keys`；`ver`（必填，与安装共用同一「版本：」下拉，`_List_Toolbar_Batch.cshtml:13-14、20-21`） | 构造 `FrameworkModel { Version = ver, BaseUrl = null, Force = true }`（`NodeFrameworkController.cs:134-135`）；对每个有 `Code` 的节点下发 `framework/uninstall`（超时 30×24×3600 秒，`NodeFrameworkController.cs:143`）；`JsonRefresh` 汇总下发/响应/超时与各节点返回（`NodeFrameworkController.cs:147-158`） | `[EntityAuthorize((PermissionFlags)16)]`（`NodeFrameworkController.cs:123`）；`keys` 为空抛 `ArgumentNullException`（`NodeFrameworkController.cs:126`）；`ver` 为空抛 `ArgumentNullException`（`NodeFrameworkController.cs:127`）；无 `Code` 的节点不加入下发列表（`NodeFrameworkController.cs:141-144`） |
| F12 | 标准 Cube CRUD | Cube 默认工具栏/行操作 | GetPage / Get / Insert / Update / Delete 等 | — | 仅重写 `Search` 过滤（`NodeFrameworkController.cs:32-58`）；无 `OnInsert` / `OnUpdate` / `Valid` / `OnActionExecuting` 重写 | 无 `_Form_*.cshtml` 于 `Views/NodeFramework`；编辑表单是否复用 `Views/Node` 或 Cube 默认：**未在源码确认** |

说明：`Search` 还读取 `areaId`、`runtime`、`framework`、`arch`、`enable`、`Q`（`NodeFrameworkController.cs:34-46、57`），但 `_List_Search.cshtml` **未**画出对应控件；是否另有 Cube 默认关键字框：**未在源码确认**。

## 4. 列表

### 搜索控件（以 cshtml 为准）

| 控件 | 字段名 | 说明 | 文件:行号 |
|------|--------|------|-----------|
| 下拉「类别：」 | `category` | `Node.FindAllCategory()`，首项「全部」 | `Stardust.Web/Areas/Nodes/Views/NodeFramework/_List_Search.cshtml:11-12` |
| 下拉「产品：」 | `product` | `Node.FindAllProduct()`，首项「全部」 | `_List_Search.cshtml:15-16` |
| 下拉「版本：」 | `version` | `Node.FindAllVersion()`，首项「全部」 | `_List_Search.cshtml:19-20` |
| 下拉「系统：」 | `osKind` | `Node.FindAllOSKind()`，首项「全部」 | `_List_Search.cshtml:23-24` |
| 日期范围片段 | 未在源码确认控件 id | Partial `_DateRange`；查询参数 `dtStart`、`dtEnd` 见 `NodeFrameworkController.cs:48-49` | `_List_Search.cshtml:27` |

注释掉的区域搜索：`@*@await Html.PartialAsync("_Area2", "")*@`（`_List_Search.cshtml:26`），页面上不渲染。

URL 查询参数（非搜索区控件）：`projectId`（`NodeFrameworkController.cs:38`）。

### 列

`NodeFrameworkController` **未**像 `NodeController` 那样在静态构造函数中 `ListFields.Clear()` 与定制链接列（`NodeController.cs:28-80` 与本控制器对比）。

列表列来自 Cube 对实体 `Node` 的默认元数据。实体属性中文名（`Stardust.Data/Nodes/节点.cs` 各 `[DisplayName]`）包括：

编号、项目、名称、编码、密钥、启用、产品、分类、版本、编译时间、操作系统、系统版本、系统种类、架构、机器名称、用户名称、本地IP、网关、DNS地址、CPU、内存、磁盘、驱动器大小、驱动器信息、最大打开文件、C运行时、像素点、分辨率、产品名、制造商、处理器、GPU、唯一标识、机器标识、序列号、主板、磁盘序列号、网卡、安装路径、**运行时**、**框架**、框架集合、时区、省份、城市、地址、位置、采样周期、同步时间、新服务器、最后版本、通道、域名列表、告警机器人、CPU告警、内存告警、磁盘告警、连接数告警、进程告警、下线告警、登录次数、最后登录、最后IP、最后活跃、在线时长、创建者、创建时间、创建地址、更新者、更新时间、更新地址、备注。

扩展显示名（Biz，非 BindColumn）：`ProjectName`（`节点.cs:839`）、`CityName`（`节点.Biz.cs:98`）是否出现在 GetPage 列：**未在源码确认**。

列在页面上的**完整顺序**与是否隐藏 ID/密钥等：**未在源码确认**（无本页 `ListFields` 定制）。

### 行操作

无 `_List_Toolbar_Custom.cshtml`；除 Cube 默认行操作外无自定义行按钮。

### 工具栏

| 控件 | 说明 | 文件:行号 |
|------|------|-----------|
| 下拉「版本：」 | 字段 `ver`，`DotNetPackage.GetVersionList()`，首项「自动（最新）」 | `_List_Toolbar_Batch.cshtml:12-13` |
| 下拉「类型：」 | 字段 `kind`，`DotNetPackage.GetKindList()`，首项「全部」 | `_List_Toolbar_Batch.cshtml:14-15` |
| 安装框架 | `data-action="action"`，`data-url` → `InstallFramework`，`data-fields="keys,ver,kind"` | `_List_Toolbar_Batch.cshtml:17-18` |
| 卸载框架 | `data-url` → `UninstallFramework`，`data-fields="keys,ver"`（共用上方 `ver` 下拉） | `_List_Toolbar_Batch.cshtml:20-21` |

整块批量工具栏包在 `@if (set.EnableSelect)` 内（`_List_Toolbar_Batch.cshtml:9-23`）。

### 图表

无。

## 5. 表单与副作用

无 `Views/NodeFramework/_Form_*.cshtml`；控制器无 `OnInsert` / `OnUpdate` / `Valid` 重写。

**安装/卸载副作用**（不直接改表结构，经节点命令执行）：

- 安装：远程 `framework/install`，payload 为 `FrameworkModel` JSON（版本串、BaseUrl、`Force=true`），见 `NodeFrameworkController.cs:92-99`。
- 卸载：远程 `framework/uninstall`，`Version` 为用户所选 `ver`，`BaseUrl=null`，`Force=true`，见 `NodeFrameworkController.cs:134-143`。
- 节点侧实际下载安装包、切换运行时：在 Stardust.Web 控制器外实现，本页仅下发命令并展示 `CommandReplyModel.Data` 文本（`NodeFrameworkController.cs:114-116`）。

框架推荐页提示文案：「安装将向节点下发 `framework/install` 指令，节点在线时会立即执行。」（`_Node_FrameworkRec.cshtml:59-60`）。

## 6. 接口一览

| 接口 | 说明 | 权限 | 返回 |
|------|------|------|------|
| 标准 Cube 列表 | Index / GetPage / GetList / Insert / Update / Delete 等 | 未在源码确认 | 分页 JSON + 列表元数据；`Search` 重写见 `NodeFrameworkController.cs:32-58` |
| `InstallFramework` | 批量安装 .NET 框架 | `[EntityAuthorize((PermissionFlags)16)]`（`NodeFrameworkController.cs:61`） | `JsonRefresh(msg)`（`NodeFrameworkController.cs:104-119`） |
| `UninstallFramework` | 批量卸载 .NET 框架 | `[EntityAuthorize((PermissionFlags)16)]`（`NodeFrameworkController.cs:123`） | `JsonRefresh(msg)`（`NodeFrameworkController.cs:158`） |

MVC **未**暴露 `GetVersionList` / `GetKindList` HTTP Action；批量下拉在 Razor 服务端调用 `DotNetPackage.GetVersionList()` / `GetKindList()`（`_List_Toolbar_Batch.cshtml:13-15`）。

`PermissionFlags` 16 在本仓库中的枚举名：**未在源码确认**。

## 7. WebApi 差异

| 项 | MVC（`Stardust.Web/.../NodeFrameworkController.cs`） | WebApi（`Stardust.WebApi/.../NodeFrameworkController.cs`） |
|----|------------------------------------------------------|------------------------------------------------------------|
| 基类 | `EntityController<Node>`（`NodeFrameworkController.cs:20`） | `NodesEntityController<Node>`（WebApi `NodeFrameworkController.cs:20`） |
| `Search` | 有（`NodeFrameworkController.cs:32-58`） | 有（WebApi `NodeFrameworkController.cs:33-58`），逻辑一致 |
| `InstallFramework` | 有（`NodeFrameworkController.cs:60-120`） | 有（WebApi `NodeFrameworkController.cs:60-120`） |
| `UninstallFramework` | 有（`NodeFrameworkController.cs:122-159`） | 有（WebApi `NodeFrameworkController.cs:132-169`） |
| `GetVersionList` | **无** Action；版本列表仅 Razor 渲染 | 有，`Json(0, null, DotNetPackage.GetVersionList())`（WebApi `NodeFrameworkController.cs:124-125`） |
| `GetKindList` | **无** Action；类型列表仅 Razor 渲染 | 有，`Json(0, null, DotNetPackage.GetKindList())`（WebApi `NodeFrameworkController.cs:129-130`） |

**WebApi 相对 MVC 无缺失的自定义批量 Action**；WebApi **额外**提供 `GetVersionList`、`GetKindList` 供 API 客户端填充安装/卸载下拉。基类差异对标准 CRUD/元数据路由的影响：**未在源码确认**。



### 2026-12-30 框架推荐重构

- 框架推荐页改为环境概览 + 最新兼容运行时和 SDK 双卡，安装仍提交到本控制器 `InstallFramework`（单节点 `keys` + 指定 `ver`/`kind`）。
- 节点侧 `NetRuntime` 补齐 `sdk` 安装类型（Windows exe、Linux tar.gz、macOS pkg），避免推荐 SDK 后仍按运行时文件处理。
- 推荐选择与兼容性过滤见 `Node.md` 的「2026-12-30 框架推荐重构」。

### 2026-11-04 WebApi 补齐记录

- 本页 2026-11-04 复核：`Search` / `InstallFramework` / `UninstallFramework` 逐行 diff 对照，逻辑一致，**无需改动**；`GetVersionList` / `GetKindList` 为 WebApi 独有 JSON（MVC 仅 Razor 渲染），不补 MVC。
- 框架推荐页签的推荐数据接口落在 `GET /Nodes/Node/FrameworkRecommend`（见 `Node.md` §7 补齐记录），安装仍走本控制器 `InstallFramework`。
- 基类差异（`EntityController` → `NodesEntityController`）为 WebApi 适配层（JsonRefresh / 导航 / 字段裁剪兼容），无行为差。
## 8. 新前端必须保留

- [ ] Nodes 菜单 `[Menu(70)]` 进入 `/Nodes/NodeFramework`
- [ ] URL `projectId` 过滤（与 `Search` 一致）
- [ ] 搜索：类别、产品、版本、系统种类（与 `_List_Search.cshtml` 四个下拉一致）
- [ ] 搜索：更新时间范围 `dtStart` / `dtEnd`（与 `_DateRange` 参数一致）
- [ ] 列表展示 `Node` 实体列（本页无 MVC 侧 ListFields 裁剪；若新前端对齐「节点管理」精简列需产品决策）
- [ ] 行多选 + 批量区（依赖 `EnableSelect` 语义）
- [ ] 安装：版本（含「自动（最新）」）+ 类型（含「全部」）+「安装框架」→ `InstallFramework`（PermissionFlags 16）
- [ ] 卸载：必选版本 +「卸载框架」→ `UninstallFramework`（PermissionFlags 16）
- [ ] 安装逻辑：按节点 OS/Arch 解析包、跳过无 `Code`/无包节点并展示原因
- [ ] 远程命令：`framework/install` / `framework/uninstall`，长超时，结果汇总（下发/响应/超时/每节点 Data）
- [ ] 框架推荐页「安装」仍可调 `InstallFramework`（单节点 `keys` + 指定 `ver`/`kind`）
- [ ] WebApi 场景：可调用 `GetVersionList`、`GetKindList`（MVC 旧页无对应 HTTP）

## 9. 证据

- `Stardust.Web/Areas/Nodes/Controllers/NodeFrameworkController.cs`
- `Stardust.WebApi/Areas/Nodes/Controllers/NodeFrameworkController.cs`
- `Stardust.Web/Areas/Nodes/Views/NodeFramework/_List_Search.cshtml`
- `Stardust.Web/Areas/Nodes/Views/NodeFramework/_List_Toolbar_Batch.cshtml`
- `Stardust.Web/Areas/Nodes/Views/Node/_Node_FrameworkRec.cshtml`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Stardust.Data/Nodes/节点.cs`
- `Stardust.Data/Nodes/节点.Biz.cs`
- `Stardust.Web/Areas/Nodes/Controllers/NodeController.cs`（对比 ListFields；`FrameworkRecommend`）
