# مستند فنی پایگاه‌داده و فرآیند ویزارد تسهیلات

> سامانه **راهکار (Rahkar)** — نسخه بر اساس Domain Entities و `ApplicationDbContext`  
> تاریخ: 2026-10-15

---

## ۱. مقدمه

این مستند دو بخش دارد:

1. **فهرست جداول و ستون‌های پایگاه‌داده** بر اساس موجودیت‌های دامنه  
2. **User Story** فرآیند ویزارد تسهیلات با تمرکز بر نقش **طرح تسهیلات** در فیلتر شدن و تعیین مراحل بعدی

ستون‌های مشترک همه جداول (`BaseEntity`):

| ستون | نوع | توضیح |
|------|-----|--------|
| `Id` | `Guid` | کلید اصلی |
| `CreatedAt` | `DateTime` | زمان ایجاد |
| `UpdatedAt` | `DateTime?` | زمان به‌روزرسانی |
| `IsDeleted` | `bool` | حذف نرم |

---

## ۲. مدل داده — جداول و ستون‌ها

### ۲.۱. اشخاص و پروفایل

#### `Persons` — فرد (مشتری، ضامن، تأمین‌کننده، …)

| ستون | نوع | توضیح |
|------|-----|--------|
| `FirstName` | `string` | نام / نام شرکت |
| `LastName` | `string?` | نام خانوادگی |
| `Type` | `PersonType` | حقیقی / حقوقی |
| `NationalId` | `string` | کد ملی / شناسه ملی |
| `BirthOrEstablishmentDate` | `DateOnly?` | تاریخ تولد / تأسیس |
| `MobileNumber` | `string` | موبایل (الزامی) |
| `ProfileImageUrl` | `string?` | تصویر پروفایل |
| `Roles` | `PersonRole` | نقش‌ها (پرچم‌ها) |
| `Email` | `string?` | ایمیل |
| `IsActive` | `bool` | فعال |
| `PasswordHash` | `string?` | رمز برای ورود بدون OTP |
| `Address` | `string?` | آدرس |
| `PostalCode` | `string?` | کد پستی |
| `Iban` | `string?` | شماره شبا |
| `LastIdentityInquiryId` | `Guid?` | آخرین استعلام هویتی موفق؛ تا `null` فیلدهای هویتی قابل ویرایش‌اند |

#### خصوصیات پویای شخص (EAV)

| جدول | ستون‌های کلیدی | توضیح |
|------|----------------|--------|
| `PersonAttributeDefinitions` | `Title`, `Code`, `ValueType`, … | تعریف خصوصیت |
| `PersonAttributes` | `PersonId`, `DefinitionId`, `Value` | مقدار خصوصیت برای فرد |

#### `PersonDocuments` — مدارک فرد / درخواست

| ستون | نوع | توضیح |
|------|-----|--------|
| `PersonId` | `Guid` | فرد |
| `RequestId` | `Guid?` | درخواست مرتبط (اختیاری) |
| `DocumentType` | `string` | نوع مدرک |
| `Title` | `string` | عنوان |
| `FileUrl` | `string` | مسیر فایل |
| `ContentType` | `string?` | MIME |
| `FileSize` | `long` | حجم |
| `Status` | `string` | `Pending` / `Approved` / `Rejected` |

---

### ۲.۲. استعلامات

#### `InquiryDefinitions` — کاتالوگ استعلام

| ستون | نوع | توضیح |
|------|-----|--------|
| `Code` | `string` | کد یکتا (مثلاً `CREDIT-GRADE`) |
| `Title` | `string` | عنوان نمایشی |
| `Description` | `string?` | شرح |
| `ApiEndpoint` | `string?` | آدرس API |
| `HttpMethod` | `string?` | GET / POST |
| `ValidityMinutes` | `int` | مدت اعتبار نتیجه (دقیقه) |
| `RequiredParameters` | `string?` | پارامترهای لازم (JSON) |
| `AuthTokenConfig` | `string?` | تنظیمات احراز |
| `IsActive` | `bool` | فعال |
| `IsInternal` | `bool` | درون‌سازمانی |
| `Cost` | `decimal?` | هزینه استعلام (ریال) |
| `OwnerOrganization` | `string?` | منبع (بانک مرکزی، ثبت احوال، …) |

#### `InquiryOutputDefinitions` — خروجی‌های قابل استفاده در قواعد طرح

| ستون | نوع | توضیح |
|------|-----|--------|
| `InquiryDefinitionId` | `Guid` | استعلام والد |
| `OutputKey` | `string` | کلید منطقی (`OverdueCount`, `Score`, …) |
| `Title` | `string` | عنوان |
| `ValueType` | `EligibilityValueType` | Number / Text / Boolean / CreditGrade / Object / Array / Date |
| `JsonPath` | `string?` | مسیر استخراج از JSON خام |
| `DefaultAggregation` | `EligibilityAggregation` | Count / Sum / Min / Max / … |
| `ArrayFilter` | `string?` | فیلتر عناصر آرایه |
| `IsActive` | `bool` | فعال |

#### `PersonInquiries` — نتیجه استعلام برای فرد

| ستون | نوع | توضیح |
|------|-----|--------|
| `PersonId` | `Guid` | فرد |
| `InquiryDefinitionId` | `Guid` | نوع استعلام |
| `RequestId` | `Guid?` | درخواست (اختیاری) |
| `RoleInContext` | `PersonRole` | نقش در زمینه (مشتری / ضامن) |
| `InquiryDate` | `DateTime` | زمان اجرا |
| `ExpiresAt` | `DateTime?` | انقضا |
| `ResultJson` | `string` | پاسخ خام API |
| `NormalizedJson` | `string` | خروجی نرمال برای قواعد |
| `DisplayText` | `string?` | متن نمایشی |
| `IsSuccessful` | `bool` | موفقیت |
| `ErrorMessage` | `string?` | خطا |
| `IsPaid` | `bool` | پرداخت هزینه |

---

### ۲.۳. کالا و گروه کالا

#### `ProductCategories`

| ستون | نوع | توضیح |
|------|-----|--------|
| `Code` | `string` | کد گروه (`CAR-DOM`, `HOME`, …) |
| `Title` | `string` | عنوان |
| `ParentId` | `Guid?` | گروه والد |
| `ImageUrl` / `Image1Url` / `Image2Url` | `string?` | تصاویر carousel و دایره‌ای |
| `PromoText` | `string?` | متن تبلیغ روی carousel |
| `IsActive` | `bool` | فعال |
| `DisplayOrder` | `int` | ترتیب |

#### `Products`

| ستون | نوع | توضیح |
|------|-----|--------|
| `CategoryId` | `Guid` | گروه کالا |
| `Code` / `Title` / `Brand` | `string` | شناسه و عنوان |
| `Price` / `OriginalPrice` | `decimal?` | قیمت |
| `DiscountPercent` | `int?` | درصد تخفیف |
| `StockQuantity` | `int?` | موجودی |
| `IsAmazing` / `IsForYou` / `IsClearance` | `bool` | برچسب‌های صفحه اصلی |
| `ExternalUrl` | `string?` | لینک تأمین‌کننده |
| `IsActive` | `bool` | فعال |

جداول وابسته:

- `ProductMedia` — رسانه‌های کالا (عکس / ویدئو)
- `ProductAttributeDefinitions` / `ProductAttributeValues` — خصوصیات کالا/گروه (`Filterable`, `Sortable`, یکتا بودن و …)

#### `ProductReservations` — قفل کالا هنگام تسهیلات

| ستون | نوع | توضیح |
|------|-----|--------|
| `RequestId` / `ProductId` / `CustomerId` | `Guid?` | ارتباط‌ها |
| `ExternalItemCode` | `string?` | کد نزد پارتنر |
| `PartnerId` | `Guid?` | تأمین‌کننده |
| `Source` | `ReservationSource` | موجودی خود / پارتنر |
| `Status` | `ReservationStatus` | Held / Confirmed / Released / Expired |
| `Quantity`, `UnitPriceRial` | … | مقدار و قیمت |
| `HeldAtUtc` / `ExpiresAtUtc` | `DateTime` | TTL قفل |
| `UnlockToken` | `string` | توکن وب‌هوک آزادسازی |

---

### ۲.۴. طرح تسهیلات و وابستگی‌ها

#### `FacilityPlans` — هسته طرح

| ستون | نوع | توضیح |
|------|-----|--------|
| `Code` / `Title` / `Description` | `string` | شناسه و عنوان |
| `IsActive` / `IsCustomizable` | `bool` | وضعیت |
| `MinAmount` / `MaxAmount` | `decimal?` | محدوده مبلغ |
| `MaxPercentageOfInvoice` | `decimal?` | سقف درصد فاکتور |
| `InterestRate` / `IsNegotiableRate` | … | نرخ سود |
| `MinInstallments` / `MaxInstallments` | `int?` | تعداد اقساط |
| `InstallmentIntervalMonths` | `int` | فاصله اقساط |
| `ProductCategoryId` | `Guid?` | گروه اصلی |
| `AllowedCategoryCodes` | `string?` | CSV کدهای مجاز گروه کالا |
| `SupplierId` | `Guid?` | تأمین‌کننده مالی |
| `MinCreditScore` | `string?` | حداقل رتبه (legacy) |
| `MaxOverdueFacilityCount` | `int?` | حداکثر معوق (legacy) |
| `MaxOverdueAmountRial` | `long?` | حداکثر مبلغ معوق (legacy) |
| `RequireNoOpenLeasingCase` | `bool` | بدون پرونده باز لیزینگ |
| `RequireNoBouncedCheque` | `bool` | بدون چک برگشتی |
| `LatePaymentPenaltyFormula` | `string?` | فرمول جریمه |
| `PaymentMethod` | `string?` | روش پرداخت |
| `HumanReviewDays` | `int` | `0` = پرداخت فوری باقیمانده؛ `>0` = بررسی انسانی |

#### `PlanEligibilityRules` — قواعد پویا بر اساس خروجی استعلام

| ستون | نوع | توضیح |
|------|-----|--------|
| `PlanId` | `Guid` | طرح |
| `InquiryDefinitionId` / `InquiryCode` | … | استعلام مرجع |
| `OutputKey` | `string` | کلید خروجی |
| `JsonPathOverride` | `string?` | مسیر سفارشی |
| `ValueType` / `Operator` / `Aggregation` | enum | نوع، عملگر، تجمیع |
| `ArrayFilter` / `ArrayValueField` | `string?` | پردازش آرایه |
| `ExpectedValue` / `ExpectedValueTo` / `ExpectedValuesCsv` | `string` | مقادیر مورد انتظار |
| `FailIfMissing` / `FailIfExpired` | `bool` | رد در نبود / انقضا |
| `IsMandatory` / `DisplayOrder` / `IsActive` | … | الزام و ترتیب |

#### `PlanRequiredCollaterals` — تضامین / وثایق الزامی طرح

| ستون | نوع | توضیح |
|------|-----|--------|
| `PlanId` | `Guid` | طرح |
| `CollateralType` | `string` | ضامن، وثیقه ملکی، چک صیادی، سفته، … |
| `MinCount` / `MaxCount` | `int` | تعداد |
| `IsMandatory` | `bool` | الزامی |
| `Conditions` | `string?` | شرایط کیفی |
| `MinAmountRial` / `MaxAmountRial` | `long?` | محدوده مبلغی |

جداول وابسته طرح:

- `PlanRequiredDocuments` — مدارک الزامی (نوع و تعداد آپلود در مرحله آخر)
- `PlanInquiryRequirements` — استعلام‌های مرتبط با طرح (مرحله و مقادیر مجاز)

---

### ۲.۵. درخواست تسهیلات

#### `FacilityRequests`

| ستون | نوع | توضیح |
|------|-----|--------|
| `RequestNumber` | `string` | شماره یکتا (مثلاً `yyyyMMdd-xxx`) |
| `CustomerId` | `Guid` | مشتری |
| `SelectedPlanId` | `Guid?` | طرح انتخاب‌شده |
| `ProductCategoryId` | `Guid?` | گروه کالا |
| `Status` | `RequestStatus` | وضعیت گردش‌کار |
| `RequestedAmount` / `ApprovedAmount` | `decimal?` | مبالغ |
| `InstallmentCount` / `InterestRate` | … | شرایط مالی |
| `SubmittedAt` / `ApprovedAt` / `ContractedAt` | `DateTime?` | مقاطع زمانی |
| `HumanReviewDeadlineAt` | `DateTime?` | مهلت بررسی انسانی |
| `CartTotalRial` / `FacilityAmountRial` / `RemainingPayableRial` | `long?` | مبالغ سبد و باقیمانده |
| `Notes` | `string?` | یادداشت |

جداول وابسته درخواست:

| جدول | توضیح |
|------|--------|
| `RequestItems` | اقلام کالا (`Title`, `UnitPrice`, `Quantity`, `SupplierId`) |
| `RequestGuarantors` | ضامن‌ها (`GuarantorId`, `Status`) |
| `RequestCollaterals` | وثایق (`CollateralType`, `EstimatedValue`, `DetailsJson`, `Status`) |
| `RequestStatusLogs` | لاگ وضعیت (`FromStatus`, `ToStatus`, `Description`, `ChangedBy`) |

---

### ۲.۶. اقساط و پرداخت

#### `Installments`

| ستون | نوع | توضیح |
|------|-----|--------|
| `RequestId` | `Guid` | قرارداد / درخواست |
| `InstallmentNumber` | `int` | شماره قسط |
| `DueDate` | `DateOnly` | سررسید |
| `PrincipalAmount` / `InterestAmount` / `TotalAmount` | `decimal` | اصل، فرع، جمع |
| `PaidAmount` / `PenaltyAmount` | `decimal` | پرداخت و جریمه |
| `Status` | `InstallmentStatus` | Pending / Due / Paid / Overdue / Partial |
| `PaidAt` / `PaymentTrackingCode` | … | زمان و پیگیری |

- `PaymentGateways` — درگاه‌ها (`Code`, `Title`, `IsActive`, `MerchantId`, …)
- `PaymentTransactions` — تراکنش‌ها (`RequestId`, `InstallmentId`, `Amount`, `Status`, `TrackingCode`, `PaidAt`)

---

### ۲.۷. وضعیت‌های درخواست (`RequestStatus`)

```
Draft → Submitted → CreditChecking → … → UnderReview
      → Approved / Rejected → Contracted → Active → Settled / Overdue
      → HumanReviewExpired   (انقضای مهلت بررسی انسانی)
```

---

## ۳. User Story — ویزارد تسهیلات با محوریت طرح

### ۳.۱. عنوان

> به‌عنوان **مشتری سامانه راهکار**، می‌خواهم پس از انتخاب کالا/گروه کالا و تکمیل اعتبارسنجی، فقط طرح‌هایی را ببینم که با سبد و وضعیت اعتباری من سازگارند و پس از انتخاب طرح، مراحل تضامین و مدارک دقیقاً مطابق همان طرح از من خواسته شود، تا درخواستم بدون ابهام به ثبت نهایی برسد.

### ۳.۲. پیش‌شرط‌ها

- مشتری وارد سامانه شده است (نشست پایدار تا خروج).
- نقطه ورود ویزارد یکی از این‌هاست:
  - سبد خرید (لیست اقلام)
  - گروه کالا از carousel / دایره‌ها (حتی با سبد خالی)
  - ادامه درخواست ذخیره‌شده
- تعاریف طرح‌ها، قواعد `PlanEligibilityRule`، تضامین و مدارک در دیتابیس (Seed / ادمین) موجودند.

### ۳.۳. جریان اصلی (Happy Path)

#### گام ۰ — ورود به ویزارد و ورودی‌ها

ویزارد پارامتر ورودی می‌گیرد: یا **لیست اقلام سبد** (شناسه کالا اختیاری، نام، قیمت، تخفیف) یا `categoryId` / `categoryCode`.  
اگر لاگین نباشد به صفحه ورود هدایت می‌شود.  
درخواست `FacilityRequest` در وضعیت `Draft` ساخته یا از ذخیره قبلی بارگذاری می‌شود.

#### گام ۱ — اعتبارسنجی (استعلامات شخص)

لیست استعلامات لازم نمایش داده می‌شود با تفکیک:

- معتبر و در مهلت  
- منقضی  
- انجام‌نشده  

مشتری رضایت و سیاست محرمانگی را می‌پذیرد؛ در صورت هزینه، از درگاه پرداخت می‌کند؛ سپس استعلامات یکی‌یکی اجرا و در `PersonInquiry` با `ResultJson` و `NormalizedJson` ذخیره می‌شوند.  
**بدون تکمیل استعلامات الزامی، ورود به انتخاب طرح مجاز نیست.**

#### گام ۲ — فیلتر و انتخاب طرح (اثر مراحل قبل بر طرح‌ها)

موتور فیلتر طرح‌های فعال را بررسی می‌کند:

**الف) فیلتر گروه کالا / سبد**  
کد گروه کالاهای سبد یا `categoryId` ورودی با `AllowedCategoryCodes` و `ProductCategoryId` طرح مقایسه می‌شود.  
طرحی که برای «خودرو دست‌دوم» است برای سبد لوازم دیجیتال نمایش داده نمی‌شود.

**ب) فیلتر نتایج استعلام (`PlanEligibilityRule`)**  
برای هر قاعده فعال طرح، از `NormalizedJson` / `ResultJson` استعلام متناظر مقدار با `JsonPath` و `Aggregation` استخراج می‌شود و با `Operator` و `ExpectedValue` مقایسه می‌گردد.

مثال‌ها:

- `OverdueCount ≤ 3`
- رتبه `≥ B+`
- مبلغ معوق `≤` سقف طرح
- نبود چک برگشتی
- نبود پرونده باز لیزینگ

**ج) قواعد legacy روی خود `FacilityPlan`**  
در صورت وجود (`MinCreditScore`, `MaxOverdueFacilityCount`, …) اعمال می‌شوند.

**خروجی گام:**

- فهرست طرح‌های **پذیرفته‌شده**
- جدول طرح‌های **ردشده** با عنوان قاعده و دلیل عدم انطباق (شفافیت برای مشتری / پشتیبانی)

مشتری یک طرح را انتخاب می‌کند؛ `SelectedPlanId` روی درخواست ذخیره می‌شود و جدول اقساط اولیه قابل محاسبه است (مبلغ، نرخ، تعداد اقساط).

#### گام ۳ — تضامین و وثایق (اثر طرح انتخابی بر مرحله بعد)

سیستم ردیف‌های `PlanRequiredCollaterals` طرح انتخاب‌شده را بار می‌کند (نوع، حداقل تعداد، شرایط، سقف مبلغ).

| نوع | فرم / اقدام |
|-----|-------------|
| ضامن | کامپوننت اعتبارسنجی شخص |
| وثیقه ملکی | مشخصات ملک + استعلام ارزش |
| چک صیادی | آپلود کارت |

نتایج در `RequestGuarantors` / `RequestCollaterals` ثبت می‌شود.  
دکمه **ادامه** فقط وقتی فعال است که همه الزام‌های طرح با وضعیت قابل قبول تکمیل شده باشند.

#### گام ۴ — مدارک

از `PlanRequiredDocuments` طرح، لیست نوع و تعداد مدارک لازم ساخته می‌شود.  
مشتری فایل‌ها را بارگذاری می‌کند (`PersonDocuments` با `RequestId`).  
اعتبارسنجی نهایی ثبت بدون تکمیل مدارک الزامی ممکن نیست.

#### گام ۵ — ثبت نهایی

پس از آخرین Validation:

1. کالاهای مرتبط `Held → Confirmed` قفل می‌شوند و سبد خالی می‌شود  
2. مبالغ `CartTotalRial` / `FacilityAmountRial` / `RemainingPayableRial` محاسبه می‌گردد  
3. اگر `HumanReviewDays` طرح **> 0** باشد → وضعیت `UnderReview` با مهلت  
4. اگر **0** باشد → `Approved` سیستمی و هدایت به پرداخت باقیمانده تا `Active` شدن قرارداد  

---

### ۳.۴. قواعد پذیرش (Acceptance Criteria)

1. با سبد خودرو، طرح‌های فقط-دیجیتال در لیست انتخاب ظاهر نمی‌شوند و در جدول رد با دلیل گروه کالا دیده می‌شوند.  
2. اگر استعلام معوق مشتری از سقف قاعده طرح بیشتر باشد، آن طرح رد می‌شود حتی اگر گروه کالا سازگار باشد.  
3. پس از انتخاب طرح A که یک ضامن و یک چک می‌خواهد، مرحله تضامین دقیقاً همان دو نوع را نشان می‌دهد نه الزامات طرح B.  
4. تغییر طرح (بازگشت به مرحله طرح) لیست تضامین و مدارک را از نو بر اساس طرح جدید می‌سازد.  
5. دکمه ادامه / ثبت نهایی تا انطباق کامل با الزامات طرح غیرفعال است.  
6. ذخیره میانی در هر مرحله امکان ادامه بعدی از همان گام را می‌دهد.

---

### ۳.۵. نمودار مفهومی وابستگی طرح

```
ورودی‌ها (سبد / گروه کالا) + نتایج PersonInquiry
                    │
                    ▼  فیلتر
     FacilityPlan + PlanEligibilityRule + AllowedCategoryCodes
                    │
                    ▼  انتخاب مشتری
              SelectedPlanId
                    │
        ┌───────────┼───────────┐
        ▼           ▼           ▼
 PlanRequired   PlanRequired   نرخ / اقساط /
 Collaterals    Documents      HumanReviewDays
        │           │           │
        ▼           ▼           ▼
  مرحله تضامین  مرحله مدارک  اقساط / بررسی انسانی
                               / پرداخت باقیمانده
```

---

### ۳.۶. سناریوی نمونه

مشتری دو قلم **لوازم خانگی** در سبد دارد. اعتبارسنجی رتبه **B** و یک معوق کوچک برمی‌گرداند.

| طرح | نتیجه فیلتر | دلیل |
|-----|-------------|------|
| لوازم خانگی ۷۵٪ | پذیرفته | گروه کالا + رتبه ≥ B |
| خودرو سخت‌گیرانه | رد | `AllowedCategoryCodes` ناسازگار |

پس از انتخاب طرح خانگی، فقط سفته / مدارک سبک‌تر خواسته می‌شود و با `HumanReviewDays = 0` مسیر پرداخت فوری باقیمانده باز می‌شود.

---

## ۴. جمع‌بندی

طرح تسهیلات هم **مصرف‌کننده** مراحل قبل است (کالا و استعلام برای فیلتر) و هم **تولیدکننده** قرارداد مراحل بعد (تضامین، مدارک، نرخ، بررسی انسانی).

مدل داده با جداول:

- `PlanEligibilityRule`
- `PlanRequiredCollaterals`
- `PlanRequiredDocuments`

این دو جهت وابستگی را صریح و قابل پیکربندی توسط ادمین می‌کند.

---

## مراجع کد

| مسیر | محتوا |
|------|--------|
| `backend/src/Rahkar.Domain/Entities/` | موجودیت‌ها |
| `backend/src/Rahkar.Domain/Enums/` | `RequestStatus`, `EligibilityEnums`, … |
| `backend/src/Rahkar.Infrastructure/Persistence/ApplicationDbContext.cs` | DbSetها و نگاشت |
| `frontend-blazor/Rahkar.UI/` یا `frontend/` | ویزارد و کاتالوگ طرح UI |

---

## پیوست مرتبط

- [روایت کامل ویزارد با کوئری و جداول قبل/بعد](wizard-process-walkthrough.md)
