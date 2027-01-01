# Stardust - แพลตฟอร์มบริการแบบกระจาย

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
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Italiano](README.it.md) | [Nederlands](README.nl.md) | [Polski](README.pl.md) | [Türkçe](README.tr.md) | [Bahasa Indonesia](README.id.md) | [فارسی](README.fa.md) | [한국어](README.ko.md) | [Tiếng Việt](README.vi.md) | [العربية](README.ar.md) | [Bahasa Melayu](README.ms.md)
<!-- lang:end -->

> ⚠️ คำแปลนี้อาจล้าสมัย; ฉบับที่ใช้อ้างอิงคือ [README ภาษาอังกฤษ](README.md)
> ℹ️ โครงสร้างของคำแปลนี้อาจล้าสมัย; ฉบับที่ใช้อ้างอิงคือ [README ภาษาอังกฤษ](README.md)

Stardust คือแพลตฟอร์มแบบบูรณาการสำหรับบริการแบบกระจายและการปฏิบัติการ: การจัดการโหนด, ศูนย์แอปพลิเคชัน, ศูนย์การกำหนดค่า, registry และการค้นพบบริการ, การมอนิเตอร์ (tracing และ APM), ศูนย์ Release (pipeline, canary และ rollback), เกตเวย์, แดชบอร์ดแบบหลายชั้น และบริการเครื่องมือ MCP

## การติดตั้ง

```bash
dotnet add package NewLife.Stardust
```

## เริ่มต้นอย่างรวดเร็ว

```csharp
var client = new StarClient("http://star.newlifex.com:6600") { AppId = "app" };
client.Start();
```

<details>
<summary><b>คุณสมบัติ</b> (6)</summary>

- การจัดการโหนดและการเชื่อมต่อแอปพลิเคชันในคอนโซลเดียว
- ศูนย์การกำหนดค่าที่ส่งข้อมูลอัตโนมัติ; registry และการค้นพบบริการ
- tracing และ APM พร้อมการแจ้งเตือนและแดชบอร์ดแบบหลายชั้น
- ศูนย์ Release: pipeline, การปล่อยแบบ canary และ rollback ด้วยคลิกเดียว
- เกตเวย์, มิดเดิลแวร์ข้อมูล MySQL/Redis และบริการเครื่องมือ MCP
- SDK เพียงบรรทัดเดียวสำหรับ .NET และภาษาอื่น ๆ น้ำหนักเบาและโฮสต์เองได้

</details>

## เอกสาร

> 📖 เอกสารฉบับเต็ม (ภาษาจีน): [เอกสารในคลัง](Doc)

## แผนผังระบบนิเวศ

ระบบนิเวศ NewLife แบ่งชั้นตามการพึ่งพา แต่ละโปรเจ็กต์มีเวอร์ชันและรอบการออกรุ่นเป็นของตนเอง แผนผังด้านล่างเหมือนกันทุกคำในทุกคลังของ NewLife; แต่ละโปรเจ็กต์ลิงก์ไปยังคลังโค้ดและแพ็กเกจ NuGet ที่ตรงกัน

| โปรเจ็กต์ | หน้าที่ | ดาวน์โหลด |
| --- | --- | --- |
| **รากฐาน** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | ไลบรารีหลักของระบบนิเวศ NewLife: รวมการบันทึก (logging), การกำหนดค่า, แคช, เครือข่าย, การทำให้เป็นอนุกรม (serialization), การจัดตารางเวลา และ APM tracing ไว้ในที่เดียว เน้นประสิทธิภาพสูงและการจัดสรรหน่วยความจำต่ำ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | มิดเดิลแวร์ข้อมูล .NET ประสิทธิภาพสูง: ใช้แคชหลายระดับ การแบ่งตารางและฐานข้อมูลอัตโนมัติ และการสืบค้นแบบ strongly typed เพื่อรองรับตารางเดียวระดับหมื่นล้านแถว ทำงานร่วมกับฐานข้อมูลหลายสิบชนิด | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | ไลบรารีสื่อสารเครือข่าย .NET ประสิทธิภาพสูง รองรับ TCP/UDP และ SRMP วัดได้จริงบนเครื่องเดียว 1.77 ล้าน pps และการเชื่อมต่ออายุยาว 4 ล้านรายการ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | กรอบการสื่อสารระยะไกล .NET แบบรวมศูนย์: ใช้ SRMP, HTTP และ WebSocket รองรับ RPC, การพุชแบบสตรีม, การส่งคำสั่งไปยังอุปกรณ์ และการอัปเดตอัตโนมัติ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | กรอบบริการข้ามแพลตฟอร์มสำหรับแอปพลิเคชัน .NET ที่ทำงานแบบต่อเนื่อง: ติดตั้งโปรแกรมเป็นบริการของระบบ มีทั้งการเริ่ม/หยุด, การเฝ้าติดตาม, การรีสตาร์ต และการฟื้นตัวอัตโนมัติ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | ชุดเทมเพลต dotnet new สำหรับโปรเจ็กต์ NewLife: ครอบคลุมระบบหลังบ้านผู้ดูแล, WebApi, เลเยอร์ข้อมูล, งานพื้นหลัง, ดีมอนระบบ และบริการเครือข่าย | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **ที่เก็บข้อมูลและข้อความ** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | ไคลเอนต์ Redis .NET ประสิทธิภาพสูง: ความหน่วงระดับไมโครวินาที พร้อมพูลการเชื่อมต่อและคิวข้อความในตัว รองรับ Redis ของ Alibaba Cloud, Tencent Cloud และ Huawei Cloud | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | ไคลเอนต์ RocketMQ .NET แบบ managed ล้วน: รองรับการเชื่อมต่อทั้งโปรโตคอล Remoting และ gRPC ไม่มีดีเพนเดนซีจากบุคคลที่สาม รองรับ Apache RocketMQ และคิวข้อความบนคลาวด์หลายเจ้า | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | การใช้งานโปรโตคอล MQTT ที่ไม่มีดีเพนเดนซีจากบุคคลที่สาม: แพ็กเกจเดียวมีทั้งไคลเอนต์และ Broker ครอบคลุม 3.1 ถึง 5.0 พร้อมคลัสเตอร์ การบริดจ์ และเอนจินกฎในตัว | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | ฐานข้อมูลไฮบริด C# ล้วน: ทำงานได้ทั้งแบบฝังตัวและแบบเครือข่าย เอนจินเดียวผสานรีเลชัน, อนุกรมเวลา, คิวข้อความ และคีย์-แวลู เพียงคัดลอกโฟลเดอร์ก็สำรองข้อมูลและย้ายระบบได้ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | ไดรเวอร์ MySQL ADO.NET แบบ C# ล้วนและไม่มีดีเพนเดนซีจากบุคคลที่สาม: เพิ่มปริมาณงานด้วยการเขียนแบบกลุ่มผ่านไปป์ไลน์และการทำงานแบบอะซิงโครนัสทั้งสาย รองรับ XCode และ EF | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | ไดรเวอร์ TDengine ADO.NET แบบ C# ล้วน: เลือก REST, WebSocket หรือ RPC แบบเนทีฟอัตโนมัติตามที่อยู่ โดยสองแบบแรกไม่ต้องใช้ไลบรารีไดนามิกในเครื่อง | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | ไดรเวอร์ ADO.NET แบบ C# ล้วนและไม่มีดีเพนเดนซีจากบุคคลที่สาม: แพ็กเกจเดียวใช้ได้กับทั้ง PrestoDB และ Trino ปรับให้เข้ากับ XCode ก่อน และรองรับ EF Core/EF6 แบบอ่านอย่างเดียว | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **เว็บและระบบกระจาย** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | โครงสร้างพื้นฐานสำหรับพัฒนาระบบหลังบ้าน .NET อย่างรวดเร็ว: เพียงกำหนดเอนทิตีก็ได้ระบบหลังบ้านผู้ดูแลที่มีสิทธิ์ผู้ใช้และ API มาตรฐาน พร้อม SSO, เซิร์ฟเวอร์ OAuth และความสามารถหลายผู้เช่าในตัว | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.Vue](https://github.com/NewLifeX/NewLife.Cube/tree/master/NewLife.Cube.Vue) | สกินฟรอนต์เอนด์ Vue 3 + Element Plus ของ Cube: เมื่อแบ็กเอนด์กำหนดคอนโทรลเลอร์และเมทาดาทาของฟิลด์ ก็ได้หน้าจอ CRUD ที่ใช้งานได้ รองรับการเขียนทับบางส่วนและการประกอบแบบไมโครฟรอนต์เอนด์ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.Vue?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.Vue) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | สกินฟรอนต์เอนด์ React 19 + Ant Design 6 ของ Cube: สร้างรายการและฟอร์มตามเมทาดาทาฟิลด์จากแบ็กเอนด์ เพียงเพิ่มแพ็กเกจคู่กับ NewLife.Cube ก็ได้ระบบหลังบ้านผู้ดูแลที่สมบูรณ์ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | รวมการค้นหาบริการ, การกำหนดค่า, การเฝ้าติดตาม, การเผยแพร่ และเกตเวย์ของแอปพลิเคชันแบบกระจายไว้ในแพลตฟอร์มเดียว เพียงเพิ่มโค้ดสองบรรทัดในแอปและติดตั้งเอเจนต์หนึ่งตัวบนโหนดก็เชื่อมต่อได้ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | แพลตฟอร์มจัดงานแบบกระจายและการคำนวณข้อมูลแบบเรียลไทม์บน .NET ล้วน: แบ่งงานใหญ่เป็นชาร์ดที่ประมวลผลขนานกัน ลองใหม่เมื่อล้มเหลวอัตโนมัติ ฝั่งธุรกิจเพียงเขียน Handler เดียว | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **AI ส่วนติดต่อผู้ใช้และ Vision** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | ไลบรารีพื้นฐาน AI โอเพนซอร์สสำหรับ .NET: ใช้อินเทอร์เฟซ IChatClient แบบรวมศูนย์เชื่อมต่อผู้ให้บริการโมเดล 47 ราย พร้อมความสามารถเรียกใช้ฟังก์ชัน, MCP, มัลติโมดัล และหลายเอเจนต์ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [ChatAI](https://github.com/NewLifeX/NewLife.AI/tree/master/NewLife.ChatAI) | ระบบสนทนาเว็บมาตรฐานโอเพนซอร์สและเกตเวย์ AI ที่สร้างบน NewLife.AI: มีการสนทนาหลายโมเดล, การจัดการทักษะและการใช้งาน และติดตั้งแยกได้หรือฝังใน ASP.NET Core | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ChatAI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ChatAI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | ไลบรารีพื้นฐานภาพ .NET แบบ managed ล้วน: เข้ารหัส/ถอดรหัสหลายรูปแบบ, ประมวลผลพิกเซล และเรนเดอร์ 2D ได้โดยไม่ต้องใช้คอมโพเนนต์กราฟิกของระบบ รองรับ NativeAOT | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Imaging?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Imaging) |
| [NewLife.UI](https://github.com/NewLifeX/NewLife.UI) | กรอบอินเทอร์เฟซข้ามแพลตฟอร์มสำหรับ HMI งานควบคุมอุตสาหกรรม, แผงเฝ้าติดตาม และสำนักงานที่ใช้เทคโนโลยีภายในประเทศ: ให้โครงสร้างอินเทอร์เฟซ, เลย์เอาต์, สไตล์ และการกำหนดเส้นทางอินพุตแบบ managed ล้วน ใช้การเชื่อมต่อเนทีฟก่อนและวาดเองเป็นทางสำรอง | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UI) |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | ไลบรารีเข้าใจภาพสำหรับ .NET: เปลี่ยนพิกเซลเป็นผลลัพธ์ข้อความ, บาร์โค้ด, วัตถุ และใบหน้าที่ค้นหาและใช้ตัดสินใจได้ โดยเปลี่ยนเอนจินการจดจำได้ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Vision?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Vision) |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | ไลบรารีแมชชีนเลิร์นนิงสำหรับข้อมูลตารางและข้อมูลสตรีมบน .NET: เปลี่ยนตารางธุรกิจเป็นโมเดลที่นำไปใช้ได้ในสี่ขั้นตอน คือดึงข้อมูล, ฝึก, บันทึก และพยากรณ์ และใช้ผลการฝึกจากภายนอกซ้ำได้ผ่าน ONNX | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ML?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ML) |
| **อุตสาหกรรมและ IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | ไลบรารีมาตรฐาน IoT: กำหนดอินเทอร์เฟซไดรเวอร์, โมเดลอุปกรณ์ และสัญญาการขนส่งแบบรวมศูนย์ แยกแพลตฟอร์ม IoT ออกจากไดรเวอร์ฮาร์ดแวร์ และมีไดรเวอร์ทั่วไปอย่างพอร์ตอนุกรม, TCP และ HTTP | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | ไลบรารีโปรโตคอล Modbus สำหรับงานภาคสนามอุตสาหกรรม: มีทั้งฝั่งมาสเตอร์และสเลฟ ครอบคลุม 19 ฟังก์ชันโค้ดและการขนส่ง TCP/UDP/RTU/ASCII รองรับการรวมที่อยู่ที่ต่อเนื่องกันเพื่อเก็บข้อมูลแบบกลุ่ม | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | ไลบรารีโปรโตคอล Siemens S7: เข้าถึงซีรีส์ S7-200 ถึง S7-1500 แบบ managed ล้วน รองรับการอ่าน/เขียน DB และพื้นที่อินพุต/เอาต์พุต มี PLC simulator ในตัว และใช้เป็นไดรเวอร์มาตรฐาน IoT ได้ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | ไลบรารีโปรโตคอล PLC ของ Omron: รองรับทั้งรุ่นอีเทอร์เน็ตและพอร์ตอนุกรมด้วย FINS/TCP, FINS/UDP และ HostLink อ่าน/เขียนพื้นที่หน่วยความจำและเฝ้าติดตามอุปกรณ์ได้โดยไม่ต้องมีดีเพนเดนซีจากบุคคลที่สาม | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | ไลบรารีสื่อสาร PLC Mitsubishi: ครอบคลุมซีรีส์ FX, Q และ iQ-R ด้วย FxLinks ผ่านพอร์ตอนุกรมและเฟรมอีเทอร์เน็ต MC, SLMP เป็น managed ล้วนและไม่พึ่งพาไลบรารีที่ต้องซื้อลิขสิทธิ์เชิงพาณิชย์ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | ไดรเวอร์สื่อสาร PLC Schneider: แปลงที่อยู่เนทีฟอย่าง %MW, %M, %I, %QW บน Modbus TCP ซ่อนรายละเอียดโปรโตคอลด้วยการอ่าน/เขียนแบบแท็กและการแปลงชนิดข้อมูลอัตโนมัติ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | ไดรเวอร์โปรโตคอล OPC UA และ OPC DA: รวมเซิร์ฟเวอร์ OPC ทั้งสองแบบเป็นอินเทอร์เฟซอ่าน/เขียนจุดข้อมูล IoT เดียวกัน ส่งผลลัพธ์พร้อม quality code และ timestamp เพื่อการควบคุมกระบวนการและการเก็บข้อมูลในงานผลิต | [![OPC UA](https://img.shields.io/nuget/dt/NewLife.OpcUa?style=flat-square&logo=nuget&label=OPC%20UA)](https://www.nuget.org/packages/NewLife.OpcUa) [![OPC DA](https://img.shields.io/nuget/dt/NewLife.OpcDa?style=flat-square&logo=nuget&label=OPC%20DA)](https://www.nuget.org/packages/NewLife.OpcDa) |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | สแตกโปรโตคอล BACnet/IP สำหรับระบบอัตโนมัติในอาคาร: พัฒนาแบบ managed ล้วน รองรับการค้นหาอุปกรณ์, อ่าน/เขียนพร็อพเพอร์ตี้, การสมัครรับการเปลี่ยนแปลง COV และการจัดการสัญญาณเตือน มีทั้งไคลเอนต์และเซิร์ฟเวอร์ และใช้เป็นไดรเวอร์แพลตฟอร์ม IoT ได้ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | สแตกครบทั้ง Network Server และ Application Server ของ LoRaWAN: พัฒนาด้วย C# ล้วน รองรับเกตเวย์ Semtech และครอบคลุมการเข้าร่วมเครือข่าย OTAA/ABP, การจัดส่งขาลง Class A/C และการบันทึกข้อมูลถาวร | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | แพลตฟอร์ม IoT และเกตเวย์เอจแบบเบา: เก็บข้อมูลอุปกรณ์ด้วยไดรเวอร์ NewLife.IoT แล้วรายงานผ่าน HTTP/MQTT พร้อมส่งคำสั่งควบคุมกลับไป ใช้เป็นโครงตั้งต้นสำหรับแพลตฟอร์มที่กำหนดเองได้ | — |
| **โทรมาติกส์ยานพาหนะ** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | ครบทั้งสายสำหรับระบุตำแหน่งและเฝ้าติดตามยานพาหนะตาม JT/T 808: ครอบคลุมโปรโตคอลสามรุ่น 2011/2013/2019 และข้อความ 70+ แบบ พร้อมเกตเวย์ TCP, ระบบจัดการบนเว็บ และบริการฝั่งรับข้อมูล | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | โปรโตคอลเชื่อมต่อแพลตฟอร์มตามมาตรฐาน JT/T 809: มีทั้งไคลเอนต์และเซิร์ฟเวอร์สำหรับแพลตฟอร์มกำกับดูแลการขนส่งระดับสูงและระดับล่าง รองรับการเข้ารหัสลิงก์ ครอบคลุมข้อความธุรกิจครบสามรุ่น 2011/2013/2019 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | โปรโตคอลวิดีโอในรถ JT/T 1078: แยกวิเคราะห์ RTP และเปลี่ยนคอนเทนเนอร์เป็น FLV/fMP4 ให้การเชื่อมต่อ TCP/UDP, การถ่ายทอดสดผ่าน HTTP/WebSocket และการเล่นไฟล์บันทึกย้อนหลัง | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **คอมโพเนนต์เฉพาะทาง** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | ไลบรารีเอกสารสำนักงานโอเพนซอร์สสำหรับ .NET: อ่านและเขียน Excel, Word, PPT, PDF และรูปแบบอื่น ๆ ได้อย่างเป็นเอกภาพโดยไม่ต้องมีดีเพนเดนซีภายนอก และมีสแนปช็อตโครงสร้างกับการแพตช์ตามจุดอ้างอิงสำหรับการแก้ไขด้วย AI | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | ไลบรารีประมวลผลเสียงข้ามแพลตฟอร์มสำหรับ .NET: เน้น managed ล้วนในการเข้ารหัส/ถอดรหัส, DSP, การประมวลผลเสียงขั้นต้น และการอ่าน/เขียนคอนเทนเนอร์ โดยประกอบห่วงโซ่สัญญาณได้อย่างอิสระ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | ไลบรารีวิดีโอ .NET สำหรับการเฝ้าติดตาม IoT และสื่อสตรีมมิ่งแบบเรียลไทม์: จัดการการเข้ารหัส/ถอดรหัส, คอนเทนเนอร์ และการส่งสตรีมด้วย API ระดับเฟรม ครอบคลุมสถานการณ์วิดีโอเช่น ONVIF และ GB/T 28181 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | รวมบริการภูมิศาสตร์ Baidu, AMap, Tencent และ Tianditu ไว้ใต้อินเทอร์เฟซ IMap เดียว มีการแปลงพิกัดไป-กลับและการตัดวงจรสำหรับหลายคีย์ในตัว เปลี่ยนผู้ให้บริการโดยไม่ต้องแก้โค้ดธุรกิจ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | ไลบรารีระบุถิ่นที่อยู่ IPv4 สำหรับฝั่งเซิร์ฟเวอร์: โหมดออฟไลน์ค้นหาแบบไบนารีบนไฟล์ memory-mapped เพื่อเลี่ยงการโหลดทั้งตาราง โหมดออนไลน์เป็นทางเลือกและมีแคช และไฟล์ข้อมูลอัปเดตอัตโนมัติ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | ไลบรารีวันหยุดจีนแบบออฟไลน์สำหรับการลงเวลา, การจัดกะ และการคิดค่าบริการ: มีข้อมูลวันหยุดและวันชดเชยในตัว คำนวณปีในอนาคตได้ พร้อมปฏิทินจันทรคติและ 24 ฤดูกาลตามปฏิทินจีน | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **เครื่องมือและผลิตภัณฑ์** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | กล่องเครื่องมือออฟไลน์ข้ามแพลตฟอร์มสำหรับนักพัฒนาและฝ่ายปฏิบัติการ: รวมความสามารถทั่วไป เช่น การสร้างโค้ด, การดีบักเครือข่ายและอุปกรณ์อุตสาหกรรม, การเข้ารหัส/ถอดรหัส, regex และการประมวลผลข้อความ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | ไลบรารีควบคุมลำดับการรันการทดสอบ xUnit: รองรับการรันตามลำดับในซอร์สโค้ด หรือระบุลำดับความสำคัญด้วยแอตทริบิวต์ TestOrder เพื่อให้เทสที่มีการพึ่งพากันทำงานตามที่คาดไว้ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [XProxy](https://github.com/NewLifeX/XProxy) | โฮสต์เซิร์ฟเวอร์พร็อกซี: กระบวนการเดียวโฮสต์การส่งต่อพอร์ต NAT และพร็อกซี HTTP แบบไปข้างหน้าและย้อนกลับพร้อมกัน ติดตั้งเป็นบริการของระบบได้ รองรับการอัปเดตการกำหนดค่าแบบร้อนและ NativeAOT | — |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | แพลตฟอร์ม Git ที่โฮสต์เองพร้อมใช้งานทันที: รองรับคลังแบบสาธารณะและส่วนตัว พร้อมสิทธิ์สองระดับคือทีมและบุคคล มีการเรียกดูโค้ด, การตรวจสอบ Blame และการตรวจสอบการกระทำย้อนหลังในตัว | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | ตัวติดตั้งรันไทม์ .NET ที่เปิดจากโฮสต์รุ่นเก่าได้: เลือกเวอร์ชัน LTS/STS ตามระบบและติดตั้งแบบเงียบอัตโนมัติ ครอบคลุม Windows และ Linux รุ่นเก่า | — |

> ป้ายแสดงแพ็กเกจ NuGet หลักของแต่ละโปรเจ็กต์; OPC แสดงแพ็กเกจ UA และ DA เคียงกัน แพ็กเกจธีม แพ็กเกจส่วนขยาย และแพ็กเกจดาวเทียมอื่น ๆ ดูได้ที่หน้า NuGet ของแต่ละโปรเจ็กต์ คอมโพเนนต์อื่นที่ไม่ได้ระบุในตารางนี้ (ส่วนขยาย Office, ไดรเวอร์โปรโตคอลและสกินต่าง ๆ) ดูได้ที่[องค์กร NewLifeX](https://github.com/NewLifeX) และ [newlifex.com](https://newlifex.com)

## ทีมงาน

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

ทีม NewLife ก่อตั้งในปี 2002 และใช้เวลากว่าสองทศวรรษในระบบนิเวศเทคโนโลยี .NET, IoT และ AI ดูแลโปรเจ็กต์โอเพนซอร์สเกือบ 100 โปรเจ็กต์ (ในจำนวนนี้ 48 โปรเจ็กต์เป็นโครงการหลักที่อยู่ในแผนผังระบบนิเวศ) เรายึดคติว่า "การเรียนรู้ไม่มีอาวุโส ผู้เชี่ยวชาญคือผู้ที่ได้รับความนับถือ"

โปรเจ็กต์โอเพนซอร์สครอบคลุมอุตสาหกรรมต่าง ๆ เช่น พลังงาน, โลจิสติกส์และการขนส่งด่วน, การแพทย์และสุขภาพ, อิเล็กทรอนิกส์ยานยนต์, การควบคุมอุตสาหกรรม, การศึกษา, อีคอมเมิร์ซข้ามพรมแดน, การบริหารองค์กร, อินเทอร์เน็ต, บิ๊กดาต้า และเทคโนโลยีสารสนเทศภายในประเทศ โดยมอบโซลูชันแบบบูรณาการทั้งซอฟต์แวร์และฮาร์ดแวร์ให้กับอุตสาหกรรมเหล่านี้

คอมโพเนนต์โอเพนซอร์สถูกดาวน์โหลดสะสม <!--nuget-total:start-->6.97M<!--nuget-total:end--> ครั้งจาก NuGet (นับทั้งระบบนิเวศ ณ 2026-12)

เว็บไซต์: https://newlifex.com · องค์กรโอเพนซอร์ส: https://github.com/NewLifeX · NuGet: https://www.nuget.org/profiles/newlife

<details>
<summary>บัญชีทางการ WeChat: 智能大石头 (สแกนเพื่อติดตาม)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## สัญญาอนุญาต

MIT License © 2002-2026 NewLife-Team

[GitHub](https://github.com/NewLifeX/Stardust) | [Website](https://newlifex.com)
