# NODE-34 外网中转

> 所属子系统：**NODE 节点中心**（原 NODE）
> 版本：v1.0 | 日期：2026-12-03
> 对应需求：NODE-34 外网中转下载、NODE-35 文件缓存自动回源、NODE-36 DotNet 安装包按需回源、NODE-37 管理界面
> 关联文档：[NODE-9-指令下发](NODE-9-指令下发.md) · [SVR-8-远程命令执行安全](SVR-8-远程命令执行安全.md) · [PUB-21-分布式文件存储](DEPLOY-21-分布式文件存储.md)

---

## 1. 背景

公司在测试环境和生产环境各部署了一套星尘平台，两个环境都不允许访问公网。平台因此无法：

- 访问 `http://x.newlifex.com` 下载新的组件包、StarAgent 安装包；
- 访问 Microsoft 官方源同步 .NET 运行时清单和安装包；
- 访问任意 URL 抓取页面或文件。

办公电脑既能访问两套平台的 StarWeb/StarServer，也能访问公网。本方案把办公电脑上已经在线的一台 StarAgent 作为“外网中转节点”，由平台下发指令让它代取文件或网页，取回后上传到平台。

**不新增独立客户端、不新增数据库表。** 中转能力做进 StarAgent 内置，复用现有登录、令牌、WebSocket、心跳、升级和事件台账。

## 2. 总体链路

```
办公电脑（能上公网）                         内网平台
┌─────────────────────────┐          ┌────────────────────────────────────┐
│ StarAgent               │          │ StarServer                          │
│  RelayManager           │  WS命令  │  RelayService                       │
│   ├ relay/fetch ◄───────┼──────────┤   ├ 先插停用附件拿 attId             │
│   ├ 下载外网 URL        │          │   ├ 选 RelayNodes 在线节点，内联下发  │
│   ├ POST Upload/File ───┼──────────►│  UploadController                   │
│   └ 事件 Relay fetch ───┼──────────►│   ├ 校验归属并保存附件               │
└─────────────────────────┘          │   └ 事件总线广播 attId               │
                                      │  CacheFileProvider                  │
                                      │   └ /files 缺文件 → RelayService    │
                                      └────────────────────────────────────┘
```

## 3. 数据模型（复用现有表）

| 表 | 用途 |
|---|---|
| `NodeCommand` | 任务：`Command=relay/fetch`、`NodeID`=中转节点、`Argument`=内联的地址与种类、`Status`、`Result` |
| `Attachment` | 文件：`Category=Relay/RelayText/RelayCache`、`Key=MD5(URL)`、`Source=URL`、`FileName/Size/Hash/ContentType/FilePath`、`Enable`、`Remark`=任务状态 JSON |

附件 `Remark` 中的状态 JSON：

```json
{"Node":"359AB559","Path":null,"Retry":0,"Msg":null}
```

- `Node`：派发节点编码。只有它能上传该任务
- `Path`：仅缓存回源任务使用，表示相对 `FileCache` 的路径
- `Retry`：已换节点重试次数
- `Msg`：非空即失败原因；为空且 `Enable=false` 表示正在下载

成功与否只看 `Enable`，不再维护 pending/running/success/failed 状态机。

## 4. 指令与接口

### 4.1 指令 `relay/fetch`

| 项 | 值 |
|---|---|
| 参数 | `{"attId":123,"url":"https://...","mode":0,"hash":"sha512:...","maxSize":123}`，地址与种类随命令内联，节点无需回查 |
| 参数长度 | `NodeCommand.Argument` 列为 500 字符，因此创建任务时地址上限 400 字符 |
| 预期校验 | `hash` 可带 `md5:`/`sha512:` 前缀，缺省按 MD5；为空不校验。`maxSize` 为 0 表示不限制 |
| 文本模式回包 | `RelayTextReply { State, ContentType, Length, Content, Message }` |
| 文件模式回包 | `started`，后台下载完成后上传 |

### 4.2 StarServer 接口

| 接口 | 鉴权 | 说明 |
|---|---|---|
| `POST /Upload/File?attId=&commandId=&hash=` | 节点令牌 | multipart 上传；附件必须存在、`Enable=false`、分类属于中转、派发节点等于当前节点 |
| `POST /Upload/Fail` | 节点令牌 | 上报失败，body 为 `RelayFailureModel`，回写任务与命令状态 |

> 上传只有一种语义：交付平台派给自己的任务。平台先插入停用附件拿到 attId，所以“存在 + 停用 + 分类 + 派发节点”就是完整授权，不需要任何白名单，节点也无法凭空往附件表写文件。
>
> 控制器命名为 `Upload` 而不是 `File`：静态文件缓存路径是 `/files`，ASP.NET Core 路径段不区分大小写，`/File/**` 会被静态文件中间件截获。

## 5. 三种使用方式

### 5.1 任意文件

管理端“资源中转”页填写 URL → 插入 `Attachment{Category=Relay, Enable=false}` 占位 → 内联下发 `relay/fetch` → 中转节点下载并上传 → 附件 `Enable=true`，可用 `/cube/file?id=` 下载。

### 5.2 网页 / JSON 文本

选择“抓取网页”，分类为 `RelayText`。中转节点直接 GET 目标地址，把内容放进 `CommandReply.Data` 返回；平台把内容保存为 `.html/.txt/.json` 附件并立即置 `Enable=true`，可在页面预览。默认上限 512KB（内容要随命令回包经 WebSocket 上行，留出一半余量，避免超过消息帧上限；更大的页面改用文件模式）。文本任务不接受文件上传。

### 5.3 文件缓存自动回源（.NET 运行时、Agent 安装包）

1. 平台把 `PluginServer` 配成 `{平台}/files`，节点安装 .NET 运行时、下载 Agent 包时请求 `/files/dotnet/xxx`、`/files/star/xxx`。
2. `CacheFileProvider` 本地没有、上游也取不到时，调用 `RelayService.EnsureCacheFileAsync(subpath)`；`dotnet/` 下的安装包按文件名查包表拿外网来源，其余文件按 `PluginServer` 拼出地址。
3. 平台建 `Attachment{Category=RelayCache}` 任务并下发指令；中转节点下载后上传，平台把文件复制到 `FileCache/subpath`。
4. 首次请求最多同步等待 30 秒；超时返回 404，后台继续下载，下一次请求直接命中。

`NodeService.CheckDotNet` 原本就用 `/files/dotnet/` 作为默认源，因此 .NET 自动推送无需改动即可受益。

### 5.4 集群同步

上传只发生在 StarServer，文件落在共享 `UploadPath`；`/files` 由 StarServer、StarWeb、WebApi 各自提供，各自有一份本地 `FileCache`。因此上传成功后：

1. `FileUploadService` 调用分布式文件存储的 `IFileStorage.PublishNewFileAsync(att.Id, att.FilePath)`——与魔方附件上传、发布包上传用的是同一条“新文件”广播（Topic `{集群}-NewFile`），不新增任何主题。
2. 各实例既有的文件存储订阅者把附件同步到本地/共享上传目录；随后 `/files` 未命中时会先查已启用的 `RelayCache` 附件，能复制就直接命中，不会重复派发中转任务。
3. 文件存储未启用或总线未就绪时静默降级，`/files` 仍可通过中转回源补齐，只是多一次下载。

## 6. DotNet 同步与安装包

- **元数据**：`DotNetSyncService` 先直连官方 `releases.json`；直连失败且配置了中转节点时，用中转的文本模式抓取 JSON 再解析。
- **安装包按需回源**：推送框架时，若配置了中转节点且包来源是外网地址，`NodeFrameworkController` 改发平台地址 `/files/dotnet/{fileName}`。节点首次请求时由中转回源并缓存，不再一次性镜像全部历史包。
- **手工推送**：`NodeFrameworkController` 会把来源补成绝对地址，并对 `/cube/file` 附加短时下载令牌；节点侧 `NetRuntime` 能识别“直链文件”和“目录”两种地址，直链不再重复拼接文件名。

## 7. 配置

### 7.1 StarServerSetting

只有一个配置项：

| 配置 | 默认值 | 说明 |
|---|---|---|
| `RelayNodes` | 空 | 可上外网的节点编码列表，逗号分隔，按顺序轮流使用在线节点；留空即关闭资源中转 |

其余参数都是内置常量，不需要也不允许调：单文件上限 1GB、文本上限 512KB、单任务超时 300 秒、缺文件同步等待 30 秒、失败换节点重试 2 次、源地址上限 400 字符、哈希上限 200 字符、地址只允许 http/https 且拒绝本机回环。

### 7.2 Agent 侧（无需配置）

Agent 侧无需任何配置。收到 `relay/fetch` 就执行，因为“谁可以当中转节点”由平台 `RelayNodes` 决定，取消授权只需把节点从该列表移除。并发上限 2、单任务超时 600 秒、暂存目录 `%TEMP%/StarRelay`（1 天前残留自动清理）都是内置常量，不对外暴露配置。

## 8. 部署与使用

1. 办公电脑安装 StarAgent，登录内网平台，保持在线。
2. 在**实际提供 `/files` 的应用**里填 `RelayNodes=<该节点编码>`（多个用逗号分隔，按优先级排序）。三套应用各读自己的配置文件：至少要给 StarServer 填；如果节点请求的 `/files` 落在 StarWeb/WebApi，它们也要填同一个值，否则那边只能复用已同步的文件，无法主动回源。
3. 每个会下发 `relay/fetch` 的应用（StarServer/StarWeb/StarWebApi）都要放行控制节点：应用管理里勾选 `AllowControlNodes`，或把 `AllowControlNodesWhenEmpty` 设为 true。下发 `relay/fetch` 与 WOL 走同一条安全约束，未放行时任务会直接失败并提示无权限。
4. 需要从平台取运行时/安装包时，把 `PluginServer` 配成 `{平台地址}/files`。
5. 任意文件：打开“节点管理 → 资源中转”，填源地址，点“下载文件”。
6. 网页/JSON：填源地址，点“抓取网页”，在列表里点“预览”。
7. 失败任务会在列表里显示状态与消息，可点“重试”；巡逻服务每 30 秒扫描超时任务并自动换节点。

## 9. 安全

- 只有 `RelayNodes` 中配置的节点会收到 `relay/fetch`；移动端、Go/Rust/C++ 原生代理与部署代理默认排除。
- 上传必须同时满足四条：附件存在、`Enable=false`、分类属于 `Relay/RelayCache`、`Remark.Node` 等于当前节点编码。附件表与 Cube 文件管理共用，分类校验避免误写其它停用附件。
- 内联地址限定 400 字符，只允许 http/https，拒绝本机回环；平台不会把令牌发给外网目标，下载使用独立 `HttpClient`。
- 平台已知目标哈希或大小时一并下发，节点边下边校验；不匹配直接丢弃临时文件并上报失败，坏文件不会进入平台。
- 中转节点通常位于办公网，能访问内网服务。平台管理员本来就能给节点下发命令，因此不额外限制目标域名；真要收紧，应在办公电脑的出口网络做限制。
- 附件下载仍走现有短时令牌 `DownloadTokenService`，`/files` 仍有 `FileCacheWhiteIP`。

## 10. 测试

- `Stardust.Tests/Relay/RelayManagerTests`：内联参数解析、文件模式下载上传、文本模式直返、失败上报、缺参数报错、哈希不匹配与超限丢弃。
- `Stardust.Tests/Relay/NetRuntimeDirectTests`：直链不再拼接文件名、目录仍然拼接。
- `Stardust.ServerTests/Relay/RelayServiceTests`：URL 规则与长度、路径规范化、状态 JSON 往返、缓存落盘、空节点直接放弃。
- `Stardust.ServerTests/Relay/FileUploadTests`：归属节点上传成功、越权节点拒绝、非中转分类拒绝、未派发拒绝、文本任务拒绝。
- 回归：`DotNetSyncTests`、`DotNetSyncDbTests`、`DownloadSourceHelperTests`、`LocaleConsistencyTests`。

## 11. 常见问题

**Q：平台没有中转节点在线怎么办？**
创建任务会直接失败并提示；`/files` 立即 404，不会空等。

**Q：首次访问 `/files/dotnet/xxx` 很慢？**
首次需要等中转下载，最多同步等待 30 秒；超时后后台继续，下一次命中。并发回源限制为 2 个。

**Q：大文件会不会占用双份空间？**
`RelayCache` 模式会在附件表和 `FileCache` 各存一份。安装包场景可接受；后续可改为硬链接或直接以文件缓存为准。

**Q：下载到坏文件怎么办？**
平台已知目标哈希或大小时随命令下发，节点边下边校验；不匹配就丢弃临时文件并上报失败，坏文件不会上传，巡逻服务随后换节点重试。

**Q：为什么不用新表存任务？**
本次明确约束不新增表。任务状态放在附件 `Remark`，执行记录复用 `NodeCommand`；任务量增大后可平滑迁移到独立表。
