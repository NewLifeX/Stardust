# Stardust - Stardust-platform voor gedistribueerde diensten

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
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Italiano](README.it.md) | [Polski](README.pl.md) | [Türkçe](README.tr.md) | [Bahasa Indonesia](README.id.md) | [فارسی](README.fa.md) | [한국어](README.ko.md) | [Tiếng Việt](README.vi.md) | [العربية](README.ar.md) | [ไทย](README.th.md) | [Bahasa Melayu](README.ms.md)
<!-- lang:end -->

> ⚠️ Deze vertaling kan verouderd zijn; het [Engelse README](README.md) is leidend.
> ℹ️ De structuur van deze vertaling kan verouderd zijn; het [Engelse README](README.md) is leidend.

Stardust is een geïntegreerd platform voor gedistribueerde diensten en beheer: knooppuntbeheer, applicatiecentrum, configuratiecentrum, registry en servicedetectie, monitoring (tracing en APM), releasecentrum (pipelines, canary-releases en rollback), gateway, gelaagde dashboards en een MCP-toolservice.

## Installatie

```bash
dotnet add package NewLife.Stardust
```

## Snelstart

```csharp
var client = new StarClient("http://star.newlifex.com:6600") { AppId = "app" };
client.Start();
```

<details>
<summary><b>Functies</b> (6)</summary>

- Knooppuntbeheer en onboarding van applicaties in één console
- Configuratiecentrum met automatische distributie; registry en servicedetectie
- Tracing en APM met alarmen en gelaagde dashboards
- Releasecentrum: pipelines, canary-releases en rollback met één klik
- Gateway, MySQL/Redis-gegevensmiddleware en MCP-toolservice
- SDK's van één regel voor .NET en andere talen, lichtgewicht en self-hosted

</details>

## Documentatie

> 📖 Volledige documentatie (Chinees): [repositorydocumenten](Doc)

## Ecosysteemkaart

Het NewLife-ecosysteem is opgebouwd uit afhankelijkheidslagen; projecten hebben elk hun eigen versie en releasecyclus. De onderstaande kaart is in alle NewLife-repositories woord voor woord gelijk; elk project linkt naar de broncode-repository en het bijbehorende NuGet-pakket.

| Project | Wat het doet | Downloads |
| --- | --- | --- |
| **Fundament** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | De kernbibliotheek waarop het NewLife-ecosysteem voortbouwt: één pakket voor logboekregistratie, configuratie, caching, netwerken, serialisatie, planning en APM-tracing, met hoge prestaties en beperkte geheugentoewijzingen. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | Hoogperformante .NET-data-middleware die met meerlaagse caching, automatische sharding over tabellen en databases en sterk getypeerde query's tabellen met tientallen miljarden rijen aankan en met tientallen databases werkt. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | Hoogperformante .NET-netwerkbibliotheek met ondersteuning voor TCP/UDP en SRMP; op één machine gemeten: 1,77 miljoen pps en 4 miljoen langdurige verbindingen. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | Uniform .NET-framework voor communicatie op afstand dat RPC, streaming-pushes, apparaatopdrachten en automatische updates over SRMP, HTTP en WebSocket uitvoert. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | Platformonafhankelijk serviceframework voor langdurig draaiende .NET-toepassingen: installeert een programma als systeemservice en voorziet in uniform starten en stoppen, monitoring, herstarten en zelfherstel. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | Verzameling `dotnet new`-projectsjablonen voor NewLife: voor onder meer beheeromgevingen, WebApi, datalagen, achtergrondtaken, systeemdaemons en netwerkservices. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **Opslag en messaging** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | Hoogperformante Redis-client voor .NET: latentie in microseconden, een ingebouwde verbindingspool en berichtenwachtrij, en ondersteuning voor Alibaba Cloud, Tencent Cloud en Huawei Cloud Redis. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | Volledig beheerde .NET-client voor RocketMQ: ondersteunt zowel Remoting als gRPC, heeft geen afhankelijkheden van derden en werkt met Apache RocketMQ en meerdere cloud-berichtenwachtrijen. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | MQTT-implementatie zonder afhankelijkheden van derden: één pakket levert zowel client als broker, dekt versies 3.1 tot en met 5.0 en bevat clustering, bridging en een regelengine. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | Pure C#-hybride database: draait zowel ingebed als via het netwerk; één engine combineert relationele opslag, tijdreeksen, een berichtenwachtrij en sleutel-waardopslag, en voor back-up en migratie volstaat het kopiëren van een map. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | Pure C#-ADO.NET-stuurprogramma voor MySQL zonder afhankelijkheden van derden: verhoogt de doorvoer via pipelining van batchschrijfacties en end-to-end asynchrone verwerking; ondersteunt XCode en EF. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | Pure C#-ADO.NET-stuurprogramma voor TDengine: kiest op basis van het adres automatisch REST, WebSocket of native RPC; de eerste twee vragen geen lokale dynamische bibliotheken. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | Pure C#-ADO.NET-stuurprogramma zonder afhankelijkheden van derden: één pakket werkt met PrestoDB en Trino, is primair afgestemd op XCode en ondersteunt alleen-lezen-gebruik met EF Core/EF6. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web en gedistribueerd** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | Snelle ontwikkelingsbasis voor .NET-beheeromgevingen: definieer een entiteit en krijg direct een beheeromgeving met gebruikersmachtigingen en standaard-API's; SSO, een OAuth-server en multitenancy zijn ingebouwd. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.Vue](https://github.com/NewLifeX/NewLife.Cube/tree/master/NewLife.Cube.Vue) | Frontend voor NewLife.Cube op basis van Vue 3 en Element Plus: zodra de backend controllers en veldmetadata definieert, zijn werkende CRUD-pagina's beschikbaar; ondersteunt gedeeltelijke overschrijving en opbouw als microfrontend. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.Vue?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.Vue) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | Frontend voor NewLife.Cube op basis van React 19 en Ant Design 6: genereert lijsten en formulieren uit de veldmetadata van de backend; met NewLife.Cube en één pakketverwijzing krijg je een complete beheeromgeving. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | Brengt serviceregistratie en -detectie, configuratie, monitoring, releases en gateways voor gedistribueerde toepassingen samen in één platform; aansluiten kost twee regels code in de toepassing en één agent per knooppunt. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | Gedistribueerd .NET-platform voor taakplanning en realtime gegevensverwerking: splitst grote taken in parallelle shards en probeert mislukte uitvoeringen automatisch opnieuw; de zakelijke logica bestaat uit één Handler. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **AI, gebruikersinterface en vision** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | Open-source AI-basisbibliotheek voor .NET: ontsluit 47 modelaanbieders via één uniforme IChatClient-interface en biedt functieaanroepen, MCP, multimodale verwerking en multi-agentmogelijkheden. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [ChatAI](https://github.com/NewLifeX/NewLife.AI/tree/master/NewLife.ChatAI) | Open-source standaard-webchatsysteem en AI-gateway op basis van NewLife.AI: biedt gesprekken met meerdere modellen en beheer van skills en verbruik, en kan zelfstandig worden uitgerold of in ASP.NET Core worden ingebed. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ChatAI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ChatAI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | Volledig beheerde beeldbibliotheek voor .NET: codeert en decodeert meerdere formaten, verwerkt pixels en rendert 2D zonder systeemgrafische componenten, en ondersteunt NativeAOT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Imaging?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Imaging) |
| [NewLife.UI](https://github.com/NewLifeX/NewLife.UI) | Platformonafhankelijk UI-framework voor industriële HMI, monitoringspanelen en kantoortoepassingen op een onafhankelijke Chinese IT-stack: volledig beheerd, met een UI-boom, lay-out, stijlen en invoerrouting; native bridges krijgen voorrang en eigen rendering dient als terugval. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UI) |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | Bibliotheek voor visuele analyse op .NET: zet pixels om in doorzoekbare resultaten voor tekst, barcodes, objecten en gezichten waarop beslissingen kunnen worden gebaseerd; de herkenningsengine is verwisselbaar. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Vision?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Vision) |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | Machine-learning-bibliotheek voor .NET met tabelgegevens en datastromen: maakt in vier stappen—gegevens ophalen, trainen, opslaan en voorspellen—van bedrijfstabellen inzetbare modellen en hergebruikt externe trainingsresultaten via ONNX. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ML?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ML) |
| **Industrie en IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | IoT-standaardbibliotheek: definieert uniforme stuurprogramma-interfaces, een apparaatmodel en transportcontracten, scheidt IoT-platforms van hardwaredrivers en levert algemene drivers voor onder meer seriële poorten, TCP en HTTP. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | Industriële Modbus-protocolbibliotheek met zowel master als slave, 19 functiecodes en TCP/UDP/RTU/ASCII-transport; ondersteunt het samenvoegen van aaneengesloten adressen voor batchgewijze uitlezing. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | Siemens S7-protocolbibliotheek: biedt volledig beheerde toegang tot onder meer de series S7-200 tot en met S7-1500, ondersteunt het lezen en schrijven van DB's en I/O-gebieden, bevat een PLC-simulator en kan als IoT-standaarddriver dienen. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | Omron-PLC-protocolbibliotheek: dekt netwerk- en seriële modellen via FINS/TCP, FINS/UDP en HostLink en biedt lezen en schrijven van geheugengebieden en apparaatbewaking zonder afhankelijkheden van derden. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | Mitsubishi Melsec-PLC-communicatiebibliotheek: dekt onder meer de FX-, Q- en iQ-R-series via seriële FxLinks en MC- en SLMP-ethernetframes; volledig beheerd en zonder afhankelijkheid van commercieel gelicentieerde bibliotheken. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | Communicatiestuurprogramma voor Schneider-PLC's: interpreteert native adressen zoals %MW, %M, %I en %QW via Modbus TCP en verbergt protocoldetails achter taggebaseerd lezen en schrijven met automatische typeconversie. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | Protocolstuurprogramma's voor OPC UA en OPC DA: verenigen beide soorten OPC-servers achter één IoT-interface voor puntuitlezing en -schrijving en retourneren resultaten met kwaliteitscode en tijdstempel; bedoeld voor procesbesturing en gegevensverzameling in de productie. | [![OPC UA](https://img.shields.io/nuget/dt/NewLife.OpcUa?style=flat-square&logo=nuget&label=OPC%20UA)](https://www.nuget.org/packages/NewLife.OpcUa) [![OPC DA](https://img.shields.io/nuget/dt/NewLife.OpcDa?style=flat-square&logo=nuget&label=OPC%20DA)](https://www.nuget.org/packages/NewLife.OpcDa) |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | Volledig beheerde BACnet/IP-protocolstack voor gebouwautomatisering: apparaatdetectie, lezen en schrijven van eigenschappen, COV-abonnementen op wijzigingen en alarmafhandeling; zowel client als server, inzetbaar als IoT-platformdriver. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | Volledige LoRaWAN-stack voor netwerk- en applicatieservers in pure C#: koppelt Semtech-gateways en verzorgt OTAA/ABP-toetreding, Class A/C-downlinkplanning en gegevensopslag. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | Lichtgewicht IoT-platform en edge-gateway: verzamelt zuidwaarts apparaatgegevens met NewLife.IoT-drivers en rapporteert en stuurt besturingen noordwaarts via HTTP/MQTT; bruikbaar als vertrekpunt voor een eigen platform. | — |
| **Voertuigtelemetrie** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | End-to-end keten voor voertuigpositionering en -monitoring met JT/T 808: dekt de edities 2011, 2013 en 2019 en meer dan 70 berichtlichamen, plus TCP-gateway, webbeheer en services die de gegevens verwerken. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | JT/T 809-protocol voor de koppeling van platforms: biedt client en server voor transporttoezichthoudende platforms op hoger en lager niveau, ondersteunt versleutelde verbindingen en dekt zakelijke berichten uit 2011, 2013 en 2019. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | JT/T 1078-protocol voor voertuigvideo: parseert RTP en remuxt naar FLV/fMP4; biedt TCP/UDP-toegang, livestreaming via HTTP/WebSocket en weergave van opnamen. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **Domeincomponenten** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | Open-source bibliotheek voor kantoordocumenten op .NET: leest en schrijft Excel, Word, PPT, PDF en andere formaten via één interface zonder externe afhankelijkheden, en biedt voor AI-bewerking structuursnapshots en ankerpatches. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | Platformonafhankelijke audiobibliotheek voor .NET: primair volledig beheerd, met codecs, DSP, spraakvoorbewerking en het lezen en schrijven van containers; signaalketens zijn vrij samen te stellen. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | Videobibliotheek voor .NET voor IoT-bewaking en realtime streaming: organiseert codecs, containers en het pushen van streams via een framegebaseerde API en dekt videoscenario's zoals ONVIF en GB/T 28181. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | Verenigt Baidu, AMap, Tencent, Tianditu en andere geoservices achter één IMap-interface, met ingebouwde coördinatenconversie en circuitbreakers voor meerdere sleutels; het wisselen van provider vereist geen codewijziging. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | IPv4-geolocatiebibliotheek voor servers: zoekt offline via een memory-mapped binaire zoekopdracht zonder de volledige tabel te laden, biedt optioneel online opzoeking met cache en werkt gegevensbestanden automatisch bij. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | Offline bibliotheek met Chinese feestdagen voor aanwezigheidsregistratie, roostering en facturatie: bevat de feestdagen en compensatiewerkdagen van eerdere jaren, kan toekomstige jaren berekenen en omvat ook de maankalender en de 24 zonneperioden. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **Hulpmiddelen en producten** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | Platformonafhankelijke offline gereedschapskist voor ontwikkelaars en beheerders: bundelt dagelijkse functies zoals codegeneratie, foutopsporing van netwerken en industriële apparaten, versleuteling en ontsleuteling, reguliere expressies en tekstverwerking. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | Bibliotheek voor het bepalen van de uitvoeringsvolgorde van xUnit-tests: voert tests uit in broncodevolgorde of gebruikt het `TestOrder`-attribuut voor prioriteit, zodat tests met onderlinge afhankelijkheden in de verwachte volgorde draaien. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [XProxy](https://github.com/NewLifeX/XProxy) | Host voor proxyservers: één proces beheert tegelijk NAT-portforwarding en HTTP-forward- en reverseproxy's, kan als systeemservice worden geïnstalleerd en ondersteunt hot reload van configuratie en NativeAOT. | — |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | Direct inzetbaar Git-platform voor zelfhosting: ondersteunt openbare en privé-repositories en rechten op team- en persoonlijk niveau, met ingebouwde codebrowser, Blame-beoordeling en audittrail. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | Installatieprogramma voor de .NET-runtime dat vanuit een oudere host kan starten: kiest automatisch de juiste LTS- of STS-versie voor het systeem en installeert deze stil, ook op oudere Windows- en Linux-systemen. | — |

> De badges tonen het primaire NuGet-pakket van elk project; bij OPC worden de UA- en DA-pakketten naast elkaar weergegeven. Andere thema-, extensie- en satellietpakketten staan op de betreffende NuGet-pagina's. Overige componenten die niet in de tabel staan (Office-extensies, protocolstuurprogramma's, skins enzovoort) vind je bij de [NewLifeX-organisatie](https://github.com/NewLifeX) en op [newlifex.com](https://newlifex.com).

## Team

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

Het NewLife-team werd in 2002 opgericht en werkt al meer dan twintig jaar aan het .NET-, IoT- en AI-ecosysteem. Het leidt bijna honderd open-sourceprojecten (waarvan 48 kernprojecten in de ecosysteemkaart staan) en heeft als motto: “leren kent geen anciënniteit — beheersing verdient respect”.

De open-sourceprojecten bestrijken onder meer energie, logistiek en pakketbezorging, gezondheidszorg, voertuigelektronica, industriële besturing, onderwijs, grensoverschrijdende e-commerce, bedrijfsbeheer, internet, big data en Chinese IT-innovatie, en bieden deze sectoren geïntegreerde software- en hardwareoplossingen.

De open-sourcecomponenten zijn <!--nuget-total:start-->6.97M<!--nuget-total:end--> keer gedownload van NuGet (ecosysteembreed, stand 2026-12).

Website: https://newlifex.com · Open-sourceorganisatie: https://github.com/NewLifeX · NuGet: https://www.nuget.org/profiles/newlife

<details>
<summary>WeChat-officieel account: 智能大石头 (scan om te volgen)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## Licentie

MIT License © 2002-2027 NewLife-Team

[GitHub](https://github.com/NewLifeX/Stardust) | [Website](https://newlifex.com)
