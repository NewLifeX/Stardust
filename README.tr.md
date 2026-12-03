# Stardust - Dağıtık Hizmet Platformu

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
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Italiano](README.it.md) | [Nederlands](README.nl.md) | [Polski](README.pl.md) | [Bahasa Indonesia](README.id.md) | [فارسی](README.fa.md) | [한국어](README.ko.md) | [Tiếng Việt](README.vi.md) | [العربية](README.ar.md) | [ไทย](README.th.md) | [Bahasa Melayu](README.ms.md)
<!-- lang:end -->

> ⚠️ Bu çeviri geride kalabilir; geçerli olan [İngilizce README](README.md) sürümüdür.
> ℹ️ Bu çevirinin yapısı geride kalabilir; geçerli olan [İngilizce README](README.md) sürümüdür.

Stardust, dağıtık hizmetler ve operasyonlar için hepsi bir arada bir platformdur: düğüm yönetimi, uygulama merkezi, yapılandırma merkezi, kayıt defteri ve hizmet bulma, izleme (tracing ve APM), sürüm merkezi (işlem hatları, kanarya sürümler ve geri alma), ağ geçidi, katmanlı gösterge panoları ve MCP araç hizmeti.

## Kurulum

```bash
dotnet add package NewLife.Stardust
```

## Hızlı Başlangıç

```csharp
var client = new StarClient("http://star.newlifex.com:6600") { AppId = "app" };
client.Start();
```

<details>
<summary><b>Özellikler</b> (7)</summary>

- Tek konsolda düğüm yönetimi ve uygulamaların sisteme dahil edilmesi
- Otomatik dağıtımlı yapılandırma merkezi; kayıt defteri ve hizmet bulma
- Uyarılar ve katmanlı gösterge panolarıyla tracing ve APM
- Sürüm merkezi: işlem hatları, kanarya sürümler ve tek tıkla geri alma
- Ağ geçidi, MySQL/Redis veri ara yazılımı ve MCP araç hizmeti
- Yapay zeka sohbet hizmeti: Alt uygulamalar, Stardust oturum açma belirteciyle büyük dil modellerini çağırır
- .NET ve diğer diller için tek satırlık SDK'lar; hafif ve kendi sunucunuzda barındırılabilir

</details>

## Belgeler

> 📖 Tam belgeler (Çince): [Depo belgeleri](Doc)

## Ekosistem Haritası

NewLife, bağımsız olarak sürümlenen açık kaynak projelerden oluşan katmanlı bir ekosistemdir. Aşağıdaki harita her NewLife deposunda birebir paylaşılır; her proje kendi deposuna ve birincil NuGet paketine bağlantı verir.

| Proje | Ne yapar | İndirmeler |
| --- | --- | --- |
| **Temel** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | Günlük kaydı, yapılandırma, önbellek, ağ, serileştirme, zamanlama ve APM izleme. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | Veri ara yazılımı: on milyarlar ölçeğinde tek tablolar, otomatik parçalama, okuma-yazma ayrımı, 10'dan fazla veritabanı. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | Yüksek performanslı ağ kitaplığı: tek makinede 1,77M pps / 14,5 Gbps (TCP 1KB, 2026-10), 4M uzun ömürlü TCP bağlantısı. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | İstemci/sunucu uygulamaları ve IoT cihazları için protokol iletişimi ve RPC çerçevesi. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | .NET uygulamalarını işletim sistemi artalan süreçleri olarak yükler: Windows hizmetleri ve Linux systemd. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | Konsol, web, API, hizmet, veri ve IoT projeleri için `dotnet new` proje şablonları. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **Veri ve Mesajlaşma** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | Mikrosaniye gecikmeli, saniyede milyonlarca işlem ve yerleşik ileti kuyrukları sunan Redis istemcisi. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | Apache RocketMQ ve Alibaba Cloud Message Queue için tamamen yönetilen RocketMQ istemcisi. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | Alibaba Cloud IoT bağlantısı dahil MQTT istemcisi ve sunucusu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | C# ile karma veritabanı: gömülü veya ağ üzerinden, ilişkisel, zaman serisi, ileti kuyruğu ve KV bir arada. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | NewLife veri yığını üzerine kurulu MySql sürücüsü ve yardımcı katmanı. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | REST, WebSocket ve yerel RPC aktarımları sunan, yerel bağımlılığı olmayan tamamen yönetilen TDengine ADO.NET sürücüsü. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | Üçüncü taraf bağımlılığı olmayan saf C# Presto/Trino ADO.NET sürücüsü ve XCode ORM entegrasyonu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web ve Dağıtık** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | Hızlı yönetim platformu çerçevesi: izinler, SSO, OAuth sunucusu ve CRUD iskeleti. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | Cube için ayrıştırılmış ön uç örneği: Swagger'lı WebAPI arka ucu ile React, Vue ve Blazor istemcileri. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | Dağıtık hizmet platformu: düğüm yönetimi, APM, yapılandırma merkezi, kayıt defteri ve sürüm merkezi. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | Parçalama, yeniden deneme ve geri doldurma ile dağıtık görev ve gerçek zamanlı veri zamanlama platformu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **Yapay Zeka ve Görü** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | 46 LLM sağlayıcısı için birleşik istemci ve kullanıma hazır bir web sohbet uygulaması olan ChatAI. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | Tamamen yönetilen görüntüleme temeli: piksel modeli, kodek sözleşmeleri, çizim ve meta veriler, sıfır yerel bağımlılıkla. | — |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | Görü algoritmaları: NewLife.Imaging üzerinde OCR, barkodlar, nesne algılama ve yüz tanıma. | — |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | .NET için tablosal makine öğrenmesi: veritabanı tablolarını ve Excel sayfalarını dağıtılabilir tahmin ve sınıflandırma modellerine dönüştürün. | — |
| **Endüstriyel ve IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | Protokol sözleşmelerini ve cihaz soyutlamalarını tanımlayan IoT standart kitaplığı. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | NewLife.IoT üzerinde Modbus TCP/RTU/ASCII uygulaması. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | NewLife.IoT üzerinde Siemens PLC protokolü. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | NewLife.IoT üzerinde Omron PLC protokolü. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | NewLife.IoT üzerinde Mitsubishi Melsec PLC protokolü. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | Modbus TCP üzerine kurulu Schneider PLC iletişim sürücüsü. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | Endüstriyel veri erişimi için OPC istemcisi. | — |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | BACnet bina otomasyonu protokol yığını. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | Uzun menzilli IoT bağlantısı için LoRaWAN düşük güçlü geniş alan protokolü. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | Ağ geçidi ve cihaz yönetimi sunan hafif açık kaynak IoT platformu. | — |
| **Araç Telematiği** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | JT/T 808 araç konumlandırma protokolü: 70'ten fazla ileti gövdesi, 2011/2013/2019. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | Ulaştırma yetkilileri için JT/T 809 platformlar arası protokol. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | JT/T 1078 araç içi video: RTP ayrıştırma, FLV/fMP4 yeniden çoğullama ve canlı akış. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **Alan Bileşenleri** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | Excel, Word, PPT, PDF ve 15'ten fazla belge biçimi için tek paket. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | Platformlar arası ses: kodekler, aygıt G/Ç, DSP, kapsayıcılar ve akış. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | Video kodekleri, kapsayıcı biçimleri, çerçeve işleme ve akış. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | Geokodlama ve koordinat dönüşümü ile Baidu, AMap, Tencent ve Tianditu üzerinde birleşik arabirim. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | Çevrimdışı bellek eşlemeli veritabanı ve çevrimiçi API yedeği ile IPv4 coğrafi konumlandırma. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | Yerleşik yıllık veriler ve ay festivali desteğiyle tamamen çevrimdışı çalışan Çin tatilleri ve telafi iş günleri tanımlama kitaplığı. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **Araçlar ve Ürünler** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | Geliştirici araç kutusu: ağ, seri bağlantı noktası, şifreleme, regex, Modbus ve MQTT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | Birim testi uzantıları: test temel sınıfları, veri odaklı testler ve bağımlılık enjeksiyonu yardımcıları. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | Kendi barındırılan Git kaynak kodu yönetim sistemi. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | Daha eski bir ana bilgisayardan başlatıldığında eşleşen .NET çalışma zamanını otomatik olarak yükler. | — |

> Rozetler her projenin birincil paketini gösterir; tema, uzantı ve uydu paketleri ilgili NuGet sayfalarında listelenir. Burada listelenmeyen 30'dan fazla paket (FTP, Office uzantıları, protokol sürücüleri ve daha fazlası) [NewLifeX kuruluşunda](https://github.com/NewLifeX) ve [newlifex.com](https://newlifex.com) adresinde mevcuttur.

## Ekip

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

2002 yılında kurulan NewLife ekibi, yirmi yılı aşkın süredir .NET ve IoT ekosistemi üzerinde çalışıyor, yaklaşık 100 açık kaynak projeyi (bunlardan 44'ü bu haritanın çekirdeğindedir) sürdürüyor ve enerji, lojistik, sağlık, endüstriyel kontrol ile internet sektörlerine yazılım ve donanım entegre çözümler sunuyor. “Öğrenmenin kıdemi olmaz — ustalık saygı kazandırır” sözüyle yaşıyoruz.

Açık kaynak bileşenleri NuGet'ten <!--nuget-total:start-->6.48M<!--nuget-total:end--> kez indirildi (ekosistem genelinde, 2026-10 itibarıyla).

Web sitesi: https://newlifex.com · Açık kaynak kuruluşu: https://github.com/NewLifeX

<details>
<summary>WeChat Resmi Hesabı: 智能大石头 (takip etmek için tarayın)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## Lisans

MIT License © 2002-2026 NewLife-Team

[GitHub](https://github.com/NewLifeX/Stardust) | [Web sitesi](https://newlifex.com)
