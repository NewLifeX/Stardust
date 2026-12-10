# DEPLOY-32 内网 NuGet 源

> 自建 NuGet 服务端：管理员在 StarWeb 后台上传 nupkg，StarServer 以 NuGet V3 协议对内网开发机提供还原与安装。适用于包体积大（20MB+）、不宜上传公共源的内部包。

## 1. 结论与定位

- **服务端**：`Stardust.Server`（StarServer，默认端口 6600）。只读端点匿名，与 `PackageController` 一致。
- **管理端**：`Stardust.Web`（StarWeb）「部署管理 → NuGet包」，菜单 90。
- **数据源**：`NuGetPackage` 表（`Stardust` 连接），文件走附件 `/cube/file`。
- 不做 `dotnet nuget push`：管理员只在后台上传，避免给开发机分配写权限。

## 2. 数据表 `NuGetPackage`

`Stardust.Data/Deployment/Model.xml`，主键 `Int32` 自增，唯一索引 `(PackageId, Version)`。

| 字段 | 说明 |
|------|------|
| `PackageId` | 包名（nuspec `id`），统一小写存储 |
| `Version` | 版本（nuspec `version`） |
| `Title`/`Description`/`Authors`/`Tags` | 来自 nuspec，Tags 逗号分隔 |
| `Dependencies` | JSON 数组，`{TargetFramework, Id, VersionRange}` |
| `TargetFrameworks` | 逗号分隔，取自依赖分组与 `lib/{tfm}` |
| `Size`/`Hash`/`Source` | nupkg 大小、MD5、`/cube/file?id=xxx.nupkg` |
| `Downloads`/`LastDownload` | 下载计数 |
| `Enable` | 停用后不再出现在版本列表与搜索中 |
| `ProjectId` | 项目作用域，与发布中心共用 `ProjectScopedEntityController` |

解析工具：`Stardust.Data/Deployment/NuGetPackageHelper.cs`，用 `ZipArchive` 读根级 `*.nuspec`，命名空间无关（兼容任意 nuspec 版本）。

## 3. 后台使用

1. StarWeb 「部署管理 → NuGet包 → 添加」。
2. 选择 `.nupkg` 上传。上传后自动解析包名、版本、作者、标签、依赖与目标框架；解析失败会删除已写入的附件并提示。
3. 同包名同版本已存在时拒绝重复上传；需升级版本请用新版本号重新打包。
4. 列表可下载、停用、删除；删除时同步删除附件。

## 4. 客户端接入

```text
# 内网任意开发机或 CI
dotnet nuget add source http://starserver.company.local:6600/nuget/v3/index.json -n company-nuget
```

- `dotnet restore`、`dotnet add package`、Visual Studio 包管理器（含删选浏览）均可使用。
- StarServer 若走 HTTPS，则不需要 `--allow-insecure-connections`；HTTP 明文需加该参数（NuGet 会提示 NU1803）。
- 建议在仓库根目录 `nuget.config` 固化源，供团队与 CI 共享。

## 4.1 上游缓存桥接（NewLife.* 等公共包）

内网开发机直连 nuget.org 往往很慢，可让本平台做一层缓存代理：本地没有、但命中通配符的包，首次请求时回源公共源下载并落盘，其后由内网高速下发。

| 配置项 | 默认值 | 说明 |
|--------|--------|------|
| `NuGetUpstream` | `https://api.nuget.org/v3/index.json` | 上游源，留空即关闭桥接 |
| `NuGetUpstreamPackages` | `NewLife.*` | 允许缓存的通配符，逗号或分号分隔、大小写不敏感，如 `NewLife.*;MySql.Data.*`；留空即不缓存 |

工作方式：

- 客户端请求 `package/{id}/index.json` 时，本地无版本 → 拉上游注册索引 → 逐个下载全部版本 nupkg 到 `{UploadPath}/nuget/upstream/{id}/{version}/`，登记 `NuGetPackage` 表，再返回版本列表。
- 客户端下载时直接由本平台下发文件（不经跳转），大包只走内网一次。
- 多实例并发下载同一版本用分布式锁去重（Redis 缓存时天然多机共享）；上游无此包时负缓存 10 分钟。
- `GET /nuget/v3/warm/{id}` 可手动预热：一次请求就把该包全部版本拉到内网，适合发布前置缓存。
- 搜索会把命中通配符的上游包名一并列出，首次安装时再回源。

安全边界：只对配置的通配符回源，避免成为任意包的开放代理；缓存目录与包表随平台部署迁移。

## 5. 接口清单（只读，匿名）

| 端点 | 作用 |
|------|------|
| `GET /nuget/v3/index.json` | 服务索引 |
| `GET /nuget/v3/package/{id}/index.json` | 版本列表 |
| `GET /nuget/v3/package/{id}/{version}/{id}.{version}.nupkg` | 下载（302 到 `/cube/file`，累加计数） |
| `GET /nuget/v3/package/{id}/{version}/{id}.{version}.nuspec` | 包内 nuspec，读取后缓存 1 小时 |
| `GET /nuget/v3/search?q=&skip=&take=` | 搜索（VS 删选用） |
| `GET /nuget/v3/registration/{id}/index.json` | 注册索引（包详情与版本历史） |
| `GET /nuget/v3/warm/{id}` | 预热缓存：一次拉取上游该包全部版本 |

## 6. 实现位置

- 数据：`Stardust.Data/Deployment/NuGet包.cs`、`NuGet包.Biz.cs`、`NuGetPackageHelper.cs`
- 后台：`Stardust.Web/Areas/Deployment/Controllers/NuGetPackageController.cs`、`Views/NuGetPackage/_Form_File.cshtml`
- 服务：`Stardust.Server/Controllers/NuGetController.cs`、`Services/NuGetService.cs`、`Services/NuGetUpstreamService.cs`

## 7. 测试

- `Stardust.Tests/Deployment/NuGetPackageHelperTests.cs`：nuspec 元数据、依赖分组、目标框架、缺 nuspec、缺 id、依赖序列化往返、平铺命名。
- `Stardust.ServerTests/Controllers/NuGetControllerTests.cs`：服务索引、版本列表（仅启用）、404、注册索引、搜索取最新版本、下载重定向与计数。
- `Stardust.ServerTests/Services/NuGetUpstreamMatchTests.cs`：通配符 `NewLife.*` / 逗号与分号多模式 / `*` / `?` 匹配与大小写敏感。

## 8. 已知边界

- 只支持后台上传与上游缓存，不支持 `dotnet nuget push`。
- 上游缓存按包拉取全部版本，版本很多的包首次请求会较慢，可用 `warm/{id}` 预跑。
- 包量按几十到几百规模设计，搜索全量分组取最新；超大源（万级）需改为数据库分组查询。
- 不校验包签名；内网源默认信任后台管理员上传的内容与配置的上游源。

