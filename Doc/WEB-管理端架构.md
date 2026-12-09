# WEB 管理端与界面体系架构

> 所属子系统：**WEB 管理端**（原 WEB）  
> 版本：v1.0 | 日期：2026-12-09  
> 对应模块：WEB 管理端与界面体系  
> 相关文档：[需求文档](需求文档.md) §3.3 | [功能清单](功能清单.md) §WEB | [Dashboard 设计稿](Dashboard/README.md) | [MVC 功能真源](MVC功能真源/README.md)  

---

## 1. 为什么有两条路线

星尘的管理界面最初完全基于 NewLife.Cube：每个实体生成一套控制器、列表页与增删改查页。功能齐全、开发速度快，但带来了三个体验问题：

| 问题 | 具体表现 |
|---|---|
| 操作路径长 | 想看完一个应用的在线、配置、发布、监控，需要在 4 个区域之间来回跳转 |
| 信息碎片化 | 同一个应用的指标分散在列表页，看不到"一屏结论" |
| 跳转多 | 列表 → 详情 → 关联列表 → 关联详情，三四层点击才能定位问题 |

因此 V4 明确了两条并存的路线，并给出收敛目标。

## 2. 三阶段演进

```
阶段一（存量）            阶段二（初步尝试）              阶段三（目标）
┌──────────────┐      ┌──────────────────────┐      ┌────────────────────────┐
│ Stardust.Web │ ───▶ │ /Dashboard/*         │ ───▶ │ Stardust.WebApi        │
│ Cube MVC     │      │ 四层看板 + 大屏       │      │ 纯 JSON 后端            │
│ 列表页 CRUD   │      │ 卡片下钻              │      │ Stardust.Web.Vue       │
└──────────────┘      └──────────────────────┘      │ 看板为核心的控制台        │
                                                      └────────────────────────┘
   功能真源              验证交互假设                    吸收验证结论
```

### 2.1 阶段一：Cube MVC（存量）

- 工程：`Stardust.Web`
- 区域：Configs / Deployment / Gateway / Monitors / MySql / Nodes / Platform / Redis / Registry（9 个 Area）
- 定位：**功能真源**。所有业务能力在这里先落地，Vue 版按此追平。逐页行为见 [MVC 功能真源](MVC功能真源/README.md)
- 不新增前端体验优化，只保持可用

### 2.2 阶段二：看板中心（初步尝试）

- 路由：`/Dashboard/System`、`/Dashboard/Project/{id}`、`/Dashboard/App/{id}`、`/Dashboard/Node/{id}`、`/Dashboard/Wallboard`
- 设计稿：[Dashboard](Dashboard/README.md)
- 核心假设：**以看板为入口、逐层下钻**比列表页更快定位问题
- 已验证的能力见[需求文档](需求文档.md) §3.17 DSH-1~DSH-10

### 2.3 阶段三：前后端分离版控制台（目标）

- `Stardust.WebApi`：复用 Web 区域控制器逻辑，只出 JSON（Swagger 可查）
- `Stardust.Web.Vue`：Vite + Vue 3 + TypeScript，按业务域组织页面

```
Stardust.Web.Vue/apps/stardust/src/views/
├─ Agent/        Agent 下载与远程部署
├─ Configs/      配置中心
├─ Console/      控制台（追踪详情等）
├─ Deployment/   发布与流水线
├─ Monitors/     监控与告警
├─ Nodes/        节点管理
├─ Platform/     项目管理与设置
├─ Redis/        Redis/MySQL 中间件
├─ Registry/     应用注册与在线
├─ Stardust/     星尘自身接入
└─ Trace/        调用链
```

## 3. 工程结构

### 3.1 三个工程的关系

```
┌──────────────────────────────────────────────────────────────┐
│                    Stardust.Web（MVC 存量）                   │
│  Areas/{Configs,Deployment,Gateway,Monitors,MySql,Nodes,      │
│         Platform,Redis,Registry}                             │
│  ├─ *Area.cs            区域注册 + DisplayName + 菜单         │
│  ├─ Controllers/*.cs    业务控制器（**功能真源**）             │
│  ├─ Models/             视图模型                             │
│  └─ Views/              Razor 视图                           │
└───────────────────────────┬──────────────────────────────────┘
                            │ 引用
        ┌───────────────────┴───────────────────┐
        ▼                                       ▼
┌───────────────────────────┐   ┌───────────────────────────────┐
│   Stardust.WebApi         │   │   Stardust.Web.Vue            │
│   （纯 JSON 后端）          │   │   （前端，调用 WebApi）        │
│                           │   │                               │
│ • Areas/ 73 个控制器       │   │ • Vite + Vue 3 + TS           │
│   复用 MVC 控制器逻辑      │   │ • apps/stardust/src/views/    │
│ • 顶部 AgentController      │   │   Agent Configs Console        │
│   ConfigController          │   │   Deployment Monitors Nodes    │
│ • 静态托管 Vue 构建产物     │   │   Platform Redis Registry      │
│ • Swagger                   │   │   Stardust Trace               │
└───────────────────────────┘   └───────────────────────────────┘
```

**关键点**：`Stardust.WebApi` 不复制业务逻辑。它引用 `Stardust.Web` 的控制器与 Startup，只改变输出格式（`View` → `Json`）。因此修一个业务 bug 在两个形态同时生效。

### 3.2 路由约定

| 层 | 路由形式 | 例子 |
|---|---|---|
| MVC | `/{Area}/{Controller}/{Action}` | `/Nodes/Node/Edit?id=1` |
| WebApi | 同上，特性路由优先 | `/Nodes/Node/Edit?id=1` 返回 JSON |
| Vue | 前端路由，`/` 重定向到控制台首页 | `/Deployment/AppPipelineRun/:id` |

Vue 侧路由有一个约束：**框架 `core/routes/index.ts` 在 `createRouter` 阶段就注册了部分静态路由**，而 vue-router 对同形态 path 是"先注册者胜"。因此业务路由表必须在 `app.use(router)` 之前落盘，且框架侧遇到同名同形态 path 时自动让位。

### 3.3 状态管理

`Stardust.Web.Vue/src/stores/` 只放三样东西：

| 文件 | 职责 |
|---|---|
| `stardustContext.ts` | 全局上下文：当前项目、当前应用、权限范围 |
| `contextParams.logic.ts` | 上下文参数的纯逻辑（可单测） |
| `contextParams.logic.test.ts` | 上述逻辑的单元测试 |

**不引入 Pinia/Vuex**：页面级状态放在组件内，跨页共享的只有"我在哪个项目/应用下"，一个响应式对象足够。引入状态库会让"数据从哪来"变模糊。

## 4. 关键技术选择

| 决策 | 选择 | 说明 |
|---|---|---|
| 前端框架 | Vue 3 + TypeScript + Vite | 组件测试用 Playwright CT，E2E 用 Playwright |
| 样式体系 | 设计令牌 `--sd-*` + Tailwind | 明暗双主题，令牌在 `Stardust.Web.Vue/src/design-system/tokens.css` |
| 构建产物托管 | 由 `Stardust.WebApi` 静态托管 | 只部署一个后端即可同时提供 API 与控制台 |
| 鉴权 | 复用 Cube 登录与 JWT | Vue 版不另建用户体系 |
| 数据隔离 | 沿用项目级 `ProjectUser` 过滤 | 与 MVC 版一致，接口层强制 |
| 状态管理 | 不引入状态库 | 跨页状态只有当前项目/应用上下文 |
| 双形态并存期 | Vue 优先落新能力，MVC 只保持可用 | 避免两边同时重构同一功能 |

## 5. 构建与分发

```
build:all
   ├─ 1. Vue 构建（vite build）→ dist/
   ├─ 2. 产物拷贝到 Stardust.WebApi/wwwroot/
   └─ 3. 后端按常规发布（dotnet publish）
```

只部署 `Stardust.WebApi` 一个进程，它就同时提供：

- `/api/**` 与特性路由的 JSON 接口；
- `/` 与前端路由的静态文件（SPA fallback 到 `index.html`）；
- Swagger 文档。

**为什么放在 WebApi 而不是单独部署**：星尘是内网平台，单进程部署能显著降低运维复杂度；确有反向代理或多后端需求时，Vue 产物也可以独立托管。

## 6. 迁移与验收

| 阶段 | 验收标准 |
|---|---|
| Vue 追平 | [WebApi 对齐状态总表](MVC功能真源/WebApi对齐状态总表.md) 全部转为"已对齐" |
| 看板迁移 | 看板四层视角 + 大屏在 Vue 版可用，并成为默认首页 |
| 收敛 | MVC 转为只读或下线，维护成本回到一套 |

## 7. 测试策略

| 层次 | 工具 | 覆盖 |
|---|---|---|
| 纯逻辑 | Vitest | `*.logic.test.ts`，如上下文参数计算、流水线单元格 |
| 组件 | Playwright CT | 单个组件渲染与交互 |
| 端到端 | Playwright（`Stardust.E2ETests`） | 页面加载、列表、增删改、空态、权限拦截 |

后端侧：`Stardust.WebApiTests` 覆盖各区域控制器的字段列表与接口返回，与 MVC 侧共用同一批控制器，因此测试覆盖对两形态同时有效。

## 8. 关键路由一览

### 8.1 MVC 区域与实例路径

| 区域 | 显示名 | 典型路径 | 对应子系统 |
|---|---|---|---|
| `Nodes` | 节点管理 | `/Nodes/Node`、`/Nodes/NodeOnline` | NODE |
| `Registry` | 应用中心 | `/Registry/App`、`/Registry/AppOnline`、`/Registry/AppService` | APP |
| `Configs` | 配置中心 | `/Configs/AppConfig`、`/Configs/ConfigData` | CONFIG |
| `Monitors` | 监控中心 | `/Monitors/TraceData`、`/Monitors/AlarmRecord` | MONITOR |
| `Deployment` | 发布中心 | `/Deployment/AppDeploy`、`/Deployment/AppPipeline` | DEPLOY |
| `Gateway` | 网关管理 | `/Gateway/GatewayRoute`、`/Gateway/GatewayCert` | GATEWAY |
| `Platform` | 平台管理 | `/Platform/GalaxyProject`、`/Platform/ProjectUser` | PLT |
| `MySql` | MySQL 监控 | `/MySql/MySqlNode` | MONITOR |
| `Redis` | Redis 管理 | `/Redis/RedisNode`、`/Redis/RedisData` | MONITOR |

### 8.2 看板路由

| 路由 | 视角 | 关键内容 |
|---|---|---|
| `/Dashboard/System` | 系统 | 全局吞吐与质量、项目健康矩阵、Top 应用、实时事件 |
| `/Dashboard/Project/{id}` | 项目 | 应用矩阵、节点资源、项目→应用→节点拓扑 |
| `/Dashboard/App/{id}` | 应用 | 在线状态、QPS/耗时/错误趋势、端点 Top、依赖 |
| `/Dashboard/Node/{id}` | 节点 | 资源时序、健康雷达、网络质量、进程守护 |
| `/Dashboard/Wallboard` | 大屏 | 16:9 全屏，四视角轮播，空格暂停 |

### 8.3 Vue 侧路由

Vue 版复用同样的业务路径（`/Nodes/Node`、`/Registry/App` 等），因此从 MVC 切到 Vue 时用户书签不需要改。新增的少数页面走独立命名路由（如 `/stardust/apps/:id`、`/Deployment/AppPipelineRun/:id`）。

---

## 9. 权限与数据隔离

### 9.1 三层过滤

```
请求
 │
 ├─ 1. 认证：Cookie / JWT → 当前用户
 │
 ├─ 2. 菜单与动作权限：Cube 角色 → 能否看到这个菜单 / 执行这个 Action
 │
 └─ 3. 数据范围：ProjectUser → 能看到哪些项目的哪些数据
      │
      └─ 无项目上下文（服务端数据面、后台任务）→ 自动放行
```

| 层 | 实现 | 说明 |
|---|---|---|
| 认证 | Cube 登录 + JWT | Vue 版复用同一套，不另建用户体系 |
| 动作权限 | `EntityController<T>` 五个标准 Action 自动绑定权限位 | Detail / Insert / Update / Delete / Export |
| 数据范围 | `ProjectScopeMiddleware` + `ProjectScopedEntityController` | 见下 |

### 9.2 项目级数据隔离

以「项目」为隔离单元（不做 SaaS 租户层）：

| 环节 | 行为 |
|---|---|
| 中间件 | `ProjectScopeMiddleware` 在 `UseCube` 之前设置请求级作用域 |
| 列表查询 | `SearchData` 注入项目条件（`ProjectScopeWhereBuilder` 写入 `PageParameter.State`） |
| 单条查询 | `FindData` 校验该条是否在可见项目内 |
| 写入 | `Valid` 校验并补全项目编号 |
| 缓存查找 | 统一经 `ProjectScopeRules.FilterVisible` |
| 全局资源 | 产品包、规则、证书、附件等显式白名单，不受项目过滤 |

**为什么不在数据层做隔离**：数据层实体方法与 XCode 查询管道若做项目过滤，服务端数据面（如 Agent 上报、统计任务）会被误拦。隔离放在 HTTP 层，边界清晰。

**为什么不用 Cube 的 `CreateWhere`**：`WhereBuilder.Eval` 对 `ITenantScope` 实体强制要求租户上下文，未启用多租户时会把正常单条读取误判为非法访问。

### 9.3 两类特殊访问

| 场景 | 做法 |
|---|---|
| 调用链分享链接 | HMAC 签名令牌，默认 24 小时，只绑定单个 traceId 且只读；无状态令牌不支持单条撤销，轮换密钥即全部失效 |
| 看板无授权 | 整页空态 + 申请入口，而不是留一张空图表让人以为是没数据 |

---

## 10. 未决问题

- 魔方 MVC 最终是"只读保留"还是"完全下线"，取决于外部是否还有直接依赖 Razor 页面的使用方
- Vue 版是否需要独立部署（不走 WebApi 托管），取决于是否有反向代理/多后端场景
- 看板能力全部迁入 Vue 后，`/Dashboard/*` 的路由是保留兼容还是直接重定向
