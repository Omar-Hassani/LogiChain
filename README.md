# LogiChain

منصة ويب لإدارة وتتبع الشحنات لشركات الشحن: تسجيل الشحنات، إدارة المستودعات والسائقين، تتبع مباشر على الخريطة عبر SignalR، وإشعارات بريدية تلقائية للعملاء.

**التقنيات:** ASP.NET Core 8 MVC · Entity Framework Core 8 (SQL Server) · ASP.NET Identity · SignalR · Bootstrap 5 RTL · Leaflet

## التشغيل محلياً

المتطلبات: .NET 8 SDK (أو أحدث) و SQL Server أو LocalDB.

```bash
cd LogiChain
dotnet run
```

- تُطبَّق الـ migrations تلقائياً عند التشغيل (`Database:MigrateOnStartup`).
- في بيئة Development يُنشأ حساب المدير `admin@logichain.com` بكلمة المرور `Admin@123`، مع شركة ومستودع تجريبيين.
- قاعدة البيانات الافتراضية في `appsettings.json` هي LocalDB. لاستخدام خادم آخر دون رفع كلمات المرور إلى git:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=...;Database=LogiChain_DB;Trusted_Connection=True;TrustServerCertificate=True"
```

## الإعدادات

| المفتاح | الوصف |
|---|---|
| `ConnectionStrings:DefaultConnection` | سلسلة الاتصال بقاعدة البيانات (ضعها في User Secrets أو متغيرات البيئة) |
| `Seed:AdminEmail` / `Seed:AdminPassword` | حساب المدير الأول؛ لا يُنشأ إذا كانت كلمة المرور فارغة |
| `Seed:DemoData` | إضافة شركة ومستودع تجريبيين إذا كانت القاعدة فارغة |
| `EmailSettings:*` | إعدادات SMTP لإشعارات العملاء؛ إذا تُركت فارغة تُسجَّل الرسائل في السجل بدل إرسالها |
| `App:PublicBaseUrl` | الرابط العام للموقع (مثل `https://track.example.com`) ويُستخدم في رموز QR والرسائل البريدية |

في بيئة الإنتاج اضبط القيم عبر متغيرات البيئة، مثل `ConnectionStrings__DefaultConnection` و `Seed__AdminPassword` و `EmailSettings__Password`.

## الأدوار والصلاحيات

| الدور | الصلاحيات |
|---|---|
| **Admin** (مدير النظام) | كل شيء: الشركات، المستودعات، المستخدمون، وجميع الشحنات |
| **Dispatcher** (موظف عمليات) | لوحة التحكم، وإنشاء الشحنات وتعديلها وإسنادها. إذا رُبط بشركة يرى شحناتها فقط |
| **Driver** (سائق) | يرى الشحنات المسندة إليه فقط، يبث موقعه، ويحدّث الحالة (انطلاق، تأخير، تسليم) |
| زائر | صفحة التتبع العامة برقم التتبع (محدودة بـ 30 طلباً في الدقيقة لكل عنوان IP) |

التسجيل العام مغلق، ويُنشئ المدير الحسابات من صفحة **المستخدمون**.

## دورة حياة الشحنة

`تم الإنشاء` ← `في المستودع` ← `تم الإسناد لسائق` ← `قيد التوصيل` ← `تم التسليم`

- إسناد سائق لشحنة في المستودع يحوّلها تلقائياً إلى «تم الإسناد».
- خدمة خلفية تفحص كل دقيقة وتعلّم الشحنات التي تجاوزت موعدها بأنها «متأخرة».
- الإلغاء لا يحذف الشحنة، بل يغيّر حالتها إلى «ملغاة» ويحفظها في السجل.
- يُكتب كل تغيير في سجل حركة الشحنة مع اسم من قام به، ويُبث مباشرة لصفحات التتبع المفتوحة.
- حمولة المستودع تُحسب تلقائياً من أوزان الشحنات المخزّنة فيه، ويُمنع تجاوز سعته.

## بنية المشروع

```
Controllers/   متحكمات MVC (Dashboard, Shipment, Driver, Company, Warehouse, Users, Profile)
Services/      منطق الأعمال: ShipmentService، المراقبة الخلفية، طابور البريد، توليد QR
Repositories/  Unit of Work والمستودعات (Repository pattern)
Hubs/          TrackingHub للتتبع المباشر
ViewModels/    نماذج النماذج (تمنع الـ over-posting)
Helpers/       الأدوار، تنسيق الحالات، التواريخ
Areas/Identity صفحات الدخول العربية (تتجاوز واجهة Identity الافتراضية)
```

## نقاط مفيدة

- `/health`: فحص صحة التطبيق والاتصال بقاعدة البيانات.
- رموز QR تُولَّد عند الطلب من `/Shipment/Qr?trackingNumber=...` ولا تُحفظ على القرص.
- تُخزَّن التواريخ بتوقيت UTC وتُعرض بالتوقيت المحلي للخادم.

## إضافة migration جديدة

```bash
dotnet ef migrations add <Name> -o Data/Migrations
```
