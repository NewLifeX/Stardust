# NewLife.Stardust - 星塵分散式平台

![GitHub top language](https://img.shields.io/github/languages/top/newlifex/stardust?logo=github)
![GitHub License](https://img.shields.io/github/license/NewLifeX/Stardust?logo=github)
![NuGet Downloads](https://img.shields.io/nuget/dt/NewLife.Stardust?logo=nuget)
![NuGet](https://img.shields.io/nuget/v/NewLife.Stardust?logo=nuget)
![NuGet prerelease](https://img.shields.io/nuget/vpre/NewLife.Stardust?label=dev%20nuget&logo=nuget)
[![test](https://github.com/NewLifeX/Stardust/actions/workflows/test.yml/badge.svg?branch=master)](https://github.com/NewLifeX/Stardust/actions/workflows/test.yml)
[![locales](https://img.shields.io/badge/locales-31-2ea44f?logo=dotnet)](Doc/多语言本地化.md)
![platform](https://img.shields.io/badge/platform-Windows%20%7C%20Linux%20%7C%20macOS%20%7C%20Android%20%7C%20iOS-blue)
![arch](https://img.shields.io/badge/arch-x64%20%7C%20arm64%20%7C%20riscv64%20%7C%20s390x-orange)
[![contributors](https://img.shields.io/github/contributors/NewLifeX/Stardust?logo=github)](https://github.com/NewLifeX/Stardust/graphs/contributors)

<!-- lang:start -->
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Italiano](README.it.md) | [Nederlands](README.nl.md) | [Polski](README.pl.md) | [Türkçe](README.tr.md) | [Bahasa Indonesia](README.id.md) | [فارسی](README.fa.md) | [한국어](README.ko.md) | [Tiếng Việt](README.vi.md) | [العربية](README.ar.md) | [ไทย](README.th.md) | [Bahasa Melayu](README.ms.md)
<!-- lang:end -->

> ⚠️ 本翻譯可能落後，以 [English README](README.md) 為準。

**星塵（Stardust）** 是一體化分散式服務與維運平台：節點管理、應用中心、設定中心、註冊中心與服務探索、監控中心（鏈路追蹤與 APM）、發佈中心（管線、灰度與回滾），並延伸出閘道管理、分層看板、MCP 工具服務與 AI 對話能力；支援服務自動註冊探索、負載平衡、動態伸縮與故障轉移。應用服務猶如宇宙中的塵埃，而作為應用服務承載體的電腦節點是為星星，星星與塵埃構成整個浩瀚星空，即為星塵！

![星塵分散式](Doc/星尘分布式.png)

示範系統：[http://star.newlifex.com](http://star.newlifex.com)

**目錄**：[快速開始](#快速開始) · [主要功能](#主要功能) · [生態版圖](#生態版圖) · [文件](#文件) · [參與貢獻](#參與貢獻) · [團隊](#團隊) · [授權條款](#授權條款)

## 快速開始

### 安裝

- 原始碼：clone 本儲存庫，使用 Visual Studio / Rider / `dotnet build` 直接編譯
- NuGet：`NewLife.Stardust`（核心）；`NewLife.Stardust.Extensions`（ASP.NET Core 擴充，傳遞引用核心套件）

```bash
dotnet add package NewLife.Stardust
```

```bash
dotnet add package NewLife.Stardust.Extensions
```

### 最小示例

```csharp
var client = new StarClient("http://star.newlifex.com:6600") { AppId = "app" };
client.Start();
```

### 啟動平台

1) 啟動 StarServer：

```
cd Stardust.Server
dotnet run
```

2) 啟動 StarWeb：

```
cd ../Stardust.Web
dotnet run
```

首次執行自動建立資料庫與資料表（預設 SQLite / 可設定 MySql / SqlServer / PostgreSql / Oracle / 達夢 等；在 `*.config` / `appsettings.*` 或環境變數中設定連接字串）。

### 部署 StarAgent 到業務節點

```
cd StarAgent
# 直接執行（偵錯）
dotnet run
# 或發佈後安裝為系統服務（範例）
dotnet publish -c Release -o publish
# Windows: StarAgent.exe -install
# Linux:   chmod +x StarAgent && ./StarAgent install
```

設定 StarServer 位址後，節點會在平台顯示。

#### 其它平台

```
# macOS 自包含套件（osx-x64 / osx-arm64）
cd Tools && build-agent-osx.bat

# Android 簡化代理（需 Android workload）
dotnet build StarAgent.Android/StarAgent.Android.csproj -c Release
# 產物：Bin/Agent/mobile/android/com.newlife.staragent-Signed.apk
pwsh StarAgent.Android/pack-android.ps1 -Mode Aot
pwsh StarAgent.Android/run-android.ps1 -Smoke

# iOS 極簡代理（需 macOS + Xcode）
bash StarAgent.iOS/run-ios.sh
```

> 行動端受系統限制：Android 需要前景服務與電池白名單；iOS 只能間歇在線（前景與 BGTask 喚醒時上報），不支援程序守護與遠端發佈。詳見 [NODE-StarAgent架構](Doc/NODE-StarAgent架构.md)。

### 建立應用 (StarWeb)

- 在「應用管理」中新建應用，產生 AppId / Secret
- 可設定分類、專案(Project)、預期連接埠、心跳策略等

### 業務應用接入

引用套件：

```
dotnet add package NewLife.Stardust.Extensions
```

在 Program / Startup：

```csharp
var builder = WebApplication.CreateBuilder(args);

// 一行接入：連接星塵平台、注入追蹤中介軟體，並啟用
// HttpClient / WebApi / 資料庫 / Redis 自動埋點。
var star = builder.Services.AddStardust("OrderService");

var app = builder.Build();
// app.UseStardust(); // 選用：需要自訂中介軟體順序時再顯式呼叫
app.RegisterService("OrderService"); // 註冊到星塵
// app.ConsumeService("UserService"); // 選用：消費其它服務
app.Run();
```

執行後即可在 StarWeb 看到執行個體在線、效能指標與呼叫鏈。

### 多語言SDK支援

除了 .NET SDK，星塵還提供多語言SDK支援：

| SDK | 說明 | 文件 |
| --- | --- | --- |
| JavaScript（瀏覽器） | UMD 單檔，登入/心跳效能/頁面與介面埋點 | [SDK/JavaScript/README.md](SDK/JavaScript/README.md) |
| JavaScript/Node.js | 登入/心跳效能/Express/Koa 埋點 | [SDK/JavaScript/README.md](SDK/JavaScript/README.md) |
| Java | Java 8+，Maven，零執行階段相依 | [SDK/Java/README.md](SDK/Java/README.md) |
| Go | Go 1.18+，APM 與設定中心 | [SDK/Go/README.md](SDK/Go/README.md) |
| Python | Python 3.7+ APM 與設定中心 | [Doc/SDK/stardust-sdk-python.md](Doc/SDK/stardust-sdk-python.md) |
| PHP | PHP 7.4+ APM 與設定中心 | [SDK/PHP/README.md](SDK/PHP/README.md) |
| Classic ASP | VBScript 登入/心跳/埋點 | [SDK/ASP/README.md](SDK/ASP/README.md) |

> 統一能力矩陣、命名與發佈計畫見 [SDK/README.md](SDK/README.md)。

**JavaScript SDK 快速範例：**

```javascript
// Node.js 環境：一行建立並啟動
const { init } = require('./SDK/JavaScript');
const tracer = init({
  server: 'http://star.example.com:6600',
  appId: 'MyApp',
  secret: 'MySecret',
  version: '1.2.3',
});

// 瀏覽器環境：推薦 loader.js 一行接入（見 SDK/README.md），也可直接呼叫 init
const webTracer = Stardust.init({
  server: 'http://star.example.com:6600',
  appId: 'MyWebApp',
  // 短期權杖由星塵簽發，應用後端不參與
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
// 自動蒐集頁面載入、路由、JS 錯誤、fetch/XHR
```

### 範本骨架

命令列中執行以下命令快速體驗NewLife元件：

```
dotnet new install NewLife.Templates
dotnet new nconsole --name test
cd test
dotnet run
```

## 主要功能

<details>
<summary><b>為什麼選擇星塵</b>（7 項）</summary>

| 優勢 | 說明 |
| --- | --- |
| 一體化 | 節點管理 / 應用中心 / 設定中心 / 註冊中心 / 服務探索 / 監控（APM）/ 發佈中心 / 閘道 / 看板 / MCP / AI 對話統一模型與介面 |
| 超輕量 | 核心庫零第三方重量級相依，單一行程即可執行，自動建立資料庫與資料表 |
| 強相容 | 同一生態覆蓋 .NET Framework 4.5 起至最新 .NET 10，多平台（Windows/Linux/macOS/Android/iOS/ARM/IoT） |
| 多語言 Agent | Go/Rust/C++ 輕量原生 Agent 可直接對接 StarServer，覆蓋無 .NET 執行階段、嵌入式與 OpenWrt 場景 |
| 高效能 | 基於 NewLife.Core & NewLife.Net 等十餘年最佳化累積，網路輸送量與序列化效能優異 |
| 極易接入 | 幾行程式碼完成接入；ASP.NET Core / Console / Service / IoT 邊緣統一方式 |
| 自帶維運 | StarAgent 守護程序 + 發佈中心（管線/灰度/回滾）+ 指標與應用日誌蒐集，極大降低分散式維運複雜度 |

</details>

<details>
<summary><b>平台核心</b>（17 項）</summary>

| 功能 | 關鍵特性 |
| --- | --- |
| 星塵代理 | StarAgent 部署在每台應用伺服器，作為系統服務守護本機應用並蒐集節點指標（CPU/記憶體/磁碟/網路/GPU），支援 Windows/Linux/macOS，並提供 Android/iOS 簡化版（註冊、心跳、指標、日誌與命令子集） |
| 節點管理 | 集中化管理多機器上的海量 StarAgent，涵蓋機房伺服器、遠端工控機與物聯網邊緣節點；提供線上離線歷史、節點資料、定位、命令下發與升級 |
| 應用中心 | 為每個應用系統分配 AppId/金鑰，集中管理線上執行個體、存取權杖、工作階段、服務消費關係與執行日誌 |
| 設定中心 | 各應用從設定中心讀取自己的設定資訊，有利於多執行個體部署與集中管理，支援環境隔離、範本繼承與推送更新 |
| 註冊中心 | 各微服務應用（服務提供者）向註冊中心上報自身服務資訊 |
| 服務探索 | 各業務應用（服務消費者）從註冊中心拉取指定服務的提供者資訊，進行分散式呼叫（不經過閘道） |
| 監控中心（APM） | 應用上報效能指標，中心建構端到端呼叫鏈與服務相依關係圖，依應用與執行個體展示 QPS/耗時/錯誤趨勢 |
| 告警管理 | 告警群組與告警紀錄，支援確認與靜默；離線節點與異常應用在看板集中呈現 |
| 發佈中心 | 在星塵主控台上發佈應用套件到多台安裝有星塵代理的應用伺服器或物聯網邊緣節點，StarAgent 負責解壓、拉起並守護程序，支援灰度發佈與一鍵回滾 |
| 管線 | 支援建立管線及執行/步驟模型，透過 webhook 自動觸發建置發佈流程，配合儲存庫 SSH 金鑰與使用者名稱密碼驗證實現自動化部署 |
| 閘道管理 | 集中管理 StarGateway 叢集、節點、路由與憑證：動態路由引擎、負載平衡、健康檢查、TLS 終止、WebSocket 代理與靜態檔案託管（SPA 回退/大檔案保護），並整合 APM 追蹤 |
| 分層看板 | 系統/專案/應用/節點四層看板與 16:9 大屏模式，支援卡片下鑽、事件流與個人化版面 |
| 資料中介 | 在同一主控台管理 MySQL 與 Redis 節點及資料（慢查詢、鍵值、訊息佇列） |
| MCP 工具服務 | 面向 LLM 與智慧體的 MCP HTTP 入口，提供權杖憑證、資源授權與稽核日誌 |
| AI 對話服務 | 下游應用復用星塵登入權杖呼叫大型語言模型，平台統一維護上游位址與金鑰，支援非串流與 SSE 串流輸出 |
| [多供應商DNS DDNS](Doc/NODE-16-阿里云DNS动态域名解析.md) | StarAgent支援動態域名解析(DDNS)，自動將節點公網IP註冊到DNS（支援阿里雲/騰訊雲(DNSPod)/優刻得(UDNS)/AWS Route53四家供應商），適用於動態IP環境 |
| .NET執行階段管理 | StarServer自動同步官方.NET發佈資訊，StarAgent支援按需安裝.NET執行階段版本，配合升級命令實現自動升級與冒煙測試回滾 |

</details>

<details>
<summary><b>架構與元件</b>（8 項）</summary>

```
+--------------------+        +-------------------+        +---------------------+
|    應用執行個體 App | <---->|  Registry/Config  | <----> |    StarServer 核心   |
| (AddStardust 擴充) |        | (服務/設定/探索)  |        |  (API & 任務/統計)   |
+---------+----------+        +---------+---------+        +----------+----------+
          |                               ^                           |
          v                               |                           v
   StarAgent (節點守護/部署/監控蒐集)     |                   StarWeb 管理介面
          |                               |                           |
       發佈部署 / 指標 / 應用日誌 -------+--- 資料儲存 (XCode ORM, 多資料庫)
```

| 元件 | 功能與典型部署 |
| --- | --- |
| StarServer | 服務平台後端（節點 / 應用 / 設定 / 註冊 / 監控 / 發佈 / 閘道 API，指標聚合與統計計算）。1~N，可橫向擴充，持久化依賴資料庫/Redis(選用) |
| StarWeb | 基於 NewLife.Cube 的管理與視覺化介面。1，可與 StarServer 同機或分離 |
| StarAgent | 安裝在每台節點主機：程序守護、遠端發佈、蒐集監控（CPU/記憶體/網路/自訂）。N（每機一執行個體），支援 Windows 服務、Linux systemd、容器或背景程序 |
| Stardust Core Library (SDK) | 客戶端 SDK，提供設定拉取、註冊探索、呼叫追蹤、效能 & 日誌上報。與業務應用同行程，透過 AddStardust/UseStardust 整合 |
| Stardust.Extensions | ASP.NET Core 擴充（AddStardust / UseStardust / RegisterService / ConsumeService）。用於業務 Web/API，暴露中介軟體與註冊/探索便捷方法 |
| 資料層 (Stardust.Data) | 基於 XCode 的實體與統計任務 |
| StarGateway / DeployAgent（選用） | 流量轉發 / 建置與分發支撐，視需求部署，可與服務探索協同 |
| Stardust.WebApi / Stardust.Web.Vue（選用） | 純 JSON API 後端與 Vue 主控台，重用 Web 區域控制器，便於前後端分離部署 |

</details>

<details>
<summary><b>監控中心</b>（4 項）</summary>

| 能力 | 說明 |
| --- | --- |
| 應用監控 | 各應用上報的效能指標，在星塵主控台視覺化展示 |
| 呼叫鏈 | 業務呼叫的端到端追蹤，例如物聯網平台遠端控制花園水泵：[傳送門](http://star.newlifex.com/trace?id=ac15452e1649035594650011be21ec) |
| 關聯圖 | 基於上報追蹤建立的服務相依關係圖 |
| TraceAnonymous | 呼叫鏈頁面支援 `TraceAnonymous` 屬性，設定後允許未登入使用者存取，適用於公開展示或示範場景 |

![應用監控](Doc/应用监控.png)
![呼叫鏈](Doc/调用链.png)
![關聯圖](Doc/关系图.png)

星塵監控介紹：[https://newlifex.com/blood/stardust_monitor](https://newlifex.com/blood/stardust_monitor)

</details>

<details>
<summary><b>設定中心</b>（4 項）</summary>

| 能力 | 關鍵特性 |
| --- | --- |
| 集中設定 | 在平台「設定中心」中為指定應用新增 Key=Value，客戶端自動下發 |
| 隔離與繼承 | 支援分環境 / 分專案設定，支援範本繼承 |
| 推送更新 | 客戶端自動長輪詢/推送更新，無需重新啟動應用 |
| 變更事件 | 修改後應用執行個體收到變更事件，可用於熱更新業務參數 |

```csharp
var star = services.AddStardust("OrderService");
var cfg = star.GetConfig();
var dbConn = cfg["Db:ConnStr"]; // 自動從平台下發
```

</details>

<details>
<summary><b>服務註冊與探索</b>（4 項）</summary>

| 能力 | 關鍵特性 |
| --- | --- |
| 註冊 | `app.RegisterService("SvcName", address: null, environment, healthUrl)` 向註冊中心上報服務執行個體 |
| 位址解析 | 未顯式 address 時自動解析本機可用位址 |
| 健康探針 | healthUrl 提供健康探針 |
| 探索 | `app.ConsumeService("SvcName")` 自動維護提供者清單，支援輪詢負載 / 故障剔除；也可透過 `ServiceProviderResolver` 自訂策略 |

```csharp
app.RegisterService("SvcName", address: null, environment, healthUrl);
app.ConsumeService("SvcName");
```

</details>

<details>
<summary><b>全鏈路追蹤與指標</b>（5 項）</summary>

| 能力 | 關鍵特性 |
| --- | --- |
| 自動 Span | SDK 內建 ITracer，進入點會自動建立 span |
| 手動 Span | 業務層需要時顯式建立 span |
| 效能計數 | QPS、耗時分佈、錯誤率 |
| 系統指標 | Agent 蒐集 CPU/記憶體/執行緒/網路 |
| 應用日誌 | 透過 NewLife.Log 上報；在「應用中心 → 應用日誌」依應用檢索 |

```csharp
using var span = star.Tracer?.NewSpan("biz:calc", new { id });
```

</details>

<details>
<summary><b>發佈中心 / 持續交付</b>（5 項）</summary>

| 步驟 | 說明 |
| --- | --- |
| 1. 建立發佈應用 | 在「發佈中心」填寫：Repository / Branch / ProjectPath / PackageFilters / 編譯參數 |
| 2. 綁定目標節點 | 綁定目標節點（StarAgent） |
| 3. 觸發建置 | 平台拉取程式碼 → 建置 → 封裝過濾 → 分發至節點 → Agent 解壓部署 → 守護執行 |
| 4. 灰度發佈 | 選擇子集節點發佈，驗證後全量 |
| 5. 回滾 | 歷史版本套件保留，可一鍵回滾 |

</details>

<details>
<summary><b>安全與權限</b>（3 項）</summary>

| 能力 | 關鍵特性 |
| --- | --- |
| 權限體系 | 繼承 NewLife.Cube 權限體系（使用者 / 角色 / 選單 / 資料權限） |
| 憑證管理 | AppId + Secret 僅在建立時可見，請妥善保存 |
| 資源隔離 | 支援按專案與分類的資源隔離 |

</details>

<details>
<summary><b>資料與儲存</b>（3 項）</summary>

| 能力 | 關鍵特性 |
| --- | --- |
| ORM | XCode（自動建表/遷移/分表/讀寫分離） |
| 資料庫 | SQLite / MySql / SqlServer / Oracle / PostgreSql / 達夢 等 |
| 資料保留 | 指標、追蹤、日誌分表儲存，長期執行自動歸檔與清理（背景排程任務） |

</details>

<details>
<summary><b>效能特性</b>（4 項）</summary>

| 特性 | 說明 |
| --- | --- |
| 高輸送量網路堆疊 | 源自 NewLife.Net |
| 零侵入 APM | 最少埋點即可統計 |
| 多級快取 | Redis 選用整合（Stardust.Server 使用 Redis 統計加速為選用） |
| 低 GC | 內部使用物件池 / 字串建置池 |

</details>

<details>
<summary><b>與常見方案對比</b>（5 項）</summary>

| 訴求 | 星塵 | 單一註冊中心 (如 Consul/Eureka) | 僅設定中心 | 傳統腳本發佈 |
| ---- | ---- | ------------------------------- | --------- | ------------ |
| 功能覆蓋 | 節點管理/應用中心/設定/註冊/探索/監控/追蹤/發佈/閘道 | 註冊 + 健康 | 設定 | 僅分發 |
| 接入複雜度 | 低 | 中 | 中 | 高 |
| 維運統一度 | 高 | 中 | 中 | 低 |
| 語言生態 | 以 .NET 為主 | 多語言 | 多語言 | 任意 |
| 遠端發佈 | 內建 | 否 | 否 | 需自建 |

*概念性對比。*

</details>

<details>
<summary><b>升級與相容</b>（3 項）</summary>

| 主題 | 策略 |
| --- | --- |
| 多目標框架 | 多目標框架同時發佈，保證舊版本應用可逐步遷移 |
| 公共 API | 新增欄位保持向後相容；刪除或變更公共 API 先標記 `[Obsolete]` |
| 升級順序 | 建議：StarServer/StarWeb → StarAgent → 業務 SDK |

</details>

<details>
<summary><b>FAQ</b>（5 項）</summary>

| 問題 | 解答 |
| --- | --- |
| 是否必須同時部署 StarServer 與 StarWeb? | 可同機；StarWeb 負責管理介面，StarServer 提供核心 API。小規模可同機部署，也可分離擴充。 |
| Agent 必須安裝系統服務嗎? | 推薦服務方式以保證當機自恢復；也可容器模式或前景偵錯執行。 |
| 支援容器 / K8s 嗎? | 支援。Agent 可作為 DaemonSet，業務 Pod 透過 SDK 接入；後續可結合 StarGateway 做入口治理。 |
| 設定熱更新需要重新啟動應用嗎? | 不需要。SDK 自動監聽，提供變更回呼。 |
| 如何自訂發佈流程? | 可擴充建置腳本或在 Repository 中附加自訂封裝腳本，再由平台執行。 |

</details>

## 生態版圖

NewLife 生態系按相依分層，各專案獨立版本、獨立發行。下面的版圖在所有 NewLife 儲存庫中逐字一致；每個專案連結到程式碼儲存庫與主 NuGet 套件。

| 專案 | 一句話定位 | 下載量 |
| --- | --- | --- |
| **基礎底座** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | 日誌、設定、快取、網路、序列化、排程與 APM 追蹤。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | 資料中介層：單表百億級、自動分表、讀寫分離，支援 10 多種資料庫。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | 高效能網路庫：單機 177 萬 pps、14.5 Gbps（TCP 1KB，2026-10 實測），400 萬 Tcp 長連線。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | 協定通訊與 RPC 框架，面向 CS 應用程式與物聯網裝置。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | 將 .NET 應用程式安裝為作業系統常駐服務：Windows 服務與 Linux systemd。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | `dotnet new` 專案範本：主控台、Web、API、服務、資料與物聯網。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **資料儲存與訊息** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | Redis 用戶端：微秒級延遲、百萬級吞吐，內建訊息佇列。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | 純受控 RocketMQ 用戶端，支援 Apache RocketMQ 與阿里雲訊息佇列。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | MQTT 用戶端與服務端，含阿里雲物聯網接入。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | C# 混合式資料庫：內嵌或網路雙模，關係型、時序、訊息佇列與 KV 於一體。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | 建構於 NewLife 資料堆疊之上的 MySql 驅動與輔助層。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | 純託管 TDengine ADO.NET 驅動：REST、WebSocket 與原生 RPC 三種連線方式，零本機相依。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | 純 C# Presto/Trino ADO.NET 驅動，零第三方相依，支援 XCode ORM 整合。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web 與分散式** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | 快速後台開發框架：權限、SSO、OAuth 服務端與 CRUD 樣板。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | 魔方前後端分離範例：WebAPI 後端 + Swagger + React/Vue/Blazor 前端。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | 分散式服務平台：節點管理、APM、設定中心、註冊中心與發佈中心。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | 分散式任務與即時資料排程平台，支援分片、重試與回溯補算。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **AI 與視覺** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | 統一接入 46 家大模型服務商，附帶開箱即用的 ChatAI Web 對話應用。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | 純託管影像基礎庫：像素模型、編解碼契約、繪製與中繼資料，零原生相依。 | — |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | 視覺演算法庫：OCR、條碼、目標偵測與人臉辨識，建構於 NewLife.Imaging 之上。 | — |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | 面向 .NET 的表格機器學習：把資料庫表與 Excel 變成可部署的預測與分類模型。 | — |
| **工業與物聯網** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | 物聯網標準庫，定義通訊協定契約與裝置抽象。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | 建構於 NewLife.IoT 之上的 Modbus TCP/RTU/ASCII 實作。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | 建構於 NewLife.IoT 之上的西門子 PLC 協定。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | 建構於 NewLife.IoT 之上的歐姆龍 PLC 協定。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | 建構於 NewLife.IoT 之上的三菱 Melsec PLC 協定。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | 施耐德 PLC 通訊驅動，基於 Modbus TCP。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | 工業資料存取的 OPC 用戶端。 | — |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | BACnet 樓宇自動化協定堆疊。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | 超低功耗物聯網遠端通訊協定 LoRaWAN。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | 開源輕量級物聯網平台，含閘道與裝置管理。 | — |
| **車聯網** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | JT/T 808 車輛定位協定：70+ 訊息體，涵蓋 2011/2013/2019 三個版本。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | JT/T 809 部標平台互聯協定，面向運輸管理部門。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | JT/T 1078 車載視訊：RTP 解析、FLV/fMP4 轉封裝與直播推送。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **領域元件** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | 一個套件涵蓋 Excel、Word、PPT、PDF 等 15+ 文件格式。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | 跨平台音訊：編解碼、裝置 IO、DSP、容器與串流處理。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | 視訊編解碼、封裝格式、影格處理與串流。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | 百度／高德／騰訊／天地圖統一介面，支援地理編碼與座標轉換。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | IPv4 歸屬地：離線記憶體映射資料庫 + 線上 API 雙來源。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | 中國假期識別庫：內建每年假期與調休資料，支援農曆節日，完全離線。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **工具與產品** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | 開發者工具箱：網路、序列埠、加解密、正規表示式、Modbus 與 MQTT。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | 單元測試擴充庫：測試基類、資料驅動與相依性注入輔助。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | 自架 Git 原始碼管理系統。 | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | 從較舊的宿主啟動時，自動安裝相符的 .NET 執行階段。 | — |

> 徽章取各專案主套件；主題套件、擴充套件與衛星套件見對應 NuGet 頁面。未在表中列出的 30 多個套件（FTP、Office 擴充、各類協定驅動等）見 [NewLifeX 組織](https://github.com/NewLifeX) 與 [newlifex.com](https://newlifex.com)。

## 文件

### 📋 核心文件（三件套）
| 文件 | 說明 |
|------|------|
| [需求文件](Doc/需求文档.md) | 願景、核心目標、功能需求、暫緩清單（v3.2） |
| [功能清單](Doc/功能清单.md) | 全部功能實現/測試/註解狀態追蹤（v3.2） |
| [架構設計](Doc/架构设计.md) | 架構文件總索引，連結各元件架構（v3.2） |

### 🏗️ 主要元件架構
| 文件 | 說明 |
|------|------|
| [StarServer 架構](Doc/SVR-StarServer架构.md) | 服務端核心（應用/設定/註冊/日誌/平台/基礎能力） |
| [NODE-StarAgent 架構](Doc/NODE-StarAgent架构.md) | 節點代理守護/監控/發佈 |
| [SDK-分散式核心SDK架構](Doc/SDK-分布式核心SDK架构.md) | 客戶端 SDK（設定/追蹤/註冊探索） |
| [APM-監控系統架構](Doc/MONITOR-监控系统架构.md) | APM 監控子系統詳細架構 |
| [PUB-遠端發佈架構](Doc/DEPLOY-远程发布架构.md) | 遠端發佈子系統詳細架構 |
| [GW-閘道架構](Doc/GATEWAY-网关架构.md) | 閘道總架構 |

### 🔧 子模組文件
| 文件 | 說明 |
|------|------|
| [NODE-9-指令下發](Doc/NODE-9-指令下发.md) | NODE-9 命令下發流程（WebSocket 雙通道） |
| [StarAgent.Native 協定規範](StarAgent.Native/spec/protocol.md) | Go/Rust/C++ 原生 Agent 協定、Schema 與一致性測試 |
| [APM-3-鏈路追蹤統計](Doc/MONITOR-3-链路追踪统计.md) | APM-3 追蹤統計效能瓶頸與最佳化 |
| [NODE-15-StarAgent遠端部署](Doc/NODE-15-StarAgent远程部署.md) | NODE-15 遠端部署方案 |
| [NODE-16-阿里雲DNS動態域名解析](Doc/NODE-16-阿里云DNS动态域名解析.md) | NODE-16 動態域名解析 |
| [NODE-14-防火牆管理](Doc/NODE-14-防火墙管理.md) | NODE-14 防火牆連接埠管理 |
| [PUB-21-分散式檔案儲存](Doc/DEPLOY-21-分布式文件存储.md) | 檔案儲存設計 |
| [PUB-23-管線部署流程](Doc/DEPLOY-23-流水线部署流程.md) | 管線編譯→上傳→部署流程 |
| [PUB-19-應用套件規範](Doc/DEPLOY-19-应用包规范.md) | 應用套件格式與規範 |
| [PUB-25-應用套件管理](Doc/DEPLOY-25-应用包管理.md) | 企業內部應用套件：後台上傳 zip + star.json，節點用 star 命令拉取、安裝、啟停 |
| [SVR-8-遠端命令執行安全](Doc/SVR-8-远程命令执行安全.md) | 安全方案 |
| [PUB-20-部署代理](Doc/DEPLOY-20-部署代理.md) | 部署代理使用說明 |
| [GW-8-閘道使用指南](Doc/GATEWAY-8-网关使用指南.md) | 閘道使用說明 |
| [NODE-17-程序管理](Doc/NODE-17-进程管理.md) | 程序啟動與守護 |
| [NODE-行動端代理](Doc/NODE-移动端代理.md) | Android/iOS 簡化代理、建置與冒煙 |
| [MCP-MCP架構](Doc/AI-MCP架构.md) | MCP HTTP 服務架構 |
| [MCP-1-token管理](Doc/AI-MCP-1-token管理.md) | MCP Token 憑證管理 |
| [MCP-2-action擴充](Doc/AI-MCP-2-action扩展.md) | MCP Action 擴充指南 |
| [MCP-3-客戶端接入](Doc/AI-MCP-3-客户端接入.md) | MCP 客戶端接入指南 |
| [AI-AI對話介面](Doc/AI-对话接口.md) | 下游應用大型語言模型對話介面（OpenAI 相容，登入權杖作 `api_key`，非串流與 SSE 串流） |

> 📖 完整文件（中文）見 [儲存庫文件](Doc)

## 參與貢獻

### 建置與測試

```bash
dotnet build 星尘.slnx -c Release
dotnet test 星尘.slnx -c Release --no-build
```

- 支援 VisualStudio（最新正式版）開啟方案編譯，也相容 `dotnet build` 命令列編譯；專案檔摒棄複雜功能以追求簡單易用，真正做到開箱即用。
- 公開強式命名憑證 `newlife.snk`，以支援獨自編譯替換組件。
- CI：`.github/workflows/test.yml` 建置方案並執行全量測試。

### 發佈

推送 `v` 前綴標籤觸發 `.github/workflows/publish.yml`。工作流程建置 `星尘.slnx`，封裝 `Stardust`、`Stardust.Extensions` 與 `DeployAgent`，並推送到 NuGet.org 與 GitHub Packages。

### 回饋

- 提交前確保 `dotnet build` 與相關測試通過，遵循儲存庫的程式碼風格與提交訊息約定。
- 透過 [Issue](https://github.com/NewLifeX/Stardust/issues) 回饋缺陷與建議；歡迎 Star 與 PR。

## 新生命開發團隊

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

新生命團隊成立於 2002 年，二十餘年專注 .NET 與物聯網技術生態，主導開源專案近百個（生態版圖收錄 44 個主幹專案），為電力、物流、醫療、工控、網際網路等行業提供軟硬體一體化解決方案；以「學無先後達者為師」為信條。

開源元件在 NuGet 累計下載 <!--nuget-total:start-->6.48M<!--nuget-total:end--> 次（全生態口徑，截至 2026-10）。

網站：https://newlifex.com · 開源組織：https://github.com/NewLifeX

<details>
<summary>微信公眾號：智能大石头（掃碼關注）</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## 授權條款

本專案基於 [MIT](https://github.com/NewLifeX/Stardust/blob/master/LICENSE) 協議開源。NewLife元件由社群共創20多年，使用MIT開源協議，**任何人可任意修改並再次發行**（無需聲明來源）！許多企業基於此建置內部開發框架時，甚至可透過批次替換原始碼中所有`NewLife`字串為貴公司名實現私有化客製。

歡迎 Star / Fork / Issue / PR，共建更完善的 .NET 分散式基礎設施。
