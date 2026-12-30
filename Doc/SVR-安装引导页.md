# SVR-安装引导页

> 所属子系统：**SVR 服务端基础（横切）**（原 SVR）
> 版本：v1.0 | 日期：2026-11-02
> 需求对应：[功能清单](功能清单.md) NODE-29

## 1. 目标

StarServer 根路径 `/` 是**平台门户**：上方展示节点/应用在线情况与今日调用统计，下方是 StarAgent 安装引导。
因为“安装目标地址”就是 StarServer 自身，页面与安装参数天然一致，只部署服务端的环境也能安装。

页面只读、匿名可访问；包的上传与管理仍在 StarWeb 后台完成。

## 2. 架构

```
浏览器 / 运维 ──► StarServer :6600
                    GET /                          安装引导页（内嵌 HTML，匿名）
                    GET /install?format=json       安装清单（匿名，缓存 60s）
                    GET /install.sh                Linux 安装脚本（动态生成）
                    GET /install.ps1               Windows 安装脚本（动态生成）
                    GET /d/{key}                   统一下载入口：数字下载码或可读文件名（现场签发令牌）
                    GET /cube/file?id=             实际文件（既有链路）
                            │ 读
                    ProductRelease / ProductPackage / DotNetPackage（StarWeb 后台维护）
                            │ 缺包兜底
                    AgentDownloadBaseUrl（公共镜像 x.newlifex.com/star）
```

分层保持两层：`InstallController` 负责取参/响应；`InstallService` 负责清单组装、脚本渲染与下载地址解析；数据仍由 XCode 实体承载，不新增 Repository。

## 3. 接口

| 接口 | 说明 |
|------|------|
| `GET /` | 安装引导页。`Accept: application/json` 或 `?format=json` 时返回清单 |
| `GET /home/summary` | 平台概览：在线/总节点、在线/总应用、今日与昨日调用、错误率、版本、运行时长、近7天趋势 |
| `GET /install` | 安装清单 JSON：`server`、`sections`（功能开关）、`versions[]`、`runtimes[]`、`mirror[]`；关闭的模块不再下发对应数据 |
| `GET /install.sh?arch=x64&runtime=10&version=` | bash 脚本，含服务端地址、包地址与校验；**省略 `arch` 时下发自检脚本**；`HomeShowInstallCommand=false` 时返回 404 |
| `GET /install.ps1?arch=x64` | PowerShell 脚本；平台由 `.ps1`/`.sh` 扩展名区分，无需 `os` 参数；`HomeShowInstallCommand=false` 时返回 404 |
| `GET /d/{key}` | 统一下载入口。`key` 为数字时是精确下载码；为文件名时按最新启用版本匹配产品包（详见下文）。只放行启用版本下的安装包；现场签发短时令牌后 302，并受按 IP 下载限流保护；旧 `/install/download/...`、`/d/a/...`、`/d/r/...` 已移除 |
| `GET /install/leaf.png`、`GET /favicon.ico` | 品牌四叶草图标（嵌入资源 `Resources/leaf.png`，缓存一天） |

**清单中的下载地址**：本站包是相对短链 `/d/{下载码}`，客户端按 `server` 补全；公共镜像包是绝对地址。下载码为数字：产品发布包是 `包编号×2`，.NET 运行时包是 `包编号×2+1`，因为两张表主键各自编号，必须区分。

**可读文件名入口**：`/d/staragent-win-x64.zip` 在最新一个启用且含匹配包的 StarAgent 版本里找 Windows/x64 的 zip；`/d/staragent-linux.tar.gz` 省略架构，表示只找 `Architecture=Any` 的通用包；系统省略时（如 `/d/StarServer.zip`）先按实际文件名精确匹配，匹配不到再找该产品最新启用版本里的通用包。产品名与文件名不区分大小写；可读入口也支持原生产品名如 `StarAgent-Go-linux-x64.zip` 和 StarServer/StarWeb 等已启用的产品包。

## 4. 数据来源与兜底

| 来源 | 内容 |
|------|------|
| `ProductRelease`（ProductCode=StarAgent、Enable、Channel） | 发布版本，新到旧 |
| `ProductPackage`（ReleaseId、OSKind、CpuArch、TargetRuntime） | 各平台安装包；`TargetRuntime` 为 `go`/`rust`/`cpp` 时归入原生 Agent |
| `DotNetPackage`（Kind=runtime） | .NET 运行时安装包；按后台数据自动挑选重要平台：win-x64 / linux-x64 / linux-arm64 / osx-arm64 / osx-x64 / win-arm64 / linux-arm / linux-musl-x64 / linux-musl-arm64；每个平台只保留版本号最新的 1 个包 |
| `AgentDownloadBaseUrl` | 公共镜像兜底，仅在服务端未维护对应包时使用 |

清单缓存 60 秒（`ICacheProvider.Cache`），因此后台发布后最迟约一分钟可见。

**不区分升级通道**：页面与清单只按 `Enable` 判定是否上架，发布版本不分 Release/Beta，避免用户面对通道选择；
需要下线的版本在后台停用即可。

**下载优先走本站**：当前版本与平台有产品发布包时，页面只列本站 `/d/{下载码}` 入口，不再展示公共镜像；
只有该版本没有可用发布包（或没有任何已启用版本）时才显示公共镜像兜底。.NET 运行时区域按平台聚合，每个平台只展示最新 1 个版本，始终展示全部重要平台，不随上方 Windows/Linux 页签隐藏。

**安装与更新格式分开**：首次安装时 Linux/macOS 取 `tar.gz`，Windows 取 `zip`；各平台节点在线更新统一优先取 `zip`，没有 zip 时才退回已有格式。首页安装包列表按当前系统只列首次安装对应的格式，更新由节点升级流程自动选包。

**同一套选包逻辑也服务于引导安装**：`POST /node/bootstrap` 由 `NodeService.GetBootstrap` 转调 `InstallService.GetBootstrap`，
与安装页共用版本优先级、系统/架构匹配与运行时就近匹配规则，不再各写一份。

## 5. 安装脚本

脚本由模板 `install-linux.tpl` / `install-windows.tpl` 参数化生成：

1. 缺少 dotnet 时先装运行时（tar.gz 解压或 exe 静默安装）
2. 下载 StarAgent 包，MD5 校验（32 位十六进制时才校验）
3. 解压到 `/opt/staragent` 或 `C:\Program Files\StarAgent`
4. 执行 `dotnet StarAgent.dll -install -server <服务端地址>`

**架构自检**：页面不再让用户选架构，命令里也不带 `arch` 参数。服务端收到无 `arch` 的请求时下发一段引导脚本——
Linux 用 `uname -m`、Windows 用 `$env:PROCESSOR_ARCHITECTURE` 识别架构，再带 `&arch=` 回拉真正的安装脚本执行。
因此同一条命令在 x64 / arm64 / arm / loongarch64 机器上都能直接跑。

**包格式按平台固定**：首次安装 Linux/macOS 只用 `tar.gz`（系统自带 `tar`），Windows 只用 `zip`（`Expand-Archive` 原生支持）。各平台在线更新统一优先 `zip`，由 `ProductRelease.MatchPackage` 选择。

脚本内的下载地址一律是 `/d/{下载码}` 短链，执行时才换令牌，所以页面打开很久后再跑脚本也不会失效。

## 6. 配置项（StarServer）

| 配置 | 默认 | 说明 |
|------|------|------|
| `AgentServerUrl` | 空 | 下发给客户端的服务端地址；为空时取请求地址。反代/端口映射时必须显式配置 |
| `EnableInstallPage` | true | 关闭后根路径恢复旧行为（跳转 StarWeb `/Agent`） |
| `HomeSummaryMode` | Magnitude | 首页概览展示模式：Hidden 不展示；Magnitude 只展示数量级（1,000+ / 1,287 万+）；Exact 展示真实数字 |
| `HomeShowInstallCommand` | true | 显示一键安装命令；关闭后隐藏命令，`/install.sh`、`/install.ps1` 返回 404（节点内部引导安装不受影响） |
| `HomeShowAgentPackages` | true | 显示 StarAgent 安装包列表；关闭后隐藏列表并禁用清单与下载入口；若一键安装开启，脚本仍可下载所需代理包 |
| `HomeShowNativePackages` | true | 显示原生 Agent 包；关闭后隐藏并禁用对应下载 |
| `HomeShowRuntimes` | true | 显示 .NET 运行时列表；关闭后隐藏列表并禁用清单与下载入口；若一键安装开启，脚本仍可下载运行时包 |
| `HomeShowMirror` | true | 显示公共镜像兜底；关闭后不下发镜像列表，不影响安装脚本使用镜像 |
| `HomeShowConsoleLink` | true | 显示管理控制台入口；关闭后不返回控制台地址，统计卡也不跳转控制台 |
| `HomeShowServerInfo` | true | 显示服务端地址、版本与运行时间 |
| `HomeDownloadLimit` | 10 | 首页安装包下载限流：每 IP 每分钟允许的签发次数和实际附件下载次数，0 关闭；多实例共用 Redis 时计数共享 |
| `AgentDownloadBaseUrl` | `https://x.newlifex.com/star/` | 公共镜像地址 |

## 7. 上传管理

- StarAgent 总包：StarWeb → 节点管理 → 产品版本 → 工具栏「上传发布总包」，上传一个外层 `.zip`；内部可同时放 `staragent10.zip`、`staragent80.tar.gz`、`staragent10-win-x64-aot.zip` 等 `staragent*.zip` / `staragent*.tar.gz`。**版本号取总包文件名**，如 `StarAgent_v2.0.2026.1230.zip` 首次创建 `v2.0.2026.1230`；同一文件名再次上传时自动追加 `B`、`C`、`D`…（`Z` 之后为 `AA`、`AB`…），不覆盖旧版本。平台按内部文件名识别运行时/系统/架构并一次登记多条发布包：无平台后缀的 `tar.gz` 按 Linux 分发登记，无平台后缀的 `zip` 保持通用，显式 OS/RID 后缀优先；回填大小、MD5 与相对下载地址（`/cube/file?id=...`）。无法识别版本号、重名内部包、空包或无法识别的内部包名会在写库前拒绝；写库中途失败会清理本次已写版本、发布包与附件。**新版本默认不启用**：上传只登记版本和发布包，不会自动升级任何节点；管理员在产品版本列表点「升级到版本」进入节点在线页，勾选节点后手动下发升级。只有显式勾选「启用」后，匹配该产品编码和通道的节点才会在心跳时自动升级（未勾选「强制升级」也会自动升一次）。
- 产品族：按内部包自动识别 `ProductCode`，.NET 版为 `StarAgent`，原生包分别为 `StarAgent-Go`/`StarAgent-Rust`/`StarAgent-Cpp`；同一总包只能属于一个产品族，混放会在写库前拒绝。版本号统一取外层文件名，因此原生包也不需要读取包内程序集版本。
- 总包与单包入口：产品版本页的「上传发布总包」只收外层总包；直接包含 `StarAgent.dll`、`StarAgent.exe`、`StarServer.dll`、`StarWeb.dll` 等程序文件的 zip 会提示“单个产品包”，请从产品版本列表的「发布包」入口进入，按单包上传。当前总包上传面向 StarAgent 系列，StarServer/StarWeb 仍通过应用部署发布。
- 完整版 StarAgent 单包：也可继续在「产品发布包」页按 OS/架构/运行时逐条上传。
- 原生 Agent：同一张发布包表，`TargetRuntime` 填 `go`/`rust`/`cpp`。
- .NET 运行时：`DotNetSyncService` 自动同步官方 releases.json；离线环境手工上传。
- 公共镜像：发布到 `x.newlifex.com/star`，作为兜底。镜像清单只保留 staragent10/staragent80/staragent60/staragent45（`net10`/`net8`/`net6`/`net45`），已下掉 net9 与 netcoreapp3.1/mips 项；
  **6/8/10 是框架依赖的 IL 包，系统与架构都中立**（同一份 dll 在任意平台可跑，也非 AOT），因此清单里标 `Any`/`Any`，仅格式分 `tar.gz` 与 `zip`；
  只有 net45 版限 Windows。脚本选包时按目标系统取对应格式（Windows→zip、Linux→tar.gz）且新版本优先，见 `SelectMirrorPackage`。
  镜像包直接 302 到外部地址，不消耗本机流量；自建站点如需完全离线，把包上传到 StarWeb 后即按本站相对地址下发。
  页面按当前平台页签过滤，镜像包直接 302 到外部地址，不消耗本机流量；自建站点如需完全离线，把包上传到 StarWeb 后即按本站相对地址下发。

## 8. 安全

- 页面与清单匿名：引导安装发生在节点注册之前，没有令牌可用；只暴露公开的安装包元数据。
- **规模数据默认量级化**：`HomeSummaryMode=Magnitude` 时只展示 `1,200+`、`1,287 万+` 这类数量级，配合同比趋势与错误率，足以体现平台在跑而不泄露精确运营数据；公网部署建议保持默认，内网可改 `Exact`，完全不想展示则设 `Hidden`（服务端也不会读取与返回统计）。
- **趋势曲线只给形状**：近 7 天调用量在服务端按峰值归一化到 0~100 后下发，页面只能画出走势，拿不到任何一天的绝对值。
- **量级化时不给百分比**：今日与昨日相差超过 10 倍时，环比百分数没有意义（例如今天 1.5k、昨天 73 万），此时改为直接展示「昨日 73 万+」。
- **概览缓存 30 秒**：公开页面刷新频率高，缓存既降低数据库压力，也避免访客通过连续刷新反推实时数据。
- 下载入口只放行"启用版本下的安装包编号"，不开放附件表任意下载。
- 令牌短时（`AttachmentTokenExpire`，默认 600 秒）且不落库，每次访问现场签发。
- 脚本对 `server` 参数做字符校验，防止注入。
- **下载限流**：`HomeDownloadLimit` 默认每 IP 每分钟 10 次，分别限制 `/d/...` 的签发和 `/cube/file` 中对 `ProductPackage`、`DotNetPackage` 附件实际下载；超出返回 429。反向代理场景按真实客户端 IP 计数；多实例配置 Redis 后共享计数。需要更强防护时可在反向代理/CDN 层追加限流。
- **首页功能开关**：每个模块可独立关闭；除隐藏页面区块外，服务端清单不再下发关闭模块的数据，关闭后的直接下载或脚本入口返回 404。令牌已签发时最长仍可能访问到文件，直到 `AttachmentTokenExpire` 到期。

## 9. 测试

| 用例 | 覆盖 |
|------|------|
| `InstallServiceTests` | 清单组装、运行时每平台最新 1 个、功能开关过滤、首次安装格式、更新优先 zip、统一数字下载码、可读文件名按平台/通用包/最新版本解析、StarServer.zip 入口、停用版本拒绝、脚本内容、非法地址拒绝、页面资源可读 |
| `ProductPackageBundleTests` | 总包文件名到版本号与内部运行时/系统/架构的映射；自动后缀 B/C/D 与 AA；原生产品族识别；单包误传识别；嵌套目录、重名、空包、无法识别包名的处理 |
| `ProductBundleUploadTests` | 总包文件名即版本、重复文件名自动追加 B/C、不覆盖旧版本、Go 原生包自动产品编码、混族拒绝、单包误传与非法总包不落库 |
| `HomeDownloadLimiterTests` | 同一 IP 超阈值拒绝、不同 IP/计数范围独立、0 关闭限流 |
| `InstallControllerProtectionTests` | 下载签发超限返回 429、关闭一键安装后脚本 404、关闭下载后直接入口 404 |
| `InstallServiceBootstrapTests` | 引导安装：原生返回组包、.NET 版返回空、缺包返回空、精确系统架构优先 |
| `InstallEndpointTests` | `/` 返回页面、`/install` 清单、`/home/summary` 概览（含 7 天趋势）、`/install.sh` 可执行、统一短链下载 302 携带令牌、旧路径 404、未知包 404 |

## 10. 与 StarWeb 的关系

- StarWeb `/Agent` 仍是旧页面（清单硬编码），**配置 `AgentServerUrl` 后自动 302 到 StarServer 安装页**，不再维护两份清单；
  未配置时保留原页面，避免旧部署突然失效。
- **统计卡跳转**：配置了 `WebUrl` 且 `HomeShowConsoleLink=true` 时，在线节点/在线应用/今日调用三张卡分别链到 StarWeb 的 `Nodes/NodeOnline`、`Registry/AppOnline`、`Monitors/AppDayStat`；未配置或关闭控制台入口则保持纯展示。
- **运行时区默认折叠**：显示平台数量徽标，点开才展开平台卡片；服务端未维护任何发布版本且未关闭镜像开关时，公共镜像自动展开。
- `/Agent?format=json` 与 `Accept: application/json` 保持旧接口不变，兼容存量客户端。
- `Stardust.Web.Vue` 下的 `views/Agent/index.vue` 未注册路由，属孤立页面，本期不动。

## 11. 后续

- 页面若需要在 StarWeb 域名下直接展示（而不是跳转），可把 `install.html` 作为静态资源同样挂过去。

## 12. 本地调试

Visual Studio 默认启动地址为 `http://localhost:6600`（`Properties/launchSettings.json`），直接打开就是安装页。
若地址后面带 `/api` 路径，说明仍是旧的调试配置，重新加载解决方案即可。
