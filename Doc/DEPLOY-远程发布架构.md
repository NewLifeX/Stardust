# PUB 远程发布 - 架构设计

> 所属子系统：**DEPLOY 发布中心**（原 PUB）  
> **版本**：v3.8 | **更新时间**：2026-07-29 | **文档状态**：最新  
> 对应模块：DEPLOY 发布中心  
> 数据模型定义：[`Stardust.Data/Deployment/Model.xml`](../Stardust.Data/Deployment/Model.xml)  

---

## 一、概述

星尘发布系统是分布式应用部署管理平台，采用**集中控制、分布式执行**架构。用户在管理控制台配置部署集、上传版本、关联节点，点击发布后 StarAgent 在目标节点上执行下载、解压、启停和守护。

### 核心特性

| 特性 | 说明 |
|------|------|
| 多版本管理 | 支持多平台（OS/Arch/TFM）自动匹配，一键回滚 |
| 分布式部署 | 单应用多节点部署，滚动发布 |
| 四种部署模式 | Standard / Shadow / Hosted / Task |
| 进程守护 | 崩溃自动重启，内存超限重启，文件变化重启 |
| SSL 证书管理 | 按域名自动匹配，支持多格式；证书独立关联节点并下发到 `/root/certs`，不随应用包携带 |
| CI/CD 流水线 | Webhook 触发 → 编译 → 打包 → 上传 → 部署 |

### 设计原则

1. **简洁性** — 字段和关联最小化，操作路径最短
2. **自动化** — 证书自动匹配、版本自动选择、流水线自动触发
3. **灵活性** — 节点级配置可覆盖部署集配置
4. **可靠性** — 进程守护、内存限制、文件监控、回滚机制

---

## 二、系统拓扑

```
┌──────────────────────────────────────────────────────────────┐
│                Stardust.Web（管理控制台）                      │
│  AppDeploy │ AppDeployNode │ AppDeployVersion │ Pipeline      │
└──────────────────────────┬───────────────────────────────────┘
                           │ HTTP API (6600)
┌──────────────────────────┴───────────────────────────────────┐
│                Stardust.Server（服务端）                       │
│                                                               │
│  ┌─ 接口层 ──────────────────────────────────────────────┐   │
│  │  DeployController  │  NodeController  │  WebSocket     │   │
│  └───────────────────────────────────────────────────────┘   │
│  ┌─ 服务层 ──────────────────────────────────────────────┐   │
│  │  DeployService（版本匹配/证书匹配/指令下发）           │   │
│  │  NodeService（节点管理/心跳监控）                      │   │
│  │  CertRenewJob（证书自动续期）                          │   │
│  └───────────────────────────────────────────────────────┘   │
│  ┌─ 数据层 ──────────────────────────────────────────────┐   │
│  │  10 张表，全部定义在 Model.xml 中                       │   │
│  │  核心：AppDeploy / AppDeployNode / AppDeployVersion     │   │
│  └───────────────────────────────────────────────────────┘   │
└──────────────────────────┬───────────────────────────────────┘
                           │ HTTP + WebSocket
        ┌──────────────────┼──────────────────┐
        ▼                  ▼                  ▼
   ┌─────────┐       ┌─────────┐       ┌─────────┐
   │StarAgent│       │StarAgent│       │StarAgent│
   │ Node A  │       │ Node B  │       │ Node C  │
   │x64/net8 │       │ARM/net10│       │x64/net10│
   └────┬────┘       └────┬────┘       └────┬────┘
        │                  │                  │
   ┌────┴────┐       ┌────┴────┐       ┌────┴────┐
   │ MyApp   │       │ MyApp   │       │ MyApp   │
   │ (SDK)   │       │ (SDK)   │       │ (SDK)   │
   └─────────┘       └─────────┘       └─────────┘
```

### 工程映射

| 工程 | 角色 |
|------|------|
| `Stardust.Data` | 数据层，Model.xml 统一定义表结构 |
| `Stardust.Server` | 服务端 API，版本匹配、证书匹配、指令下发 |
| `Stardust.Web` | Cube 管理界面，CRUD 控制器 + 视图 |
| `Stardust`（核心库） | `ServiceManager` + 部署策略 + `DeployInfo` 模型 |
| `StarAgent` | Windows 服务 / Linux systemd，执行部署 |
| `DeployAgent` | 编译节点，拉代码 → 编译 → 打包 → 上传 |

---

## 三、核心概念

### 3.1 实体关系

```
AppDeploy（部署集）           SslCertificate（证书）
  ├── AppDeployNode（1:N）       ├── SslCertificateNode（1:N）→ Node（目标机器）
  │     └── Node（目标机器）      └── 通过 Domain 匹配 AppDeploy.Urls
  ├── AppDeployVersion（1:N）  AppPipeline（流水线）
  │     └── Attachment（zip包）   ├── AppPipelineRun（1:N）
  ├── AppDeployHistory（1:N）     │     └── AppPipelineStep（1:N）
  └── AppBuildNode（1:N）         └── BuildNode → DeployNodes
        └── Node（编译机器）
```

> 表结构定义见 [`Model.xml`](../Stardust.Data/Deployment/Model.xml)，执行 `xcode` 命令生成实体类。

### 3.2 部署集（AppDeploy）

应用的可部署单元。一个应用可有多个部署集（如 arm 版和 x64 版），每个部署集关联一组节点和多个版本。

核心配置：启动文件名、参数、工作目录、环境变量、最大内存、部署模式。

### 3.3 部署版本（AppDeployVersion）

每个部署集可上传多个版本（zip 包）。版本标注 OS / Arch / TargetFramework，服务端根据目标节点平台自动选择最佳匹配版本。

### 3.4 部署节点（AppDeployNode）

部署集与目标机器的关联。节点级可覆盖部署集的启动配置（FileName / Arguments / WorkingDirectory 等）。`Delay` 字段支持滚动发布。

### 3.5 SSL 证书（SslCertificate）

按域名管理证书。部署时通过 `AppDeploy.Urls` 自动提取域名，匹配有效期内的证书，根据节点 OS 选择 Pfx（Windows）或 Pem（Linux）格式。

证书下发与应用发布解耦：`SslCertificateNode` 记录证书与节点的关联，控制台点「下发」后向节点发送 `cert/sync`，节点拉到 `/root/certs`（即代理目录的 `../certs`）并重载 Nginx。详见 [PUB-24-证书下发](DEPLOY-24-证书下发.md)。

### 3.6 流水线（AppPipeline）

CI/CD 自动化：Webhook 触发 → 编译节点拉代码编译打包 → 上传版本 → 自动发布到目标节点。

### 3.7 应用包（复用 AppDeploy）

企业内部的软件包目录，直接复用发布中心的部署集与部署版本（PUB-25）：

- 一个包 = 一个应用部署集，包名 = `项目名/应用名`；多应用拆成多个部署集。
- 包版本 = `AppDeployVersion`，同一版本可为不同 OS/Arch/TargetFramework 上传多份。
- zip 根目录的 `star.json` 可选；没有清单时由服务端按部署集运行参数合成。
- 节点用 `star` 命令（StarAgent 的别名）从本机代理连接的服务端拉取、安装、启停，与控制台推送共用同一份版本元数据。

详见 [PUB-25-应用包管理](DEPLOY-25-应用包管理.md)。

---

## 四、部署模式

| 模式 | 值 | 行为 | 适用场景 |
|------|-----|------|---------|
| **Standard** | 10 | 解压到工作目录，直接运行 | 大多数应用（推荐） |
| **Shadow** | 11 | 解压到影子目录，配置保留在工作目录 | 热更新、频繁发布 |
| **Hosted** | 12 | 仅解压，不启动进程 | IIS / Nginx 托管 |
| **Task** | 13 | 运行一次后完成，不守护 | 脚本、数据库迁移 |

**兼容性**：旧版模式值 0-4 被新版客户端自动映射为 10-13，新旧客户端共存平滑过渡。

**包内目录**：zip 内的子目录（如 `zh-Hans` 卫星程序集、`wwwroot`、`Locales`）原样解压到目标目录，不做顶层平铺或按扩展名过滤；打包侧的 `PackageFilters` 只按文件名通配匹配，匹配到的子目录文件同样保留相对路径。

策略实现：
- `StandardDeployStrategy` / `ShadowDeployStrategy` / `HostedStrategy` / `TaskStrategy`
- 统一接口 `IDeployStrategy`，`ServiceController` 通过工厂创建

---

## 五、版本匹配机制

`AppDeploy.GetDeployVersion()` 根据节点平台从版本列表中筛选：

```
1. 取 Enable=true 的版本，按 ID 倒序（最新优先）
2. 依次匹配：OS → Arch → TargetFramework
3. OS/Arch=0 或 TFM 为空表示通用，匹配所有节点
4. TFM 向上兼容：net8.0 可运行在 net9.0/net10.0/net11.0 节点
```

单版本与多版本都按上述规则匹配；节点缺少目标运行时时，Agent 拉取不会拿到该版本。上传版本和「使用版本」不校验节点，允许先切版本再配置节点；真正下发节点前（逐节点发布、批量发布、自动发布与流水线部署）校验，不兼容节点不下发并在部署历史记录原因。

**回滚**：代理本地保留上次稳定运行满 10 分钟的 zip 包（`{BackupPath}/{服务名}/` 下的原始 zip + `deploy.json`）；新版本连续 10 次拉起失败时自动回滚一次并上报 `warn` 事件。回滚后的旧包仍失败则停止拉起并上报 `error`。失败版本不做落盘隔离，服务端再次下发仍会下载；但同一失败版本重复下发不会清零失败计数，避免新旧包都失败后一直重试，换版本后自动恢复尝试。平台侧仍保留「禁用问题版本 → 重新发布」的集群级回滚能力，两者互补。

---

## 六、发布流程

```
用户在 AppDeployNode 列表点击"发布"
    │
    ▼
Web DeployService.Control("install")
    ├── 设置 deployNode.Enable = true
    └── SendNodeCommandAsync("deploy/install", {Id, DeployName, AppName})
        │
        ▼  WebSocket 实时推送，HTTP 轮询兜底
        │
StarAgent.ServiceManager.OnInstall()
    ├── PullService() → GET /node/getDeploy → 获取 DeployInfo
    │     └── Server DeployService.BuildDeployInfo()
    │           ├── GetDeployVersion() 平台匹配
    │           ├── 查找 SSL 证书（Domain 匹配）
    │           └── 构建 DeployInfo {Url, Hash, Service, ...}
    │
    ├── Download(info, svc) → 下载 zip → MD5 校验 → 覆盖原文件
    ├── ServiceController.Start()
    │     └── IDeployStrategy.Extract() → 解压到工作目录/影子目录
    │     └── IDeployStrategy.Execute() → 启动进程
    │
    └── 守护：ServiceManager.DoWork() 定时（30s）
          ├── 进程存活检查
          ├── 内存超限检查
          ├── 文件变化检查（ReloadOnChange）
          └── 上报心跳
```

---

## 七、客户端架构（StarAgent）

### 组件关系

```
ServiceManager（总管）
  ├── 注册指令："deploy/install" "deploy/start" "deploy/stop" ...
  ├── 定时器 DoWork()：健康检查 + 配置拉取
  └── 管理多个 ServiceController（每个应用一个）
        │
        └── ServiceController
              ├── IDeployStrategy（解压 + 启动）
              ├── 进程监控（存活/内存/文件变化）
              └── 事件上报（EventProvider）
```

### 指令处理

| 指令 | 处理 |
|------|------|
| `deploy/install` | PullService → Download → Strategy.Extract → Strategy.Execute |
| `deploy/start` | 设置 Enable=true → 启动进程 |
| `deploy/stop` | 终止进程 |
| `deploy/restart` | Stop + Start |
| `deploy/uninstall` | 终止进程 → 设置 Enable=false |
| `deploy/compile` | 仅编译节点：拉代码 → 编译 → 打包 → 上传 |

---

## 八、关键设计决策

| 决策 | 选择 | 理由 |
|------|------|------|
| 版本匹配 | OS → Arch → TFM 逐层筛选 | 一个版本包只为一个平台编译，精确匹配确保兼容 |
| 发布前运行时校验 | 逐节点发布、自动发布与流水线在下发前校验节点运行时和平台；使用版本不限制 | 避免把目标框架不兼容的包推给节点，同时允许先切版本后添加节点 |
| MultiVersion | 开关控制，开启后自动选最新匹配版本 | 新应用默认开启，老应用保持单版本行为 |
| 节点级配置覆盖 | AppDeployNode 可覆盖 FileName/Arguments 等 | 同一应用不同节点可能需要不同参数 |
| 部署模式兼容 | 旧版 0-4 映射为新版 10-13 | 平滑升级，无需同时升级所有 Agent |
| 启动失败回滚 | 代理本地保留上次稳定包，连续 10 次失败自动回滚一次 | 断网也能恢复；只回退到验证过的包，避免回滚到中间坏版本 |
| 证书格式选择 | Windows → Pfx，Linux → Pem | 自动适配，减少人工配置 |
| 证书下发 | 独立「证书节点」关联 + `cert/sync`，不混入应用包 | 避免"主包/资源包"两套概念；续期只需重新下发证书 |
| 应用包归属 | 并入发布中心，复用 AppDeploy/AppDeployVersion | 一个包一个应用，与应用管理一一对应；避免两套应用目录和版本数据漂移 |
| Nginx 证书路径 | 配置写 `{CertDir}`/`{CertName}` 占位符，节点发布时解析 | 服务端不知道节点证书绝对路径，节点才知道 |
| 数据清理 | Truncate / Delete 双模式 | 灵活适配不同数据库权限 |
| 通信双通道 | HTTP 心跳 + WebSocket 指令 | 实时性 + 可靠性 |
| 流水线状态 | Pending → Building → UploadSucceeded → Deploying → Success/Failed | 细粒度追踪，快速定位失败环节 |
| 流水线触发 | 统一入队 + 同流水线串行 + 提交级构建 | 避免并发构建互相破坏、避免编译“分支最新”而非触发提交 |
| 产物归属 | 按提交号 + 构建开始时间匹配版本 | 并发/手工上传时不会误部署其它版本的包 |

---

## 九、最佳实践

| 场景 | 建议 |
|------|------|
| 版本命名 | `{主}.{次}.{年}.{月日}`，如 `1.0.2025.0701` |
| 部署模式 | 绝大多数应用用 Standard；频繁更新用 Shadow |
| 滚动发布 | 给不同节点设置不同的 Delay（0/60/120 秒） |
| 回滚 | 代理本地自动回滚（上次稳定包，连续 10 次失败触发一次）；平台侧禁用问题版本 → 重新发布作为兜底 |
| 灰度发布 | 先发布少数节点观察，确认后全量 |

---

## 十、故障排查

| 现象 | 可能原因 | 排查 |
|------|----------|------|
| 发布后节点未更新 | WebSocket 断开 | 检查 LastActive、StarAgent 日志 |
| 进程启动失败 | 文件权限 / 依赖缺失 | 检查 StarAgent 日志，手动运行 |
| 证书未匹配 | Domain 不一致 / 证书过期 | 检查 Urls 和证书有效期 |
| 版本选错 | OS/Arch/TFM 设置不正确 | 检查版本平台字段 |

### 日志位置

| 组件 | 路径 |
|------|------|
| Web / Server | `Logs/*.log` |
| StarAgent | `Logs/staragent.log` |
| 应用 | `<工作目录>/logs/*.log` |

---

## 十一、接口速查

### 11.1 服务端 API（StarServer 6600）

| 端点 | 方法 | 用途 |
|---|---|---|
| `/deploy/GetDeploy` | POST | StarAgent 拉取该节点应部署的应用清单 |
| `/deploy/Download` | GET | 下载应用包（返回文件流或重定向到 `/files`） |
| `/deploy/Upload` | POST | DeployAgent 上传编译产物 |
| `/deploy/Pull` | POST | DeployAgent 拉取待编译任务 |
| `/deploy/Report` | POST | 上报编译/部署结果 |

### 11.2 控制台接口（Web / WebApi）

| 区域 | 主要控制器 | 用途 |
|---|---|---|
| 部署 | `AppDeployController` | 部署集管理 |
| 部署 | `AppDeployNodeController` | 部署集与节点的关联 |
| 部署 | `AppDeployVersionController` | 版本上传与平台匹配 |
| 部署 | `AppDeployHistoryController` | 部署历史 |
| 流水线 | `AppPipelineController` | 流水线定义 |
| 流水线 | `AppPipelineRunController` | 运行记录与取消 |
| 流水线 | `AppPipelineStepController` | 步骤配置 |
| 流水线 | `PipelineWebhookController` | 接收 Git 推送 |
| 编译节点 | `AppBuildNodeController` | 编译节点管理 |
| 产物 | `AttachmentController` | 附件上传与分发 |
| 证书 | `SslCertificateController` / `SslCertificateNodeController` | 证书管理与下发 |
| 产品 | `ProductReleaseController` / `ProductPackageController` | 产品版本与发布包 |
| 部署代理 | `AgentDeployController` | 远程部署 StarAgent |

### 11.3 应用包结构

```
myapp.zip
├─ star.json            （可选）
│    {
│      "name": "MyApp",
│      "version": "1.0.2025.0701",
│      "entry": "MyApp.dll",
│      "args": "--urls http://*:5001",
│      "env": { "ASPNETCORE_ENVIRONMENT": "Production" }
│    }
├─ MyApp.dll
├─ MyApp.dll.config
├─ appsettings.json
└─ ...（应用全部依赖）
```

**没有 `star.json` 时**：平台按约定推断入口（`.exe` 或同名 `.dll`），启动参数取默认值。详见 [DEPLOY-19-应用包规范](DEPLOY-19-应用包规范.md)。

---

## 十二、配置项速查

### 12.1 部署代理（DeployAgent）

| 配置 | 说明 | 注意 |
|---|---|---|
| `Server` | StarServer 地址 | 必须可达 |
| `Secret` | 部署代理凭据 | 与 StarServer 登记的密钥一致 |
| `BuildPath` | 编译工作目录 | 需要足够磁盘空间 |
| `UploadPath` | 产物上传目录 | 与 StarServer 共享时同一路径 |

### 12.2 StarServer 侧

| 配置 | 说明 | 注意 |
|---|---|---|
| `UploadPath` | 应用包与附件存储路径 | 多实例共享时必须一致，靠 `.lock` 互斥 |
| `FileLockTimeout` | 文件锁超时（默认 30 秒） | 太小会误判失败 |
| `AutoDeploy` | 流水线成功后是否自动部署 | 未勾选节点时不下发 |
| `DeployTimeout` | 部署超时 | 超时后按失败处理 |

### 12.3 应用部署配置（部署集字段）

| 字段 | 说明 |
|---|---|
| `Mode` | Standard / Shadow / Hosted / Task |
| `Urls` | 应用监听地址（影响证书匹配） |
| `Entry` | 启动入口 |
| `Args` | 启动参数 |
| `Delay` | 滚动发布的启动延迟（秒） |
| `Workshop` / `WorkDir` | 工作目录 |
| `EnableAutoStart` | 是否随 Agent 启动 |
| `MaxMemory` | 内存上限（超出触发重启） |

---

## 十三、相关文档

| 想知道什么 | 看这份 |
|---|---|
| 应用包格式规范 | [DEPLOY-19-应用包规范](DEPLOY-19-应用包规范.md) |
| 部署代理说明 | [DEPLOY-20-部署代理](DEPLOY-20-部署代理.md) |
| 分布式文件存储 | [DEPLOY-21-分布式文件存储](DEPLOY-21-分布式文件存储.md) |
| 流水线流程 | [DEPLOY-23-流水线部署流程](DEPLOY-23-流水线部署流程.md) |
| 证书下发 | [DEPLOY-24-证书下发](DEPLOY-24-证书下发.md) |
| 应用包管理 | [DEPLOY-25-应用包管理](DEPLOY-25-应用包管理.md) |
| 节点侧执行 | [StarAgent 架构](NODE-StarAgent架构.md) |
| 功能状态 | [功能清单](功能清单.md) §DEPLOY |
