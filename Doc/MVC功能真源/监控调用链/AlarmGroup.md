# 告警组（Monitors/AlarmGroup）

> 块：监控调用链
> MVC：`Stardust.Web/Areas/Monitors/Controllers/AlarmGroupController.cs`
> WebApi：`Stardust.WebApi/Areas/Monitors/Controllers/AlarmGroupController.cs`
> 盘点：2026-11-02
> **WebApi 对齐状态：✅ 已完成（2026-11-04）**——MVC 功能已全部在 WebApi 实现或已一致（缺口补齐/行为对齐/有意不补三类逐项标注）；本次处理明细见 §7「2026-11-04 WebApi 补齐记录」；整体验证=dotnet build Release 0 错误 + 6681 冒烟 + McpApiTests 40/40；状态总表=Doc/MVC功能真源/WebApi对齐状态总表.md

**视图目录说明**：`Stardust.Web/Areas/Monitors/Views/AlarmGroup` **不存在**（磁盘上无该文件夹，无任何 `.cshtml`）。列表与表单沿用 Cube 默认壳；搜索控件以本目录 cshtml 为准则 **未提供**（见第 4 节）。

## 1. 用户用它做什么

菜单特性：`[Menu(20)]`（`Stardust.Web/Areas/Monitors/Controllers/AlarmGroupController.cs:12`），未写第二参数 `false`，与同类 `[Menu(15, true, …)]`（`AlarmRecordController.cs:9`）对照，**未在源码确认**是否等价于进监控中心侧栏；区域为「监控中心」`MonitorsArea`（`Stardust.Web/Areas/Monitors/MonitorsArea.cs:9-10`）。

维护 **告警组**：按名称（可与项目/节点/应用分类名对应）配置是否启用、告警机器人 WebHook、测试用内容模版；多个监控告警项可引用组名统一投递。列表可对单行 **测试** 推送、查看 **告警历史**、打开 **审计日志**。

## 2. 入口与跳转

### 页面 URL

| 用途 | URL 模板 | 证据 |
|------|----------|------|
| 列表 | GET `/Monitors/AlarmGroup` 或 `/Monitors/AlarmGroup/Index` | Cube `MonitorsArea` 标准路由；`EntityController<AlarmGroup>`（`AlarmGroupController.cs:14`） |
| 新增 | GET/POST `/Monitors/AlarmGroup/Add` | Cube 标准 CRUD，控制器未覆盖 `Add` |
| 编辑 | GET/POST `/Monitors/AlarmGroup/Edit?Id={id}` | Cube 标准 |
| 删除 | Cube 标准 Delete 入口 | 控制器未覆盖 `Delete` |
| 马上执行（测试告警） | POST `/Monitors/AlarmGroup/ExecuteNow?id={id}` | `AlarmGroupController.cs:65-67`；列表列 `data-action="action"`（`:24`） |

### 谁链进来

| 来源 | 文案 | URL |
|------|------|-----|
| 监控中心侧栏 | 实体显示名「告警组」（Cube 菜单，顺序 20） | GET `/Monitors/AlarmGroup`（`AlarmGroupController.cs:12`） |
| 应用顶栏 `_App_Nav.cshtml` | — | **未**链到 `/Monitors/AlarmGroup`（全文无 `AlarmGroup`；监控相关仅「监控中心」「监控大屏」→ `AppTracer` / `AppDayStat`，`:83-87`） |
| 节点顶栏 `_Node_Nav.cshtml` | — | **未**链到本页（全文无 `AlarmGroup`，`:18-30`） |
| 项目顶栏 `_Project_Nav.cshtml` | 「监控」 | `/Monitors/AppTracer?projectId={projectId}`（`:22`），**非**告警组列表 |
| 其它 MVC 控制器 / 视图 | — | 全仓库仅控制器自身 ListField 与 WebApi 副本引用 `/Monitors/AlarmGroup/ExecuteNow`（检索范围 `Stardust` 源码） |

### 本页链出去

| 列/按钮文案 | 目标 URL | 证据 |
|-------------|----------|------|
| 测试 | POST `/Monitors/AlarmGroup/ExecuteNow?id={Id}` | `AlarmGroupController.cs:21-24` |
| 告警历史 | GET `/Monitors/AlarmHistory?groupId={Id}` | `AlarmGroupController.cs:27-30` |
| 审计日志 | GET `/Admin/Log?category=告警组&linkId={Id}`（`Target=_frame`） | `AlarmGroupController.cs:33-37` |
| 标准行操作（Cube 默认） | 编辑 `/Monitors/AlarmGroup/Edit?Id=`、删除（具体 HTTP 与文案未在本控制器视图目录确认） | 控制器未自定义行操作 |

## 3. 功能清单

| ID | 用户动作 | 入口 | HTTP 与路径 | 参数 | 成功时发生什么 | 失败或禁用条件 |
|----|----------|------|-------------|------|----------------|----------------|
| AG-01 | 打开告警组列表 | 监控中心菜单 | GET `/Monitors/AlarmGroup` | 分页及 `Search` 可读 query（见 AG-02） | 渲染 Cube 默认列表；静态构造注册三列链接字段（`AlarmGroupController.cs:16-38`） | 权限沿用 Cube / 区域默认：未在控制器内单独声明 |
| AG-02 | 条件分页查询 | 列表刷新 / URL query | GET `/Monitors/AlarmGroup` | `Id`：若 `>0` 则只返回该条（`:46-50`）；`name`（`:53`）；`enable`（`:54`）；`dtStart`、`dtEnd`（`:56-57`）；`Q` 关键字（`:59`）；分页参数 | 调用 `AlarmGroup.Search(name, enable, start, end, Q, p)`（`:59`）；实体层按名称精确、启用、更新时间区间、`Q` 匹配 WebHook/CreateUser/CreateIP/UpdateUser/UpdateIP（`Stardust.Data/Monitors/告警组.Biz.cs:105-114`） | `Id>0` 但找不到实体时走后续 Search，**未**单独报错 |
| AG-03 | 新增告警组 | 列表「新增」（Cube 默认） | GET/POST `/Monitors/AlarmGroup/Add` | 表单字段见第 5 节 | 插入前实体 `Valid`：`Name` 非空（`告警组.Biz.cs:33-42`）；拦截器写创建者/时间/IP（`:20-23`）；`LogOnChange=true` 记变更审计（`AlarmGroupController.cs:18`） | `Name` 空抛 `ArgumentNullException`（`告警组.Biz.cs:39`） |
| AG-04 | 编辑告警组 | 行「编辑」 | GET/POST `/Monitors/AlarmGroup/Edit` | 同上 | 同 AG-03 校验与拦截器；审计同上 | 同 AG-03 |
| AG-05 | 删除告警组 | 行「删除」 | Cube 标准 Delete | `Id` | Cube 标准删除；审计同上 | 数据库唯一索引 `Name`、外键引用：未在控制器内单独处理 |
| AG-06 | 测试告警（马上执行） | 列表列「测试」 | POST `/Monitors/AlarmGroup/ExecuteNow` | `id`：注释写逗号分隔多个（`:63`），实现为 `id.ToInt()` 只解析整段字符串为首整数（`:70`） | 找到实体且 `Enable==true` 时 `RobotHelper.SendAlarm(entity.Name, entity.WebHook, "报警测试", entity.Content)`（`:71-74`）；成功 `JsonRefresh("OK", 0)`（`:77`） | 需 `[EntityAuthorize(PermissionFlags.Update)]`（`:65`）；实体不存在或未启用：**仍返回 OK**，不发送（`:71-75`）；发送失败且 `hi.Error` 非空抛异常 → `Json(500, "执行失败！" + ex.Message)`（`:74-81`） |

控制器 **无** `OnInsert` / `OnUpdate` 覆盖；**无**批量自定义 Action。

## 4. 列表

### 搜索控件

无。视图目录 `Areas/Monitors/Views/AlarmGroup` 不存在，**无** `_List_Search.cshtml` 或其它 cshtml 渲染搜索框。  
说明：`Search` 仍读取 `Id`、`name`、`enable`、`dtStart`、`dtEnd`、`Q`（`AlarmGroupController.cs:46-59`），若 URL 或外层框架带入上述 query，会参与过滤；**本页视图目录未提供对应控件**。

### 列

控制器静态构造 **新增** 链接列（`AlarmGroupController.cs:20-38`），未 `RemoveListField`：

| 列名（DisplayName/Header） | 类型 | 证据 |
|----------------------------|------|------|
| 测试 | 链 / POST action | `:21-24` |
| 告警历史 | 链 | `:27-30` |
| 审计日志 | 链（新 frame） | `:33-37` |

实体表字段（`Stardust.Data/Monitors/Model.xml:355-368`、`告警组.cs:26-144`），经 Cube 默认 List 与上述追加列一并展示，**未**在视图目录确认隐藏规则：

- 编号（Id）
- 项目（ProjectId，映射 GalaxyProject 显示名 ProjectName，`告警组.cs:196-202`）
- 名称（Name）
- 启用（Enable）
- 告警机器人（WebHook）
- 内容（Content）
- 创建者（CreateUser）
- 创建者（CreateUserID）
- 创建时间（CreateTime）
- 创建地址（CreateIP）
- 更新者（UpdateUser）
- 更新人（UpdateUserID）
- 更新时间（UpdateTime）
- 更新地址（UpdateIP）

### 行操作

未在 `Views/AlarmGroup` 自定义。沿用 Cube 实体列表默认 **编辑**、**删除**（按钮文案与是否含「详情」：未在源码确认）。

### 工具栏

未在 `Views/AlarmGroup` 自定义。沿用 Cube 默认 **新增**、刷新及框架自带批量能力（是否展示：未在源码确认）。

### 图表

无。

## 5. 表单与副作用

### 表单字段

控制器未配置 `AddFormFields` / `EditFormFields` 移除项。推断新增/编辑表单包含实体全部可写字段：**ProjectId**、**Name**、**Enable**、**WebHook**、**Content**，以及 Cube 默认是否展示扩展字段（CreateUserID、CreateTime 等）：**未在视图目录确认**。

### 校验

`Name` 必填（`告警组.Biz.cs:39`）；有脏数据才校验（`:35-36`）。

### 连带写入

- 实体拦截器：`UserInterceptor`、`TimeInterceptor`、`IPInterceptor`（`告警组.Biz.cs:20-23`）。
- 控制器 `LogOnChange = true`（`AlarmGroupController.cs:18`），变更写入管理端审计日志；列表「审计日志」列 category=`告警组`（`:36`）。

### 加密

无（本控制器与实体未涉及）。

### 测试发送副作用

`ExecuteNow` 成功路径调用 `RobotHelper.SendAlarm`（`AlarmGroupController.cs:73`），可能写入告警历史记录（`Stardust.Data/RobotHelper.cs:51-68` 构造 `AlarmHistory`）；MVC 动作本身不 Redirect。

## 6. 接口一览

| 类型 | 动词 | 路径 | 权限 / 说明 | 返回 |
|------|------|------|-------------|------|
| 自定义 | POST | `/Monitors/AlarmGroup/ExecuteNow?id=` | `[EntityAuthorize(PermissionFlags.Update)]`（`:65`） | 成功 `JsonRefresh("OK", 0)`；失败 HTTP 500 JSON 消息（`:77-81`） |
| 标准 | GET/POST | `/Monitors/AlarmGroup/Add`、`Edit`、Delete、Index | Cube `EntityController` | HTML 或框架约定 JSON |
| 标准 | — | GetPage / Get / Insert / Update / Delete（WebApi） | `WebEntityController<AlarmGroup>` | API 约定；`Monitors/AlarmGroup/meta` 有测试引用（`Stardust.WebApiTests/Areas/MonitorsTests.cs:19`） |

## 7. WebApi 差异

| 对比项 | MVC | WebApi |
|--------|-----|--------|
| 基类 | `EntityController<AlarmGroup>`（`AlarmGroupController.cs:14`） | `WebEntityController<AlarmGroup>`（`Stardust.WebApi/.../AlarmGroupController.cs:15`） |
| `ListFields` 三链列 | 同左 | 与 MVC 一致（WebApi `:21-39`） |
| `Search` | 同左 | 与 MVC 一致（WebApi `:45-60`） |
| `ExecuteNow` | 有 | 有，逻辑一致（WebApi `:66-83`） |
| `LogOnChange` | true | true（WebApi `:19`） |

**WebApi 缺失的自定义 Action：无**（仅自定义 Action 为 `ExecuteNow`，WebApi 已实现）。

### 2026-11-04 WebApi 补齐记录

- 复核：MVC 与 WebApi 逐行 diff。`Search`（`Id>0` 精确返回、name/enable/dtStart/dtEnd/Q）与 `ExecuteNow`（`Enable` 判定 + `RobotHelper.SendAlarm` + 成功 `JsonRefresh("OK",0)`/失败 `Json(500)`）逻辑一致，仅基类与注释差异，**无需修改**。
- 「测试/告警历史/审计日志」链接列的 Url/Target/DataAction 为列表元数据（`GetFields` 可取），审计日志打开属视图横切，按约定不补。

## 8. 新前端必须保留

- [ ] 监控中心菜单进入告警组列表（Menu 顺序 20）
- [ ] 列表支持 query 过滤：`Id` 单条、`name`、`enable`、`dtStart`/`dtEnd`、`Q`（与 MVC `Search` 一致）
- [ ] 列表列：实体字段（Id、ProjectId/项目名、Name、Enable、WebHook、Content、创建/更新人与时间、IP）及「测试」「告警历史」「审计日志」
- [ ] 「测试」POST ExecuteNow，需 Update 权限；启用组才真正发机器人；失败提示「执行失败！」+ 原因
- [ ] 「告警历史」跳转 `/Monitors/AlarmHistory?groupId={Id}`
- [ ] 「审计日志」打开 `/Admin/Log?category=告警组&linkId={Id}`（frame 目标）
- [ ] 新增/编辑：`Name` 必填；保存走用户/时间/IP 拦截与变更审计
- [ ] 标准新增、编辑、删除 CRUD

## 9. 证据

- `Stardust.Web/Areas/Monitors/Controllers/AlarmGroupController.cs`
- `Stardust.WebApi/Areas/Monitors/Controllers/AlarmGroupController.cs`
- `Stardust.Web/Areas/Monitors/MonitorsArea.cs`
- `Stardust.Web/Areas/Monitors/Controllers/AlarmHistoryController.cs`（链出目标 `groupId`）
- `Stardust.Web/Areas/Monitors/Controllers/AlarmRecordController.cs`（Menu 对照）
- `Stardust.Web/Views/Shared/_App_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Node_Nav.cshtml`
- `Stardust.Web/Views/Shared/_Project_Nav.cshtml`
- `Stardust.Data/Monitors/告警组.cs`
- `Stardust.Data/Monitors/告警组.Biz.cs`
- `Stardust.Data/Monitors/Model.xml`（AlarmGroup 表）
- `Stardust.Data/RobotHelper.cs`（SendAlarm）
- `Stardust.WebApiTests/Areas/MonitorsTests.cs`
