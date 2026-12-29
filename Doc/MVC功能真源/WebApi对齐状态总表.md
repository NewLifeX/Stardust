# WebApi 对齐 MVC — 状态总表

> 日期：2026-11-04
> 目标：MVC 宿主 Stardust.Web（6680）已有的功能全部在 WebApi（Stardust.WebApi，6681）实现，逻辑与 MVC 保持一致
> 真源：Doc/MVC功能真源/ 74 份单页文档（§3 功能清单 / §5 表单副作用 / §6 接口一览 / §7 WebApi 差异）
> 差距逐项标注在各单页 §7 与本文 §3/§4，含 MVC 源码行号。
> 状态含义：✅ 已对齐（WebApi 有对等实现且验证通过）；🟦 前端已覆盖（MVC 页面数据由既有 API 承载，不造重复接口）；⬜ 不补（视图横切/安全收窄/宿主专属，原因逐项标注）

## 1. 汇总

| 功能块 | 页数 | 新增文件 | 修改文件 | 本次新增路由 | 处理者 | 状态 |
|--------|------|----------|----------|--------------|--------|------|
| 应用注册（Registry） | 9 | 0 | 3 | 0（7 处行为级对齐） | be-appreg | ✅ |
| 配置中心（Configs）+ 根 Config | 5+1 | 0（原 1=AppQuote 控制器，2026-11-04 晚随功能移除） | 0 | 1 | be-config | ✅（AppQuote ❌ 已移除，见 §7.2） |
| 发布部署（Deployment） | 11 | 0 | 1 | 0（1 处行为对齐） | be-deploy | ✅ |
| 节点代理（Nodes）+ 根 Agent | 16+1 | 1 | 3 | 4 | be-node | ✅ |
| 监控调用链（Monitors）+ 根 Trace | 16+1 | 3 | 6 | 1 | be-monitor | ✅ |
| 网关（Gateway） | 4 | 0 | 0 | 0 | be-platform2 | ✅ |
| 数据中间件（MySql/Redis） | 5 | 0 | 0 | 0 | be-platform2 | ✅ |
| 平台（Platform） | 7 | 0 | 0 | 0 | be-platform2 | ✅ |
| **合计** | **74** | **5** | **13** | **6** | — | — |

- 逐份文档 §7 末尾均已追加「### 2026-11-04 WebApi 补齐记录」（74/74）。
- 统一构建：`dotnet build Stardust.WebApi -c Release` → **0 错误**（联合全量验证）。
- 6681 冒烟：见本文 §5；MCP 引擎 32 工具正常（initialize 200）。

## 2. 本次新增接口路由（6 条）

| 动词 | 路由 | 功能 | 真源依据 | 备注 |
|------|------|------|----------|------|
| GET | `/Config/GetAll?appId=&secret=&scope=&version=` | 应用密钥拉取配置（SDK/客户端预览） | 其他/Config.md | 鉴权三层照抄 MVC：appId 校验→ManageProvider TryLogin→tokenService.Authorize(autoRegister=false)+IP 黑白名单；行为副作用逐行照抄（version 短路/CheckScope/GetConfigs/WorkerId 下发/自动建 AppConfig/UpdateOnline/禁用拒绝/RefreshWorkerId） |
| GET | `/Agent` | 代理安装页数据（下载目录 JSON） | 节点代理/Agent下载页.md | AgentServerUrl 非本站重定向保留；[AllowAnonymous]；目录与 MVC GetAgentData() 同构 |
| GET | `/Agent/Probe` | 本机 StarAgent 探测（localhost:5500/info，3s 超时） | 同上 | MVC 为浏览器探测用户本机，API 由宿主代为执行（文档已注明差异） |
| GET | `/api/Nodes/AgentDeploy/Index` | 部署面板首屏默认值（serverUrl/downloadUrl） | 节点代理/AgentDeploy.md | 对齐 MVC ViewBag |
| GET | `/api/Nodes/Node/FrameworkRecommend?id=` | 框架推荐 JSON（按节点环境只推荐最新兼容的 .NET 运行时与 SDK） | 节点代理/Node.md | [EntityAuthorize(Update)]；复用 DotNetPackage.GetRecommendation，并保留 GetRecommendations 兼容字段；安装走已有 NodeFramework/InstallFramework |
| GET | `/api/trace/graph?id=&layout=&pageIndex=&pageSize=` | 调用链关系图节点边数据（force/circular） | 监控调用链/调用链详情.md | 私有 Search 逐行移植 MVC 401 行（SampleData2 备份回查/边界补前一天/archive 写 Backup+TraceItem.TraceId/DFS 排序）；鉴权等价 TraceAuthorize（登录通过→TraceAnonymous 只读放行→401 结构化响应） |

## 3. 行为级对齐（不新增路由，逻辑与 MVC 对齐）

| 位置 | 对齐内容 |
|------|----------|
| AppOnlineController | OnlineState 虚拟列（在线/离线）；IsOnline 心跳判定统一（SessionTimeout 兜底 600s，对齐 MVC 9d117ab1）；Execute/FreeMemory 跳过离线会话并追加「跳过离线N个」；OnActionExecuting EnableAdd=false；Snapshot 在线判定统一走 IsOnline（原 60s 兜底不一致已修） |
| AppMeterController / AppServiceController | Search 补 PageSetting.EnableAdd=false（/meta 下发，SPA 消费禁新增；MVC 同名行为） |
| AppDeployVersionController.Upload | 补 entity.TraceId = DefaultSpan.Current?.TraceId（对齐 MVC Valid(post) 显式写入，消除对实体 TraceInterceptor 兜底的语义依赖） |
| AgentDeployController | Deploy/TestConnection 转发补 Bearer（MVC 安全 V-3）；executeOn=web 错误文案走 L.T 键（zh 译文与原固定文案逐字一致）；新增 Index 默认值 |
| AlarmRecordController | 补 RemoveField（AckTime/AckUser/SilenceTime）——MVC 实体新字段后 WebApi 未同步的裁剪补齐 |
| AppDayStat / AppMinuteStat / TraceDayStat / TraceHourStat / TraceMinuteStat | 日期范围统一 MonitorSearchHelper.ResolveDateRange、合计行 NeedState——对齐 MVC 11-02 后演进（盘点文档未记，以源码为准捕捉） |
| ProductPackageController | **2026-11-04 复核补齐** SaveFile 上传副作用（写 FileHash/Size、Source=/cube/file?id=… 相对地址，返回 null 防物理路径覆盖）——MVC 2026-11-02（ff63355c）在首轮盘点后新增，首轮对齐未覆盖；对照组 DotNetPackage/NodeVersion 两侧本就有 |

## 4. 有意不补清单（逐项原因）

| 项 | 类型 | 原因 |
|----|------|------|
| MVC Redirect → WebApi JsonRefresh | 形态契约 | SPA 契约，全站统一保留 |
| McpTokenResource OnInsert 强制 IsAll=false | 安全收窄 | 有意决策，不回补 MVC 的 IsAll=true 直提 |
| AppPipelineRun/Detail 带 [EntityAuthorize(Detail)] | 安全收窄 | BE-1 决策保留（MVC 无鉴权为页面形态） |
| TraceUrl / LocalizedTraceUrl 链接列 | 视图横切 | 前端自建 /trace/:traceId 链（F14 已上线） |
| 服务端 ECharts/IndexView 注入 | 视图横切 | 前端 GetPage 行数据自绘 |
| _App_Nav/_Node_Nav/_Project_Nav 导航 Partial | 视图横切 | SPA 路由与 AppTabs 承担 |
| 表单 GroupView（_Form_SelectNode 等） | 视图横切 | Lov/选择器由 SPA 自做 |
| 根 Trace 的 Index（时间轴/日志详情） | 前端已覆盖 | /trace/:traceId 全局路由由 GET /api/Monitors/SampleData?traceId= 承载；**关系图视图已接 /api/trace/graph（2026-11-04 晚，API 优先+自解析回退，瀑布/关系图切换）** |
| 根 Trace 的 Share 分享令牌 | 宿主专属 | 依赖 MVC 宿主登录会话与 /trace?token= 页面体系，无 API 消费方 |
| Agent 下载页 setserver | 宿主形态 | MVC 本为浏览器直连本机，无服务端语义 |
| ConfigHistory TraceUrl | 视图横切 | 同上；Diff/Rollback 为 WebApi 增强（MVC 无，保留） |
| WebApi 独有增强（Categories/Diff/Rollback/GetFields/LovList 等） | 增强保留 | 既定决策，不回补 MVC |

## 5. 验证记录

| 验证项 | 结果 |
|--------|------|
| `dotnet build Stardust.WebApi -c Release`（联合全量） | ✅ 0 错误（15 警告为既有 CA1416/CS0108 等，均在未改动文件） |
| WebApi 宿主重启（6681） | ✅ 在线，MCP 引擎 32 工具注册 |
| 冒烟 · 新增接口 | ✅ /Agent 200 code=0；/Agent/Probe 200 code=0；/Config/GetAll 进 action（缺 appId→500 参数校验）；/api/Nodes/AgentDeploy/Index 403（未登录拦截，带 token 可达）；/api/trace/graph 未登录→HTTP 401 结构化 |
| 冒烟 · 行为对齐接口 | ✅ AppOnline/AppService/AppMeter meta 未登录→401；/api/Registry/AppOnline/Snapshot 未登录→403；Node/FrameworkRecommend 未登录→401；AppPipelineRun/Detail 未登录→401 |
| 冒烟 · 宿主健康 | ✅ /Cube/Site、/Cube/Health 200 code=0；/mcp initialize 200；/cube/info 带 Accept:application/json 返回结构化 401（未登录属正常，带 token 即 200） |
| McpApiTests 回归（Stardust.McpApiTests，对着 6681 跑） | ✅ **40/40 全部通过**（16s；先清库内 mcpapi-pipeline 残留避免唯一键冲突） |
| 2026-11-04 复核补丁（补 ProductPackage.SaveFile + API 版 SaveFile 返回值修正 ×3 控制器） | ✅ 旁路编译 **0 错误**；E2E 冒烟：先建行→`/attachments` 带 id 上传→行内 FileHash/Size/Source（`/cube/file?id=…` 相对地址）齐备；无 id 临时上传 code=0（修前该链路 NRE 500）；测试行已清理 |
| 冒烟 · AppClientLog 组合（复核 ⚠️ 项） | ✅ 无 appId+无日期 / appId=-1 / appId=7 无日期 三组合均 HTTP 200 code=0 返回空列表，不报错；「要求 appId>0」确认为有意门槛（分表查询+新前端契约），跨应用行为与 MVC 的差异见复核报告 |
| 2026-11-04 移除 AppQuote（应用依赖）功能（用户终裁） | ✅ 删双控制器+实体 2 文件+Model.xml 表段+Menu 残留行（备份后删 ID=131）；旁路编译 WebApi 0 错 / MVC 真源 0 错；前端 F15 全套拆除；`check` 0 错 / `test:unit` 1209（1215−6）/ `test:ct` 273（279−6）全绿，数量精确对账 |

## 6. 已知非回归说明

- `/cube/info` 用 Accept */* 探活时呈 404：未登录→302 重定向 /Admin/User/Login→API 宿主无 Razor 登录页→404。属 NuGet 包 NewLife.Cube 6.16.2026.1030 既有行为，非本次引入；带 JSON Accept 或 token 探活正常。昨日的 200 为带 token 探活。
- Stardust.Server.csproj 的其它在途改动为同期并行会话遗留工作区状态，与本轮无关，未动。

## 7. 逐页状态（74 页）

### 7.1 应用注册（9 页，be-appreg）

| 单页 | MVC→WebApi 结论 | 处理 | 状态 |
|------|-----------------|------|------|
| App | Search/钩子一致；_App_Nav 属视图横切 | 不补（视图） | ✅ |
| AppClientLog | Search 超集重写（BE-1，appId/clientId/threadId/kind/默认当天/SearchSafe） | 确认一致 | ✅ |
| AppCommand | 一致 | 无改动 | ✅ |
| AppConsume | 一致 | 无改动 | ✅ |
| AppHistory | 一致；TraceUrl 横切不补 | 无改动 | ✅ |
| AppMeter | 补 EnableAdd=false；ECharts 横切不补 | 行为对齐 | ✅ |
| AppOnline | OnlineState/IsOnline/跳过离线/EnableAdd/Snapshot 兜底 600s | 行为对齐 5 处 | ✅ |
| AppService | 补 EnableAdd=false（任务点名项） | 行为对齐 | ✅ |
| Service | 一致 | 无改动 | ✅ |

### 7.2 配置中心 + 根 Config（6 页，be-config）

| 单页 | MVC→WebApi 结论 | 处理 | 状态 |
|------|-----------------|------|------|
| AppConfig | Search/Valid/Publish/SyncApp 逐行一致；Categories 为增强保留 | 无改动 | ✅ |
| AppQuote | **功能已按用户决策彻底移除（2026-11-04 晚）**：后端双控制器+实体+Model.xml 表段、前端 F15 全套均删，门禁全绿（详见 AppQuote.md 移除记录） | 功能移除 ❌ 已移除 |
| AppRule | 静态块一致，无自定义 Action | 无改动 | ✅ |
| ConfigData | Search/OnUpdate/OnDelete/Publish 一致；MVC Add 覆盖由 OnInsert 等价 | 无改动 | ✅ |
| ConfigHistory | Search 一致；Diff/Rollback 增强保留；TraceUrl 横切 | 无改动 | ✅ |
| 根 Config | **唯一缺口**：GetAll 鉴权与副作用逐行照抄 MVC | 新建 ConfigController.cs | ✅ |

### 7.3 发布部署（11 页，be-deploy）

| 单页 | MVC→WebApi 结论 | 处理 | 状态 |
|------|-----------------|------|------|
| AppBuildNode | Operate/Search 一致（同 DeployService.Compile） | 无改动 | ✅ |
| AppDeploy | Search/Valid/SyncApp/NotifyChange 逐字节一致 | 无改动 | ✅ |
| AppDeployHistory | 一致 | 无改动 | ✅ |
| AppDeployNode | Operate/BatchOperate/Search/Valid/OnInsert/OnUpdate/OnDelete 一致（同 DeployService.Control） | 无改动 | ✅ |
| AppDeployVersion | Upload 与 MVC Valid(post) 逐字段对齐（补 TraceId 显式写入）；SaveFile/OnFileSaved/UseVersion 一致 | 行为对齐 1 处 | ✅ |
| AppPipeline | CopyWebhook/Trigger/GetDeployNodes/GetDeployProject 一致 | 无改动 | ✅ |
| AppPipelineRun | Search/Reprocess 一致；Detail 带 [EntityAuthorize(Detail)]（安全收窄保留，BE-1） | 无改动 | ✅ |
| AppPipelineStep | 一致（只读） | 无改动 | ✅ |
| Attachment | 一致 | 无改动 | ✅ |
| PipelineWebhook | Webhook 匿名+HMAC 一致；GetFields 为增强保留 | 无改动 | ✅ |
| SslCertificate | 一致 | 无改动 | ✅ |

### 7.4 节点代理 + 根 Agent（17 页，be-node）

| 单页 | MVC→WebApi 结论 | 处理 | 状态 |
|------|-----------------|------|------|
| Agent下载页（根） | 安装页 HTML→目录 JSON；Probe 服务端探测 | 新建 AgentController.cs | ✅ |
| AgentDeploy | Index 默认值新增；Deploy/TestConnection 补 Bearer；文案 L.T 对齐 | 行为对齐 3 处 | ✅ |
| DomainProvider | 一致 | 无改动 | ✅ |
| DotNetPackage | 一致 | 无改动 | ✅ |
| Node | FrameworkRecommend 新增；NodeSearch/Trace/SetAlarm/ResetAlarm/Fix/RefreshDns 对照一致 | 补 1 Action | ✅ |
| NodeCommand | 一致 | 无改动 | ✅ |
| NodeData | 一致 | 无改动 | ✅ |
| NodeFramework | Install/Uninstall/GetVersionList/GetKindList 对照一致 | 无改动 | ✅ |
| NodeHistory | 一致 | 无改动 | ✅ |
| NodeLocation | 一致 | 无改动 | ✅ |
| NodeOnline | CheckUpgrade/UpgradeTo/SyncTime/Restart/Reboot/Execute 对照一致 | 无改动 | ✅ |
| NodeRule | 一致 | 无改动 | ✅ |
| NodeStat | 一致（ECharts 横切不补） | 无改动 | ✅ |
| NodeVersion | 一致 | 无改动 | ✅ |
| ProductPackage | 复核发现 SaveFile 上传副作用未同步（MVC 11-02 ff63355c 新增），已补齐同构实现并冒烟 | 复核补齐 1 处（2026-11-04） | ✅ |
| ProductRelease | 一致 | 无改动 | ✅ |

### 7.5 监控调用链 + 根 Trace（17 页，be-monitor）

| 单页 | MVC→WebApi 结论 | 处理 | 状态 |
|------|-----------------|------|------|
| 调用链详情（根） | Graph 数据接口新增；Index 前端已覆盖；Share 宿主专属不补；未登录 401 结构化 | 新建 TraceController.cs+GraphViewModel；**前端关系图视图已消费（2026-11-04 晚）** | ✅ |
| AlarmGroup | ExecuteNow 对照一致 | 无改动 | ✅ |
| AlarmHistory | 一致 | 无改动 | ✅ |
| AlarmRecord | 补字段裁剪（AckTime/AckUser/SilenceTime） | 行为对齐 | ✅ |
| AppDayStat | 补 ResolveDateRange/NeedState | 行为对齐 | ✅ |
| AppMinuteStat | 补 ResolveDateRange | 行为对齐 | ✅ |
| AppTracer | Fix/FixOldData 对照一致 | 无改动 | ✅ |
| SampleData | 一致（前端 /trace/:traceId 数据源） | 无改动 | ✅ |
| SampleData2 | 一致 | 无改动 | ✅ |
| Trace | 搜索入口一致（Areas 版） | 无改动 | ✅ |
| TraceData | Trace/Exclude 对照一致；分表查询走时间分片 | 无改动 | ✅ |
| TraceDayStat | date 兜底 ResolveDateRange | 行为对齐 | ✅ |
| TraceHourStat | 同上 | 行为对齐 | ✅ |
| TraceItem | Fix/FixDisplay 对照一致 | 无改动 | ✅ |
| TraceMinuteStat | 同上 | 行为对齐 | ✅ |
| TraceRule | 一致 | 无改动 | ✅ |

### 7.6 网关 + 数据中间件 + 平台（16 页，be-platform2）

| 单页 | MVC→WebApi 结论 | 处理 | 状态 |
|------|-----------------|------|------|
| GatewayCert | 一致（逐字节） | 无改动 | ✅ |
| GatewayCluster | 一致（逐字节） | 无改动 | ✅ |
| GatewayNode | 一致（逐字节） | 无改动 | ✅ |
| GatewayRoute | 一致（除 MVC 侧 UTF-8 BOM 外逐字节，内容 0 差异） | 无改动 | ✅ |
| MySqlData | 一致（逐字节） | 无改动 | ✅ |
| MySqlNode | Refresh 存在且一致 | 无改动 | ✅ |
| RedisData | 一致（只读基类适配；ECharts/PageSetting 横切不补） | 无改动 | ✅ |
| RedisMessageQueue | 一致；TraceUrl 横切不补 | 无改动 | ✅ |
| RedisNode | 一致（HttpUtility→WebUtility 等价改写；NodeSearch [LovList] 增强保留） | 无改动 | ✅ |
| GalaxyProject | 一致；_Project_Nav 横切不补；列表编辑已有 | 无改动 | ✅ |
| McpAudit | 一致；TraceUrl 横切不补 | 无改动 | ✅ |
| McpServer | 一致 | 无改动 | ✅ |
| McpToken | Reset 显式路由防 Detail/{id} 捕获（等价） | 无改动 | ✅ |
| McpTokenResource | OnInsert 强制 IsAll=false 安全收窄保留 | 无改动（有意） | ✅ |
| ProjectUser | Search/EnsureLink 为 PLT-2 已对齐状态 | 无改动 | ✅ |
| StarServer | 逐字节一致（除 BOM）；Config 全量覆盖语义未动（前端依赖） | 无改动 | ✅ |

## 8. 维护约定

- 后续新增/修改 WebApi 控制器时：同步更新对应单页 §7 与本表状态列；缺口回补走同一套「单页文档→差距矩阵→实现→验证」流程。
- 本表由 lead 维护；各单页 §7 由处理成员回写。