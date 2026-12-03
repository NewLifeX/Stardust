# Stardust - Nền tảng dịch vụ phân tán Stardust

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
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Italiano](README.it.md) | [Nederlands](README.nl.md) | [Polski](README.pl.md) | [Türkçe](README.tr.md) | [Bahasa Indonesia](README.id.md) | [فارسی](README.fa.md) | [한국어](README.ko.md) | [العربية](README.ar.md) | [ไทย](README.th.md) | [Bahasa Melayu](README.ms.md)
<!-- lang:end -->

> ⚠️ Bản dịch này có thể đã lỗi thời; bản [README tiếng Anh](README.md) là nguồn chuẩn.
> ℹ️ Cấu trúc của bản dịch này có thể đã lỗi thời; bản [README tiếng Anh](README.md) là nguồn chuẩn.

Stardust là nền tảng tích hợp cho dịch vụ phân tán và vận hành: quản lý nút, trung tâm ứng dụng, trung tâm cấu hình, registry và khám phá dịch vụ, giám sát (tracing và APM), trung tâm phát hành (pipeline, canary và rollback), gateway, dashboard phân tầng và dịch vụ công cụ MCP.

## Cài đặt

```bash
dotnet add package NewLife.Stardust
```

## Bắt đầu nhanh

```csharp
var client = new StarClient("http://star.newlifex.com:6600") { AppId = "app" };
client.Start();
```

<details>
<summary><b>Tính năng</b> (7)</summary>

- Quản lý nút và đưa ứng dụng lên nền tảng trong một giao diện điều khiển duy nhất
- Trung tâm cấu hình với phân phối tự động; registry và khám phá dịch vụ
- Tracing và APM với cảnh báo và dashboard phân tầng
- Trung tâm phát hành: pipeline, phát hành canary và rollback chỉ với một cú nhấp
- Gateway, middleware dữ liệu MySQL/Redis và dịch vụ công cụ MCP
- Dịch vụ chat AI: ứng dụng hạ nguồn gọi mô hình ngôn ngữ lớn qua token đăng nhập của Stardust
- SDK một dòng cho .NET và các ngôn ngữ khác, nhẹ và tự lưu trữ

</details>

## Tài liệu

> 📖 Tài liệu đầy đủ (tiếng Trung): [Tài liệu trong kho](Doc)

## Bản đồ hệ sinh thái

NewLife là một hệ sinh thái phân tầng gồm các dự án mã nguồn mở được đánh phiên bản độc lập. Bản đồ dưới đây được dùng nguyên văn ở mọi kho NewLife; mỗi dự án liên kết tới kho của nó và gói NuGet chính.

| Dự án | Chức năng | Lượt tải |
| --- | --- | --- |
| **Nền tảng** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | Ghi log, cấu hình, cache, mạng, tuần tự hóa, lập lịch và tracing APM. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | Middleware dữ liệu: bảng đơn ở quy mô hàng chục tỷ dòng, tự động phân mảnh, tách đọc-ghi, hơn 10 cơ sở dữ liệu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | Thư viện mạng hiệu năng cao: 1,77 triệu pps / 14,5 Gbps trên một máy (TCP 1KB, 2026-10), 4 triệu kết nối TCP dài hạn. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | Giao tiếp giao thức và khung RPC cho ứng dụng client/server và thiết bị IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | Cài đặt ứng dụng .NET như daemon của hệ điều hành: dịch vụ Windows và systemd trên Linux. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | Mẫu dự án `dotnet new` cho console, web, API, dịch vụ, dữ liệu và IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **Dữ liệu & nhắn tin** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | Client Redis với độ trễ micro giây, hàng triệu thao tác/giây và hàng đợi thông điệp tích hợp. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | Client RocketMQ thuần managed cho Apache RocketMQ và Alibaba Cloud Message Queue. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | Client và máy chủ MQTT, bao gồm kết nối Alibaba Cloud IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | Cơ sở dữ liệu lai viết bằng C#: nhúng hoặc qua mạng, quan hệ, chuỗi thời gian, hàng đợi thông điệp và KV trong một. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | Trình điều khiển MySql và lớp trợ giúp xây trên ngăn xếp dữ liệu NewLife. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | Trình điều khiển TDengine ADO.NET thuần managed với truyền tải REST, WebSocket và RPC gốc, không phụ thuộc native. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | Trình điều khiển Presto/Trino ADO.NET thuần C# không phụ thuộc bên thứ ba, tích hợp ORM XCode. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web & phân tán** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | Khung nền tảng quản trị nhanh: phân quyền, SSO, máy chủ OAuth và khung CRUD. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | Mẫu front-end tách rời cho Cube: backend WebAPI kèm Swagger cùng client React, Vue và Blazor. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | Nền tảng dịch vụ phân tán: quản lý nút, APM, trung tâm cấu hình, đăng ký và trung tâm phát hành. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | Nền tảng lập lịch tác vụ phân tán và dữ liệu thời gian thực với phân mảnh, thử lại và backfill. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **AI & thị giác** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | Client thống nhất cho 46 nhà cung cấp LLM cùng ChatAI, ứng dụng chat web sẵn sàng chạy. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | Nền tảng xử lý ảnh thuần managed: mô hình pixel, khế ước codec, vẽ và siêu dữ liệu không phụ thuộc native. | — |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | Thuật toán thị giác: OCR, mã vạch, phát hiện đối tượng và nhận diện khuôn mặt trên nền NewLife.Imaging. | — |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | Học máy dạng bảng cho .NET: biến bảng cơ sở dữ liệu và trang tính Excel thành mô hình dự đoán và phân loại có thể triển khai. | — |
| **Công nghiệp & IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | Thư viện chuẩn IoT định nghĩa khế ước giao thức và trừu tượng thiết bị. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | Triển khai Modbus TCP/RTU/ASCII trên nền NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | Giao thức PLC Siemens trên nền NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | Giao thức PLC Omron trên nền NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | Giao thức PLC Mitsubishi Melsec trên nền NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | Trình điều khiển giao tiếp PLC Schneider xây trên Modbus TCP. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | Client OPC cho truy cập dữ liệu công nghiệp. | — |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | Ngăn xếp giao thức tự động hóa tòa nhà BACnet. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | Giao thức diện rộng công suất thấp LoRaWAN cho kết nối IoT tầm xa. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | Nền tảng IoT mã nguồn mở nhẹ với quản lý gateway và thiết bị. | — |
| **Telematics xe cộ** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | Giao thức định vị xe JT/T 808: hơn 70 thân thông điệp, 2011/2013/2019. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | Giao thức nền tảng-nền tảng JT/T 809 cho cơ quan quản lý giao thông. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | Video trên xe JT/T 1078: phân tích RTP, remux FLV/fMP4 và phát trực tiếp. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **Thành phần miền** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | Một gói cho Excel, Word, PPT, PDF và hơn 15 định dạng tài liệu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | Âm thanh đa nền tảng: codec, I/O thiết bị, DSP, container và streaming. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | Codec video, định dạng container, xử lý khung hình và streaming. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | Giao diện thống nhất trên Baidu, AMap, Tencent và Tianditu với mã hóa địa lý và chuyển đổi tọa độ. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | Định vị địa lý IPv4 với cơ sở dữ liệu ánh xạ bộ nhớ ngoại tuyến và API trực tuyến dự phòng. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | Thư viện nhận diện ngày lễ và ngày làm bù của Trung Quốc với dữ liệu theo năm tích hợp và hỗ trợ lễ âm lịch, hoàn toàn ngoại tuyến. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **Công cụ & sản phẩm** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | Hộp công cụ nhà phát triển: mạng, cổng nối tiếp, mã hóa, regex, Modbus và MQTT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | Tiện ích mở rộng kiểm thử đơn vị: lớp cơ sở test, test hướng dữ liệu và trợ giúp tiêm phụ thuộc. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | Hệ thống quản lý mã nguồn Git tự lưu trữ. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | Tự động cài đặt .NET runtime phù hợp khi được khởi chạy từ host cũ hơn. | — |

> Huy hiệu hiển thị gói chính của mỗi dự án; các gói theme, tiện ích mở rộng và vệ tinh được liệt kê trên trang NuGet tương ứng. Hơn 30 gói không có trong danh sách này (FTP, tiện ích Office, trình điều khiển giao thức, v.v.) có tại [tổ chức NewLifeX](https://github.com/NewLifeX) và trên [newlifex.com](https://newlifex.com).

## Nhóm

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

Thành lập năm 2002, nhóm NewLife đã dành hơn hai thập kỷ cho hệ sinh thái .NET và IoT, duy trì gần 100 dự án mã nguồn mở (44 dự án là nòng cốt của bản đồ này) và cung cấp giải pháp phần cứng, phần mềm tích hợp cho các ngành điện lực, logistics, y tế, điều khiển công nghiệp và internet. Chúng tôi theo đuổi phương châm “học vấn không phân thứ bậc — tinh thông ắt được tôn trọng”.

Các thành phần mã nguồn mở đã được tải <!--nuget-total:start-->6.48M<!--nuget-total:end--> lần từ NuGet (toàn hệ sinh thái, tính đến 2026-10).

Website: https://newlifex.com · Tổ chức mã nguồn mở: https://github.com/NewLifeX

<details>
<summary>Tài khoản WeChat chính thức: 智能大石头 (quét mã để theo dõi)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## Giấy phép

MIT License © 2002-2026 NewLife-Team

[GitHub](https://github.com/NewLifeX/Stardust) | [Website](https://newlifex.com)
