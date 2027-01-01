# Stardust - Stardust 分散サービスプラットフォーム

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
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Italiano](README.it.md) | [Nederlands](README.nl.md) | [Polski](README.pl.md) | [Türkçe](README.tr.md) | [Bahasa Indonesia](README.id.md) | [فارسی](README.fa.md) | [한국어](README.ko.md) | [Tiếng Việt](README.vi.md) | [العربية](README.ar.md) | [ไทย](README.th.md) | [Bahasa Melayu](README.ms.md)
<!-- lang:end -->

> ⚠️ この翻訳は古い場合があります。基準は [英語版 README](README.md) です。
> ℹ️ この翻訳の構成は古い場合があります。基準は[英語版 README](README.md)です。

Stardust は、ノード管理、アプリケーション センター、構成センター、レジストリとサービス検出、監視 (トレースと APM)、リリース センター (パイプライン、カナリア、ロールバック)、ゲートウェイ、階層ダッシュボード、MCP ツール サービスを備えた統合型の分散サービス運用プラットフォームです。

## インストール

```bash
dotnet add package NewLife.Stardust
```

## クイックスタート

```csharp
var client = new StarClient("http://star.newlifex.com:6600") { AppId = "app" };
client.Start();
```

<details>
<summary><b>主な機能</b> (6)</summary>

- ノード管理とアプリケーション接続を 1 つのコンソールで
- プッシュ配信に対応した構成センター、レジストリとサービス検出
- トレースと APM、アラート、階層ダッシュボード
- リリース センター：パイプライン、カナリア リリース、ワンクリック ロールバック
- ゲートウェイ、MySQL/Redis データ ミドルウェア、MCP ツール サービス
- .NET と多言語向けの 1 行 SDK、軽量でセルフホスト

</details>

## ドキュメント

> 📖 詳細ドキュメント（中国語）： [リポジトリ内ドキュメント](Doc)

## エコシステムマップ

NewLife エコシステムは依存関係に基づいて階層化され、各プロジェクトは独立したバージョン管理とリリースを行います。以下のマップはすべての NewLife リポジトリで逐語的に同一であり、各プロジェクトはコードリポジトリと対応する NuGet パッケージにリンクしています。

| プロジェクト | 概要 | ダウンロード数 |
| --- | --- | --- |
| **基盤** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | NewLife エコシステムの基盤となるコアライブラリ：ログ、構成、キャッシュ、ネットワーク、シリアライズ、スケジューリング、APM トレーシングを統一的に提供し、高性能と低アロケーションを両立します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | 高性能 .NET データミドルウェア：多層キャッシュ、自動シャーディング、型付きクエリにより単一テーブルで数百億件級のデータを支え、数十種類のデータベースに対応します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | 高性能 .NET ネットワーク通信ライブラリ：TCP/UDP と SRMP プロトコルに対応し、単一マシンで 177 万 pps、400 万の長接続を実測しました。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | 統一された .NET リモート通信フレームワーク：SRMP、HTTP、WebSocket 上で RPC、ストリーミング配信、デバイスへのコマンド送信、自動更新を提供します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | 長時間稼働する .NET アプリケーション向けのクロスプラットフォームサービスフレームワーク：プログラムをシステムサービスとしてインストールし、起動・停止、監視、再起動、自動復旧を統一的に提供します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | NewLife プロジェクト向けの dotnet new テンプレート集：管理画面、Web API、データレイヤー、バックグラウンドタスク、システムデーモン、ネットワークサービスを網羅します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **データとメッセージング** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | 高性能 .NET Redis クライアント：マイクロ秒級の遅延を実現し、接続プールとメッセージキューを内蔵。Alibaba Cloud、Tencent Cloud、Huawei Cloud の Redis にも対応します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | 純マネージド .NET RocketMQ クライアント：Remoting と gRPC の両プロトコルに対応し、サードパーティ依存はゼロ。Apache RocketMQ と複数のクラウドメッセージキューに適合します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | サードパーティ依存ゼロの MQTT プロトコル実装：1 つのパッケージでクライアントと Broker を提供し、3.1 から 5.0 までをカバー。クラスタリング、ブリッジ、ルールエンジンを内蔵します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | 純 C# 製ハイブリッドデータベース：組み込みとネットワークの 2 モードで動作し、1 つのエンジンに関係型、時系列、メッセージキュー、キーバリューストアを統合。フォルダーをコピーするだけでバックアップと移行ができます。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | 純 C# かつサードパーティ依存ゼロの MySQL ADO.NET ドライバー：パイプライン化された一括書き込みとエンドツーエンドの非同期処理でスループットを高め、XCode と EF に対応します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | 純 C# 製 TDengine ADO.NET ドライバー：アドレスに応じて REST、WebSocket、ネイティブ RPC を自動選択し、前の 2 つはローカルの動的ライブラリが不要です。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | 純 C# かつサードパーティ依存ゼロの ADO.NET ドライバー：1 つのパッケージで PrestoDB と Trino に対応し、XCode を優先的にサポート。読み取り専用の EF Core/EF6 も利用できます。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web と分散** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | .NET 向けの管理画面を高速開発するための基盤：エンティティを定義するだけで、ユーザー権限と標準 API を備えた管理画面が得られます。SSO、OAuth サーバー、マルチテナント機能を内蔵します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.Vue](https://github.com/NewLifeX/NewLife.Cube/tree/master/NewLife.Cube.Vue) | Cube の Vue 3 + Element Plus フロントエンドスキン：バックエンドでコントローラーとフィールドのメタデータを定義すると、すぐに使える CRUD 画面が得られ、部分的な上書きとマイクロフロントエンドへの組み込みに対応します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.Vue?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.Vue) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | Cube の React 19 + Ant Design 6 フロントエンドスキン：バックエンドのフィールドメタデータに従って一覧とフォームを生成し、NewLife.Cube と組み合わせてパッケージを参照するだけで完全な管理画面が得られます。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | 分散アプリケーションの登録・検出、構成、監視、リリース、ゲートウェイを 1 つのプラットフォームに集約。アプリケーションは 2 行のコードを追加し、ノードにはエージェントを 1 つインストールするだけで接続できます。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | 純 .NET 製の分散タスクスケジューリングとリアルタイムデータ計算プラットフォーム：大きなタスクを並列シャードに分割し、失敗時は自動リトライ。ビジネス側は Handler を 1 つ書くだけです。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **AI・UI・ビジョン** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | .NET 向けのオープンソース AI 基盤ライブラリ：統一された IChatClient インターフェイスで 47 社のモデルサービスプロバイダーに接続し、関数呼び出し、MCP、マルチモーダル、マルチエージェント機能を提供します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [ChatAI](https://github.com/NewLifeX/NewLife.AI/tree/master/NewLife.ChatAI) | NewLife.AI をベースにしたオープンソースの標準 Web チャットシステム兼 AI ゲートウェイ：マルチモデル対話、スキル、使用量管理を提供し、単独でデプロイするか ASP.NET Core に組み込めます。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ChatAI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ChatAI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | 純マネージド .NET 画像基盤ライブラリ：OS のグラフィックスコンポーネントなしで多形式のエンコード・デコード、ピクセル処理、2D レンダリングを実行でき、NativeAOT にも対応します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Imaging?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Imaging) |
| [NewLife.UI](https://github.com/NewLifeX/NewLife.UI) | 産業用 HMI、監視パネル、中国の国産 IT 環境でのオフィス業務向けのクロスプラットフォーム UI フレームワーク：純マネージドで UI ツリー、レイアウト、スタイル、入力ルーティングを提供し、ネイティブブリッジを優先して自前描画をフォールバックとします。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UI) |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | .NET 向けの画像理解ライブラリ：ピクセルを、検索・判断に使えるテキスト、バーコード、検出対象、顔の結果に変換し、認識エンジンは差し替え可能です。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Vision?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Vision) |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | .NET 向けの表形式・ストリームデータ機械学習ライブラリ：データ取得、学習、保存、推論の 4 ステップで業務テーブルをデプロイ可能なモデルに変え、ONNX を通じて外部の学習成果を再利用できます。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ML?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ML) |
| **産業と IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | IoT 標準ライブラリ：統一されたドライバーインターフェイス、物モデル、トランスポート契約を定義し、IoT プラットフォームとハードウェアドライバーを分離。シリアルポート、TCP、HTTP などの汎用ドライバーも提供します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | 産業現場向けの Modbus プロトコルライブラリ：マスターとスレーブの両方を備え、19 個のファンクションコードと TCP/UDP/RTU/ASCII 伝送をカバー。連続アドレスをまとめて一括収集できます。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | シーメンス S7 プロトコルライブラリ：S7-200 から S7-1500 などのシリーズに純マネージドでアクセスし、DB と入出力エリアの読み書き、PLC シミュレーターの内蔵に対応。IoT 標準ドライバーとしても利用できます。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | オムロン PLC プロトコルライブラリ：FINS/TCP、FINS/UDP、HostLink で Ethernet 接続機種とシリアル接続機種をカバーし、サードパーティ依存ゼロでメモリエリアの読み書きとデバイス監視を実現します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | 三菱 PLC 通信ライブラリ：シリアル FxLinks と MC、SLMP の Ethernet フレームで FX、Q、iQ-R などのシリーズをカバーし、純マネージドで商用ライセンスライブラリに依存しません。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | シュナイダー PLC 通信ドライバー：Modbus TCP をベースに %MW、%M、%I、%QW などのネイティブアドレスを解釈し、タグベースの読み書きと自動型変換でプロトコルの詳細を隠蔽します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | OPC UA と OPC DA のプロトコルドライバー：2 種類の OPC サーバーを IoT ポイントの読み書きインターフェイスに統一し、品質コードとタイムスタンプ付きの結果を返します。プロセス制御と製造業のデータ収集向けです。 | [![OPC UA](https://img.shields.io/nuget/dt/NewLife.OpcUa?style=flat-square&logo=nuget&label=OPC%20UA)](https://www.nuget.org/packages/NewLife.OpcUa) [![OPC DA](https://img.shields.io/nuget/dt/NewLife.OpcDa?style=flat-square&logo=nuget&label=OPC%20DA)](https://www.nuget.org/packages/NewLife.OpcDa) |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | BACnet/IP ビルディングオートメーションプロトコルスタック：純マネージドでデバイス検出、プロパティの読み書き、COV 変更購読、アラーム処理を実装し、クライアントとサーバーの両方を備え、IoT プラットフォームのドライバーとして利用できます。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | LoRaWAN のネットワークサーバーとアプリケーションサーバーのフルスタック：純 C# 実装で、Semtech ゲートウェイに接続し、OTAA/ABP によるネットワーク参加、Class A/C のダウンリンクスケジューリング、データの永続化を行います。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | 軽量な IoT プラットフォーム兼エッジゲートウェイ：サウスバウンドでは NewLife.IoT ドライバーでデバイスデータを収集し、ノースバウンドでは HTTP/MQTT で報告と制御コマンドの送信を行います。独自プラットフォームのスキャフォールドとしても使えます。 | — |
| **車載テレマティクス** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | JT/T 808 の車両位置情報と監視をエンドツーエンドで扱うライブラリ：2011/2013/2019 の 3 バージョンと 70 以上のメッセージボディに対応し、TCP ゲートウェイ、Web 管理、メッセージ消費サービスを付属します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | JT/T 809 プラットフォーム間相互接続プロトコル：上位・下位の運輸监管部门プラットフォーム向けのクライアントとサーバーを提供し、リンク暗号化に対応。2011/2013/2019 の 3 バージョンの業務メッセージをカバーします。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | JT/T 1078 車載ビデオプロトコル：RTP を解析して FLV/fMP4 にリマックスし、TCP/UDP 接続、HTTP/WebSocket ライブ配信、録画再生を提供します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **ドメインコンポーネント** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | .NET 向けのオープンソースオフィス文書ライブラリ：外部依存ゼロで Excel、Word、PPT、PDF などの形式を統一的に読み書きし、AI 編集向けに構造スナップショットとアンカーパッチを提供します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | .NET 向けのクロスプラットフォーム音声処理ライブラリ：純マネージド実装を優先してコーデック、DSP、音声前処理、コンテナの読み書きを実現し、信号チェーンを自由に組み合わせられます。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | IoT 監視とリアルタイムストリーミング向けの .NET ビデオライブラリ：フレーム単位の API でコーデック、コンテナ、ストリーム配信を構成し、ONVIF や GB/T 28181 などの映像シーンをカバーします。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | 1 つの IMap インターフェイスで百度地図、高徳地図、テンセント地図、天地図などの地理サービスを統合。座標相互変換とマルチ Key のサーキットブレーカーを内蔵し、ベンダーを切り替えてもコードを変更する必要はありません。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | サーバー向けの IPv4 ジオロケーションデータベース：オフラインではメモリマップ上の二分検索でテーブル全体の読み込みを回避し、オンライン検索は任意でキャッシュ付き。データファイルは自動更新されます。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | 勤怠、シフト管理、課金向けのオフライン中国祝日ライブラリ：例年の休日と振替休日を内蔵し、将来の年も算出可能。旧暦と二十四節気も付属します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **ツールと製品** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | 開発者と運用担当者向けのクロスプラットフォーム・オフラインツールボックス：コード生成、ネットワークと産業機器のデバッグ、暗号化・復号、正規表現、テキスト処理などの一般的な機能を統合します。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | xUnit テストの実行順序を制御するライブラリ：ソースの順序での実行に対応し、TestOrder 属性で優先度を指定して、依存関係のあるテストケースを意図どおりに実行できます。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [XProxy](https://github.com/NewLifeX/XProxy) | プロキシサーバーホスト：1 つのプロセスで NAT ポート転送、HTTP フォワードプロキシとリバースプロキシを同時にホストし、システムサービスとしてインストール可能。構成のホットリロードと NativeAOT に対応します。 | — |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | すぐに使えるセルフホスト型 Git プラットフォーム：パブリックとプライベートのリポジトリ、チームと個人の 2 段階の権限に対応し、コード閲覧、Blame レビュー、操作監査を内蔵します。 | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | 低バージョンのホストから起動できる .NET ランタイムインストーラー：OS に応じて LTS/STS バージョンを自動選択してサイレントインストールし、古い Windows と Linux にも対応します。 | — |

> バッジは各プロジェクトの主要な NuGet パッケージを示します。OPC は UA と DA の 2 パッケージを並べて表示しています。その他のテーマパッケージ、拡張パッケージ、サテライトパッケージは各 NuGet ページを参照してください。表に掲載していないその他のコンポーネント（Office 拡張、各種プロトコルドライバー、スキンなど）は [NewLifeX 組織](https://github.com/NewLifeX) と [newlifex.com](https://newlifex.com) をご覧ください。

## 新生命開発チーム

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

新生命チーム（NewLife）は 2002 年に設立され、20 年以上にわたり .NET、IoT、AI の技術エコシステムに注力してきました。100 近いオープンソースプロジェクトを主導し（エコシステムマップには 48 の主要プロジェクトを収録）、「学問に先後なし、達する者が師である」を信条としています。

オープンソースプロジェクトは、電力、物流・宅配、医療・健康、自動車エレクトロニクス、産業制御、教育、越境 EC、企業管理、インターネット、ビッグデータ、中国の IT 国産化（信創）などの業界に広がり、これらの業界にソフトウェアとハードウェアを一体化したソリューションを提供しています。

オープンソースコンポーネントは NuGet で累計 <!--nuget-total:start-->6.97M<!--nuget-total:end--> 回ダウンロードされています（エコシステム全体、2026-12 時点）。

ウェブサイト：https://newlifex.com · オープンソース組織：https://github.com/NewLifeX · NuGet：https://www.nuget.org/profiles/newlife

<details>
<summary>WeChat 公式アカウント：智能大石头（スキャンしてフォロー）</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## ライセンス

MIT License © 2002-2026 NewLife チーム

[GitHub](https://github.com/NewLifeX/Stardust) | [Website](https://newlifex.com)
