# چاپ‌یار — چاپ PDF و دوروی دستی

اپلیکیشن WinForms فارسی و راست‌چین برای ویندوز ۱۰، با هدف چاپ PDF روی چاپگر تک‌رو. خروجی نسخهٔ انتشار یک پوشهٔ قابل‌حمل x64 است؛ نصب‌کننده ندارد و در زمان اجرا به اینترنت یا حساب کاربری وصل نمی‌شود. روی رایانه باید .NET Framework 4.8 نصب باشد.

## فایل‌های پروژه

- `src/PrintYar.App/MainForm.cs` — فرم فارسی، بازکردن/کشیدن فایل، پیش‌نمایش، تنظیمات چاپ و دستیار دو مرحله‌ای دورو.
- `src/PrintYar.App/PrintEngine.cs` — چاپ با `PrintDocument`، چاپ پس‌زمینه، لغو، انتخاب جهت/کاغذ، grayscale و رندر صفحه‌به‌صفحه با 300 DPI.
- `src/PrintYar.App/UserSettings.cs` — نگهداری تنظیمات انتخاب‌شده در `%AppData%\PrintYar\settings.xml`.
- `src/PrintYar.App/Program.cs` — شروع برنامه و پیام خطای سراسری.
- `src/PrintYar.App/PrintYar.App.csproj` — پروژهٔ x64 برای .NET Framework 4.8 و کپی `pdfium.dll` در کنار فایل اجرایی.
- `src/PrintYar.Core/PageOrder.cs` — تابع خالص تجزیهٔ بازه و ترتیب صفحات؛ مستقل از رابط کاربری.
- `src/PrintYar.Core/PrintYar.Core.csproj` — پروژهٔ هستهٔ منطقی .NET Framework 4.8.
- `tests/PrintYar.Core.Tests/PageOrderTests.cs` — تست‌های واحد ترتیب فرد/زوج، Reverse، بازهٔ نزولی، بازهٔ ترکیبی، ارقام فارسی و ورودی نامعتبر.
- `tests/PrintYar.Core.Tests/PrintYar.Core.Tests.csproj` — پروژهٔ MSTest.
- `.github/workflows/windows-release.yml` — ساخت و تست روی `windows-latest`، تولید ZIP و انتشار ZIP در GitHub Releases برای تگ‌های `v*`.
- `PrintYar.sln` — Solution کامل برای اپ، هسته و تست‌ها.

## وابستگی PDFium

از `Cube.Pdf.Pdfium` نسخهٔ دقیق `9.10.0` استفاده شده است؛ این شاخه برای .NET Framework 4.6 و بالاتر بسته‌بندی می‌شود و در .NET Framework 4.8 قابل‌استفاده است. این انتخاب جایگزین wrapper قدیمی `PdfiumViewer 2.13.0` (منتشرشده در ۲۰۱۷) شده است. وابستگی بومی دقیق `Cube.Native.Pdfium.Lite 158.0.8127` برای Windows x64 در خروجی کپی می‌شود؛ اندازهٔ DLL تقریباً ۷٫۴ MiB است. [صفحهٔ رسمی بسته در NuGet](https://www.nuget.org/packages/Cube.Native.Pdfium.Lite/158.0.8127). Lite گزینه‌های V8/XFA را حذف می‌کند و برای رندر و چاپ معمول PDF کافی است.

صفحات برای چاپ به‌اندازهٔ ناحیهٔ قابل‌چاپ رندر می‌شوند؛ بنابراین فقط یک صفحهٔ تصویری در هر لحظه نگه‌داری می‌شود، نه کل سند. حالت Fit نسبت صفحه را حفظ می‌کند و چاپ واقعی/درصدی نیز اگر از حاشیهٔ قابل‌چاپ بزرگ‌تر باشد کوچک می‌شود تا از لبهٔ کاغذ بیرون نزند.

## تست و بیلد

روی ویندوز دارای .NET SDK 8 و ابزارهای هدف‌گیری .NET Framework 4.8، یک خط فرمان: `dotnet restore PrintYar.sln && dotnet test tests/PrintYar.Core.Tests/PrintYar.Core.Tests.csproj -c Release --no-restore && dotnet publish src/PrintYar.App/PrintYar.App.csproj -c Release --no-restore -o publish`.

بیلد رسمی و ZIP انتشار از GitHub Actions انجام می‌شود: تگ `v1.0.0` (یا نسخهٔ بعدی) را push کنید تا workflow تست‌ها را اجرا و فایل `PrintYar-v1.0.0-win-x64.zip` را در GitHub Releases بسازد. اجرای دستی workflow نیز ZIP را به‌عنوان artifact همان run می‌گذارد؛ مسیر پوشهٔ موقت در runner، `publish` است.

## سه ریسک محتمل چاپ دوروی دستی و پیشگیری

1. **برگرداندن اشتباه دسته یا جهت خروجی چاپگر:** پس از مرحلهٔ اول، برنامه تا انتخاب «ادامه: چاپ زوج‌ها» صبر می‌کند و پیام فارسی مشخص می‌دهد؛ زوج‌ها نیز به‌صورت پیش‌فرض برعکس مرتب می‌شوند و این گزینه قابل خاموش‌کردن است.
2. **بازهٔ نامعتبر، صفحهٔ جاافتاده یا تکراری:** بازه پیش از چاپ اعتبارسنجی می‌شود؛ بازهٔ معکوس پشتیبانی می‌شود و صفحات تکراری فقط یک‌بار وارد صف می‌شوند. چند حالت حساس، از جمله ۱۰ صفحهٔ فرد، زوج‌های معکوس، `36-1`، بازهٔ ترکیبی و ورودی نامعتبر در CI تست می‌شوند.
3. **پشت خالی در تعداد صفحهٔ فرد، حاشیهٔ چاپگر یا چاپگر خاموش:** پیش از چاپ دورو تعداد برگ و وضعیت صفحهٔ بدون پشت اعلام می‌شود؛ تصویر در مرکز ناحیهٔ قابل‌چاپ رسم و اندازه‌اش محدود می‌شود؛ خطای چاپگر پیام فارسی دارد و چاپ جاری قابل‌لغو است.
