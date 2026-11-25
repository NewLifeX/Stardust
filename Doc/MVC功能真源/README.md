# MVC 功能真源 — 盘点方案

> 日期：2026-11-02
> 范围：仓库内 `Stardust.Web`（旧 MVC / Razor，端口 6680）
> 用途：重构前端时缺了哪些旧功能，以这里为准，再逐个接到新前端和新接口。本目录只盘点，不改业务代码。

旧管理端不是「一个应用一个页面」。点进某个应用后，顶上有一条页签，页签分别落到注册、配置、发布、监控四个区域。节点、项目也各有一条同样的页签。所以真源按**控制器一页一档**落盘，再用下面三张旅程表把页签串起来。

每份单页按「用户做什么 / 入口 / 功能清单 / 副作用 / 接口」记源码真实行为，一控制器一档。

## 三张旅程（用户实际点的页签）

源码在 `Stardust.Web/Views/Shared/`。截图上的「配置跟踪」在源码里的文案是**配置数据**。

### 应用 `_App_Nav.cshtml`

有 `appId` 才出现。配置、发布、监控会按该应用已有的配置 / 部署集 / 跟踪器补上 `configId`、`deployId`、`monitorId`（只有一条时自动带上）。

| 页签 | 出现条件 | URL | 文档 |
|------|----------|-----|------|
| {应用名} | 总是 | `/Registry/App/Edit?Id={appId}` | `应用注册/App.md` |
| 实例 | 总是 | `/Registry/AppOnline?appId=` | `应用注册/AppOnline.md` |
| 历史 | 总是 | `/Registry/AppHistory?appId=` | `应用注册/AppHistory.md` |
| 命令 | 总是 | `/Registry/AppCommand?appId=` | `应用注册/AppCommand.md` |
| 性能 | 总是 | `/Registry/AppMeter?appId=` | `应用注册/AppMeter.md` |
| 注册中心 | 总是 | `/Registry/AppService?appId=` | `应用注册/AppService.md` |
| 服务消费 | 总是 | `/Registry/AppConsume?appId=` | `应用注册/AppConsume.md` |
| 配置中心 | 总是 | `/Configs/AppConfig?appId=&configId=` | `配置中心/AppConfig.md` |
| 配置数据 | 该应用能定位到一条 AppConfig | `/Configs/ConfigData?appId=&configId=` | `配置中心/ConfigData.md` |
| 发布中心 | 总是 | `/Deployment/AppDeploy?appId=&deployId=` | `发布部署/AppDeploy.md` |
| 上传新版本 | 能定位到部署集 | `/Deployment/AppDeployVersion?appId=&deployId=` | `发布部署/AppDeployVersion.md` |
| 部署发布 | 能定位到部署集 | `/Deployment/AppDeployNode?enable=1&appId=&deployId=` | `发布部署/AppDeployNode.md` |
| 监控中心 | 总是 | `/Monitors/AppTracer?appId=&monitorId=` | `监控调用链/AppTracer.md` |
| 监控大屏 | 能定位到跟踪器 | `/Monitors/AppDayStat?appId=&monitorId=` | `监控调用链/AppDayStat.md` |

发布中心列表上的「编译节点」「部署节点」「版本」是链接列，分别进 `AppBuildNode`、`AppDeployNode`、`AppDeployVersion`。截图红框就是这一行。

应用页签**没有**单独入口、但属于同一应用的页面（日志、配置历史、流水线、部署历史、分钟统计等）记在对应控制器文档的「谁链进来」，不塞进这张表。

### 节点 `_Node_Nav.cshtml`

| 页签 | 出现条件 | URL | 文档 |
|------|----------|-----|------|
| {节点名} | 总是 | `/Nodes/Node/Edit?Id={nodeId}` | `节点代理/Node.md` |
| 在线 | 总是 | `/Nodes/NodeOnline?nodeId=` | `节点代理/NodeOnline.md` |
| 历史 | 总是 | `/Nodes/NodeHistory?nodeId=` | `节点代理/NodeHistory.md` |
| 命令 | 总是 | `/Nodes/NodeCommand?nodeId=` | `节点代理/NodeCommand.md` |
| 性能 | 总是 | `/Nodes/NodeData?nodeId=` | `节点代理/NodeData.md` |
| 框架推荐 | 总是 | `/Nodes/Node/FrameworkRecommend?id=` | `节点代理/Node.md`（同一控制器的 Action） |
| 应用在线 | ProductCode 为 StarAgent | `/Registry/AppOnline?nodeId=` | `应用注册/AppOnline.md` |
| 应用发布 | ProductCode 为 StarAgent | `/Deployment/AppDeployNode?enable=1&nodeId=` | `发布部署/AppDeployNode.md` |

时间范围 `dtStart` / `dtEnd` 会沿页签带下去。

### 项目 `_Project_Nav.cshtml`

| 页签 | URL | 文档 |
|------|-----|------|
| {项目名} | `/Platform/GalaxyProject/Edit?Id=` | `平台/GalaxyProject.md` |
| 节点 | `/Nodes/Node?projectId=` | `节点代理/Node.md` |
| 节点在线 | `/Nodes/NodeOnline?projectId=` | `节点代理/NodeOnline.md` |
| Redis 节点 | `/Redis/RedisNode?projectId=` | `数据中间件/RedisNode.md` |
| 应用 | `/Registry/App?projectId=` | `应用注册/App.md` |
| 应用在线 | `/Registry/AppOnline?projectId=` | `应用注册/AppOnline.md` |
| 监控 | `/Monitors/AppTracer?projectId=` | `监控调用链/AppTracer.md` |
| 配置 | `/Configs/AppConfig?projectId=` | `配置中心/AppConfig.md` |
| 发布 | `/Deployment/AppDeploy?projectId=` | `发布部署/AppDeploy.md` |

调用链详情页自己还有四个视图（`Views/Trace/_Nav.cshtml`）：调用链、日志详情、关系图、关系环。文档在 `监控调用链/调用链详情.md`。

## 分目录

| 目录 | 控制器数 | 包含 |
|------|----------|------|
| `应用注册/` | 9 | Registry 全部 |
| `配置中心/` | 5 | Configs 全部 |
| `发布部署/` | 11 | Deployment 全部（含 Webhook、附件、证书） |
| `节点代理/` | 16 | Nodes 全部 + 根目录 Agent 下载页 |
| `监控调用链/` | 16 | Monitors 全部 + 根目录 Trace |
| `网关/` | 4 | Gateway 全部 |
| `平台/` | 7 | Platform 全部（项目、成员、StarServer、MCP） |
| `数据中间件/` | 5 | Redis 3 + MySql 2 |
| `其他/` | 1 | 根目录 `ConfigController` |
| 合计 | 74 | 基类 `Areas/WebEntityController.cs` 不单列 |

每个控制器一个子代理，只写自己的那份 markdown。WebApi 同名控制器用来标「接口还在不在」，不把 WebApi 独有的新功能写进本目录。

## 和已有文档的分工

- `Doc/功能清单.md` 是模块完成度（SDK/节点/APM 实现了没有），不是页面功能。
- `Doc/待迁移页面.md` 只列当年判断「有自定义逻辑」的约 48 页，标准 CRUD 被排除。这次 74 页全要，标准 CRUD 也写清列、搜索和钩子。
- `Doc/待迁移Api.md`、`Doc/API接口清单.md` 是接口迁移记录，不代替页面行为。

## 不在本次范围

- `Stardust.Server`（6600）的登录、心跳、埋点上报。那是协议，不是管理页。
- StarAgent 本机面板（节点上的 7 个 tab）。
- 新前端已经接上的页面。对照记录不放在单页。
