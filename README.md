# AppStarter (Murtaja Starter)

An ASP.NET Core 10 starter for real projects and for teaching: an **admin panel** and a **REST API** that share one
database, one set of services and one uploads folder.

**What is inside**

- Admin panel (Metronic): users, roles, permissions, banners (the CRUD example), site settings, dashboard
- Arabic and English with right-to-left layout
- REST API with JWT sign in, refresh tokens (many devices, rotation), forgot password by e-mail code or SMS code
- Layers: `Domain` / `Application` / `Infrastructure` / `Web` / `Api`
- A test project: unit tests, service tests (SQLite in memory) and API integration tests

| Project | What it is |
|---|---|
| `AppStarter.Domain` | Entities and constants (depends on nothing) |
| `AppStarter.Application` | DTOs, service interfaces, rules |
| `AppStarter.Infrastructure` | Database, Identity, service implementations, files |
| `AppStarter.Web` | The admin panel (pages + cookie sign in) |
| `AppStarter.Api` | The REST API (JSON + JWT) |
| `AppStarter.Tests` | The tests |

## Make your own project from the template

You need the **.NET 10 SDK** and **SQL Server** (Express is enough).

```powershell
# 1. Once, inside your copy of this repository: register the template
dotnet new install .

# 2. Anywhere: create your project (the name must be a valid C# name: letters and digits, no spaces or dashes)
dotnet new murtaja -n Shop
```

Every `AppStarter` (folders, files, namespaces, database name, site name) becomes `Shop`, and the user-secrets ids are
new. To remove the template later: `dotnet new uninstall <path of this repository>`.

Then follow **[the setup steps below](#getting-started)** (Arabic): secrets, run order, common problems.

## Learn with it

The project comes with a **Learning guide** (Arabic + English): the structure, the Banner CRUD built step by step with
real code from this project, users and permissions, languages, the API, tests, and a task after each part.

- Run the admin panel and press **"Learning guide"** at the bottom of the menu, or
- open `AppStarter.Web/wwwroot/guide/index.html` in a browser (no need to run the project).

Cloned the repository just to learn? Skip the template step and go straight to the
[setup steps](#getting-started) (Arabic).

## Run the tests

```powershell
dotnet test AppStarter.Tests
```

No SQL Server is needed for the tests.

## License

The code is MIT (see [LICENSE](LICENSE)). The Metronic theme in `AppStarter.Web/wwwroot/assets` is **not** part of it:
it is a commercial product, this repository must stay private, and every project needs its own Metronic license.

---

## بالعربي

قالب جاهز لمشاريع ASP.NET Core 10: لوحة تحكم وREST API بيشاركوا نفس قاعدة البيانات والخدمات ومجلد الصور.
فيه مستخدمين وأدوار وصلاحيات، عربي وإنجليزي مع RTL، تسجيل دخول JWT مع refresh tokens، نسيت كلمة السر، ومشروع اختبارات.

لإنشاء مشروعك من القالب:

```powershell
dotnet new install .
dotnet new murtaja -n Shop
```

بعدها اتبع خطوات التشغيل تحت.

<a id="getting-started"></a>

### تشغيل المشروع خلال 10 دقائق

**المتطلبات:** .NET 10 SDK، و SQL Server (نسخة Express تكفي)، ومحرّر واحد: **Visual Studio 2026** (نسخة Community مجانية)، أو **VS Code** مع إضافة C# Dev Kit، أو **Rider**. Visual Studio 2022 ما بيقدر يبني مشاريع .NET 10.

**1. افتح المشروع.** افتح `AppStarter.slnx` (جدول المشاريع فوق).

**2. قاعدة البيانات.** في `appsettings.json` لكل من `AppStarter.Web` و`AppStarter.Api` بتلاقي `ConnectionStrings:DefaultConnection`.
**لازم يكون نفسه بالمشروعين.** غيّره إذا اسم السيرفر عندك مختلف عن `.\SQLEXPRESS`.

**3. الأسرار (لا تُكتب أبداً داخل الملفات).** افتح Terminal داخل مجلد الحل:

```powershell
cd AppStarter.Web
dotnet user-secrets set "Seed:SuperAdminPassword" "ChooseAStrongPassword1"

cd ..\AppStarter.Api
dotnet user-secrets set "Jwt:SecretKey" "write-here-a-long-random-text-of-at-least-32-characters"
```

**الإيميل** موجود أصلاً بالملف `AppStarter.Web/appsettings.Development.json` تحت `Seed:SuperAdminEmail`، فبتحط كلمة السر بس. إذا بدك إيميل ثاني، غيّره بالملف أو حطّه بالـ user-secrets بنفس الاسم.
على السيرفر الحقيقي نفس القيم بتنكتب كـ Environment Variables: `Seed__SuperAdminEmail`, `Seed__SuperAdminPassword`, `Jwt__SecretKey`.

**4. شغّل لوحة التحكم أولاً.** شغّل `AppStarter.Web` (البروفايل `http` أو `https`).
أول تشغيل **بينشئ قاعدة البيانات** ويزرع الأدوار والصلاحيات وحساب الـ Super Admin.
وسجّل دخول بإيميل ملف `appsettings.Development.json` وكلمة السر اللي حطيتها بالخطوة 3.

**5. شغّل الـ API.** شغّل `AppStarter.Api`، وافتح:

| الصفحة | العنوان |
|---|---|
| Swagger | `http://localhost:5200/swagger` |
| Scalar | `http://localhost:5200/scalar/v1` |
| فحص الصحة | `http://localhost:5200/health` |
| ملف الطلبات الجاهزة | `AppStarter.Api/Http/AppStarter.Api.http` |

الـ API **ما بيحتاج لوحة التحكم شغّالة**، بس يحتاج إنها اشتغلت مرة وجهّزت قاعدة البيانات. وبالعكس: لوحة التحكم **ما بتحتاج الـ API أبداً**.
لتشغيل المشروعين مع بعض: كليك يمين على الـ Solution ← **Configure Startup Projects** ← **Multiple startup projects**.

**6. أشياء بتفيدك**
- **الإيميل والـ SMS:** بالتطوير ما بينبعتوا فعلاً، بينكتبوا بالـ Console (`[DEV EMAIL]`, `[DEV SMS]`). منها بتاخد كود "نسيت كلمة المرور".
- **اللغة:** عربي وإنجليزي. الأول حسب لغة المتصفح، وبعدها حسب اختيارك من زر اللغة. بالـ API: الهيدر `Accept-Language`.
- **الصور:** بتنحفظ بمجلد `uploads` بجانب المشاريع، والمشروعين بيشاركوه.

**7. مشاكل شائعة**

| الرسالة | الحل |
|---|---|
| `Could not copy ... locked by AppStarter.Web` | نفس المشروع شغّال. أوقفه ثم ابنِ من جديد. |
| `No Super Admin account yet` | ما حطيت `Seed:SuperAdminEmail` و`Seed:SuperAdminPassword` (الخطوة 3). |
| `Jwt:SecretKey is missing` | ما حطيت المفتاح للـ API (الخطوة 3)، أو أقصر من 32 حرف. |
| الـ API بيرجّع خطأ إنه دور `User` مش موجود | شغّل `AppStarter.Web` مرة وحدة (الخطوة 4). |
| `429 Too Many Requests` | أكثر من 10 طلبات بالدقيقة على الدخول. انتظر دقيقة. |

*تنبيه:* قالب Metronic ترخيصه مدفوع، فالمستودع لازم يبقى خاص، وكل مشروع بحاجة ترخيصه.

**المطوّر:** م. محمود مرتجى
