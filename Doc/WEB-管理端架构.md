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

## 3. 关键技术选择

| 决策 | 选择 | 说明 |
|---|---|---|
| 前端框架 | Vue 3 + TypeScript + Vite | 与 `Stardust.Web.Vue` 现状一致；组件测试用 Playwright CT |
| 样式体系 | 设计令牌 `--sd-*` + Tailwind | 明暗双主题，令牌定义在 `Stardust.Web.Vue/src/design-system/tokens.css` |
| 构建产物托管 | 由 `Stardust.WebApi` 静态托管 | 只部署一个后端即可同时提供 API 与控制台 |
| 鉴权 | 复用 Cube 登录与 JWT | Vue 版不另建用户体系 |
| 数据隔离 | 沿用项目级 `ProjectUser` 过滤 | 与 MVC 版一致，接口层强制 |
| 双形态并存期 | Vue 优先落新能力，MVC 只保持可用 | 避免两边同时重构同一功能 |

## 4. 后端接口分层

```
Stardust.Web (MVC)          ←── 区域控制器（业务真源）
      │
      ├─ Views/*.cshtml     ←── 魔方视图
      │
      └─ Areas/*/Controllers ←── 同一批控制器
                    │
                    ▼
            Stardust.WebApi  ←── 复用控制器逻辑，只出 JSON
                    │
                    ▼
            Stardust.Web.Vue ←── 调用 JSON 接口
```

`Stardust.WebApi` 不复制业务逻辑，而是引用 `Stardust.Web` 的控制器与 Startup，把结果序列化为 JSON。新增业务逻辑只需要改一处。

## 5. 迁移与验收

| 阶段 | 验收标准 |
|---|---|
| Vue 追平 | [WebApi 对齐状态总表](MVC功能真源/WebApi对齐状态总表.md) 全部转为"已对齐" |
| 看板迁移 | DSH-1~DSH-10 的能力在 Vue 版可用，并成为默认首页 |
| 收敛 | MVC 转为只读或下线，维护成本回到一套 |

## 6. 未决问题

- 魔方 MVC 最终是"只读保留"还是"完全下线"，取决于外部是否还有直接依赖 Razor 页面的使用方
- Vue 版是否需要独立部署（不走 WebApi 托管），取决于是否有反向代理/多后端场景
