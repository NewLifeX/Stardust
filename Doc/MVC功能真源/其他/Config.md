# 配置拉取（Config）

> 块：其他  
> MVC：`Stardust.Web/Controllers/ConfigController.cs`  
> WebApi：`Stardust.WebApi/ConfigController.cs`（2026-11-04 补齐，见 §7 记录）  
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

根目录 `ConfigController` **无** `[Menu]` 特性（`Stardust.Web/Controllers/ConfigController.cs:14-15`）。`Stardust.Web/Views/Config` 目录下**无** `.cshtml` 文件，无 Cube 列表或编辑页。

面向**已注册应用**提供 HTTP 配置拉取：校验应用标识与密钥后，按作用域聚合键值配置；客户端可带本地**版本号**，版本未变时可不下发 `Configs`。类注释：「配置中心服务。向应用提供配置服务」（`Stardust.Web/Controllers/ConfigController.cs:13`）。

本 Action 在应用密钥校验之外，还要求 **Cube 后台已登录**（`ManageProvider.User != null`，`Stardust.Web/Controllers/ConfigController.cs:21`）；未登录时抛 `ApiException(ApiCode.Unauthorized, …)`（`Stardust.Web/Controllers/ConfigController.cs:21`）。配置内容的维护在配置中心 Area（如 `/Configs/AppConfig`），与本控制器不是同一类页面。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 依据 |
|------|----------|------|
| 拉取配置（路由约定） | `/Config/GetAll` | `[Route("[controller]/[action]")]`（`Stardust.Web/Controllers/ConfigController.cs:14`）+ Action 名 `GetAll`（`Stardust.Web/Controllers/ConfigController.cs:18`） |
| 浏览器预览（列表链出，小写路径） | `/config/getall?appId={Name}&secret={appSecret}` | `Stardust.Web/Areas/Configs/Controllers/AppConfigController.cs:60-66`；`appSecret` 为实体扩展属性 `AppSecret`（`Stardust.Data/Configs/应用配置.Biz.cs:72-74`） |

**非 HTML 页**：无视图；成功响应经 `[ApiFilter]` 包装为 JSON（见 §6）。

### 谁链进来

| 来源 | 说明 | 文件:行号 |
|------|------|-----------|
| 应用配置列表「预览」 | 新窗口打开 `/config/getall?appId={Name}&secret={appSecret}`，未带 `scope`、`version` | `Stardust.Web/Areas/Configs/Controllers/AppConfigController.cs:60-66` |
| 应用 / 节点 / 项目导航 | 链到 `/Configs/AppConfig` 等，**不**直接链本 `GetAll` | `Stardust.Web/Views/Shared/_App_Nav.cshtml:58`、`Stardust.Web/Views/Shared/_Project_Nav.cshtml:23` |
| 仓库 SDK | 请求 `{server}/Config/GetAll?Token=…`，POST JSON 体含 `AppId`、`Secret`、`ClientId`、`Scope`、`Version` | `SDK/Go/stardust/config.go:144-145`、`SDK/Python/stardust_sdk/config_client.py:128-137`、`SDK/PHP/src/StardustConfig.php:131-138` |
| SDK 目标主机 | 指向部署中的 Stardust 服务地址，**未在源码确认**是否固定为 `Stardust.Web` 6680 | 同上 SDK 文件 |

说明：本 MVC `GetAll` **无** `[HttpPost]`、`[FromBody]`（`Stardust.Web/Controllers/ConfigController.cs:17-18`），形参为 `appId`、`secret`、`scope`、`version`（无 `clientId`）；SDK POST JSON 与本 Action 的绑定方式**未在源码确认**。`/config/getall` 与 `/Config/GetAll` 是否同一端点依赖宿主路由大小写策略，**未在源码确认** `Stardust.Web` 是否改写默认规则。

### 本页链出去

无（JSON API；浏览器预览为新窗口打开接口结果，无页面内导航）。

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| C01 | 拉取应用配置 | SDK、脚本或浏览器预览 | `/Config/GetAll` 或 `/config/getall` | Query/绑定：`appId`、`secret`、`scope`、`version`（`Stardust.Web/Controllers/ConfigController.cs:18`）；`[ApiFilter]` 注入 `token`（`Cube/NewLife.Cube/Common/ApiFilterAttribute.cs:38-41`），本 Action **未**声明 `token` 形参 | 见 C05–C10 | 见 C02–C04、C14 |
| C02 | （校验）空应用标识 | 同上 | 同上 | `appId` 为空 | — | `ArgumentNullException(nameof(appId))`（`Stardust.Web/Controllers/ConfigController.cs:20`） |
| C03 | （校验）后台未登录 | 同上 | 同上 | — | — | `ApiException(ApiCode.Unauthorized, …)`（`Stardust.Web/Controllers/ConfigController.cs:21`） |
| C04 | （校验）应用令牌与 IP | `Valid` → `tokenService.Authorize(appId, secret, false, ip)` | 同上 | `appId`、`secret`；`ip = HttpContext.GetUserHost()`（`Stardust.Web/Controllers/ConfigController.cs:25`、`Stardust.Web/Controllers/ConfigController.cs:54-55`） | 返回 `App` | 用户名为空、IP 黑白名单、应用禁用、密钥不匹配且重注册模式不允许等（`Stardust.Server/Services/AppTokenService.cs:20-55`）；经 `[ApiFilter]` 的 HTTP 状态码与 body **未在源码确认** |
| C05 | 版本未变短路 | 同上 | 同上 | `version >= app.Version` | 返回 `ConfigInfo`，仅 `Version`、`UpdateTime`，**无** `Configs`（`Stardust.Web/Controllers/ConfigController.cs:28`） | — |
| C06 | 自动解析作用域 | 同上 | 同上 | `scope` 为空 | `scope = AppRule.CheckScope(app.Id, ip, null)`（`Stardust.Web/Controllers/ConfigController.cs:31`） | 无匹配规则时 `CheckScope` 返回 `null`（`Stardust.Data/Configs/应用规则.Biz.cs:117-135`） |
| C07 | 记录本次作用域（内存） | 同上 | 同上 | — | `online.Scope = scope`（`Stardust.Web/Controllers/ConfigController.cs:32`）；本 Action **无** `online.SaveAsync` | — |
| C08 | 组装配置字典 | 同上 | 同上 | 解析后的 `scope` | `configService.GetConfigs(app, scope)`（`Stardust.Web/Controllers/ConfigController.cs:34`）；本应用、引用应用、全局应用、按作用域筛选、跳过 `_` 前缀键（`Stardust.Server/Services/ConfigService.cs:129-194`） | — |
| C09 | 下发 WorkerId | 同上 | 同上 | `app.EnableWorkerId` 且字典含 `WorkerIdName` | 键值改为 `online.WorkerId` 字符串（`Stardust.Web/Controllers/ConfigController.cs:37-38`；默认键名 `NewLife.WorkerId`，`Stardust.Server/Services/ConfigService.cs:20-21`） | `EnableWorkerId == false` 时不覆写 |
| C10 | 返回完整配置包 | 同上 | 同上 | 未命中 C05 | `ConfigInfo`：`Version`、`Scope`、`SourceIP`、`NextVersion`、`NextPublish`、`UpdateTime`、`Configs`（`Stardust.Web/Controllers/ConfigController.cs:40-49`；模型 `Stardust/Models/ConfigInfo.cs:4-25`） | — |
| C11 | （副作用）自动创建 `AppConfig` | `Valid` | 随 C01 | — | 按 `appId` 找不到时 `Insert`（`Name`、`AppId`、`Enable` 来自 `App`）（`Stardust.Web/Controllers/ConfigController.cs:57-68`） | — |
| C12 | （副作用）补全 `AppConfig.AppId` | `Valid` | 随 C01 | `app.AppId == 0` | 写入 `ap.Id` 后 `Update`（`Stardust.Web/Controllers/ConfigController.cs:71-75`） | — |
| C13 | （副作用）更新在线心跳 | `Valid` | 随 C01 | — | `appOnline.UpdateOnline(ap, null, ip, appId)`（`Stardust.Web/Controllers/ConfigController.cs:79`）；第三参为 `clientId`（此处 `null`），第四参形参名为 `token`、传入值为 **appId 字符串** | `UpdateOnline` 返回 `null` 时 `Valid` **未**判空（`Stardust.Web/Controllers/ConfigController.cs:79-85`） |
| C14 | （副作用）禁用应用配置拒绝 | `Valid` | 随 C01 | `!app.Enable`（`AppConfig` 实体） | — | `ArgumentOutOfRangeException`（`Stardust.Web/Controllers/ConfigController.cs:82`） |
| C15 | （副作用）刷新 WorkerId | `Valid` | 随 C01 | `app.EnableWorkerId` | `configService.RefreshWorkerId(app, online)`（`Stardust.Web/Controllers/ConfigController.cs:85`） | 未启用 WorkerId 时不调用 |
| C16 | JSON 信封包装 | `[ApiFilter]` | 随 C01 | — | 正常：`{ code, data }`，`data` 为 Action 返回值（`Cube/NewLife.Cube/Common/ApiFilterAttribute.cs:71-74`） | 异常：`Remoting.ApiException` → `{ code, message, data }`；其它 → `{ code: 500, message, data }`（`Cube/NewLife.Cube/Common/ApiFilterAttribute.cs:52-67`） |

对外 **public Action** 仅 `GetAll`（`Stardust.Web/Controllers/ConfigController.cs:18`）。`Valid` 为 `private`（`Stardust.Web/Controllers/ConfigController.cs:52`）。无 Cube `GetPage` / `Insert` / `Update` / `Delete`。

## 4. 列表

无（无 `Stardust.Web/Views/Config` 视图、无 Cube 列表页）。

### 搜索控件

无。

### 列

无。

### 行操作

无。

### 工具栏

无。

### 图表

无。

## 5. 表单与副作用

无新增/编辑表单。

**一次 `GetAll` 可能触发的写库与副作用**：

| 行为 | 证据 |
|------|------|
| `App` 密钥/IP 校验，可能写应用历史 | `Stardust.Web/Controllers/ConfigController.cs:55`、`Stardust.Server/Services/AppTokenService.cs:18-68` |
| 不存在则插入 `AppConfig` | `Stardust.Web/Controllers/ConfigController.cs:59-68` |
| 同步 `AppConfig.AppId` | `Stardust.Web/Controllers/ConfigController.cs:71-75` |
| 更新 `AppOnline`（`clientId` 为 `null`） | `Stardust.Web/Controllers/ConfigController.cs:79`、`Stardust.Server/Services/AppOnlineService.cs:120-147` |
| 启用 WorkerId 时分配/刷新 WorkerId | `Stardust.Web/Controllers/ConfigController.cs:85`、`Stardust.Server/Services/ConfigService.cs:201-231` |
| 设置 `online.Scope` 但本 Action 不持久化 | `Stardust.Web/Controllers/ConfigController.cs:32` |

无加密字段、无上传、无只读表单控件。

## 6. 接口一览

| 类型 | 方法 | 路径 | 调用方 | 返回 |
|------|------|------|--------|------|
| 自定义 Action | **未在源码确认**（无 `[HttpGet]`/`[HttpPost]`） | `/Config/GetAll`（预览常用 `/config/getall`） | SDK、Agent、配置中心列表「预览」 | `[ApiFilter]` 包装 JSON；`data` 为 `ConfigInfo` 或 C05 短响应 |
| 私有逻辑 | — | — | `GetAll` 内部 | `Valid` → `AppConfig`（`Stardust.Web/Controllers/ConfigController.cs:52-88`） |

**绑定参数**（`GetAll`）：`appId`、`secret`、`scope`、`version`（`Stardust.Web/Controllers/ConfigController.cs:18`）。

标准 Cube CRUD：**无**。

## 7. WebApi 差异

`Stardust.WebApi/Controllers/ConfigController.cs` **不存在**（盘点日确认）。

| MVC（根目录） | WebApi |
|---------------|--------|
| `GetAll` | **无**同名控制器与 Action |

说明：`Stardust.WebApi/Areas/Configs/Controllers/AppConfigController.cs` 等为配置中心**实体** CRUD，不是本根目录应用拉取 API。仓库内 `Stardust.Server/Controllers/ConfigController.cs` 另有生产向 `GetAll`（多参数、POST 重载、无 `ManageProvider.User` 校验），**不属于**本次 MVC 盘点文件，**未在源码确认**与 `Stardust.Web` 是否同进程暴露。


### 2026-11-04 WebApi 补齐记录（be-config）

上表「WebApi 无同名控制器」为 2026-11-02 盘点状态。本日新建 `Stardust.WebApi/ConfigController.cs`，**逐行对照 MVC 真源补齐**（差距矩阵 `.temp/gap/config.md` §6）：

| 项 | 说明 |
|----|------|
| 新增 Action | `GetAll`：`GET|POST /Config/GetAll?appId=&secret=&scope=&version=`（`[Route("[controller]/[action]")]` + `[ApiFilter]`，与 MVC 同；另有 default 路由兜底） |
| 鉴权（未简化） | ① `appId` 空抛 `ArgumentNullException`；② `ManageProvider.User == null` 抛 `ApiException(ApiCode.Unauthorized)`（API 宿主经 Cube `TryLogin`：Session → Token/Header/Query/Cookie 自动登录，语义同 MVC 后台登录态）；③ `tokenService.Authorize(appId, secret, false, ip)` 应用密钥校验，`autoRegister=false`，含 IP 黑白名单（`AppTokenService.cs:24`，源码编译进 WebApi） |
| 行为（同 MVC） | `version >= app.Version` 短路仅回 `Version`/`UpdateTime`；`scope` 空时 `AppRule.CheckScope`；`online.Scope` 赋值不持久化；`GetConfigs` 聚合；`EnableWorkerId` 时用 `online.WorkerId` 覆盖 `WorkerIdName`（默认 `NewLife.WorkerId`）；返回 `ConfigInfo` 全字段 |
| 副作用（同 MVC） | 自动创建 `AppConfig`（Name/AppId/Enable 取自 App）、补全 `AppConfig.AppId`、`appOnline.UpdateOnline(ap, null, ip, appId)`、禁用 `AppConfig` 抛 `ArgumentOutOfRangeException`、`RefreshWorkerId` |
| 与 Stardust.Server 生产向 GetAll 的关系 | 两个不同鉴权语义的接口：本版（同 MVC）= Cube 登录态 + 应用密钥（autoRegister=false），服务预览与指向 6681 的 SDK；`Stardust.Server/Controllers/ConfigController.cs` = 令牌解码/POST 重载（ConfigInModel）/`setting.AppAutoRegister`，由 StarServer 宿主暴露。新前端「预览」链（AppConfig 列表 `/config/getall?appId={Name}&secret={appSecret}`）在 6681 宿主现已可达 |

DI 已就绪：`AppTokenService`/`ConfigService`/`AppOnlineService`（`Stardust.WebApi/Startup.cs:64-66`）。编译验证：`dotnet build Stardust.WebApi -c Release` 0 错误。

## 8. 新前端必须保留

- [ ] HTTP `/Config/GetAll`（及预览 `/config/getall`）：参数 `appId`、`secret`、`scope`、`version`
- [ ] 叠加 Cube 登录：`ManageProvider.User` 非空（`Stardust.Web/Controllers/ConfigController.cs:21`）
- [ ] 应用 `appId`+`secret` 校验（`autoRegister=false`，`Stardust.Web/Controllers/ConfigController.cs:55`）
- [ ] `version >= app.Version` 时仅返回 `Version`、`UpdateTime`，不下发 `Configs`（`Stardust.Web/Controllers/ConfigController.cs:28`）
- [ ] `scope` 为空时用 `AppRule.CheckScope(app.Id, ip, null)`（`Stardust.Web/Controllers/ConfigController.cs:31`）
- [ ] 全量响应字段：`Version`、`Scope`、`SourceIP`、`NextVersion`、`NextPublish`、`UpdateTime`、`Configs`（`Stardust.Web/Controllers/ConfigController.cs:40-49`）
- [ ] `EnableWorkerId` 时用在线 `WorkerId` 覆盖 `WorkerIdName`（默认 `NewLife.WorkerId`）（`Stardust.Web/Controllers/ConfigController.cs:37-38`）
- [ ] 副作用：自动创建/更新 `AppConfig`、更新在线、禁用 `AppConfig` 拒绝、RefreshWorkerId（`Stardust.Web/Controllers/ConfigController.cs:59-85`）
- [ ] `[ApiFilter]` 成功/失败 JSON 信封（`Cube/NewLife.Cube/Common/ApiFilterAttribute.cs:52-74`）
- [ ] 配置中心列表「预览」仍链 `/config/getall?appId={Name}&secret={appSecret}`（`Stardust.Web/Areas/Configs/Controllers/AppConfigController.cs:60-66`）

## 9. 证据

| 路径 |
|------|
| `Stardust.Web/Controllers/ConfigController.cs` |
| `Stardust/Models/ConfigInfo.cs` |
| `Stardust.Web/Areas/Configs/Controllers/AppConfigController.cs` |
| `Stardust.Data/Configs/应用配置.Biz.cs` |
| `Stardust.Data/Configs/应用规则.Biz.cs` |
| `Stardust.Server/Services/AppTokenService.cs` |
| `Stardust.Server/Services/ConfigService.cs` |
| `Stardust.Server/Services/AppOnlineService.cs` |
| `Cube/NewLife.Cube/Common/ApiFilterAttribute.cs` |
| `Stardust.Web/Views/Shared/_App_Nav.cshtml` |
| `Stardust.Web/Views/Shared/_Project_Nav.cshtml` |
| `SDK/Go/stardust/config.go` |
| `SDK/Python/stardust_sdk/config_client.py` |
| `SDK/PHP/src/StardustConfig.php` |

功能清单 C01–C16 均可在 `Stardust.Web/Controllers/ConfigController.cs` 及上表关联文件行号范围内对照。`Stardust.Web/Views/Config` 无 cshtml。
