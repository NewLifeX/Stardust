# 配置数据（Configs/ConfigData）

> 块：配置中心  
> MVC：`Stardust.Web/Areas/Configs/Controllers/ConfigDataController.cs`  
> WebApi：`Stardust.WebApi/Areas/Configs/Controllers/ConfigDataController.cs`  
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

## 1. 用户用它做什么

菜单特性：`[Menu(0, false)]`（`Stardust.Web/Areas/Configs/Controllers/ConfigDataController.cs:12`），不进侧栏菜单，经应用页签或应用配置列表链入。

管理某个 **AppConfig（应用配置）** 下的键值对：查看在用值（`Value`）与待发布草稿（`NewValue` / `NewVersion` / `NewStatus`），新增项、修改未发布或草稿态数据，对已发布在用项的变更走「新版本 + 发布」流程；工具栏可一次性发布并通知在线应用。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 |
|------|----------|
| 列表 | `/Configs/ConfigData`（Cube 标准 `Index`；常用查询参数 `appId`、`configId`，以及分页参数） |
| 新增 | `/Configs/ConfigData/Add` |
| 编辑 | `/Configs/ConfigData/Edit?Id={id}` |
| 删除 | `/Configs/ConfigData/Delete`（Cube 标准删除入口，具体 HTTP 动词由框架表单/链接决定，未在视图目录单独确认） |
| 发布 | `/Configs/ConfigData/Publish?configId={configId}`（工具栏按钮，`data-action="action"`） |

视图目录 **无** `Index.cshtml`，列表沿用 Cube 默认列表壳，仅挂载 `_List_Search.cshtml`、`_List_Toolbar_Batch.cshtml` 两个片段（`Stardust.Web/Areas/Configs/Views/ConfigData/`）。

### 谁链进来

| 来源 | 文案 | URL |
|------|------|-----|
| 应用顶栏 `_App_Nav.cshtml` | 配置数据 | `/Configs/ConfigData?appId={appId}&configId={config.Id}`（需已解析出 `AppConfig`；`Stardust.Web/Views/Shared/_App_Nav.cshtml:59-61`） |
| 应用配置列表 `AppConfigController` 链接列 | 管理配置 | `/Configs/ConfigData?configId={Id}`（`Stardust.Web/Areas/Configs/Controllers/AppConfigController.cs:33-38`） |
| 节点顶栏 `_Node_Nav.cshtml` | — | 未链到本页 |
| 项目顶栏 `_Project_Nav.cshtml` | — | 未链到本页 |

`_App_Nav` 在路径为 `/Configs/ConfigData` 且 query 无 `appId` 时，会用 `configId` 反查 `AppConfig` 补全 `appId`（`Stardust.Web/Views/Shared/_App_Nav.cshtml:18-22`）。

### 本页链出去

| 入口 | 目标 |
|------|------|
| 列表标准行操作（Cube 默认） | 编辑页 `/Configs/ConfigData/Edit?Id=`、删除动作（未在 `Views/ConfigData` 自定义，具体文案未在源码确认） |
| 新增成功 | `RedirectToAction("Index", new { appId = entity.ConfigId })`（`Stardust.Web/Areas/Configs/Controllers/ConfigDataController.cs:88`），即回到列表并带 `appId` 查询参数（值为实体 `ConfigId`，即 AppConfig 主键） |

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| CD-01 | 打开配置数据列表 | 顶栏「配置数据」、AppConfig「管理配置」 | GET `/Configs/ConfigData` | 见 `Search`：`configId`、`key`、`scope`、`dtStart`、`dtEnd`、`Q`、分页（`Stardust.Web/Areas/Configs/Controllers/ConfigDataController.cs:54-68`） | 渲染列表；`configId>0` 时 `PageSize` 为 20 会被改为 500（`:66-67`）；`EnableAdd=configId>0`（`:70`）；存在 `NewVersion>AppConfig.Version` 的行时 `EnableSelect=true`（`:76-77`） | `configId<=0` 时不可新增（`:70`） |
| CD-02 | 新增一条配置 | 列表「新增」（Cube 标准，仅 `EnableAdd` 时） | GET/POST `/Configs/ConfigData/Add` | 表单字段见第 5 节；实体 `Valid` 要求 `ConfigId`、`Key`（`Stardust.Data/Configs/配置数据.Biz.cs:53-54`） | POST 前设 `NewVersion = Config.AcquireNewVersion()`（`ConfigDataController.cs:85-86`）；保存后跳转列表（`:88`）；实体 `OnInsert` 写配置历史（`配置数据.Biz.cs:88-94`） | 校验失败抛参数异常 |
| CD-03 | 编辑并保存 | 行「编辑」 | GET/POST `/Configs/ConfigData/Edit` | 表单见第 5 节 | 有脏数据时分配新 `NewVersion`（`ConfigDataController.cs:111-113`）；实体 `OnUpdate` 写历史（`配置数据.Biz.cs:99-103`） | **`Version>0`（已发布在用）** 时改 `Key`/`Scope`/`Value` 抛 `ArgumentException`（`ConfigDataController.cs:104-108`） |
| CD-04 | 切换启用/禁用 | 编辑表单 `Enable` | POST `/Configs/ConfigData/Edit` | `Enable` | **`Version>0`**：写入 `NewStatus` 为 `[[Enabled]]`/`[[Disabled]]`，并把 `Enable` 还原为原值，待发布生效（`ConfigDataController.cs:114-122`）；未发布版本走默认更新 | 同 CD-03 的字段锁定 |
| CD-05 | 删除配置 | 行「删除」 | Cube 标准 Delete | `Id` | **`Version==0`**：物理删除，历史记录 Delete（`ConfigDataController.cs:131`、`配置数据.Biz.cs:108-112`） | **`Version>0`**：不真删，设 `Version=AcquireNewVersion()`、`NewStatus=[[Deleted]]` 并 `OnUpdate`（`ConfigDataController.cs:134-138`） |
| CD-06 | 发布新版（整包） | 工具栏「发布新版」 | POST `/Configs/ConfigData/Publish` | `configId`（`ConfigDataController.cs:141`；按钮 `Stardust.Web/Areas/Configs/Views/ConfigData/_List_Toolbar_Batch.cshtml:12`） | `ConfigService.Publish` 发布 AppConfig、下发 `config/publish` 命令；`JsonRefresh` 提示「发布成功！共通知{rs}个应用」（`ConfigDataController.cs:143-145`） | 按钮仅当 `PageSetting.EnableSelect==true` 时渲染（`_List_Toolbar_Batch.cshtml:10-15`）；服务层已是最新版本时 `ApiException(701)`（`Stardust.Server/Services/ConfigService.cs:328`，控制器未单独捕获，失败表现未在 MVC 控制器内确认） |
| CD-07 | 标准列表 CRUD 壳 | Cube 默认 | GetPage / Get / Insert / Update / Delete | 框架约定 | 字段布局由 `ListFields`/`AddFormFields`/`EditFormFields` 静态配置（`ConfigDataController.cs:16-34`） | 权限与框架全局规则：未在源码确认 |

## 4. 列表

### 搜索控件

无。`_List_Search.cshtml` 未渲染任何输入控件；`_DateRange` 引用已注释（`Stardust.Web/Areas/Configs/Views/ConfigData/_List_Search.cshtml:9`）。  
说明：`Search` 仍读取 `configId`、`key`、`scope`、`dtStart`、`dtEnd`、`Q`（`ConfigDataController.cs:56-68`），但 **本视图目录未提供对应搜索框**；若 URL 或外层框架带入上述 query，仍会参与过滤。

### 列

由控制器静态构造函数调整 Cube 默认 List 字段（`ConfigDataController.cs:16-21`）：

- 移除列：`Remark`、`CreateIP`、`UpdateIP`
- 调整顺序：`Value` 置于 `Scope` 前；`NewValue` 置于 `NewStatus` 前

实体字段（`Stardust.Data/Configs/Model.xml:111-129`）经上述调整后，列表展示字段为：**编号（Id）**、**应用（ConfigId，映射 AppConfig）**、**名称（Key）**、**数值（Value）**、**作用域（Scope）**、**版本（Version）**、**启用（Enable）**、**期望值（NewValue）**、**新状态（NewStatus）**、**新版本（NewVersion）**、**创建者（CreateUserID）**、**创建时间（CreateTime）**、**更新者（UpdateUserID）**、**更新时间（UpdateTime）**。  
链接列、格式化规则若由 Cube 默认渲染：未在 `Views/ConfigData` 确认。

### 行操作

未在 `Views/ConfigData` 自定义。沿用 Cube 实体列表默认 **编辑**、**删除**（具体按钮文案与是否含「详情」：未在源码确认）。

### 工具栏

| 控件 | 条件 | 行为 |
|------|------|------|
| 发布新版 | `PageSetting.EnableSelect==true` | POST `Publish`（`_List_Toolbar_Batch.cshtml:10-14`） |
| 新增 | `PageSetting.EnableAdd==true`（`configId>0`） | Cube 标准新增（控制器未自定义工具栏片段） |
| 其它批量/刷新 | — | 未在 `Views/ConfigData` 自定义 |

### 图表

无。

## 5. 表单与副作用

### 新增表单（`AddFormFields`）

移除：`CreateUserID`、`CreateTime`、`CreateIP`、`UpdateUserID`、`UpdateTime`、`UpdateIP`、`Version`、`NewVersion`、`NewValue`、`NewStatus`（`ConfigDataController.cs:23-25`）。  
保留字段推断为：`ConfigId`、`Key`、`Scope`、`Value`、`Enable`（基于实体属性与移除列表；若 Cube 默认还含其它字段：未在源码确认）。

保存时控制器 `Add` 设置 `NewVersion`（`:85-86`）；WebApi 等价逻辑在 `OnInsert`（见第 7 节）。

### 编辑表单（`EditFormFields`）

移除：`CreateUserID`、`CreateTime`、`CreateIP`、`UpdateUserID`、`UpdateTime`、`UpdateIP`、`Version`、`NewVersion`（`:27-29`）。  
`Value` 只读（`:31-34`）。  
`NewValue`、`NewStatus` 未从编辑表单移除，可编辑（相对新增表单差异）。

### 校验（实体 `Valid`）

`ConfigId` 必填、`Key` 必填；`Scope` 可空（`配置数据.Biz.cs:53-55`）。保存前 Trim `Key`/`Value`/`Scope`（`:60-62`）。

### 连带写入

任意 Insert/Update/Delete 成功时，实体层写 **ConfigHistory**（`配置数据.Biz.cs:88-112`）。  
发布调用 `ConfigService.Publish`，更新 AppConfig 版本并向应用（及可引用子应用）发送 `config/publish`（`Stardust.Server/Services/ConfigService.cs:321-343`）。

### 加密

无（本控制器与视图未涉及）。

## 6. 接口一览

| 类型 | 动词 | 路径 | 说明 |
|------|------|------|------|
| 自定义 | POST | `/Configs/ConfigData/Publish?configId=` | 调用 `ConfigService.Publish`；返回 `JsonRefresh` 消息（`ConfigDataController.cs:141-145`） |
| 标准 | GET/POST | `/Configs/ConfigData/Add` | MVC 覆盖：设 `NewVersion` 后 `base.Add`，再 Redirect Index（`:83-88`） |
| 标准 | — | GetPage / Get / Insert / Update / Delete | 与 Cube 一致；Insert/Update/Delete 受 `OnUpdate`/`OnDelete` 及实体 `Valid`、历史副作用约束 |

权限：未在 `ConfigDataController` 内单独声明；沿用 `ConfigsEntityController` / 区域默认：未在源码确认。

## 7. WebApi 差异

| 对比项 | MVC | WebApi |
|--------|-----|--------|
| `Publish` | 有（`:141-145`） | 有（`Stardust.WebApi/Areas/Configs/Controllers/ConfigDataController.cs:142-147`） |
| 新增后行为 | `Add` 覆盖：设 `NewVersion` + Redirect Index（MVC `:83-88`） | `OnInsert` 设 `NewVersion`，无 Redirect（WebApi `:83-89`） |
| `Search` / `OnUpdate` / `OnDelete` | 同左 | 与 MVC 一致 |

**WebApi 缺失的自定义 Action：无**（`Publish` 均有；`Add` 为框架标准 Action，非额外路由名）。


### 2026-11-04 WebApi 补齐记录（be-config）

逐 Action 对照 MVC 与 WebApi 同名控制器（差距矩阵 `.temp/gap/config.md` §3）：`Search`（configId>0 → PageSize 500、EnableAdd、EnableSelect）、`OnUpdate`（Version>0 锁 Key/Scope/Value；Enable→NewStatus 反转待发布）、`OnDelete`（Version==0 真删 / 否则 bump Version + `NewStatus=[[Deleted]]`）、`Publish` 与静态字段配置均与 MVC 一致。MVC `Add` 覆盖（设 `NewVersion` + Redirect Index）在 WebApi 由 `OnInsert` 钩子等价实现（设 `NewVersion`，无视图跳转，属 Redirect→API 契约差异，不补）。本次**无代码改动**。

## 8. 新前端必须保留

- [ ] 隐藏菜单页，经 AppConfig「管理配置」与应用顶栏「配置数据」进入，URL 带 `configId`（及常用 `appId`）
- [ ] 列表仅在指定 `configId>0` 时可新增
- [ ] 指定 `configId` 且默认页大小 20 时，列表一次拉取最多 500 条
- [ ] 存在待发布行（`NewVersion` 大于 AppConfig 当前 `Version`）时显示工具栏「发布新版」
- [ ] 工具栏「发布新版」POST Publish，成功提示通知应用数量
- [ ] 列表列：Id、应用(ConfigId)、Key、Value、Scope、Version、Enable、NewValue、NewStatus、NewVersion、创建/更新人与时间（无 Remark、CreateIP、UpdateIP）
- [ ] 新增：不含 Version/NewVersion/NewValue/NewStatus 表单项；保存分配 NewVersion
- [ ] 编辑：Value 只读；已发布（Version>0）不可改 Key、Scope、Value
- [ ] 编辑 Enable：已发布项改为写 NewStatus 并保留当前 Enable 直至发布
- [ ] 删除：未发布（Version==0）真删；已发布标记 NewStatus 删除并 bump Version
- [ ] 保存/删除写 ConfigHistory（与后端实体行为一致）
- [ ] MVC 新增成功回到列表并带 query（等价于 Redirect 的 `appId=configId` 参数）

## 9. 证据

- `Stardust.Web/Areas/Configs/Controllers/ConfigDataController.cs`
- `Stardust.Web/Areas/Configs/Views/ConfigData/_List_Search.cshtml`
- `Stardust.Web/Areas/Configs/Views/ConfigData/_List_Toolbar_Batch.cshtml`
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`（已读，无 ConfigData 引用）
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`（已读，无 ConfigData 引用）
- `Stardust.Web/Areas/Configs/Controllers/AppConfigController.cs`（链入列）
- `Stardust.WebApi/Areas/Configs/Controllers/ConfigDataController.cs`
- `Stardust.Data/Configs/配置数据.cs`
- `Stardust.Data/Configs/配置数据.Biz.cs`
- `Stardust.Data/Configs/Model.xml`（ConfigData 表）
- `Stardust.Server/Services/ConfigService.cs`（Publish 行为）
