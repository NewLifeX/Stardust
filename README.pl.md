# Stardust - Platforma usług rozproszonych Stardust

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
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Italiano](README.it.md) | [Nederlands](README.nl.md) | [Türkçe](README.tr.md) | [Bahasa Indonesia](README.id.md) | [فارسی](README.fa.md) | [한국어](README.ko.md) | [Tiếng Việt](README.vi.md) | [العربية](README.ar.md) | [ไทย](README.th.md) | [Bahasa Melayu](README.ms.md)
<!-- lang:end -->

> ⚠️ To tłumaczenie może być nieaktualne; wiążące jest [angielskie README](README.md).
> ℹ️ Struktura tego tłumaczenia może być nieaktualna; wiążące jest [angielskie README](README.md).

Stardust to jednolita platforma usług rozproszonych i eksploatacji: zarządzanie węzłami, centrum aplikacji, centrum konfiguracji, rejestr i odnajdywanie usług, monitorowanie (śledzenie i APM), centrum wydań (potoki, wdrożenia kanarkowe i wycofywanie), brama, wielopoziomowe pulpity oraz usługa narzędzi MCP.

## Instalacja

```bash
dotnet add package NewLife.Stardust
```

## Szybki start

```csharp
var client = new StarClient("http://star.newlifex.com:6600") { AppId = "app" };
client.Start();
```

<details>
<summary><b>Funkcje</b> (7)</summary>

- Zarządzanie węzłami i dołączanie aplikacji w jednej konsoli
- Centrum konfiguracji z automatycznym dostarczaniem; rejestr i odnajdywanie usług
- Śledzenie i APM z alarmami oraz wielopoziomowymi pulpitami
- Centrum wydań: potoki, wdrożenia kanarkowe i wycofanie jednym kliknięciem
- Brama, oprogramowanie pośredniczące do danych MySQL/Redis oraz usługa narzędzi MCP
- Usługa czatu AI: aplikacje podrzędne wywołują duże modele językowe przez token logowania Stardust
- Jednowierszowe zestawy SDK dla .NET i innych języków, lekkie i hostowane samodzielnie

</details>

## Dokumentacja

> 📖 Pełna dokumentacja (w języku chińskim): [Dokumenty repozytorium](Doc)

## Mapa ekosystemu

NewLife to warstwowy ekosystem niezależnie wersjonowanych projektów open source. Poniższa mapa jest udostępniana dosłownie w każdym repozytorium NewLife; każdy projekt zawiera link do swojego repozytorium i głównego pakietu NuGet.

| Projekt | Co robi | Pobrania |
| --- | --- | --- |
| **Fundament** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | Rejestrowanie logów, konfiguracja, pamięć podręczna, obsługa sieci, serializacja, harmonogram zadań i śledzenie APM. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | Oprogramowanie pośredniczące do danych: pojedyncze tabele w skali dziesiątek miliardów wierszy, automatyczne fragmentowanie, rozdzielenie odczytu i zapisu, ponad 10 baz danych. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | Wydajna biblioteka sieciowa: 1,77 mln pps / 14,5 Gbps na jednej maszynie (TCP 1KB, 2026-10), 4 mln długotrwałych połączeń TCP. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | Komunikacja protokołami i framework RPC dla aplikacji klient/serwer oraz urządzeń IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | Instaluje aplikacje .NET jako demony systemowe: usługi Windows i systemd w Linuksie. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | Szablony projektów `dotnet new` dla projektów konsolowych, web, API, usług, danych i IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **Dane i komunikacja** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | Klient Redis z opóźnieniem w mikrosekundach, milionami operacji na sekundę i wbudowanymi kolejkami komunikatów. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | W pełni zarządzany klient RocketMQ dla Apache RocketMQ i Alibaba Cloud Message Queue. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | Klient i serwer MQTT, w tym łączność z Alibaba Cloud IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | Hybrydowa baza danych w C#: wbudowana lub sieciowa, relacyjna, szeregów czasowych, kolejka komunikatów i KV w jednym. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | Sterownik MySql i warstwa pomocnicza zbudowana na stosie danych NewLife. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | W pełni zarządzany sterownik ADO.NET do TDengine z transportem REST, WebSocket i natywnym RPC, bez zależności natywnych. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | Czysty sterownik ADO.NET Presto/Trino w C# bez zależności innych firm, z integracją z ORM XCode. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web i systemy rozproszone** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | Framework do szybkiego budowania platform administracyjnych: uprawnienia, SSO, serwer OAuth i szkielet CRUD. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | Rozdzielony przykład frontendu dla Cube: backend WebAPI z dokumentacją Swagger oraz klienci React, Vue i Blazor. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | Rozproszona platforma usług: zarządzanie węzłami, APM, centrum konfiguracji, rejestr usług i centrum wydań. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | Platforma do rozproszonych zadań i planowania danych w czasie rzeczywistym z fragmentowaniem, ponowieniami i uzupełnianiem zaległości. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **AI i wizja** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | Ujednolicony klient dla 46 dostawców LLM oraz ChatAI — gotowa do uruchomienia aplikacja czatu webowego. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | W pełni zarządzany fundament przetwarzania obrazu: model pikseli, kontrakty kodeków, rysowanie i metadane bez zależności natywnych. | — |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | Algorytmy wizji komputerowej: OCR, kody kreskowe, wykrywanie obiektów i rozpoznawanie twarzy na bazie NewLife.Imaging. | — |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | Uczenie maszynowe na danych tabelarycznych dla .NET: zamień tabele baz danych i arkusze Excel w gotowe do wdrożenia modele prognozowania i klasyfikacji. | — |
| **Przemysł i IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | Standardowa biblioteka IoT definiująca kontrakty protokołów i abstrakcje urządzeń. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | Implementacja Modbus TCP/RTU/ASCII na bazie NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | Protokół sterowników Siemens PLC na bazie NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | Protokół sterowników Omron PLC na bazie NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | Protokół sterowników Mitsubishi Melsec PLC na bazie NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | Sterownik komunikacji ze sterownikami Schneider zbudowany na Modbus TCP. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | Klient OPC do dostępu do danych przemysłowych. | — |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | Stos protokołów automatyki budynkowej BACnet. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | Protokół LoRaWAN o małym zużyciu energii do łączności IoT na duże odległości. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | Lekka platforma IoT open source z zarządzaniem bramami i urządzeniami. | — |
| **Telematyka pojazdów** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | Protokół pozycjonowania pojazdów JT/T 808: ponad 70 typów treści komunikatów, wersje 2011/2013/2019. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | Protokół platforma-platforma JT/T 809 dla organów transportu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | Wideo pokładowe JT/T 1078: parsowanie RTP, remuksowanie do FLV/fMP4 i transmisja strumieniowa na żywo. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **Komponenty domenowe** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | Jeden pakiet dla Excel, Word, PPT, PDF i ponad 15 formatów dokumentów. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | Wieloplatformowe audio: kodeki, wejście/wyjście urządzeń, DSP, kontenery i strumieniowanie. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | Kodeki wideo, formaty kontenerów, przetwarzanie klatek i strumieniowanie. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | Ujednolicony interfejs dla Baidu, AMap, Tencent i Tianditu z geokodowaniem i konwersją współrzędnych. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | Geolokalizacja IPv4 z bazą danych offline mapowaną w pamięci i zapasowym interfejsem API online. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | Biblioteka rozpoznawania chińskich świąt i dni roboczych wyrównawczych z wbudowanymi danymi rocznymi i obsługą świąt księżycowych, w pełni offline. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **Narzędzia i produkty** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | Zestaw narzędzi dla programistów: sieć, port szeregowy, kryptografia, wyrażenia regularne, Modbus i MQTT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | Rozszerzenia testów jednostkowych: klasy bazowe testów, testy sterowane danymi i pomocniki wstrzykiwania zależności. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | Samodzielnie hostowany system zarządzania kodem źródłowym Git. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | Automatycznie instaluje pasujące środowisko uruchomieniowe .NET, gdy zostanie uruchomiony ze starszego hosta. | — |

> Odznaki pokazują główny pakiet każdego projektu; pakiety motywów, rozszerzeń i satelitarne są wymienione na ich stronach NuGet. Ponad 30 pakietów niewymienionych tutaj (FTP, rozszerzenia Office, sterowniki protokołów i inne) jest dostępnych w [organizacji NewLifeX](https://github.com/NewLifeX) i na [newlifex.com](https://newlifex.com).

## Zespół

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

Zespół NewLife, założony w 2002 roku, od ponad dwóch dekad działa w ekosystemie .NET i IoT, utrzymuje blisko 100 projektów open source (44 z nich to projekty kluczowe dla tej mapy) i dostarcza zintegrowane rozwiązania sprzętowo-programowe dla branż energetycznej, logistycznej, ochrony zdrowia, sterowania przemysłowego i internetowej. Kierujemy się motto „nauka nie ma starszeństwa — mistrzostwo budzi szacunek”.

Komponenty open source zostały pobrane z NuGet <!--nuget-total:start-->6.48M<!--nuget-total:end--> razy (w całym ekosystemie, stan na 2026-10).

Strona internetowa: https://newlifex.com · Organizacja open source: https://github.com/NewLifeX

<details>
<summary>Oficjalne konto WeChat: 智能大石头 (zeskanuj, aby obserwować)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## Licencja

MIT License © 2002-2026 NewLife-Team

[GitHub](https://github.com/NewLifeX/Stardust) | [Website](https://newlifex.com)
