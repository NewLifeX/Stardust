# 平台设置（Platform/StarServer）

> 块：平台
> MVC：`Stardust.Web/Areas/Platform/Controllers/StarServerController.cs`
> WebApi：`Stardust.WebApi/Areas/Platform/Controllers/StarServerController.cs`（2026-11-04 复核：与 MVC 除 UTF-8 BOM 外逐字节一致、内容 0 差异；Update 全量覆盖语义保持）
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(10, true)]`、`[DisplayName("平台设置")]`、`[PlatformArea]`（MVC / WebApi 均为空类继承，`StarServerController.cs:8-12`）。

本页是 Cube `ConfigController<StarServerSetting>` 的配置编辑页：读写 `StarServer` 分类下的服务端全局设置（令牌、会话、自动注册、监控周期、数据保留、上传与文件缓存、MCP 开关与敏感词、限流、CORS、附件鉴权等）。实体/配置类为 `Stardust.Server.StarServerSetting`（`Stardust.Server/Setting.cs:21-215`），经 `DbConfigProvider` 落库（`Setting.cs:25`）。控制器类体为空，无公开自定义 Action；`Views/StarServer` **不存在**，走 Cube 默认对象表单。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL | 说明 |
|------|-----|------|
| 平台设置（MVC） | `/Platform/StarServer` | Cube `ConfigController` 默认 Index/编辑；无自定义 Action |
| WebApi 配置读写 | `/api/Platform/StarServer`（及 Cube Config 标准 GET/PUT） | 以 WebApi 宿主路由注册为准；**未在源码确认**完整 REST 路径表 |

### 谁链进来

| 来源 | 说明 |
|------|------|
| 平台侧栏「平台设置」 | `[Menu(10, true)]`（MVC / WebApi `:8`） |
| `_App_Nav` / `_Node_Nav` / `_Project_Nav` | **未**出现本页链接（三导航必读范围无 `/Platform/StarServer`） |
| 新控制台治理 · AI·MCP | 已通过 `GET/PUT` 读写部分字段（`EnableMcp`、`McpActionSet`、`SensitiveKeywords` 等）；完整字段表见 §4 |

### 本页链出去

无列表链接列；配置页保存后留在本页。无自定义跳转 Action。

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| SS01 | 打开平台设置 | 侧栏 / 配置入口 | GET Config Index | 无 | 展示 `StarServerSetting` 全部可编辑属性 | 未在源码确认权限粒度 |
| SS02 | 保存平台设置 | 表单提交 | PUT/POST Config（Cube 标准） | 配置字段全集 | 写入 DbConfig `StarServer` 分类；影响 6600/管理端运行时行为 | 未在源码确认字段级校验文案 |
| SS03 | 开关 MCP | 新前端连接指引等 | GET→改 `EnableMcp`→PUT 完整对象 | `EnableMcp` | 启用后暴露 `POST /mcp`（`Setting.cs:177-179`） | ConfigController 全量覆盖语义，局部字段 PUT 需带齐对象 |

控制器内 **无** 公开自定义 Action（历史 MVC 与 WebApi 类体均为空，仅继承 `ConfigController<StarServerSetting>`）。

## 4. 列表

本页不是实体列表，是配置表单。无搜索、无行操作、无图表。

### 配置字段（`StarServerSetting`，用户可感知）

| 属性 | 用途摘要 | 证据 |
|------|----------|------|
| `Language` | UI 语言 | `Setting.cs:35` |
| `Port` | 服务端口，默认 6600 | `:39` |
| `TokenSecret` / `TokenExpire` | JWT 算法密钥与有效期 | `:43-47` |
| `SessionTimeout` / `SaltTime` | 会话超时、盐值偏差 | `:51-55` |
| `AutoRegister` / `AppAutoRegister` | 节点/应用自动注册 | `:59-63` |
| `WhiteIP` | 准入白名单 | `:67` |
| `NodeCodeFormula` / `NodeCodeLevel` | 节点编码公式与辨识度 | `:71-75` |
| `MonitorFlowPeriod` / `MonitorBatchPeriod` / `MonitorSavePeriod` / `MonitorPatrolPeriod` / `AlarmPeriod` | 监控与告警周期 | `:79-95` |
| `WebUrl` | 控制台地址（告警链接） | `:103` |
| `DataRetention` / `DataRetention2` / `DataRetention3` / `ClearMode` | 数据保留与清理模式 | `:107-119` |
| `UploadPath` / `MaxUploadSize` | 上传目录与最大包体 | `:123-127` |
| `FileCache` / `FileCacheWhiteIP` / `FileStorageProvide` / `FileStorageFetch` | 文件缓存与跨节点文件 | `:131-143` |
| `UplinkServer` | 上级服务器 | `:147` |
| `FixedCity` | 固定城市 | `:151` |
| `TraceAnonymous` | 调用链匿名访问 | `:155` |
| `DotNetSyncPeriod` / `DotNetSyncUrl` | .NET 运行时同步 | `:159-163` |
| `AgentDownloadBaseUrl` | Agent 资源下载基址 | `:167` |
| `AllowControlNodesWhenEmpty` | 可控节点为空时是否放行 | `:175` |
| `EnableMcp` / `McpActionSet` / `SensitiveKeywords` | MCP 与敏感配置打码 | `:179-187` |
| `RateLimitPaths` / `RateLimitTimes` | 限流 | `:191-195` |
| `AnonymousReport` | 匿名埋点上报 | `:199` |
| `CorsOrigins` | CORS 白名单 | `:203` |
| `ValidateAttachment` / `PublicAttachmentCategories` / `AttachmentTokenExpire` | 附件下载鉴权 | `:207-215` |

## 5. 表单与副作用

无控制器级 `OnInsert`/`Valid` 钩子。副作用在 `StarServerSetting.OnLoaded` 及各服务读配置处（本盘点不展开协议层）。保存采用 Config 全量覆盖语义：前端局部更新须先 GET 再 PUT 完整对象（与 MCP 连接指引已踩坑一致）。

## 6. 接口一览

| 接口 | 说明 | 权限 | 返回 |
|------|------|------|------|
| Cube `ConfigController` 标准 GET/PUT | 读写 `StarServerSetting` | 未在源码确认 | 配置 JSON / 保存结果 |

无自定义 Action。

## 7. WebApi 差异

| 项 | MVC | WebApi |
|----|-----|--------|
| 控制器 | 空类继承 `ConfigController<StarServerSetting>`（`StarServerController.cs:11-13`） | 同文（WebApi 文件 `11-13`） |
| 自定义 Action | 无 | 无 |
| 视图目录 | `Views/StarServer` 不存在，走 Cube 默认对象表单 | 不提供 Razor；由 API + 新前端消费 |

**自定义 Action 在 WebApi 均有对应**（两侧均无额外 Action）。**WebApi 缺失：无。**

### 2026-11-04 WebApi 补齐记录

- 核验：MVC 与 WebApi 的 StarServerController.cs 逐行 diff（忽略行尾），基线 HEAD 89c6a95f。
- 结论：两文件除 MVC 侧 UTF-8 BOM 外逐字节一致（内容 0 差异；空 ConfigController&lt;StarServerSetting&gt;，无自定义 Action）。
- 语义保护：ConfigController.Update 全量覆盖语义保持不动（前端 fetchMcpRuntime/setMcpEnabled 依赖 GET→改字段→PUT 完整对象）。
- 处理：新增 Action 0 个、修改 0 处；不补项：无。差距矩阵：.temp/gap/platform.md；构建 0 错误。

## 8. 新前端必须保留

- [ ] 平台设置入口（侧栏或治理子页）可读可写 `StarServerSetting`
- [ ] `EnableMcp` 开关（二次确认 + 全量对象回存）
- [ ] `McpActionSet`、`SensitiveKeywords` 可见（可只读或可编辑，与产品一致）
- [ ] `AgentDownloadBaseUrl`（接入向导 / Agent 下载页依赖）
- [ ] `TraceAnonymous`（调用链匿名策略）
- [ ] `WebUrl`（告警跳转控制台地址）
- [ ] 令牌与会话相关：`TokenSecret`、`TokenExpire`、`SessionTimeout`、`SaltTime`（高敏，展示策略未在源码确认）
- [ ] 自动注册与白名单：`AutoRegister`、`AppAutoRegister`、`WhiteIP`
- [ ] 监控周期与数据保留：`Monitor*`、`AlarmPeriod`、`DataRetention*`、`ClearMode`
- [ ] 上传与附件：`UploadPath`、`MaxUploadSize`、`ValidateAttachment`、`PublicAttachmentCategories`、`AttachmentTokenExpire`
- [ ] 限流与 CORS：`RateLimitPaths`、`RateLimitTimes`、`CorsOrigins`
- [ ] 保存采用 GET→改字段→PUT 完整对象，避免 Config 全量覆盖丢字段

## 9. 证据

- `Stardust.Web/Areas/Platform/Controllers/StarServerController.cs`
- `Stardust.WebApi/Areas/Platform/Controllers/StarServerController.cs`
- `Stardust.Server/Setting.cs`
