# مستندات فنی سامانه راهکار (Rahkar)

> نسخه مستند: 2026-10-10  
> دامنه: اعطای تسهیلات مالی / خرید اعتباری کالا

---

> **مرتبط:** [جداول دیتابیس و User Story ویزارد / طرح‌ها](docs/database-and-wizard.md)

## ۱. خلاصه محصول

**راهکار** یک سامانه وب (با قابلیت نصب به‌صورت PWA/موبایل) برای:

1. کاتالوگ کالا و سبد خرید  
2. درخواست تسهیلات چندمسیره (کالا → اعتبارسنجی → طرح → تضامین → مدارک)  
3. محاسبه اقساط (PMT)  
4. پرداخت شبیه‌سازی‌شده و پنل مدیریت پایه  

واحد پول در API عمدتاً **ریال** و در کارت‌های فروشگاهی UI گاهی **تومان** است؛ یکدست‌سازی واحد در فاز بعدی توصیه می‌شود.

---

## ۲. معماری کلی

```
┌─────────────────────────────────────────────────────────────┐
│  Clients                                                     │
│  • Blazor Server (Rahkar.BlazorServer)                       │
│  • Blazor WASM + PWA (Rahkar.BlazorWasm)                     │
│  • HTML/JS استاتیک (frontend/)                               │
│         ▲                                                    │
│         │ HTTP JSON (JWT)                                    │
│         ▼                                                    │
│  Rahkar.Api  (:5080)  Minimal APIs + OpenAPI/Scalar          │
│         │                                                    │
│  Application (Interfaces / DTOs)                             │
│         │                                                    │
│  Infrastructure (EF Core, Services, JWT, Seed)               │
│         │                                                    │
│  Domain (Entities, Enums)                                    │
│         │                                                    │
│  DB: SQLite | SQL Server | InMemory (پیکربندی)               │
└─────────────────────────────────────────────────────────────┘
```

### اصول

| اصل | پیاده‌سازی |
|-----|------------|
| جداسازی FE/BE | API مستقل؛ UI فقط از HTTP استفاده می‌کند |
| Clean Architecture | Domain ← Application ← Infrastructure ← Api |
| اشتراک UI بلazor | `Rahkar.UI` (RCL) بین Server و WASM |
| CORS توسعه | هر Origin روی `localhost` / `127.0.0.1` |

---

## ۳. ساختار پوشه‌ها

```
Rahkar/
├── TECHNICAL.md                 ← این سند
├── README.md                    ← راهنمای اجرا
├── backend/
│   └── src/
│       ├── Rahkar.Domain
│       ├── Rahkar.Application
│       ├── Rahkar.Infrastructure
│       └── Rahkar.Api
├── frontend/                    ← HTML/JS سبک
└── frontend-blazor/
    ├── Rahkar.UI                ← صفحات، کامپوننت‌ها، سرویس‌های کلاینت
    ├── Rahkar.BlazorServer
    └── Rahkar.BlazorWasm
```

---

## ۴. دامنه (Domain)

### ۴.۱ موجودیت‌های اصلی

| موجودیت | توضیح |
|---------|--------|
| `Person` | مشتری / ضامن / ادمین |
| `ProductCategory` | درخت گروه کالا |
| `Product` | کالا (قیمت ریال، پرچم‌های فروشگاهی) |
| `ProductMedia` | عکس/ویدئو |
| `ProductAttributeDefinition` | تعریف خصوصیت (گروهی یا ProductOnly) |
| `ProductAttributeValue` | مقدار تایپ‌شده خصوصیت روی کالا |
| `FacilityPlan` | طرح تسهیلات |
| `FacilityRequest` | درخواست تسهیلات |
| `RequestItem` / `RequestGuarantor` / `RequestCollateral` | اقلام و تضامین |
| `Installment` | قسط قرارداد |
| `InquiryDefinition` / `PersonInquiry` | تعریف و نتیجه استعلام |
| `PaymentGateway` / `PaymentTransaction` | درگاه و تراکنش |

### ۴.۲ خصوصیات کالا (EAV تایپ‌شده)

- **Scope**
  - `Category`: برای همه کالاهای یک گروه  
  - `ProductOnly`: فقط روی کالاهای مشخص  
- **ValueType**: `Text` | `Number` | `Boolean` | `Date` | `Lookup` | `FormulaParameter`  
- **Lookup**: `LookupTableName`, `LookupDataMember`, `LookupDisplayMember`  
- **Filterable / Sortable**: برای فیلتر لیست و مرتب‌سازی  
- ذخیره مقدار: ستون‌های `ValueText` / `ValueNumber` / `ValueBoolean` / `ValueDate` / `ValueLookupKey` + اختیاری `ValueJson`

### ۴.۳ وضعیت درخواست (`RequestStatus`)

`Draft` → `Submitted` → `CreditChecking` → `UnderReview` → `Approved` / `Rejected` → `Contracted` → `Active` → `Settled`  
(+ `Cancelled`)

---

## ۵. لایه Application / Infrastructure

- اینترفیس‌ها در `Rahkar.Application.Interfaces` (مثلاً `IProductService`, `IAuthService`, `IFacilityRequestService`)  
- پیاده‌سازی در `Rahkar.Infrastructure.Services`  
- `ApplicationDbContext` + Fluent Configurations + Soft Delete  
- `DbSeeder`: دسته، کالا، خصوصیت، طرح، استعلام، کاربر دمو، درگاه  
- JWT: `ITokenService` / تنظیمات `JwtSettings`  
- Migration مهم کالا: `20261010125026_AddProductsAndAttributes`

---

## ۶. API (Rahkar.Api)

پایه: `http://localhost:5080`  
مستندات تعاملی: `/scalar` — OpenAPI: `/openapi/v1.json`

### Auth
| متد | مسیر | توضیح |
|-----|------|--------|
| POST | `/api/auth/otp/send` | ارسال OTP (کد در کنسول API) |
| POST | `/api/auth/otp/verify` | تأیید OTP → JWT |

### Catalog / Products
| متد | مسیر | توضیح |
|-----|------|--------|
| GET | `/api/categories` | گروه‌های کالا |
| GET | `/api/plans` | طرح‌های فعال |
| GET | `/api/plans/{id}` | جزئیات طرح |
| GET | `/api/products` | جستجو/فیلتر/صفحه‌بندی (`filters=CODE:val\|...`) |
| GET | `/api/products/{id}` | جزئیات + media + attributes |
| GET | `/api/product-attributes` | تعاریف خصوصیت (`filterableOnly`) |

### Requests / Installments / Payment / Admin
- درخواست: CRUD سبک + `submit`  
- اقساط: `calculate` (PMT)، `generate`، لیست بر اساس request  
- پرداخت: لیست درگاه + `pay` شبیه‌سازی  
- ادمین: plans / categories / inquiries  

JSON: `ReferenceHandler.IgnoreCycles`، نام‌گذاری camelCase.

---

## ۷. فرانت‌اند Blazor (`Rahkar.UI`)

### ۷.۱ ثبت سرویس‌ها (`AddRahkarUi`)

| سرویس | عمر | نقش |
|-------|-----|-----|
| `AuthState` | Scoped | توکن، موبایل، remember |
| `RahkarApiClient` | Scoped | HTTP به API |
| `ProductCatalog` | Singleton | کاتالوگ دمو آفلاین |
| `CartService` | Scoped | سبد خرید |
| `CreditHistoryService` | Scoped | وضعیت استعلام‌های کاربر (کلاینت) |
| `WizardProgressService` | Scoped | ذخیره مرحله ویزارد در localStorage |

### ۷.۲ صفحات کلیدی

| مسیر | صفحه | نقش |
|------|------|-----|
| `/` | HomePage | کارousel + بخش‌های فروشگاهی |
| `/login` | LoginPage | OTP؛ فلش = ارسال کد |
| `/cart` | CartPage | سبد؛ «استفاده از تسهیلات» |
| `/request/{id?}` | RequestWizardPage | ویزارد ۵ مرحله‌ای |
| `/dashboard` | DashboardPage | منوی راست + پنل محتوا |
| `/product/{id}` | ProductDetailPage | معرفی کالا |
| `/catalog` | CatalogPage | لیست/گروه |
| `/installments` | InstallmentsPage | جدول PMT |
| `/payment` | PaymentPage | درگاه نمونه |
| `/admin` | AdminPage | مدیریت پایه |

### ۷.۳ ویزارد درخواست

**ورودی:** `WizardCart` (از `CartService` در زمان ورود).  
اقلام: ProductId اختیاری، Title، CategoryCode، UnitPriceToman، DiscountPercent، Quantity، Brand، …

مراحل (`WizardDefaults.StepTitles`) — بدون انتخاب کالا:

1. اعتبارسنجی (لیست استعلام: معتبر / منقضی / انجام‌نشده)  
2. انتخاب طرح  
3. تضامین  
4. مدارک  

**ورود:**
- الزام لاگین؛ در غیر این صورت → `/login`  
- سبد خالی فعلاً مسدود (پشتیبانی بعداً)  
- مسیر پیشنهادی: سبد → «استفاده از تسهیلات» → `/request/new?fromCart=1`

**فازهای اعتبارسنجی (`CreditPhase`):**

| فاز | معنی |
|-----|------|
| 0 | رضایت و لیست هزینه استعلام‌ها |
| 1 | ورود کد ملی / تاریخ تولد |
| 2 | اجرای استعلام‌ها + progress |
| 3 | وضعیت سوابق (معتبر / منقضی / انجام‌نشده) |

**ذخیره پیش‌نویس:** `WizardProgressService` کلید `rahkar.wizard.{requestId}` در `localStorage` (Step، CreditPhase، Product، Plan).  
از داشبورد «ادامه» همان مرحله را بازیابی می‌کند.

### ۷.۴ دمو اعتبارسنجی بر اساس موبایل

`CreditHistoryService.ApplyDemoProfile`:

- پایان موبایل `9` → همه معتبر  
- پایان `5` یا `7` → بخشی معتبر/منقضی  
- سایر → عمدتاً انجام‌نشده  

### ۷.۵ UI/UX توافق‌شده

- فونت **یکان** (`wwwroot/fonts/yekan-400.woff2`)  
- RTL، موبایل‌اول، ریسپانسیو  
- هدر: برند، سبد (+badge)، ورود/آواتار (بدون آیکون زنگ)  
- کارت کالا: دو تصویر (اصلی/hover)، دکمه سبد آیکونی، تخفیف شگفت‌انگیز  
- لاگین: فقط فلش برای ارسال OTP؛ «مرا به خاطر بسپار» به‌صورت `⬜ متن`

---

## ۸. جریان‌های کسب‌وکار

### مسیر ۱ — از کالا / سبد
کاتالوگ → سبد → استفاده از تسهیلات → (اعتبارسنجی در صورت نیاز) → طرح → تضامین → مدارک → ثبت

### مسیر ۲ — از طرح (آینده)
انتخاب طرح اول؛ کالا اختیاری / نقدی / ریدایرکت B2B

### مسیر ۳ — پریمیوم (آینده)
مبلغ و مدت توسط مشتری؛ نرخ محاسبه‌شده

---

## ۹. اقساط (PMT)

\[
PMT = P \cdot \frac{r(1+r)^n}{(1+r)^n - 1},\quad r = \frac{rate_{annual}}{12\times 100}
\]

خروجی: شماره قسط، تاریخ، مبلغ، اصل، فرع، مانده اصل/فرع.  
اختیاری: کارمزد مابه‌التفاوت نرخ اسمی و نرخ واقعی.

پیاده‌سازی: API `InstallmentService` + کلاینت `InstallmentCalculator`.

---

## ۱۰. امنیت و نشست

- احراز هویت OTP + JWT  
- `AuthState` + `AuthPersist` (localStorage با انقضا در حالت remember)  
- افزودن به سبد در UI فعلی نیازمند لاگین است  
- CORS محدود به localhost در توسعه  

---

## ۱۱. اجرا و عیب‌یابی

```bash
# API
cd backend && dotnet run --project src/Rahkar.Api

# Blazor Server
cd frontend-blazor && dotnet run --project Rahkar.BlazorServer
```

| مشکل | اقدام |
|------|--------|
| PendingModelChanges | Migration جدید؛ یا حذف `rahkar.db` |
| CORS | Origin باید localhost باشد |
| OTP | کد در کنسول API چاپ می‌شود |
| Seed کالا | اگر دسته هست و کالا نیست، `SeedProductsOnlyAsync` |

کاربر دمو: موبایل `09123456789`

---

## ۱۲. قرارداد مستندسازی کد (الزامی از این به بعد)

1. **C# عمومی:** XML doc (`///`) روی کلاس‌ها و متدهای public  
2. **Razor:** بلوک `@* ... *@` بالای صفحه/کامپوننت (هدف، پارامترها، وابستگی‌ها)  
3. **API endpoint:** توضیح در `.WithTags` و در صورت نیاز comment بالای `Map*`  
4. **تغییر رفتار کسب‌وکار:** به‌روزرسانی همین `TECHNICAL.md`  
5. **README:** فقط اجرا و پیش‌نیاز؛ جزئیات فنی در این سند  

---

## ۱۳. بدهی فنی / فاز بعد

- [ ] یکدست‌سازی ریال/تومان در کل سیستم  
- [ ] API واقعی سوابق استعلام به‌جای دمو موبایل  
- [ ] ذخیره پیشرفت ویزارد سمت سرور  
- [ ] مسیر طرح‌اول و پریمیوم  
- [ ] تصاویر اختصاصی هر کالا از CDN  
- [ ] تست خودکار (Unit برای PMT و Product filter)  


## ۱۴. کامپوننت اعتبارسنجی اشخاص (`PersonCreditCheck`)

پارامترها: NationalId?, BirthDate?, Mobile?, PaymentGatewayUrl, Inquiries[]

مراحل: ورود اطلاعات → رضایت/لیست استعلام → (درگاه در صورت مبلغ>0) → اجرای استعلام با دو ProgressBar → OnCompleted

APIهای نمونه رایگان: NationalIdCheck داخلی، Agify، Genderize، Nationalize، JSONPlaceholder، HttpBin

درگاه: `/gateway/pay` — فرم کارت، پرداخت موفق + شماره پیگیری، بازگشت با `payment=ok&tracking=...`


## ۱۵. رزرو / قفل کالا (Soft Hold)

الگوی رایج مارکت‌پلیس و لیزینگ (مشابه Amazon cart reservation و dealer vehicle hold):

1. **شروع درخواست تسهیلات** → اقلام سبد با TTL (`Reservation:HoldDays`، پیش‌فرض ۳ روز) قفل می‌شوند.
2. **موجودی داخلی** → `Product.HeldQuantity` افزایش؛ موجودی آزاد = Stock − Held.
3. **کالای پارتنر** → وضعیت `PartnerStatusCode=Pending` + `UnlockToken` برای سیستم ثالث.
4. **آزادسازی**: انقضای TTL، لغو دستی، یا وب‌هوک `POST /api/reservations/partner-unlock`.
5. **تأیید نهایی قرارداد** → Status=Confirmed (فروش قطعی).

### API
- `POST /api/reservations/hold`
- `GET /api/reservations/by-request/{id}`
- `POST /api/reservations/{id}/release`
- `POST /api/reservations/partner-unlock`
- `POST /api/reservations/expire-overdue`

### یکتایی خصوصیت کالا
`ProductAttributeDefinition.IsUnique` — مثلاً شماره شاسی؛ اعتبارسنجی با `POST /api/products/validate-unique-attributes`.


## ۱۶. فیلتر طرح تسهیلات و وابستگی مراحل بعد

### فیلتر نمایش طرح (ورودی ویزارد → انتخاب طرح)
عوامل:
- **گروه/کالای سبد** (`AllowedCategoryCodes` / `ProductCategoryId`)
- **نتایج استعلام**: حداقل رتبه اعتباری، حداکثر تعداد/مبلغ معوق، ممنوعیت چک برگشتی، ممنوعیت پرونده باز لیزینگ

مثال طرح A (خودرو کارکرده):
- گروه: `CAR-USED` / `CAR-DOM`
- حداکثر ۳ معوق بانکی، حداکثر ۳۰ میلیون تومان معوق
- بدون پرونده باز لیزینگ، حداقل رتبه `B+`

پیاده‌سازی کلاینت: `PlanCatalog.Filter(categoryCodes, CreditSnapshot)`

### وابستگی مراحل بعد به طرح انتخابی
پس از `SelectPlan`:
- **تضامین**: از `PlanRequiredCollateral` / `PlanDefinition.Collaterals` (تعداد و نوع و شرایط)
- **مدارک**: از `PlanRequiredDocument` / `PlanDefinition.Documents`

سرویس: `frontend-blazor/Rahkar.UI/Services/PlanCatalog.cs`


## ۱۷. PlanEligibilityRule (کامل)

### موجودیت‌ها
- `InquiryOutputDefinition` — کاتالوگ خروجی هر استعلام (Key, ValueType, JsonPath, Aggregation)
- `PlanEligibilityRule` — قاعده طرح: InquiryCode + OutputKey + Operator + Expected*
- `PersonInquiry.NormalizedJson` — خروجی استاندارد برای قاعده
- `PersonInquiry.ResultJson` — پاسخ خام

### انواع مقدار
Number, Boolean, Text, CreditGrade, Object, Array, Date

### عملگرها
Equal, NotEqual, <, ≤, >, ≥, Between, In, NotIn, Contains, Regex, IsTrue/False, Exists, Any, All

### تجمیع روی لیست
Count, Sum, Min, Max, Avg, First, Length + ArrayFilter (`status=Overdue`) + ArrayValueField

### سرویس‌ها
- `IInquiryValueExtractor` / `InquiryValueExtractor`
- `IPlanEligibilityService` / `PlanEligibilityService`
- کلاینت: `PlanEligibilityEngine` + قواعد داخل `PlanCatalog`

### API
- `POST /api/plans/{planId}/eligibility` body: `{ personId }`
- `POST /api/plans/filter-eligible` body: `{ personId, planIds }`
