# Stardust - پلتفرم Stardust برای سرویس‌های توزیع‌شده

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
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Italiano](README.it.md) | [Nederlands](README.nl.md) | [Polski](README.pl.md) | [Türkçe](README.tr.md) | [Bahasa Indonesia](README.id.md) | [한국어](README.ko.md) | [Tiếng Việt](README.vi.md) | [العربية](README.ar.md) | [ไทย](README.th.md) | [Bahasa Melayu](README.ms.md)
<!-- lang:end -->

> ⚠️ ممکن است این ترجمه از نسخه اصلی عقب‌تر باشد؛ نسخه معتبر [English README](README.md) است.
> ℹ️ ممکن است ساختار این ترجمه از نسخه اصلی عقب‌تر باشد؛ نسخه معتبر [English README](README.md) است.

Stardust یک پلتفرم یکپارچه برای سرویس‌های توزیع‌شده و عملیات است: مدیریت گره، مرکز برنامه‌ها، مرکز پیکربندی، رجیستری و کشف سرویس، پایش (ردیابی و APM)، مرکز انتشار (خطوط لوله، انتشار تدریجی و بازگردانی)، گیت‌وی، داشبوردهای لایه‌بندی‌شده و سرویس ابزار MCP.

## نصب

```bash
dotnet add package NewLife.Stardust
```

## شروع سریع

```csharp
var client = new StarClient("http://star.newlifex.com:6600") { AppId = "app" };
client.Start();
```

<details>
<summary><b>ویژگی‌ها</b> (6)</summary>

- مدیریت گره و پذیرش برنامه‌ها در یک کنسول
- مرکز پیکربندی با تحویل خودکار؛ رجیستری و کشف سرویس
- ردیابی و APM با هشدارها و داشبوردهای لایه‌بندی‌شده
- مرکز انتشار: خطوط لوله، انتشار تدریجی (Canary) و بازگردانی با یک کلیک
- گیت‌وی، میان‌افزار داده MySQL/Redis و سرویس ابزار MCP
- SDKهای تک‌خطی برای .NET و زبان‌های دیگر، سبک و خودمیزبان

</details>

## مستندات

> 📖 مستندات کامل (چینی): [مستندات مخزن](Doc)

## نقشه زیست‌بوم

زیست‌بوم NewLife بر پایه وابستگی‌ها لایه‌بندی شده است و هر پروژه نسخه و چرخه انتشار مستقل خود را دارد. نقشه زیر در همه مخزن‌های NewLife عیناً یکسان است؛ هر پروژه به مخزن کد و بسته NuGet متناظر خود پیوند دارد.

| پروژه | کارکرد | دانلودها |
| --- | --- | --- |
| **پایه** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | کتابخانه هسته پایه زیست‌بوم NewLife: ثبت لاگ، پیکربندی، حافظه نهان، شبکه، سریال‌سازی، زمان‌بندی و ردیابی APM را یکپارچه ارائه می‌دهد و کارایی بالا را با تخصیص حافظه کم همراه می‌کند. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | میان‌افزار داده .NET با کارایی بالا: با حافظه نهان چندسطحی، شاردینگ و تفکیک خودکار جدول‌ها و پایگاه‌های داده و پرس‌وجوی نوع‌قوی، جدول‌های منفرد در مقیاس ده‌ها میلیارد ردیف را پشتیبانی می‌کند و با ده‌ها پایگاه داده سازگار است. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | کتابخانه ارتباط شبکه .NET با کارایی بالا: از پروتکل‌های TCP/UDP و SRMP پشتیبانی می‌کند و در آزمون روی یک ماشین به 1.77 میلیون pps و 4 میلیون اتصال دیرپا رسیده است. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | چارچوب یکپارچه ارتباط از راه دور .NET: فراخوانی RPC، ارسال جریانی، ارسال دستور به دستگاه‌ها و به‌روزرسانی خودکار را روی SRMP، HTTP و WebSocket ارائه می‌دهد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | چارچوب سرویس چندپلتفرمی برای برنامه‌های دیرپای .NET: برنامه را به‌عنوان سرویس سیستم نصب می‌کند و راه‌اندازی، توقف، پایش، راه‌اندازی مجدد و خودترمیمی را یکپارچه فراهم می‌کند. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | مجموعه قالب‌های dotnet new برای پروژه‌های NewLife: پنل مدیریت، WebApi، لایه داده، کارهای پس‌زمینه، سرویس نگهبان سیستم و سرویس‌های شبکه را پوشش می‌دهد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **داده و پیام‌رسانی** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | کلاینت Redis برای .NET با کارایی بالا: تأخیر در حد میکروثانیه، مخزن اتصال و صف پیام داخلی، سازگار با Redis در Alibaba Cloud، Tencent Cloud و Huawei Cloud. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | کلاینت کاملاً مدیریت‌شده RocketMQ برای .NET: اتصال با دو پروتکل Remoting و gRPC، بدون هیچ وابستگی شخص ثالث، سازگار با Apache RocketMQ و صف‌های پیام چند سرویس ابری. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | پیاده‌سازی پروتکل MQTT بدون هیچ وابستگی شخص ثالث: کلاینت و Broker هر دو در یک بسته، پوشش نسخه‌های 3.1 تا 5.0، همراه با خوشه‌بندی، پل و موتور قواعد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | پایگاه داده هیبریدی تماماً C#: در دو حالت نهفته و شبکه‌ای کار می‌کند و یک موتور، پایگاه داده رابطه‌ای، سری‌زمانی، صف پیام و ذخیره‌سازی کلید-مقدار را یکجا دارد؛ برای پشتیبان‌گیری و انتقال کافی است پوشه را کپی کنید. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | درایور ADO.NET برای MySQL، تماماً C# و بدون وابستگی شخص ثالث: با نوشتن دسته‌ای خط‌لوله‌ای و ناهمگامی در کل مسیر، توان عبوری را بالا می‌برد و از XCode و EF پشتیبانی می‌کند. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | درایور ADO.NET TDengine تماماً C#: بر اساس آدرس، خودکار میان REST، WebSocket یا RPC بومی انتخاب می‌کند؛ دو گزینه نخست به کتابخانه پویا روی ماشین نیاز ندارند. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | درایور ADO.NET تماماً C# و بدون وابستگی شخص ثالث: یک بسته برای PrestoDB و Trino، با اولویت سازگاری با XCode و پشتیبانی فقط‌خواندنی از EF Core/EF6. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **وب و توزیع‌شده** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | زیرساخت توسعه سریع پنل مدیریت برای .NET: با تعریف هر موجودیت، پنل مدیریتی با مجوزهای کاربر و API استاندارد به‌دست می‌آید؛ SSO، سرور OAuth و چندمستأجری به‌صورت داخلی فراهم است. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.Vue](https://github.com/NewLifeX/NewLife.Cube/tree/master/NewLife.Cube.Vue) | پوسته فرانت‌اند Cube با Vue 3 + Element Plus: پس از تعریف کنترلر و فراداده فیلدها در بک‌اند، صفحه‌های CRUD آماده به‌دست می‌آید؛ امکان بازنویسی موضعی و سوار کردن روی ریزفرانت‌اند وجود دارد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.Vue?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.Vue) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | پوسته فرانت‌اند Cube با React 19 + Ant Design 6: بر پایه فراداده فیلدهای بک‌اند فهرست‌ها و فرم‌ها را تولید می‌کند؛ با NewLife.Cube و افزودن بسته‌ها، پنل مدیریت کامل فراهم می‌شود. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | ثبت و کشف سرویس، پیکربندی، پایش، انتشار و دروازه برنامه‌های توزیع‌شده را در یک پلتفرم گرد می‌آورد؛ برای اتصال، برنامه دو خط کد اضافه می‌کند و هر گره یک عامل نصب می‌کند. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | پلتفرم زمان‌بندی کارهای توزیع‌شده و محاسبه داده بلادرنگ تماماً .NET: کارهای بزرگ را به بخش‌های موازی تقسیم می‌کند و در صورت خطا خودکار تلاش مجدد می‌کند؛ کسب‌وکار فقط یک Handler می‌نویسد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **هوش مصنوعی، رابط کاربری و بینایی** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | کتابخانه پایه هوش مصنوعی متن‌باز برای .NET: با رابط یکپارچه IChatClient به 47 ارائه‌دهنده سرویس مدل وصل می‌شود و فراخوانی تابع، MCP، چندوجهی و چندعاملی را فراهم می‌کند. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [ChatAI](https://github.com/NewLifeX/NewLife.AI/tree/master/NewLife.ChatAI) | سیستم گفتگوی وب استاندارد و دروازه هوش مصنوعی متن‌باز بر پایه NewLife.AI: گفتگو با چند مدل، مدیریت مهارت‌ها و مصرف را فراهم می‌کند و می‌توان آن را مستقل مستقر کرد یا در ASP.NET Core جاسازی کرد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ChatAI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ChatAI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | کتابخانه پایه تصویرپردازی .NET با کد کاملاً مدیریت‌شده: بدون نیاز به مؤلفه‌های گرافیکی سیستم، کدگذاری و رمزگشایی چندقالبی، پردازش پیکسل و رندر دوبعدی را انجام می‌دهد و از NativeAOT پشتیبانی می‌کند. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Imaging?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Imaging) |
| [NewLife.UI](https://github.com/NewLifeX/NewLife.UI) | چارچوب رابط کاربری چندپلتفرمی برای HMI صنعتی، پنل‌های پایش و محیط‌های اداری بومی‌سازی‌شده: درخت رابط کاربری، چیدمان، سبک و مسیریابی ورودی را کاملاً مدیریت‌شده فراهم می‌کند؛ پل بومی در اولویت است و رسم سفارشی نقش پشتیبان را دارد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UI) |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | کتابخانه درک بینایی برای .NET: پیکسل‌ها را به نتایج متن، بارکد، شیء و چهره تبدیل می‌کند که قابل جستجو و تصمیم‌گیری هستند؛ موتور تشخیص قابل جایگزینی است. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Vision?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Vision) |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | کتابخانه یادگیری ماشین برای داده‌های جدولی و جریانی در .NET: با چهار گام دریافت داده، آموزش، ذخیره و پیش‌بینی، جدول‌های کسب‌وکار را به مدل‌های قابل استقرار تبدیل می‌کند و با ONNX از خروجی آموزش بیرونی بهره می‌گیرد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ML?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ML) |
| **صنعتی و IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | کتابخانه استاندارد اینترنت اشیا: رابط یکپارچه درایور، مدل شیء و قرارداد انتقال را تعریف می‌کند تا پلتفرم IoT از درایورهای سخت‌افزاری جدا شود؛ درایورهای عمومی پورت سریال، TCP و HTTP را نیز ارائه می‌دهد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | کتابخانه پروتکل Modbus برای محیط صنعتی: هر دو سمت اصلی و پیرو را دارد، 19 کد عملکرد و انتقال‌های TCP/UDP/RTU/ASCII را پوشش می‌دهد و جمع‌آوری دسته‌ای با ادغام آدرس‌های پیوسته را پشتیبانی می‌کند. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | کتابخانه پروتکل S7 زیمنس: دسترسی کاملاً مدیریت‌شده به خانواده‌های S7-200 تا S7-1500، خواندن و نوشتن نواحی DB و ورودی/خروجی، شبیه‌ساز PLC داخلی و قابلیت استفاده به‌عنوان درایور استاندارد IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | کتابخانه پروتکل PLC Omron: با FINS/TCP، FINS/UDP و HostLink مدل‌های شبکه‌ای و سریالی را پوشش می‌دهد و بدون وابستگی شخص ثالث، خواندن و نوشتن نواحی حافظه و پایش دستگاه را ممکن می‌کند. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | کتابخانه ارتباط PLC میتسوبیشی: با FxLinks سریالی و قاب‌های اترنت MC و SLMP خانواده‌های FX، Q و iQ-R را پوشش می‌دهد؛ کاملاً مدیریت‌شده است و به کتابخانه‌های دارای مجوز تجاری وابسته نیست. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | درایور ارتباط PLC اشنایدر: بر پایه Modbus TCP آدرس‌های بومی مانند %MW، %M، %I و %QW را تجزیه می‌کند و با خواندن و نوشتن برچسبی و تبدیل نوع خودکار، جزئیات پروتکل را پنهان می‌کند. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | درایور پروتکل OPC UA و OPC DA: دو نوع سرور OPC را زیر یک رابط خواندن و نوشتن نقاط IoT یکپارچه می‌کند و نتیجه را با کد کیفیت و برچسب زمانی برمی‌گرداند؛ برای کنترل فرایند و جمع‌آوری داده تولیدی. | [![OPC UA](https://img.shields.io/nuget/dt/NewLife.OpcUa?style=flat-square&logo=nuget&label=OPC%20UA)](https://www.nuget.org/packages/NewLife.OpcUa) [![OPC DA](https://img.shields.io/nuget/dt/NewLife.OpcDa?style=flat-square&logo=nuget&label=OPC%20DA)](https://www.nuget.org/packages/NewLife.OpcDa) |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | پشته پروتکل اتوماسیون ساختمان BACnet/IP: کشف دستگاه، خواندن و نوشتن ویژگی‌ها، اشتراک تغییر COV و مدیریت هشدار را کاملاً مدیریت‌شده پیاده‌سازی می‌کند؛ هم کلاینت و هم سرور دارد و می‌تواند درایور پلتفرم IoT باشد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | پشته کامل سرور شبکه و برنامه LoRaWAN: پیاده‌سازی تماماً C#، اتصال به گیت‌وی‌های Semtech، ثبت شبکه OTAA/ABP، زمان‌بندی ارسال پایین‌رو Class A/C و ذخیره‌سازی داده‌ها. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | پلتفرم سبک اینترنت اشیا و دروازه لبه: در سمت جنوبی با درایورهای NewLife.IoT داده دستگاه‌ها را جمع می‌کند و در سمت شمالی با HTTP/MQTT گزارش می‌دهد و فرمان می‌فرستد؛ می‌تواند اسکلت پلتفرم سفارشی باشد. | — |
| **تله‌ماتیک خودرو** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | زنجیره کامل موقعیت‌یابی و پایش خودرو JT/T 808: پوشش سه نسخه 2011/2013/2019 و بیش از 70 بدنه پیام، همراه با دروازه TCP، مدیریت وب و سرویس مصرف. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | پروتکل اتصال پلتفرم‌های نظارتی JT/T 809: کلاینت و سرور پلتفرم‌های حمل‌ونقل سطح بالا و پایین را فراهم می‌کند، رمزگذاری پیوند را پشتیبانی می‌کند و پیام‌های سه نسخه 2011/2013/2019 را پوشش می‌دهد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | پروتکل ویدیوی درون‌خودرو JT/T 1078: RTP را تجزیه و به FLV/fMP4 بازبسته‌بندی می‌کند؛ اتصال TCP/UDP، پخش زنده HTTP/WebSocket و پخش دوباره ضبط‌ها را ارائه می‌دهد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **مؤلفه‌های دامنه** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | کتابخانه متن‌باز اسناد اداری برای .NET: خواندن و نوشتن یکپارچه قالب‌های Excel، Word، PPT و PDF بدون هیچ وابستگی بیرونی، همراه با عکس فوری ساختاری و وصله‌های لنگر برای ویرایش با هوش مصنوعی. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | کتابخانه پردازش صدا چندپلتفرمی برای .NET: کدگذاری و رمزگشایی، DSP، پیش‌پردازش گفتار و خواندن و نوشتن ظرف‌ها را با اولویت کد مدیریت‌شده پیاده می‌کند؛ زنجیره سیگنال آزادانه ترکیب می‌شود. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | کتابخانه ویدیویی .NET برای پایش اینترنت اشیا و پخش جریانی بلادرنگ: با API در سطح فریم، کدگذاری و رمزگشایی، ظرف‌ها و پخش جریانی را سازمان می‌دهد و سناریوهای ONVIF و GB/T 28181 را پوشش می‌دهد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | با یک رابط IMap سرویس‌های جغرافیایی Baidu، AMap، Tencent و Tianditu را یکپارچه می‌کند؛ تبدیل مختصات و قطع‌کن مدار برای چند کلید داخلی است و تغییر ارائه‌دهنده در کسب‌وکار نیازی به تغییر کد ندارد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | کتابخانه مکان‌یابی IPv4 برای سمت سرور: در حالت آفلاین با جستجوی دودویی روی نگاشت حافظه از بارگذاری کل جدول پرهیز می‌کند، در حالت آنلاین اختیاری است و حافظه نهان دارد و فایل داده خودکار به‌روزرسانی می‌شود. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | کتابخانه آفلاین تعطیلات چین برای حضور و غیاب، برنامه‌ریزی شیفت و محاسبه هزینه: تعطیلات و جابه‌جایی روزهای کاری سال‌های گذشته را در خود دارد، سال‌های آینده را محاسبه می‌کند و تقویم قمری و 24 دوره خورشیدی را همراه دارد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **ابزارها و محصولات** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | جعبه‌ابزار آفلاین چندپلتفرمی برای توسعه‌دهندگان و مدیران سیستم: تولید کد، اشکال‌زدایی شبکه و دستگاه‌های صنعتی، رمزگذاری و رمزگشایی، عبارت باقاعده و پردازش متن را یکجا دارد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | کتابخانه کنترل ترتیب اجرای آزمون xUnit: اجرا به ترتیب کد منبع را پشتیبانی می‌کند و با ویژگی TestOrder می‌توان اولویت تعیین کرد تا آزمون‌های وابسته به ترتیب همان‌گونه که انتظار می‌رود اجرا شوند. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [XProxy](https://github.com/NewLifeX/XProxy) | میزبان سرور پروکسی: در یک فرایند هم‌زمان NAT پرت‌فورواردینگ و پروکسی HTTP مستقیم و معکوس را میزبانی می‌کند، می‌تواند سرویس سیستم شود و به‌روزرسانی گرم پیکربندی و NativeAOT را پشتیبانی می‌کند. | — |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | پلتفرم Git خودمیزبان آماده به کار: مخزن‌های عمومی و خصوصی و مجوزهای دو سطحی تیم و فرد را پشتیبانی می‌کند و مرور کد، بازبینی Blame و ممیزی عملیات را در خود دارد. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | نصب‌کننده زمان اجرای .NET که می‌تواند از میزبان‌های نسخه قدیمی آغاز شود: بر اساس سیستم نسخه LTS/STS را خودکار انتخاب و بی‌صدا نصب می‌کند و Windows و Linux قدیمی را پوشش می‌دهد. | — |

> نشان‌ها بسته اصلی NuGet هر پروژه را نشان می‌دهند؛ برای OPC هر دو بسته UA و DA در کنار هم آمده است. سایر بسته‌های موضوعی، بسته‌های افزونه و ماهواره‌ای در صفحه NuGet مربوط به هر پروژه فهرست شده‌اند. دیگر مؤلفه‌هایی که در جدول نیامده‌اند (افزونه‌های Office، درایورهای پروتکل، پوسته‌ها و غیره) در [سازمان NewLifeX](https://github.com/NewLifeX) و [newlifex.com](https://newlifex.com) در دسترس هستند.

## تیم

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

تیم NewLife در سال 2002 بنیان‌گذاری شد و بیش از دو دهه را در زیست‌بوم فناوری .NET، اینترنت اشیا و هوش مصنوعی گذرانده است؛ نزدیک به 100 پروژه متن‌باز را رهبری می‌کند (نقشه زیست‌بوم 48 پروژه اصلی را در بر دارد) و شعار آن این است: «دانش ارشدیت نمی‌شناسد — تسلط، احترام می‌آورد».

پروژه‌های متن‌باز این تیم صنایع برق، لجستیک و پست، بهداشت و درمان، الکترونیک خودرو، کنترل صنعتی، آموزش، تجارت الکترونیک فرامرزی، مدیریت سازمانی، اینترنت، داده‌های کلان و فناوری اطلاعات بومی چین را پوشش می‌دهند و برای این صنایع راه‌حل‌های یکپارچه نرم‌افزاری و سخت‌افزاری ارائه می‌دهند.

مؤلفه‌های متن‌باز تا 2026-12 در مجموع <!--nuget-total:start-->6.97M<!--nuget-total:end--> بار از NuGet دانلود شده‌اند (به‌حساب کل زیست‌بوم).

وب‌سایت: https://newlifex.com · سازمان متن‌باز: https://github.com/NewLifeX · NuGet: https://www.nuget.org/profiles/newlife

<details>
<summary>حساب رسمی WeChat: 智能大石头 (برای دنبال‌کردن اسکن کنید)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## مجوز

مجوز MIT © 2002-2026 تیم NewLife

[GitHub](https://github.com/NewLifeX/Stardust) | [وب‌سایت](https://newlifex.com)
