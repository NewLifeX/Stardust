# 部署版本（Deployment/AppDeployVersion）

> 块：发布部署
> MVC：`Stardust.Web/Areas/Deployment/Controllers/AppDeployVersionController.cs`
> WebApi：`Stardust.WebApi/Areas/Deployment/Controllers/AppDeployVersionController.cs`（2026-11-04 对照：Upload 补显式 TraceId，其余与 MVC 一致）
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(80, false)]`（`AppDeployVersionController.cs:17-18`），**不进**侧栏菜单；所属区域为「发布中心」`DeploymentArea`（`DeploymentArea.cs:8-11`）。实体描述为「部署版本。应用的多个可发布版本，主要管理应用程序包，支持随时切换使用不同版本，来自上传或自动编译」（`Stardust.Data/Deployment/部署版本.cs:16-19`）。

在指定应用部署集下查看历史上传/编译的版本包，上传 Zip 新版本、下载已有包、将某一版本设为部署集当前使用版本并触发自动发布。应用上下文顶栏页签文案为「上传新版本」（`_App_Nav.cshtml:73`）。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL |
|------|-----|
| 列表 | `/Deployment/AppDeployVersion` |
| 列表（按部署集） | `/Deployment/AppDeployVersion?deployId={deployId}` |
| 列表（应用顶栏上下文） | `/Deployment/AppDeployVersion?appId={appId}&deployId={deployId}` |
| 列表（单条，按 id） | `/Deployment/AppDeployVersion?id={id}` |
| 新增 | `/Deployment/AppDeployVersion/Add`（需 query 带有效 `deployId` 时列表才启用「添加」，见 `AppDeployVersionController.cs:74-75`） |
| 编辑 | `/Deployment/AppDeployVersion/Edit?Id={id}` |
| 详情 | `/Deployment/AppDeployVersion/Detail?id={id}` |
| 使用版本 | `/Deployment/AppDeployVersion/UseVersion?Id={id}` |

视图目录**无** `Index.cshtml`、`Edit.cshtml`、`_List_Search.cshtml`、`_List_Toolbar_Custom.cshtml`；列表与表单沿用 Cube 默认视图。自定义片段仅 `_Form_File.cshtml`（资源地址 `Url` 字段上传与下载，`Stardust.Web/Areas/Deployment/Views/AppDeployVersion/`）。

### 谁链进来

| 来源 | 页签/文案 | URL |
|------|-----------|-----|
| 应用导航 | 上传新版本 | `/Deployment/AppDeployVersion?appId={appId}&deployId={deploy.Id}`（`_App_Nav.cshtml:71-73`；仅当解析到 `deploy` 非空） |
| 发布中心列表 | 列「版本」 | `/Deployment/AppDeployVersion?deployId={Id}`（`AppDeployController.cs:58-61`） |
| 发布中心列表 | 列「版本管理」 | `/Deployment/AppDeployVersion?deployId={Id}`（`AppDeployController.cs:64-68`） |

`_Node_Nav.cshtml`、`_Project_Nav.cshtml` 中**无**指向 `/Deployment/AppDeployVersion` 的链接（已全文检索 `AppDeployVersion`，无匹配）。

### 本页链出去

| 入口 | 目标 |
|------|------|
| 列「应用部署集」（DeployName） | `/Deployment/AppDeploy?deployId={DeployId}`（`AppDeployVersionController.cs:34-35`） |
| 列「使用版本」（UseVersion） | POST/Ajax `/Deployment/AppDeployVersion/UseVersion?Id={Id}`（`AppDeployVersionController.cs:38-43`） |
| 列「追踪」（TraceId，`TraceUrl()`） | 追踪 URL **未在源码确认**具体模板（`AppDeployVersionController.cs:29`） |
| 编辑/新增表单「资源地址」已有文件时 | `<a href="{Url}">下载</a>`，指向实体 `Url`（一般为 `/cube/file?id={attachmentId}{ext}`，`AppDeployVersionController.cs:195`；`_Form_File.cshtml:17-19`） |

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| V01 | 打开部署版本列表 | 应用顶栏「上传新版本」或发布中心「版本/版本管理」 | GET `/Deployment/AppDeployVersion` | 分页；`deployId`、`appId` 常由入口 URL 带入 | Cube 默认列表；`PageSetting.EnableNavbar=false`（`AppDeployVersionController.cs:75`） | 未在源码确认权限粒度 |
| V02 | 按部署集看版本 | 带 `deployId` 的列表 URL | GET 同上 | `deployId` | `AppDeployVersion.Search(deployId, …)` 过滤该部署集（`AppDeployVersionController.cs:70-77`；`部署版本.Biz.cs:113-123`） | `deployId` 无效时仍走 Search，`deployId >= 0` 才加条件（`部署版本.Biz.cs:117`） |
| V03 | 按 Id 看单条 | URL `id` | GET 同上 | `id` | 仅返回该 Id 一条（`AppDeployVersionController.cs:63-67`） | Id 无效时走常规 Search |
| V04 | 条件分页查询 | 列表搜索区（Cube 默认） | GET 同上 | `Search` 另读 `dtStart`、`dtEnd`、`Q`（`AppDeployVersionController.cs:71-77`） | 按更新时间区间、`Q` 匹配 Url/CreateIP/UpdateIP/Remark（`部署版本.Biz.cs:120-121`） | 本控制器视图目录**无** `_List_Search.cshtml`，搜索控件 name 与标签**未在源码确认** |
| V05 | 新增版本（上传） | 列表「添加」（仅 `deployId>0` 时启用） | GET+POST `/Deployment/AppDeployVersion/Add` | 表单字段；`Url` 为 file 上传（见 §5） | GET 插入前：`Enable=true`，`Version=yyyyMMdd-HHmmss`（`AppDeployVersionController.cs:83-86`）；POST 校验上传文件名与部署集 `PackageName` 匹配（`AppDeployVersionController.cs:91-99`）；`OnInsert` 后 `Deploy.Fix()`（`AppDeployVersionController.cs:113-117`）；`LogOnChange=true`（`AppDeployVersionController.cs:31`） | `deployId<=0` 时 `EnableAdd=false` 无法添（`AppDeployVersionController.cs:74`）；包名不匹配抛 `InvalidOperationException`（`AppDeployVersionController.cs:98-99`） |
| V06 | 保存上传文件 | 新增/编辑表单提交含 Zip | POST Add/Edit | multipart 中 `Url_attachment` 等 | `SaveFile` 写附件、`Hash`/`Size`/`Url`，`entity.Update()`（`AppDeployVersionController.cs:186-197`）；`OnFileSaved` 调用 `DeployService` 识别 .NET/Nginx（`AppDeployVersionController.cs:222-235`）；若部署集 `Enable` 且 `AutoPublish` 则更新部署集 `Version` 并 `Publish(install)`（`AppDeployVersionController.cs:199-205`）；返回 `null` 避免上层覆盖 `Url`（`AppDeployVersionController.cs:212-213`） | 无文件时走标准保存；发布异常向上抛出（`AppDeployVersionController.cs:291-294`） |
| V07 | 编辑版本 | 列表行编辑 | GET+POST `/Deployment/AppDeployVersion/Edit?Id=` | `Id` + 表单 | `OnUpdate` 写 `TraceId`、`Deploy.Fix()`（`AppDeployVersionController.cs:138-146`） | 未在源码确认 Update 权限文案 |
| V08 | 删除版本 | 列表行删除 | POST `/Deployment/AppDeployVersion/Delete` | `keys` | 若 `Url` 非空则解析 Attachment Id，删磁盘文件与 Attachment 记录（`AppDeployVersionController.cs:164-178`）；`OnDelete` 后 `Deploy.Fix()`（`AppDeployVersionController.cs:181-182`） | Attachment 或文件不存在时跳过文件删除仍删实体；未在源码确认 Delete 权限 |
| V09 | 使用版本 | 列「使用版本」 | GET `/Deployment/AppDeployVersion/UseVersion?Id=` | `Id` | 校验启用、Version、Url 非空（`AppDeployVersionController.cs:241-246`）；写版本 `TraceId`；部署集 `Version` 设为该版本；`await Publish(app)` 对启用且 `AutoPublish` 的部署集向启用节点发 `install`（`AppDeployVersionController.cs:251-256`、`261-296`）；`JsonRefresh("成功！")`（`AppDeployVersionController.cs:258`） | 版本不存在/未启用/无 Version/无文件时抛异常（`AppDeployVersionController.cs:242-246`）；需 Update 权限（`AppDeployVersionController.cs:238`） |
| V10 | 下载包文件 | 编辑/新增表单 | GET 实体 `Url` | 无 | 浏览器请求 `/cube/file?id=…`（由 Cube 附件服务提供，路径写入见 `AppDeployVersionController.cs:195`） | `Url` 为空时不渲染「下载」链接（`_Form_File.cshtml:17-19`） |

## 4. 列表

### 搜索控件（以 cshtml 为准）

视图目录无 `_List_Search.cshtml`，**未在源码确认**列表页具体搜索控件及其 `name`。

以下参数在 `Search` 中使用，通常由 URL 或 Cube 默认搜索区提交：`deployId`、`id`、`dtStart`、`dtEnd`、`Q`（`AppDeployVersionController.cs:63-77`）。

### 列

静态构造移除列表字段：`Hash`、`CommitId`、`CommitLog`、创建者/创建时间/创建地址（`RemoveCreateField`）、`Remark`（`AppDeployVersionController.cs:23-25`）。扩展列与链接：

| 列/显示名 | 字段或虚拟列 | 行为 |
|-----------|--------------|------|
| 编号 | Id | Cube 默认 |
| 应用部署集 | DeployName | 链 `/Deployment/AppDeploy?deployId={DeployId}`（`AppDeployVersionController.cs:34-35`） |
| 版本 | Version | Cube 默认 |
| 启用 | Enable | Cube 默认 |
| 资源地址 | Url（ItemType=file） | 列表单元格渲染方式**未在源码确认**；值为 `/cube/file?id={id}{ext}`（`AppDeployVersionController.cs:195`） |
| 覆盖文件 | Overwrite | Cube 默认 |
| 发布模式 | Mode | Cube 默认 |
| 文件大小 | Size（GMK） | Cube 默认 |
| 操作系统 | OS | Cube 默认 |
| CPU架构 | Arch | Cube 默认 |
| 目标框架 | TargetFramework | Cube 默认 |
| 进度 | Progress | Cube 默认 |
| 提交时间 | CommitTime | Cube 默认（`CommitId`/`CommitLog` 已移除） |
| 追踪 | TraceId | `ListFields.TraceUrl()`（`AppDeployVersionController.cs:29`），URL 模板**未在源码确认** |
| 更新者 | UpdateUserId | Cube 默认 |
| 更新时间 | UpdateTime | Cube 默认 |
| 更新地址 | UpdateIP | Cube 默认 |
| 使用版本 | UseVersion（锚在 Enable） | Ajax 动作链 `/Deployment/AppDeployVersion/UseVersion?Id={Id}`，标题「应用部署集使用该版本」（`AppDeployVersionController.cs:38-43`） |

### 行操作

Cube 默认行操作（编辑、删除等）**未在源码确认**具体按钮文案；本目录无 `_List_Data` 定制。

### 工具栏

| 按钮 | 证据 |
|------|------|
| 添加 | 仅当 `deployId>0` 时 `PageSetting.EnableAdd=true`（`AppDeployVersionController.cs:74-75`） |

无 `_List_Toolbar_Custom.cshtml`、无 `_List_Toolbar_Batch.cshtml`。Cube 默认其它工具栏按钮**未在源码确认**。

### 图表

无。

## 5. 表单与副作用

### 字段与片段

- 新增表单移除创建者相关字段与 `Hash`（`AppDeployVersionController.cs:27-28`）。
- `Url`（资源地址）使用 `_Form_File.cshtml`：文本框、`Url_attachment` 文件选择（`accept` 为 zip 相关 MIME，`_Form_File.cshtml:13-16`）、有值时「下载」链接（`_Form_File.cshtml:17-19`）。

### 保存副作用

| 时机 | 行为 | 证据 |
|------|------|------|
| 新增 GET | `Enable=true`，自动生成 `Version` 时间戳 | `AppDeployVersionController.cs:83-86` |
| 新增 POST | 上传文件名须匹配部署集 `PackageName`；写 `TraceId` | `AppDeployVersionController.cs:91-107` |
| 插入/更新/删除后 | 关联 `AppDeploy.Fix()` | `AppDeployVersionController.cs:117`、`146`、`182` |
| 文件保存后 | 更新 `Hash`、`Size`、`Url`；可选自动改部署集版本并 `Publish` | `AppDeployVersionController.cs:186-205` |
| 文件保存后 | `ReadDotNet` / `ReadNginx` / `BuildNginx`；广播附件 | `AppDeployVersionController.cs:222-235` |
| 删除 | 删除 Attachment 磁盘文件与记录 | `AppDeployVersionController.cs:164-178` |
| 使用版本 | 更新部署集当前版本；`Publish` 向启用节点 `install` | `AppDeployVersionController.cs:251-296` |

实体层 `Version` 非空校验（`部署版本.Biz.cs:35`）。

## 6. 接口一览

| 类型 | 动词 | 路径 | 权限 | 返回 |
|------|------|------|------|------|
| 自定义 | GET | `/Deployment/AppDeployVersion/UseVersion?Id=` | `[EntityAuthorize(PermissionFlags.Update)]`（`AppDeployVersionController.cs:238`） | `JsonRefresh` 刷新提示（`AppDeployVersionController.cs:258`） |
| 标准 CRUD | GET/POST | `/Deployment/AppDeployVersion`（Index）、`/Add`、`/Edit`、`/Delete`、`/Detail` | Cube 实体授权 **未在源码确认**明细 | Cube 默认 MVC 视图/JSON |

`Publish` 为控制器内私有方法，非独立 HTTP Action（`AppDeployVersionController.cs:261`）。

## 7. WebApi 差异

- 公开自定义 Action：`UseVersion` 在 WebApi 同名控制器中存在（`Stardust.WebApi/Areas/Deployment/Controllers/AppDeployVersionController.cs:244-265`），签名与 MVC 一致。
- `OnFileSaved`：WebApi 将 `NewLife.Cube.Entity.Attachment` 按 Id 桥接为 `Stardust.Data.Deployment.Attachment` 再调用 `DeployService`（WebApi `AppDeployVersionController.cs:226-238`）；MVC 直接使用 Cube `Attachment`（MVC `AppDeployVersionController.cs:226-231`）。意图均为识别包与 Nginx 后广播。
- 除此以外，钩子（`Search`、`Valid`、`SaveFile`、`OnDelete`、`UseVersion`/`Publish`）与 MVC 对齐。

**WebApi 缺失的自定义 Action：无。**

### 2026-11-04 WebApi 补齐记录

- 对照：`UseVersion`/`Search`/`Valid`（包名匹配 PackageName、post 写 TraceId）/OnInsert/OnUpdate（TraceId+Deploy.Fix）/OnDelete（删 Attachment 文件与记录+Fix）/`SaveFile`（Hash/Size/Url `/cube/file?id=`+自动发布）/`OnFileSaved`（ReadDotNet/ReadNginx/BuildNginx，经 Attachment 桥接）与 MVC 一致；`Upload`（multipart deployId+file+可选 remark）与 MVC 表单上传流程对齐：包名校验、自动版本号 yyyyMMdd-HHmmss、OnInsert→SaveFile（Hash·Size·Url·自动发布）、失败回滚版本行。
- 修改：`Upload` 内补 `entity.TraceId = DefaultSpan.Current?.TraceId;`——对齐 MVC `Valid(post)` 的显式写入（实体 `TraceInterceptor` 兜底之外再保证语义一致）。
- 不补（横切）：MVC `LocalizedTraceUrl()` 在 WebApi 为 `TraceUrl` shim。
- 验证：`dotnet build Stardust.WebApi/Stardust.WebApi.csproj -c Release --no-restore` **0 错误**（2026-11-04）。
- 差距矩阵全文：`.temp/gap/deploy.md`

## 8. 新前端必须保留

- [ ] 应用顶栏「上传新版本」进入指定 `appId` + `deployId` 的版本列表
- [ ] 无有效 `deployId` 时不可新增版本；有 `deployId` 时可上传
- [ ] 列表按部署集、更新时间、`Q` 过滤（与 `Search` 参数一致）
- [ ] 上传 Zip（accept 与包类型一致），包名须匹配部署集 `PackageName`
- [ ] 新增时默认启用并自动生成版本号 `yyyyMMdd-HHmmss`
- [ ] 上传成功后写入 `Hash`、`Size`、`Url`（`/cube/file?id=…` 形态）
- [ ] 上传后可选自动更新部署集当前版本并对启用节点执行 install（`AutoPublish`）
- [ ] 上传后 .NET / Nginx 识别与配置注入（与 `DeployService` 行为一致）
- [ ] 表单与列表侧可下载已上传包（`Url` 指向 cube 文件）
- [ ] 行内「使用版本」：校验后切换部署集当前版本并触发发布
- [ ] 删除版本时删除关联 Attachment 文件与记录，并 `Fix` 部署集
- [ ] 列表链到发布中心（DeployName）、发布中心链回本页（版本/版本管理）
- [ ] 变更审计（`LogOnChange`）

## 9. 证据

- `Stardust.Web/Areas/Deployment/Controllers/AppDeployVersionController.cs`
- `Stardust.Web/Areas/Deployment/Views/AppDeployVersion/_Form_File.cshtml`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Stardust.Web/Areas/Deployment/Controllers/AppDeployController.cs`
- `Stardust.Web/Areas/Deployment/DeploymentArea.cs`
- `Stardust.Data/Deployment/部署版本.cs`
- `Stardust.Data/Deployment/部署版本.Biz.cs`
- `Stardust.WebApi/Areas/Deployment/Controllers/AppDeployVersionController.cs`
