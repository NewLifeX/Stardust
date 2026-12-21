<!-- generated from README.md by sync-readme-package.ps1; do not edit -->

# NewLife.Stardust - Stardust Distributed Platform

![GitHub top language](https://img.shields.io/github/languages/top/newlifex/stardust?logo=github)
![GitHub License](https://img.shields.io/github/license/NewLifeX/Stardust?logo=github)
![NuGet Downloads](https://img.shields.io/nuget/dt/NewLife.Stardust?logo=nuget)
![NuGet](https://img.shields.io/nuget/v/NewLife.Stardust?logo=nuget)
![NuGet prerelease](https://img.shields.io/nuget/vpre/NewLife.Stardust?label=dev%20nuget&logo=nuget)
[![test](https://github.com/NewLifeX/Stardust/actions/workflows/test.yml/badge.svg?branch=master)](https://github.com/NewLifeX/Stardust/actions/workflows/test.yml)
[![locales](https://img.shields.io/badge/locales-31-2ea44f?logo=dotnet)](https://github.com/NewLifeX/Stardust/blob/master/Doc/多语言本地化.md)
![platform](https://img.shields.io/badge/platform-Windows%20%7C%20Linux%20%7C%20macOS%20%7C%20Android%20%7C%20iOS-blue)
![arch](https://img.shields.io/badge/arch-x64%20%7C%20arm64%20%7C%20riscv64%20%7C%20s390x-orange)
[![contributors](https://img.shields.io/github/contributors/NewLifeX/Stardust?logo=github)](https://github.com/NewLifeX/Stardust/graphs/contributors)

<!-- lang:start -->
🌐 [简体中文](https://github.com/NewLifeX/Stardust/blob/master/README.zh-CN.md) | [繁體中文](https://github.com/NewLifeX/Stardust/blob/master/README.zh-TW.md) | [Español](https://github.com/NewLifeX/Stardust/blob/master/README.es.md) | [Deutsch](https://github.com/NewLifeX/Stardust/blob/master/README.de.md) | [日本語](https://github.com/NewLifeX/Stardust/blob/master/README.ja.md) | [Français](https://github.com/NewLifeX/Stardust/blob/master/README.fr.md) | [Português](https://github.com/NewLifeX/Stardust/blob/master/README.pt.md) | [Русский](https://github.com/NewLifeX/Stardust/blob/master/README.ru.md) | [Italiano](https://github.com/NewLifeX/Stardust/blob/master/README.it.md) | [Nederlands](https://github.com/NewLifeX/Stardust/blob/master/README.nl.md) | [Polski](https://github.com/NewLifeX/Stardust/blob/master/README.pl.md) | [Türkçe](https://github.com/NewLifeX/Stardust/blob/master/README.tr.md) | [Bahasa Indonesia](https://github.com/NewLifeX/Stardust/blob/master/README.id.md) | [فارسی](https://github.com/NewLifeX/Stardust/blob/master/README.fa.md) | [한국어](https://github.com/NewLifeX/Stardust/blob/master/README.ko.md) | [Tiếng Việt](https://github.com/NewLifeX/Stardust/blob/master/README.vi.md) | [العربية](https://github.com/NewLifeX/Stardust/blob/master/README.ar.md) | [ไทย](https://github.com/NewLifeX/Stardust/blob/master/README.th.md) | [Bahasa Melayu](https://github.com/NewLifeX/Stardust/blob/master/README.ms.md)
<!-- lang:end -->

**Stardust** is an all-in-one distributed service and operations platform. Application services are like dust in the universe, and the computer nodes that host them are the stars; stars and dust together form the vast starry sky, which is Stardust.

It packs "how a distributed application runs, is configured, traced, released, monitored and reached" into one platform. With the .NET SDK, an application adds two lines of code, a machine installs one agent, and Stardust does the rest.

![Stardust](https://github.com/NewLifeX/Stardust/blob/master/Doc/星尘分布式.png)

Demo system: [http://star.newlifex.com](http://star.newlifex.com)

**Contents**: [Quick Start](#quick-start) · [Main Features](#main-features) · [Ecosystem Map](#ecosystem-map) · [Documentation](#documentation) · [Contributing](#contributing) · [Team](#team) · [License](#license)

**Nine subsystems**

| # | Code | Subsystem | What it does |
|:--:|---|---|---|
| 1 | `SDK` | Stardust SDK | The .NET SDK offers two-line access to config, registry, tracing, metrics and logs. Coverage varies across Java, JavaScript, Go, Python and PHP; see the [SDK capability matrix](https://github.com/NewLifeX/Stardust/blob/master/SDK/README.md). |
| 2 | `NODE` | Node Center | Centrally manage the StarAgent on every machine: heartbeat, metrics, process guard, remote commands, web panel. |
| 3 | `APP` | App Center | App lifecycle: keys and tokens, online instances, service registration and discovery, consumer relations, app logs. |
| 4 | `CONFIG` | Config Center | Multi-environment configuration push and hot reload, with IP / datacenter scoped rules. |
| 5 | `MONITOR` | Monitor Center | Two tracks: **tracing** answers "where is this request slow", **metrics** answer "how many calls, how many errors". Plus alerting and middleware monitoring. |
| 6 | `DEPLOY` | Deploy Center | Pipelines, package upload, per-node rollout, process guard, rollback, SSL certificates, file distribution. |
| 7 | `GATEWAY` | Gateway Center | Exactly three jobs: HTTP forwarding, SSL termination, and on-demand start/stop driven by StarAgent. |
| 8 | `AI` | AI Center | Exposes supported platform operations over **MCP** through built-in tools for LLMs; also serves platform-internal AI use. |
| 9 | `WEB` | StarWeb | The UI layer: Cube MVC (legacy) plus a Vue front/back-separated console, dashboard-first. |

Cross-cutting: `PLT` platform management · `SVR` server foundation · `I18N` 31-language localization.

> **Ordering.** The table follows dependency order, which is also build order. By *daily importance* it is `MONITOR` > `APP` > `DEPLOY` > `NODE` > `CONFIG` > `AI` > `GATEWAY` > `SDK` > `WEB`. `SDK` ranks last on importance (you integrate once and forget) yet first on build order (nothing has data without it).

**Why Stardust**

| Advantage | What it gives you |
|---|---|
| One database | Core paths need only a database; Redis / MQ are optional add-ons. |
| Client-side sampling | Sampling plus server-side aggregation cuts transport and storage by 90%+ versus full tracing. |
| Native operations | Agent-based process guard, release pipelines, metrics and log collection out of the box. |
| A gateway that sleeps | Idle web apps are stopped by the agent and woken on the next request — many apps on a small box. |
| Shared operations, two audiences | Console operations with a built-in MCP tool are also available to an AI assistant, without a custom adapter. |
| A UI that answers questions | Dashboard-first: system → project → app → node, drilled down, not dozens of list pages. |

**Deliberately out of scope**: full-text log search (use ELK), full-capture APM (use SkyWalking/Pinpoint), SaaS multi-tenancy, every Nginx feature, AI session hosting. Reasoning in [requirements §5](https://github.com/NewLifeX/Stardust/blob/master/Doc/需求文档.md).

## Quick Start

### Install

- Source: clone this repository and build directly with Visual Studio / Rider / `dotnet build`
- NuGet: `NewLife.Stardust` (core); `NewLife.Stardust.Extensions` (ASP.NET Core extensions, brings the core package transitively)

```bash
dotnet add package NewLife.Stardust.Extensions
```

### Start the platform

1) Start StarServer:

```
cd Stardust.Server
dotnet run
```

2) Start StarWeb:

```
cd ../Stardust.Web
dotnet run
```

On first run, the database and tables are created automatically (SQLite by default; MySql / SqlServer / PostgreSql / Oracle / DaMeng etc. are configurable; set the connection string in `*.config` / `appsettings.*` or environment variables).

### Deploy StarAgent to business nodes

```
cd StarAgent
# Run directly (debug)
dotnet run
# Or publish and install as a system service (example)
dotnet publish -c Release -o publish
# Windows: StarAgent.exe -install
# Linux:   chmod +x StarAgent && ./StarAgent install
```

After configuring the StarServer address, the node will appear on the platform.

#### NativeAOT (single-file native binary, recommended for small-memory nodes)

```
# net10.0 only; do not pass PublishAot as a global property
dotnet publish StarAgent/StarAgent.csproj -c Release -f net10.0 -r linux-arm64 `
  --self-contained true -p:StarAgentAot=true -o publish

# or use the publish script (cross-compile args + two size profiles)
pwsh Tools/Scripts/publish-aot.ps1 -Rid linux-arm64 -Compiler clang -ObjCopy aarch64-linux-gnu-objcopy
pwsh Tools/Scripts/publish-aot.ps1 -Rid win-x64 -Slim      # smaller: zh/en word tables only, no stack line numbers

# release packaging: pack the already-built Bin/Agent output into zip/tar.gz (fast, no rebuild)
pwsh Tools/pack-agent.ps1

# full release: re-publish AOT for win-x64/linux-x64/linux-arm64 plus framework-dependent any
pwsh Tools/pack-agent.ps1 -Publish
```

Measured on PC / A2: 16.1 / 18.5 MB single file (Slim 14.8 / 18.0 MB), first heartbeat RSS 64 / 42 MB (JIT 115 / 121 MB), first heartbeat 4.6 / 3.5 s. See [NODE-StarAgent-多语言性能对比](https://github.com/NewLifeX/Stardust/blob/master/Doc/NODE-StarAgent-多语言性能对比.md) and [NODE-StarAgent发布计划](https://github.com/NewLifeX/Stardust/blob/master/Doc/NODE-StarAgent发布计划.md).

#### Other platforms

```
# macOS self-contained packages (osx-x64 / osx-arm64)
cd Tools && build-agent-osx.bat

# Android simplified agent (requires the Android workload)
dotnet build StarAgent.Android/StarAgent.Android.csproj -c Release
# Output: Bin/Agent/mobile/android/com.newlife.staragent-Signed.apk
pwsh StarAgent.Android/pack-android.ps1 -Mode Aot
pwsh StarAgent.Android/run-android.ps1 -Smoke

# iOS minimal agent (requires macOS + Xcode)
bash StarAgent.iOS/run-ios.sh
```

> Mobile platforms are subject to system limitations: Android requires a foreground service and a battery whitelist; iOS can only be online intermittently (reporting in the foreground and when awakened by BGTask) and does not support process supervision or remote release. See [NODE-StarAgent Architecture](https://github.com/NewLifeX/Stardust/blob/master/Doc/NODE-StarAgent架构.md) for details.

### Create an application (StarWeb)

- Create a new application in "Application Management" to generate an AppId / Secret
- You can configure the category, project, expected port, heartbeat policy, etc.

### Integrate a business application

Reference the package:

```
dotnet add package NewLife.Stardust.Extensions
```

In Program / Startup:

```csharp
var builder = WebApplication.CreateBuilder(args);

// One line: connect to Stardust, inject the tracing middleware, and enable
// HttpClient / WebApi / database / Redis auto-instrumentation.
var star = builder.Services.AddStardust("OrderService");

var app = builder.Build();
// app.UseStardust(); // Optional: only when you need a custom middleware order
app.RegisterService("OrderService"); // Register with Stardust
// app.ConsumeService("UserService"); // Optional: consume other services
app.Run();
```

After it starts, you can see the instance online, performance metrics, and call chains in StarWeb.

### Multi-language SDK Support

In addition to the .NET SDK, Stardust also provides multi-language SDK support:

| SDK | Description | Documentation |
| --- | --- | --- |
| JavaScript (browser) | UMD single file; login/heartbeat performance/page and API instrumentation | [SDK/JavaScript/README.md](https://github.com/NewLifeX/Stardust/blob/master/SDK/JavaScript/README.md) |
| JavaScript/Node.js | Login/heartbeat performance/Express/Koa instrumentation | [SDK/JavaScript/README.md](https://github.com/NewLifeX/Stardust/blob/master/SDK/JavaScript/README.md) |
| Java | Java 8+, Maven, zero runtime dependencies | [SDK/Java/README.md](https://github.com/NewLifeX/Stardust/blob/master/SDK/Java/README.md) |
| Go | Go 1.18+, APM and configuration center | [SDK/Go/README.md](https://github.com/NewLifeX/Stardust/blob/master/SDK/Go/README.md) |
| Python | Python 3.7+ APM and configuration center | [Doc/SDK/stardust-sdk-python.md](https://github.com/NewLifeX/Stardust/blob/master/Doc/SDK/stardust-sdk-python.md) |
| PHP | PHP 7.4+ APM and configuration center | [SDK/PHP/README.md](https://github.com/NewLifeX/Stardust/blob/master/SDK/PHP/README.md) |
| Classic ASP | VBScript login/heartbeat/instrumentation | [SDK/ASP/README.md](https://github.com/NewLifeX/Stardust/blob/master/SDK/ASP/README.md) |

> See [SDK/README.md](https://github.com/NewLifeX/Stardust/blob/master/SDK/README.md) for the unified capability matrix, naming, and release plan.

**JavaScript SDK quick example:**

```javascript
// Node.js: one-line create and start
const { init } = require('./SDK/JavaScript');
const tracer = init({
  server: 'http://star.example.com:6600',
  appId: 'MyApp',
  secret: 'MySecret',
  version: '1.2.3',
});

// Browser: prefer the one-line loader.js (see SDK/README.md), or call init directly
const webTracer = Stardust.init({
  server: 'http://star.example.com:6600',
  appId: 'MyWebApp',
  // Short-lived token issued by Stardust; the app backend is not involved
  tokenProvider: async () => {
    const body = await (await fetch('/stardust/browser-token', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ appId: 'MyWebApp' }),
    })).json();
    return body.data || body;
  },
  version: '1.2.3',
});
// Automatically collects page loads, routes, JS errors, fetch/XHR
```

### Template scaffolding

Run the following commands in a command line to quickly try the NewLife components:

```
dotnet new install NewLife.Templates
dotnet new nconsole --name test
cd test
dotnet run
```

## Main Features

<details>
<summary><b>Why Stardust</b> (9)</summary>

| Advantage | What it gives you |
| --- | --- |
| All-in-one | Node management / application center / configuration center / registry / service discovery / monitoring (APM) / release center / gateway / dashboards / MCP / AI chat, with a unified model |
| Ultra-lightweight | The core library has no heavy third-party dependencies and runs in a single process, with automatic database and table creation |
| Strong compatibility | One ecosystem covers .NET Framework 4.5 through the latest .NET 10, across multiple platforms (Windows/Linux/macOS/Android/iOS/ARM/IoT) |
| Multi-language agents | Go/Rust/C++ native agents are **research samples** that measure how far the .NET agent can be optimized (size, memory, cold start); they are not a complete production replacement |
| UI/UX | Moving from Cube list pages to a dashboard-first console. The dashboard center validates the interaction; the Vue front/back-separated console is the target |
| Multi-language | StarAgent panel, StarWeb/StarServer UI and runtime messages support 31 languages; Java 8 and JavaScript SDKs are the current focus |
| High performance | Built on more than a decade of optimization in NewLife.Core & NewLife.Net, with excellent network throughput and serialization performance |
| Easy integration | Integrate with just a few lines of code; the same approach for ASP.NET Core / Console / Service / IoT edge |
| Built-in operations | StarAgent daemon + release center (pipelines, canary, rollback) + metric and application-log collection, greatly reducing the complexity of distributed operations |

</details>

<details>
<summary><b>Platform Core</b> (18)</summary>

| Feature | Key Characteristics |
| --- | --- |
| Stardust Agent | StarAgent is deployed on every application server and, as a system service, supervises local applications and collects node metrics (CPU/memory/disk/network/GPU). It supports Windows/Linux/macOS and also provides simplified Android/iOS builds (registration, heartbeat, metrics, logs and a command subset) |
| Node management | Centrally manage massive numbers of StarAgents across machines, covering server nodes in data centers, remote industrial PCs, and IoT edge computing nodes; online/offline history, node data, location, commands and upgrades |
| Application center | Assign an AppId/Secret to each application system and manage online instances, access tokens, sessions, service relationships and runtime logs in one place |
| Configuration center | Each application reads its own configuration from the configuration center, which facilitates multi-instance deployment and centralized management, with environment isolation, template inheritance and push updates |
| Registry | Each microservice application (service provider) reports its own service information to the registry |
| Service discovery | Each business application (service consumer) pulls provider information for the specified service from the registry and makes distributed calls (without going through a gateway) |
| Monitoring center (APM) | Applications report performance metrics; the center builds end-to-end traces and service dependency graphs, and shows QPS/latency/error trends per application and instance |
| Alerting | Alarm groups and alarm records with acknowledge and silence actions; offline nodes and anomalous applications surface on the dashboards |
| Release center | Publish application packages from the Stardust console to multiple application servers or IoT edge nodes with StarAgent installed; StarAgent unpacks, starts and supervises the processes, with canary releases and one-click rollback |
| Pipeline | Create pipelines with run/step models, trigger builds and releases via webhooks, and authenticate repositories with SSH keys or username/password |
| Gateway | StarGateway is the traffic entry for Stardust-managed web apps. Three things only: HTTP forwarding, SSL certificate termination, and on-demand start/stop via StarAgent (stop idle apps, wake on the next request). It is not meant to replace every Nginx feature |
| Dashboards | System / project / application / node dashboards plus a 16:9 wallboard mode, with drill-down links, event streams and personalized layouts |
| Data middleware | Manage MySQL and Redis nodes and data (slow queries, keys, message queues) from the same console |
| MCP tool service | An MCP HTTP endpoint for LLMs and agents, with token credentials, resource authorization and audit logs |
| AI chat service | Downstream applications call large language models through an OpenAI-compatible endpoint (`POST /v1/chat/completions`) using their Stardust sign-in token as the `api_key`; the platform keeps one upstream endpoint and key and supports both non-streaming and SSE streaming responses |
| [Multi-provider DNS DDNS](https://github.com/NewLifeX/Stardust/blob/master/Doc/NODE-16-阿里云DNS动态域名解析.md) | StarAgent supports dynamic DNS (DDNS), automatically registering the node's public IP with DNS (Alibaba Cloud/Tencent Cloud (DNSPod)/UCloud (UDNS)/AWS Route53), suitable for dynamic IP environments |
| .NET runtime management | StarServer automatically synchronizes official .NET release information, and StarAgent can install .NET runtime versions on demand, working with upgrade commands to enable automatic upgrades and smoke-test rollback |
| Intranet NuGet feed | Upload `.nupkg` in the console; StarServer serves it over NuGet V3 (`/nuget/v3/index.json`) for `dotnet restore` / `dotnet add package` / Visual Studio, so large internal packages stay inside the company network. It can also cache public packages matching patterns (default NewLife.*, comma or semicolon separated, case-insensitive) from nuget.org, so intranet machines get NewLife packages without slow direct downloads. See [DEPLOY-32](https://github.com/NewLifeX/Stardust/blob/master/Doc/DEPLOY-32-内网NuGet源.md) |

</details>

<details>
<summary><b>Architecture &amp; Components</b> (8)</summary>

```
+--------------------+        +-------------------+        +---------------------+
|   App Instance     | <----> |  Registry/Config  | <----> |   StarServer Core   |
| (AddStardust ext)  |        | (service/config/  |        | (API & task/stats)  |
+---------+----------+        |    discovery)     |        +----------+----------+
          |                   +---------+---------+                   |
          v                             ^                             v
   StarAgent (node supervision/deploy/monitoring)             StarWeb admin UI
          |                             |                             |
          Release deployment / metrics / app logs ------+--- Data storage (XCode ORM, multi-database)
```

| Component | Function and typical deployment |
| --- | --- |
| StarServer | Service platform backend (node / application / configuration / registry / monitoring / release / gateway APIs, metric aggregation and statistics computation). 1~N, horizontally scalable; persistence depends on a database/Redis (optional) |
| StarWeb | Management and visualization UI based on NewLife.Cube. 1, on the same machine as StarServer or separated |
| StarAgent | Installed on every node host: process supervision, remote release, and monitoring collection (CPU/memory/network/custom). N (one instance per machine); Windows service, Linux systemd, container, or background process |
| Stardust Core Library (SDK) | Client SDK providing configuration pull, registry discovery, call tracing, and performance & log reporting. Runs in the same process as the business application; integrated via AddStardust/UseStardust |
| Stardust.Extensions | ASP.NET Core extensions (AddStardust / UseStardust / RegisterService / ConsumeService). Used by business Web/API projects; exposes middleware and convenience methods for registration/discovery |
| Data layer (Stardust.Data) | XCode-based entities and statistics tasks |
| StarGateway / DeployAgent (optional) | Traffic forwarding / build and distribution support; deployed as required and can work together with service discovery |
| Stardust.WebApi / Stardust.Web.Vue (optional) | JSON-only API backend and Vue console; reuses the Web area controllers for headless or separated front-end deployments |

</details>

<details>
<summary><b>Monitoring Center</b> (4)</summary>

| Capability | Description |
| --- | --- |
| Application monitoring | Performance metrics reported by every application, visualized in the Stardust console |
| Call chain | End-to-end trace of a business call, for example an IoT platform remotely controlling a garden water pump: [portal](http://star.newlifex.com/trace?id=ac15452e1649035594650011be21ec) |
| Relationship graph | Service dependency graph built from reported traces |
| TraceAnonymous | The call chain page supports the `TraceAnonymous` property. When set, unauthenticated users are allowed to access it, which is suitable for public display or demonstration scenarios |

![Application monitoring](https://github.com/NewLifeX/Stardust/blob/master/Doc/应用监控.png)
![Call chain](https://github.com/NewLifeX/Stardust/blob/master/Doc/调用链.png)
![Relationship graph](https://github.com/NewLifeX/Stardust/blob/master/Doc/关系图.png)

Stardust monitoring introduction: [https://newlifex.com/blood/stardust_monitor](https://newlifex.com/blood/stardust_monitor)

</details>

<details>
<summary><b>Configuration Center</b> (4)</summary>

| Capability | Key Characteristics |
| --- | --- |
| Centralized configuration | Add Key=Value entries for the specified application in the platform's "Configuration Center"; the client delivers them automatically |
| Isolation and inheritance | Per-environment / per-project configuration with template inheritance |
| Push updates | The client automatically long-polls/pushes updates; no restart is required |
| Change events | After a change, application instances receive a change event that can be used to hot-update business parameters |

```csharp
var star = services.AddStardust("OrderService");
var cfg = star.GetConfig();
var dbConn = cfg["Db:ConnStr"]; // Delivered automatically from the platform
```

</details>

<details>
<summary><b>Service Registration and Discovery</b> (4)</summary>

| Capability | Key Characteristics |
| --- | --- |
| Registration | `app.RegisterService("SvcName", address: null, environment, healthUrl)` reports the service instance to the registry |
| Address resolution | When address is not specified explicitly, an available local address is resolved automatically |
| Health probe | healthUrl provides a health probe for the registered service |
| Discovery | `app.ConsumeService("SvcName")` automatically maintains the provider list, supporting round-robin load balancing / failure eviction; `ServiceProviderResolver` allows custom strategies |

```csharp
app.RegisterService("SvcName", address: null, environment, healthUrl);
app.ConsumeService("SvcName");
```

</details>

<details>
<summary><b>Distributed Tracing &amp; Metrics</b> (5)</summary>

| Capability | Key Characteristics |
| --- | --- |
| Automatic spans | The SDK has a built-in ITracer; entry points automatically create spans |
| Manual spans | Create spans explicitly wherever business-level tracing is needed |
| Performance counters | QPS, latency distribution and error rate |
| System metrics | Agent collects CPU/memory/threads/network |
| Application logs | Reported through NewLife.Log and queried per application in the application center |

```csharp
using var span = star.Tracer?.NewSpan("biz:calc", new { id });
```

</details>

<details>
<summary><b>Release Center / Continuous Delivery</b> (5)</summary>

| Step | Description |
| --- | --- |
| 1. Create a release application | In the "Release Center" fill in: Repository / Branch / ProjectPath / PackageFilters / build arguments |
| 2. Bind target nodes | Bind the target nodes (StarAgent) |
| 3. Trigger the build | The platform pulls code → builds → filters packages → distributes to nodes → Agent unzips and deploys → supervises execution |
| 4. Canary release | Release to a subset of nodes first, then to all after verification |
| 5. Rollback | Historical version packages are retained, and one-click rollback is available |

</details>

<details>
<summary><b>Security &amp; Permissions</b> (3)</summary>

| Capability | Key Characteristics |
| --- | --- |
| Permission model | Inherits the NewLife.Cube permission system (user / role / menu / data permissions) |
| Credentials | AppId + Secret are only visible at creation time; please keep them safe |
| Isolation | Resource isolation by project and category is supported |

</details>

<details>
<summary><b>Data &amp; Storage</b> (3)</summary>

| Capability | Key Characteristics |
| --- | --- |
| ORM | XCode (automatic table creation/migration/table sharding/read-write splitting) |
| Databases | SQLite / MySql / SqlServer / Oracle / PostgreSql / DaMeng, etc. |
| Retention | Metrics, traces, and logs are stored in sharded tables, with automatic archiving and cleanup for long-running systems (background scheduled tasks) |

</details>

<details>
<summary><b>Performance</b> (4)</summary>

| Characteristic | Description |
| --- | --- |
| High-throughput network stack | From NewLife.Net |
| Non-intrusive APM | Statistics with minimal instrumentation |
| Multi-level caching | Optional Redis integration (Redis-based statistics acceleration is optional in Stardust.Server) |
| Low GC | Internal use of object pools / string builder pools |

</details>

<details>
<summary><b>Comparison with Common Solutions</b> (5)</summary>

| Concern | Stardust | Single registry (e.g. Consul/Eureka) | Configuration center only | Traditional script deployment |
| ---- | ---- | ------------------------------- | --------- | ------------ |
| Feature coverage | Node management / app center / config / registry / discovery / monitoring / tracing / release / gateway | Registry + health | Configuration | Distribution only |
| Integration complexity | Low | Medium | Medium | High |
| Operations consistency | High | Medium | Medium | Low |
| Language ecosystem | Primarily .NET | Multi-language | Multi-language | Any |
| Remote release | Built-in | No | No | Build your own |

*Conceptual comparison.*

</details>

<details>
<summary><b>Upgrade &amp; Compatibility</b> (3)</summary>

| Topic | Policy |
| --- | --- |
| Multi-targeting | Multiple target frameworks are published simultaneously so that older applications can migrate gradually |
| Public API | New fields remain backward compatible; public APIs are marked `[Obsolete]` before removal or change |
| Upgrade order | Recommended: StarServer/StarWeb → StarAgent → business SDK |

</details>

<details>
<summary><b>FAQ</b> (5)</summary>

| Question | Answer |
| --- | --- |
| Must StarServer and StarWeb be deployed together? | They can run on the same machine; StarWeb provides the management UI and StarServer provides the core APIs. For small-scale deployments they can share a machine, or they can be separated for scaling. |
| Must the Agent be installed as a system service? | The service mode is recommended so that it recovers automatically after a crash; container mode or foreground debugging is also possible. |
| Are containers / K8s supported? | Yes. The Agent can run as a DaemonSet, and business Pods integrate through the SDK; StarGateway can later be combined for ingress governance. |
| Does configuration hot reload require restarting the application? | No. The SDK listens automatically and provides change callbacks. |
| How do I customize the release process? | You can extend the build script or attach a custom packaging script in the Repository, which is then executed by the platform. |

</details>

## Ecosystem Map

NewLife is a layered ecosystem of independently versioned open-source projects. The map below is shared verbatim by every NewLife repository; each project links to its repository and its primary NuGet package.

| Project | What it does | Downloads |
| --- | --- | --- |
| **Foundation** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | Logging, configuration, caching, networking, serialization, scheduling and APM tracing. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | Data middleware: single tables at the tens-of-billions scale, automatic sharding, read-write splitting, 10+ databases. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | High-performance network library: 1.77M pps / 14.5 Gbps on a single machine (TCP 1KB, 2026-10), 4M long-lived TCP connections. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | Protocol communication and RPC framework for client/server applications and IoT devices. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | Installs .NET applications as OS daemons: Windows services and Linux systemd. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | `dotnet new` project templates for console, web, API, service, data and IoT projects. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **Data & Messaging** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | Redis client with microsecond latency, millions of ops/s and built-in message queues. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | Pure managed RocketMQ client for Apache RocketMQ and Alibaba Cloud Message Queue. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | MQTT client and server, including Alibaba Cloud IoT connectivity. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | Hybrid database in C#: embedded or networked, relational, time-series, message queue and KV in one. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | MySql driver and helper layer built on the NewLife data stack. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | Pure managed TDengine ADO.NET driver with REST, WebSocket and native RPC transports, no native dependency. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | Pure C# Presto/Trino ADO.NET driver with zero third-party dependencies and XCode ORM integration. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web & Distributed** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | Rapid admin-platform framework: permissions, SSO, OAuth server and CRUD scaffolding. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | Decoupled front-end sample for Cube: WebAPI backend with Swagger plus React, Vue and Blazor clients. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | Distributed service platform: node management, APM, configuration center, registry and release center. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | Distributed task and real-time data scheduling platform with sharding, retries and backfill. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **AI & Vision** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | Unified client for 46 LLM providers plus ChatAI, a ready-to-run web chat application. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | Pure managed imaging foundation: pixel model, codec contracts, drawing and metadata with zero native dependencies. | — |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | Vision algorithms: OCR, barcodes, object detection and face recognition on top of NewLife.Imaging. | — |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | Tabular machine learning for .NET: turn database tables and Excel sheets into deployable prediction and classification models. | — |
| **Industrial & IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | IoT standard library defining protocol contracts and device abstractions. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | Modbus TCP/RTU/ASCII implementation on top of NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | Siemens PLC protocol on top of NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | Omron PLC protocol on top of NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | Mitsubishi Melsec PLC protocol on top of NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | Schneider PLC communication driver built on Modbus TCP. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | OPC client for industrial data access. | — |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | BACnet building-automation protocol stack. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | LoRaWAN low-power wide-area protocol for long-range IoT connectivity. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | Lightweight open-source IoT platform with gateway and device management. | — |
| **Vehicle Telematics** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | JT/T 808 vehicle positioning protocol: 70+ message bodies, 2011/2013/2019. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | JT/T 809 platform-to-platform protocol for transport authorities. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | JT/T 1078 in-vehicle video: RTP parsing, FLV/fMP4 remuxing and live streaming. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **Domain Components** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | One package for Excel, Word, PPT, PDF and 15+ document formats. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | Cross-platform audio: codecs, device I/O, DSP, containers and streaming. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | Video codecs, container formats, frame processing and streaming. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | Unified interface over Baidu, AMap, Tencent and Tianditu with geocoding and coordinate conversion. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | IPv4 geolocation with an offline memory-mapped database and an online API fallback. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | Chinese holiday and adjusted-workday identification library with built-in annual data and lunar festival support, fully offline. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **Tools & Products** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | Developer toolbox: network, serial port, crypto, regex, Modbus and MQTT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | Unit test extensions: test base classes, data-driven tests and dependency-injection helpers. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | Self-hosted Git source code management system. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | Installs the matching .NET runtime automatically when launched from an older host. | — |

> Badges show the primary package of each project; theme, extension and satellite packages are listed on their NuGet pages. The 30+ packages not listed here (FTP, Office extensions, protocol drivers and more) are available under the [NewLifeX organization](https://github.com/NewLifeX) and on [newlifex.com](https://newlifex.com).

## Documentation

**Start with the [Requirements Document](https://github.com/NewLifeX/Stardust/blob/master/Doc/需求文档.md)** — it is the single entry point: vision, the nine subsystems and the full architecture map.

| Document | Description |
|------|------|
| [Requirements (需求文档)](https://github.com/NewLifeX/Stardust/blob/master/Doc/需求文档.md) | **Entry point.** Vision, nine subsystems, feature map, scope decisions |
| [Feature List (功能清单)](https://github.com/NewLifeX/Stardust/blob/master/Doc/功能清单.md) | Implementation / test / comment status for all 210 features |
| [Architecture (架构设计)](https://github.com/NewLifeX/Stardust/blob/master/Doc/架构设计.md) | Architecture index and cross-cutting design decisions |

**Subsystem architecture**

| Subsystem | Document |
|---|---|
| `SDK` | [Stardust SDK](https://github.com/NewLifeX/Stardust/blob/master/Doc/SDK-分布式核心SDK架构.md) · [multi-language SDKs](https://github.com/NewLifeX/Stardust/blob/master/SDK/README.md) |
| `NODE` | [StarAgent](https://github.com/NewLifeX/Stardust/blob/master/Doc/NODE-StarAgent架构.md) |
| `APP` / `CONFIG` | [StarServer core](https://github.com/NewLifeX/Stardust/blob/master/Doc/SVR-StarServer架构.md) |
| `MONITOR` | [Monitoring overview](https://github.com/NewLifeX/Stardust/blob/master/Doc/MONITOR-监控中心总览.md) · [details](https://github.com/NewLifeX/Stardust/blob/master/Doc/MONITOR-监控系统架构.md) |
| `DEPLOY` | [Remote release](https://github.com/NewLifeX/Stardust/blob/master/Doc/DEPLOY-远程发布架构.md) · [intranet NuGet feed](https://github.com/NewLifeX/Stardust/blob/master/Doc/DEPLOY-32-内网NuGet源.md) |
| `GATEWAY` | [Gateway](https://github.com/NewLifeX/Stardust/blob/master/Doc/GATEWAY-网关架构.md) |
| `AI` | [MCP](https://github.com/NewLifeX/Stardust/blob/master/Doc/AI-MCP架构.md) · [chat endpoint](https://github.com/NewLifeX/Stardust/blob/master/Doc/AI-对话接口.md) |
| `WEB` | [Admin console](https://github.com/NewLifeX/Stardust/blob/master/Doc/WEB-管理端架构.md) · [dashboards](https://github.com/NewLifeX/Stardust/blob/master/Doc/Dashboard/README.md) |
| `I18N` | [Localization](https://github.com/NewLifeX/Stardust/blob/master/Doc/多语言本地化.md) · [coverage](https://github.com/NewLifeX/Stardust/blob/master/Doc/多语言覆盖.md) |

## Contributing

### Build and test

```bash
dotnet build 星尘.slnx -c Release
dotnet test 星尘.slnx -c Release --no-build
```

- The solution opens in Visual Studio (latest stable) and also builds from the command line with `dotnet build`; project files avoid complex features to stay out-of-the-box.
- The strong-name certificate `newlife.snk` is published so you can build and replace assemblies independently.
- CI: `.github/workflows/test.yml` builds the solution and runs the full test suite.

### Release

Push a `v`-prefixed tag to trigger `.github/workflows/publish.yml`. The workflow builds `星尘.slnx`, packs `Stardust`, `Stardust.Extensions` and `DeployAgent`, and pushes the packages to NuGet.org and GitHub Packages.

### Feedback

- Before submitting, make sure `dotnet build` and the relevant tests pass; follow the repository conventions for code style and commit messages.
- Report bugs and suggestions via [Issue](https://github.com/NewLifeX/Stardust/issues); Stars and PRs are welcome.

## Team

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

Founded in 2002, the NewLife team has spent more than two decades on the .NET and IoT ecosystem, maintains nearly 100 open-source projects (44 of them core to this map), and delivers integrated software and hardware solutions for power, logistics, healthcare, industrial control and internet industries. We live by the motto "learning has no seniority — mastery earns respect".

Open-source components have been downloaded <!--nuget-total:start-->6.48M<!--nuget-total:end--> times from NuGet (ecosystem-wide, as of 2026-10).

Website: https://newlifex.com · Open source organization: https://github.com/NewLifeX

<details>
<summary>WeChat Official Account: 智能大石头 (scan to follow)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## License

This project is licensed under [MIT](https://github.com/NewLifeX/Stardust/blob/master/LICENSE). NewLife components have been co-created by the community for more than 20 years and are released under the MIT open-source license: **anyone can modify and redistribute them freely** (no attribution required). Many enterprises build internal development frameworks on top of them; private customization can even be achieved by batch-replacing all `NewLife` strings in the source code with the company name.

Welcome to Star / Fork / Issue / PR to build a better .NET distributed infrastructure together.
