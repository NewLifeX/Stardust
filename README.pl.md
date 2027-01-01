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
<summary><b>Funkcje</b> (6)</summary>

- Zarządzanie węzłami i dołączanie aplikacji w jednej konsoli
- Centrum konfiguracji z automatycznym dostarczaniem; rejestr i odnajdywanie usług
- Śledzenie i APM z alarmami oraz wielopoziomowymi pulpitami
- Centrum wydań: potoki, wdrożenia kanarkowe i wycofanie jednym kliknięciem
- Brama, oprogramowanie pośredniczące do danych MySQL/Redis oraz usługa narzędzi MCP
- Jednowierszowe zestawy SDK dla .NET i innych języków, lekkie i hostowane samodzielnie

</details>

## Dokumentacja

> 📖 Pełna dokumentacja (w języku chińskim): [Dokumenty repozytorium](Doc)

## Mapa ekosystemu

Ekosystem NewLife jest podzielony na warstwy według zależności, a projekty są wersjonowane i wydawane niezależnie. Poniższa mapa jest dosłownie taka sama we wszystkich repozytoriach NewLife; każdy projekt prowadzi do swojego repozytorium i odpowiadającego mu pakietu NuGet.

| Projekt | Co robi | Pobrania |
| --- | --- | --- |
| **Fundament** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | Podstawowa biblioteka rdzenia ekosystemu NewLife: w jednym pakiecie zapewnia rejestrowanie logów, konfigurację, pamięć podręczną, obsługę sieci, serializację, harmonogram zadań i śledzenie APM, łącząc wysoką wydajność z małą liczbą alokacji. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | Wysokowydajne oprogramowanie pośredniczące do danych dla .NET: dzięki wielopoziomowej pamięci podręcznej, automatycznemu dzieleniu tabel i baz danych oraz zapytaniom silnie typowanym obsługuje pojedyncze tabele o rozmiarze dziesiątek miliardów wierszy i jest zgodne z dziesiątkami baz danych. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | Wysokowydajna biblioteka komunikacji sieciowej dla .NET: obsługuje protokoły TCP/UDP i SRMP, a w pomiarach na pojedynczej maszynie osiąga 1,77 mln pps i utrzymuje 4 mln długotrwałych połączeń. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | Ujednolicony framework komunikacji zdalnej dla .NET: oparty na SRMP, HTTP i WebSocket, obsługuje RPC, strumieniowe wypychanie danych, wysyłanie poleceń do urządzeń i automatyczne aktualizacje. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | Wieloplatformowy framework usług dla długotrwale działających aplikacji .NET: instaluje program jako usługę systemową i zapewnia uruchamianie, zatrzymywanie, monitorowanie, ponowne uruchamianie oraz samonaprawę. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | Zestaw szablonów `dotnet new` dla projektów NewLife: obejmuje panele administracyjne, WebAPI, warstwę danych, zadania w tle, demony systemowe i usługi sieciowe. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **Przechowywanie danych i komunikacja** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | Wysokowydajny klient Redis dla .NET: zapewnia opóźnienia rzędu mikrosekund, wbudowaną pulę połączeń i kolejkę komunikatów oraz współpracę z Redis w chmurach Alibaba Cloud, Tencent Cloud i Huawei Cloud. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | W pełni zarządzany klient RocketMQ dla .NET: obsługuje protokoły Remoting i gRPC, nie ma zależności zewnętrznych i współpracuje z Apache RocketMQ oraz kolejkami komunikatów wielu dostawców chmury. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | Implementacja protokołu MQTT bez zależności zewnętrznych: w jednym pakiecie dostarcza klienta i brokera, obsługuje wersje od 3.1 do 5.0 oraz wbudowane klastrowanie, mosty i silnik reguł. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | Hybrydowa baza danych napisana w całości w C#: działa w trybie osadzonym i sieciowym, a jeden silnik łączy model relacyjny, dane szeregów czasowych, kolejkę komunikatów i magazyn klucz-wartość. Skopiowanie katalogu wystarcza do wykonania kopii zapasowej lub migracji. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | Sterownik ADO.NET do MySQL napisany w całości w C# bez zależności zewnętrznych: potokowe zapisy wsadowe i asynchroniczność na całej ścieżce zwiększają przepustowość, a wsparcie obejmuje XCode i EF. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | Sterownik ADO.NET do TDengine napisany w całości w C#: na podstawie adresu automatycznie wybiera REST, WebSocket lub natywne RPC, przy czym dwa pierwsze tryby nie wymagają lokalnej biblioteki natywnej. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | Sterownik ADO.NET do PrestoDB i Trino napisany w całości w C# bez zależności zewnętrznych: priorytetowo obsługuje XCode, a w EF Core i EF6 zapewnia obsługę tylko do odczytu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web i systemy rozproszone** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | Fundament szybkiego tworzenia paneli administracyjnych dla .NET: wystarczy zdefiniować encję, aby otrzymać panel administracyjny z uprawnieniami użytkowników i standardowym API, a wbudowane mechanizmy SSO, serwer OAuth i obsługa wielu dzierżawców przyspieszają rozwój. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.Vue](https://github.com/NewLifeX/NewLife.Cube/tree/master/NewLife.Cube.Vue) | Skórka frontendowa dla Cube oparta na Vue 3 i Element Plus: po zdefiniowaniu kontrolerów i metadanych pól na backendzie od razu otrzymujesz działające strony CRUD, z możliwością częściowego nadpisywania i montowania w architekturze mikrofrontendów. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.Vue?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.Vue) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | Skórka frontendowa dla Cube oparta na React 19 i Ant Design 6: generuje listy i formularze z metadanych pól backendu, a razem z NewLife.Cube po dodaniu pakietów daje kompletny panel administracyjny. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | Platforma usług rozproszonych: łączy rejestrację i odkrywanie usług, konfigurację, monitorowanie, publikowanie i bramę w jednym systemie, dzięki czemu aplikacja wymaga dodania dwóch linii kodu, a węzeł zainstalowania jednego agenta. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | Napisana w całości w .NET platforma do rozproszonego planowania zadań i obliczeń danych w czasie rzeczywistym: dzieli duże zadania na równoległe fragmenty, automatycznie ponawia nieudane operacje, a w kodzie biznesowym wystarczy napisać jeden Handler. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **AI, interfejs użytkownika i wizja komputerowa** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | Otwarta biblioteka fundamentowa AI dla .NET: udostępnia ujednolicony interfejs IChatClient do łączenia się z 47 dostawcami usług modelowych oraz zapewnia wywoływanie funkcji, MCP, obsługę wielu modalności i pracę wielu agentów. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [ChatAI](https://github.com/NewLifeX/NewLife.AI/tree/master/NewLife.ChatAI) | Otwarty, standardowy system czatu webowego i brama AI oparte na NewLife.AI: oferują rozmowy z wieloma modelami, zarządzanie umiejętnościami i zużyciem, a także wdrożenie samodzielne lub osadzenie w ASP.NET Core. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ChatAI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ChatAI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | W pełni zarządzana biblioteka podstawowa do przetwarzania obrazu dla .NET: bez systemowych komponentów graficznych zapewnia kodowanie i dekodowanie wielu formatów, przetwarzanie pikseli i renderowanie 2D, a także obsługę NativeAOT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Imaging?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Imaging) |
| [NewLife.UI](https://github.com/NewLifeX/NewLife.UI) | Wieloplatformowy framework interfejsu użytkownika dla przemysłowych interfejsów HMI, paneli monitoringu i aplikacji biurowych z chińskiego ekosystemu Xinchuang: w całości zarządzany, dostarcza drzewo elementów interfejsu, układ, style i trasowanie danych wejściowych, preferując mostki natywne z własnym renderowaniem jako rozwiązaniem zastępczym. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UI) |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | Biblioteka rozumienia obrazu dla .NET: zamienia piksele w wyniki, które można przeszukiwać i na których można opierać decyzje — tekst, kody kreskowe, obiekty i twarze; silnik rozpoznawania można wymieniać. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Vision?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Vision) |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | Biblioteka uczenia maszynowego dla .NET przeznaczona do danych tabelarycznych i strumieniowych: w czterech krokach — pobranie danych, uczenie, zapis i predykcja — zamienia tabele biznesowe w gotowe do wdrożenia modele, a dzięki ONNX pozwala ponownie wykorzystać wyniki uczenia uzyskane poza biblioteką. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ML?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ML) |
| **Przemysł i IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | Standardowa biblioteka IoT: definiuje ujednolicone interfejsy sterowników, modele urządzeń i kontrakty transportowe, oddziela platformy IoT od sterowników sprzętowych oraz dostarcza typowe sterowniki dla portu szeregowego, TCP i HTTP. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | Biblioteka protokołu Modbus dla przemysłowych sieci polowych: udostępnia zarówno stronę master, jak i slave, obsługuje 19 kodów funkcji oraz transport TCP/UDP/RTU/ASCII, a także łączenie ciągłych adresów w zbiorcze odczyty. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | Biblioteka protokołu S7 dla sterowników Siemens: w pełni zarządzany dostęp do serii od S7-200 do S7-1500, odczyt i zapis bloków DB oraz obszarów wejść i wyjść, wbudowany symulator PLC i możliwość użycia jako standardowy sterownik IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | Biblioteka protokołu sterowników Omron: FINS/TCP, FINS/UDP i HostLink obsługują modele z interfejsem sieciowym i portem szeregowym, a bez zależności zewnętrznych umożliwia odczyt i zapis obszarów pamięci oraz monitorowanie urządzeń. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | Biblioteka komunikacji ze sterownikami Mitsubishi PLC: obsługuje serie FX, Q i iQ-R przez szeregowe ramki FxLinks oraz ramki Ethernet MC i SLMP, jest w całości zarządzana i nie wymaga komercyjnych bibliotek z licencją. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | Sterownik komunikacji ze sterownikami Schneider PLC: bazuje na Modbus TCP i mapuje natywne adresy %MW, %M, %I i %QW na odczyt i zapis w stylu tagów, a automatyczna konwersja typów ukrywa szczegóły protokołu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | Sterownik protokołów OPC UA i OPC DA: ujednolica oba typy serwerów OPC w interfejs odczytu i zapisu punktów IoT, zwraca wyniki z kodem jakości i znacznikiem czasu i jest przeznaczony do sterowania procesami oraz zbierania danych w produkcji. | [![OPC UA](https://img.shields.io/nuget/dt/NewLife.OpcUa?style=flat-square&logo=nuget&label=OPC%20UA)](https://www.nuget.org/packages/NewLife.OpcUa) [![OPC DA](https://img.shields.io/nuget/dt/NewLife.OpcDa?style=flat-square&logo=nuget&label=OPC%20DA)](https://www.nuget.org/packages/NewLife.OpcDa) |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | Stos protokołu automatyki budynkowej BACnet/IP: w pełni zarządzana implementacja odkrywania urządzeń, odczytu i zapisu właściwości, subskrypcji zmian COV oraz obsługi alarmów, dostępna zarówno jako klient, jak i serwer, może też działać jako sterownik platformy IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | Kompletny stos serwera sieciowego i aplikacyjnego LoRaWAN: napisany w całości w C#, współpracuje z bramami Semtech, obsługuje dołączanie OTAA/ABP, planowanie transmisji w dół dla klas A i C oraz utrwalanie danych. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | Lekka platforma IoT i brama brzegowa: w kierunku południowym zbiera dane urządzeń przez sterowniki NewLife.IoT, a w kierunku północnym raportuje dane przez HTTP/MQTT i przekazuje polecenia sterujące; może służyć jako szkielet własnej platformy. | — |
| **Telematyka pojazdów** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | Kompletny łańcuch obsługi pozycjonowania i monitoringu pojazdów w protokole JT/T 808: obejmuje wersje z lat 2011, 2013 i 2019 oraz ponad 70 typów komunikatów, a wraz z nim dostępne są brama TCP, panel webowy i usługi konsumenckie. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | Protokół wymiany między platformami JT/T 809 dla organów nadzoru transportu: dostarcza klienta i serwer dla nadrzędnych i podrzędnych platform nadzoru, obsługuje szyfrowanie łącza i komunikaty biznesowe trzech wersji z lat 2011, 2013 i 2019. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | Protokół wideo pokładowego JT/T 1078: parsuje RTP i remuksuje strumień do FLV/fMP4, a także zapewnia dostęp przez TCP/UDP, transmisję na żywo przez HTTP/WebSocket i odtwarzanie nagrań. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **Komponenty domenowe** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | Otwarta biblioteka dokumentów biurowych dla .NET: bez zewnętrznych zależności ujednolica odczyt i zapis plików Excel, Word, PPT, PDF i innych formatów, a do edycji przez AI udostępnia migawki struktury i łatki oparte na kotwicach. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | Wieloplatformowa biblioteka przetwarzania dźwięku dla .NET: w pierwszej kolejności implementuje w czystym kodzie zarządzanym kodeki, DSP, wstępne przetwarzanie mowy oraz odczyt i zapis kontenerów, a łańcuch przetwarzania sygnału można swobodnie komponować. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | Biblioteka wideo dla .NET przeznaczona do monitoringu IoT i strumieniowania w czasie rzeczywistym: API działające na poziomie klatek obejmuje kodowanie i dekodowanie, kontenery i publikowanie strumienia, a scenariusze obejmują ONVIF, GB/T 28181 i inne zastosowania wideo. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | Jeden interfejs IMap ujednolica usługi map Baidu, AMap, Tencent i Tianditu: dzięki wbudowanej konwersji współrzędnych i mechanizmowi circuit breakera dla wielu kluczy API zmiana dostawcy map nie wymaga zmian w kodzie. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | Biblioteka geolokalizacji IPv4 dla serwerów: w trybie offline korzysta z wyszukiwania binarnego na pliku odwzorowanym w pamięci, unikając wczytywania całej tabeli; tryb online jest opcjonalny, korzysta z pamięci podręcznej, a pliki danych aktualizują się automatycznie. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | Działająca w pełni offline biblioteka chińskich świąt do ewidencji czasu pracy, planowania zmian i rozliczeń: zawiera historyczne dane o dniach wolnych i dodatkowych dniach roboczych wynikających z przesunięć świąt, potrafi obliczać przyszłe lata, a także uwzględnia kalendarz księżycowy i 24 terminy słoneczne. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **Narzędzia i produkty** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | Wieloplatformowy zestaw narzędzi offline dla programistów i administratorów: łączy generowanie kodu, debugowanie sieci i urządzeń przemysłowych, szyfrowanie i odszyfrowywanie, wyrażenia regularne oraz przetwarzanie tekstu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | Biblioteka sterująca kolejnością wykonywania testów xUnit: pozwala wykonywać testy w kolejności kodu źródłowego lub wyznaczać priorytety atrybutem TestOrder, aby przypadki zależne od siebie działały zgodnie z oczekiwaniem. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [XProxy](https://github.com/NewLifeX/XProxy) | Host serwera proxy: w jednym procesie obsługuje jednocześnie przekierowanie portów NAT oraz proxy HTTP w trybie forward i reverse, można go zainstalować jako usługę systemową, a obsługa obejmuje przeładowywanie konfiguracji na gorąco i NativeAOT. | — |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | Gotowa do użycia, samodzielnie hostowana platforma Git: obsługuje repozytoria publiczne i prywatne oraz dwupoziomowe uprawnienia zespołowe i indywidualne, a także wbudowane przeglądanie kodu, przeglądanie Blame i audyt operacji. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | Instalator środowiska uruchomieniowego .NET uruchamiany z poziomu starszego hosta: automatycznie wybiera wersję LTS lub STS i instaluje ją w trybie cichym, obejmując stare wersje Windows i Linuksa. | — |
> Odznaki pokazują główny pakiet NuGet każdego projektu; OPC ma osobne odznaki dla pakietów UA i DA, a pakiety motywów, rozszerzeń i pakiety satelitarne są wymienione na ich stronach NuGet. Pozostałe komponenty niewymienione w tabeli (rozszerzenia Office, sterowniki różnych protokołów, skórki i inne) znajdują się w [organizacji NewLifeX](https://github.com/NewLifeX) i na [newlifex.com](https://newlifex.com).

## Zespół

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

Zespół NewLife, założony w 2002 roku, od ponad dwóch dekad koncentruje się na ekosystemie technologicznym .NET, IoT i AI, prowadzi blisko 100 projektów open source (w mapie ekosystemu ujęto 48 projektów głównych) i kieruje się zasadą „nauka nie ma starszeństwa — mistrzostwo budzi szacunek”.

Projekty open source obejmują branże energetyczną, logistyki i przesyłek ekspresowych, ochrony zdrowia, elektroniki samochodowej, sterowania przemysłowego, edukacji, transgranicznego handlu elektronicznego, zarządzania przedsiębiorstwami, internetową, big data oraz krajowego ekosystemu informatycznego Xinchuang. Dla tych branż dostarczamy zintegrowane rozwiązania sprzętowo-programowe.

Komponenty open source zostały pobrane z NuGet <!--nuget-total:start-->6.97M<!--nuget-total:end--> razy (w całym ekosystemie, stan na 2026-12).

Strona internetowa: https://newlifex.com · Organizacja open source: https://github.com/NewLifeX · NuGet: https://www.nuget.org/profiles/newlife

<details>
<summary>Oficjalne konto WeChat: 智能大石头 (zeskanuj, aby obserwować)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## Licencja

MIT License © 2002-2026 NewLife-Team

[GitHub](https://github.com/NewLifeX/Stardust) | [Website](https://newlifex.com)
