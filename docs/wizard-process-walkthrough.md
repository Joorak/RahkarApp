# روایت گام‌به‌گام ویزارد تسهیلات (با داده و کوئری واقعی Seed)

> سامانه **راهکار (Rahkar)**  
> سناریو ثابت: مشتری **علی رضایی** (`09123456789` / کدملی `0012345678`) دو قلم **لوازم خانگی** در سبد دارد و روی «استفاده از تسهیلات» کلیک می‌کند.  
> واحد پول در جداول: **ریال**.

---

## پیش‌فرض‌های سناریو

| مورد | مقدار |
|------|--------|
| مشتری | علی رضایی — `Persons.MobileNumber = 09123456789` |
| سبد | ۱) لباسشویی پاکشوما — قیمت پس از تخفیف ۱۶٬۵۹۹٬۰۰۰ تومان ≈ ۱۶۵٬۹۹۰٬۰۰۰ ریال<br>۲) ظرفشویی پاکشوما — ۳۷٬۳۰۹٬۰۰۰ تومان ≈ ۳۷۳٬۰۹۰٬۰۰۰ ریال |
| جمع سبد تقریبی | ≈ ۵۳۹٬۰۸۰٬۰۰۰ ریال |
| گروه کالا | `HOME` (لوازم خانگی) |
| زمان نمونه | 2026-10-15 |

---

## گام ۰ — ورود به ویزارد و ایجاد / بازیابی درخواست

### جداول درگیر
- `Persons`
- `FacilityRequests`
- `RequestItems`
- `RequestStatusLogs`
- `ProductReservations` (قفل موقت کالا)

### محتوای مرتبط قبل از ورود

**Persons (مشتری دمو Seed):**

| FirstName | LastName | NationalId | MobileNumber | Roles |
|-----------|----------|------------|--------------|--------|
| علی | رضایی | 0012345678 | 09123456789 | Customer |

```sql
SELECT Id, FirstName, LastName, NationalId, MobileNumber
FROM Persons
WHERE MobileNumber = '09123456789' AND IsDeleted = 0;
-- → @CustomerId
```

اگر لاگین نباشد → هدایت به صفحه ورود؛ پس از OTP موفق، ادامه.

### ایجاد درخواست Draft

```sql
INSERT INTO FacilityRequests (
  Id, RequestNumber, CustomerId, ProductCategoryId, Status,
  CartTotalRial, Notes, CreatedAt, IsDeleted
) VALUES (
  @RequestId,
  strftime('%Y%m%d','now') || '-001',
  @CustomerId,
  (SELECT Id FROM ProductCategories WHERE Code = 'HOME'),
  0, -- Draft
  539080000,
  'ورود از سبد خرید',
  datetime('now'),
  0
);

INSERT INTO RequestItems (Id, RequestId, Title, UnitPrice, Quantity, CreatedAt, IsDeleted)
VALUES
  (lower(hex(randomblob(16))), @RequestId, N'ماشین لباسشویی پاکشوما TLAB ۱۲۰۱ S', 165990000, 1, datetime('now'), 0),
  (lower(hex(randomblob(16))), @RequestId, N'ماشین ظرفشویی پاکشوما PDV 3513 W', 373090000, 1, datetime('now'), 0);

INSERT INTO RequestStatusLogs (Id, RequestId, FromStatus, ToStatus, Description, ChangedBy, CreatedAt, IsDeleted)
VALUES (lower(hex(randomblob(16))), @RequestId, 0, 0, N'ایجاد پیش‌نویس از سبد', N'Customer', datetime('now'), 0);
```

**FacilityRequests بعد از درج:**

| RequestNumber | CustomerId | Status | CartTotalRial | SelectedPlanId |
|---------------|------------|--------|---------------|----------------|
| 20261015-001 | @CustomerId | Draft (0) | 539080000 | NULL |

**RequestItems:**

| Title | UnitPrice | Quantity |
|-------|-----------|----------|
| ماشین لباسشویی پاکشوما … | 165990000 | 1 |
| ماشین ظرفشویی پاکشوما … | 373090000 | 1 |

کالاها در صورت موجودی خود شرکت با `ProductReservations.Status = Held` و TTL قفل می‌شوند.

---

## گام ۱ — اعتبارسنجی (استعلامات شخص)

### ۱.۱ جدول کاتالوگ استعلامات (`InquiryDefinitions`)

محتوای Seed:

| Code | Title | OwnerOrganization | ApiUrl | ValidityMinutes | Cost | IsInternal |
|------|-------|-------------------|--------|-----------------|------|------------|
| CIVIL_REGISTRY | اطلاعات شناسنامه‌ای و عکس | ثبت احوال | /api/inquiries/civil-registry | 1440 | 120000 | false |
| SHAHKAR | انطباق شماره تلفن و کد ملی | سامانه CRA / شاهکار | /api/inquiries/shahkar | 1440 | 85000 | false |
| FACILITY_SUMMARY | خلاصه وضعیت تسهیلات | بانک مرکزی | /api/inquiries/facility-summary | 720 | 450000 | false |
| CREDIT_GRADE | درجه اعتباری شخص | بانک مرکزی | /api/inquiries/credit-grade | 720 | 750000 | false |
| BOUNCED_CHEQUE | چک برگشتی | صیاد / بانک مرکزی | /api/inquiries/bounced-cheque | 720 | 200000 | false |
| INTERNAL_LEASING | پرونده باز لیزینگ | لیزینگ داخلی | /api/inquiries/internal-leasing | 60 | 0 | true |
| PROPERTY_VALUE | استعلام آدرس و ارزش ملک | کارشناسی ملک | /api/inquiries/property-value | 2880 | 350000 | false |

```sql
SELECT Code, Title, OwnerOrganization, ApiUrl, ValidityMinutes, Cost, IsActive, IsInternal
FROM InquiryDefinitions
WHERE IsDeleted = 0 AND IsActive = 1
ORDER BY Cost;
```

### ۱.۲ استعلام‌های مرتبط با طرح‌های محتمل (`PlanInquiryRequirements`)

برای مسیر لوازم خانگی، Seed حداقل این‌ها را به طرح HOME وصل کرده:

```sql
SELECT p.Code AS PlanCode, d.Code AS InquiryCode, d.Title, r.Stage
FROM PlanInquiryRequirements r
JOIN FacilityPlans p ON p.Id = r.PlanId
JOIN InquiryDefinitions d ON d.Id = r.InquiryDefinitionId
WHERE p.Code = 'HOME-12-36' AND r.IsDeleted = 0;
```

| PlanCode | InquiryCode | Title | Stage |
|----------|-------------|-------|-------|
| HOME-12-36 | CIVIL_REGISTRY | اطلاعات شناسنامه‌ای و عکس | CreditCheck |
| HOME-12-36 | SHAHKAR | انطباق شماره تلفن و کد ملی | CreditCheck |
| HOME-12-36 | FACILITY_SUMMARY | خلاصه وضعیت تسهیلات | CreditCheck |

در عمل UI معمولاً مجموعه اتحاد استعلام‌های طرح‌های فیلترپذیر + استعلام‌های عمومی شخص را نشان می‌دهد.

### ۱.۳ وضعیت فعلی مشتری–استعلام (`PersonInquiries`) قبل از اجرا

```sql
SELECT d.Code, d.Title, pi.InquiryDate, pi.ExpiresAt, pi.IsSuccessful, pi.IsPaid,
  CASE
    WHEN pi.Id IS NULL THEN 'NotDone'
    WHEN pi.IsSuccessful = 1 AND (pi.ExpiresAt IS NULL OR pi.ExpiresAt > datetime('now')) THEN 'Valid'
    WHEN pi.IsSuccessful = 1 THEN 'Expired'
    ELSE 'Failed'
  END AS ValidityStatus
FROM InquiryDefinitions d
LEFT JOIN PersonInquiries pi
  ON pi.InquiryDefinitionId = d.Id
 AND pi.PersonId = @CustomerId
 AND pi.IsDeleted = 0
WHERE d.IsActive = 1 AND d.IsDeleted = 0
  AND d.Code IN ('CIVIL_REGISTRY','SHAHKAR','FACILITY_SUMMARY','CREDIT_GRADE','BOUNCED_CHEQUE','INTERNAL_LEASING')
ORDER BY d.Code;
```

**خروجی نمونه قبل از اولین اعتبارسنجی:** همه `NotDone`.

### ۱.۴ پس از پذیرش، پرداخت (در صورت Cost>0) و اجرای APIها

برای هر استعلام لازم که Valid نیست:

```sql
INSERT INTO PersonInquiries (
  Id, PersonId, InquiryDefinitionId, RequestId, RoleInContext,
  InquiryDate, ExpiresAt, ResultJson, NormalizedJson, DisplayText,
  IsSuccessful, IsPaid, CreatedAt, IsDeleted
) VALUES (...);
```

**نمونه بعد از اجرای موفق:**

| Code | ValidityStatus | NormalizedJson | IsPaid |
|------|----------------|----------------|--------|
| CIVIL_REGISTRY | Valid | `{"matched":true,"fullName":"علی رضایی"}` | true |
| SHAHKAR | Valid | `{"matched":true}` | true |
| FACILITY_SUMMARY | Valid | `{"OverdueCount":1,"OverdueAmount":50000000}` | true |
| CREDIT_GRADE | Valid | `{"grade":"B+"}` | true |
| BOUNCED_CHEQUE | Valid | `{"hasBounced":false,"count":0}` | true |
| INTERNAL_LEASING | Valid | `{"hasOpenCase":false}` | true |

وضعیت درخواست:

```sql
UPDATE FacilityRequests SET Status = 2 /* CreditChecking */, UpdatedAt = datetime('now')
WHERE Id = @RequestId;
```

**شرط ادامه:** همه استعلام‌های الزامی مرحله CreditCheck در وضعیت Valid باشند؛ در غیر این صورت دکمه مرحله بعد غیرفعال است.

---

## گام ۲ — انتخاب طرح (فیلتر با کالا + استعلام)

### ۲.۱ محتوای جدول طرح‌ها (`FacilityPlans`) — Seed

| Code | Title | InterestRate | MaxPercentageOfInvoice | MaxAmount | ProductCategory (Code) | HumanReviewDays | PaymentMethod |
|------|-------|--------------|------------------------|-----------|------------------------|-----------------|---------------|
| HOME-12-36 | لوازم خانگی - ۱۲ تا ۳۶ ماهه | 26 | 70 | 2e9 | HOME | 0 | بدون ضامن با چک صیادی |
| CAR-USED | خودرو کارکرده - ایران‌خودرو | 23 | 50 | 5e9 | CAR-DOM | 5 | ۲ ضامن + سند رهنی |
| CAR-ZERO | خودرو صفر - تا ۷ میلیارد | توافقی | — | 7e9 | CAR-DOM | 7 | وثیقه ملکی + چک |
| MED-70 | تجهیزات پزشکی - ۷۰٪ | 27 | 70 | — | MEDICAL | 3 | ۱ ضامن |
| DIGITAL-STD | لوازم دیجیتال | 26 | 70 | 1e9 | DIGITAL | 0 | بدون ضامن با چک صیادی |

```sql
SELECT Code, Title, InterestRate, MaxPercentageOfInvoice, MaxAmount,
       (SELECT Code FROM ProductCategories c WHERE c.Id = p.ProductCategoryId) AS CategoryCode,
       HumanReviewDays, IsActive
FROM FacilityPlans p
WHERE IsDeleted = 0 AND IsActive = 1;
```

### ۲.۲ فیلتر گروه کالا (قبل از قواعد استعلام)

```sql
-- طرح‌هایی که با گروه کالای درخواست (HOME) سازگارند
SELECT p.Code, p.Title, c.Code AS CategoryCode
FROM FacilityPlans p
LEFT JOIN ProductCategories c ON c.Id = p.ProductCategoryId
WHERE p.IsActive = 1 AND p.IsDeleted = 0
  AND (
    c.Code = 'HOME'
    OR (p.AllowedCategoryCodes IS NOT NULL AND instr(p.AllowedCategoryCodes, 'HOME') > 0)
  );
```

**خروجی فیلتر کالا:**

| Code | Title | CategoryCode |
|------|-------|--------------|
| HOME-12-36 | لوازم خانگی - ۱۲ تا ۳۶ ماهه | HOME |

(طرح‌های CAR-* و DIGITAL و MED به‌خاطر ناسازگاری گروه کالا از لیست انتخاب خارج می‌شوند و در جدول رد با دلیل «گروه کالا» می‌آیند.)

### ۲.۳ اعمال قواعد استعلام (`PlanEligibilityRules` در صورت وجود)

اگر برای طرح قاعده تعریف شده باشد:

```sql
SELECT r.*, d.Code AS InquiryCode
FROM PlanEligibilityRules r
LEFT JOIN InquiryDefinitions d ON d.Id = r.InquiryDefinitionId
WHERE r.PlanId = @PlanId AND r.IsActive = 1 AND r.IsDeleted = 0
ORDER BY r.DisplayOrder;
```

موتور با `NormalizedJson` مشتری مقایسه می‌کند، مثلاً:

- `CREDIT_GRADE.grade >= B`
- `FACILITY_SUMMARY.OverdueCount <= 3`
- `FACILITY_SUMMARY.OverdueAmount <= 100000000`

با داده نمونه (`B+` و ۱ معوق ۵۰ میلیون) طرح **HOME-12-36** قبول می‌شود.

**جدول شفاف رد طرح‌ها (نمونه UI):**

| عنوان طرح | قاعده | دلیل عدم انطباق |
|-----------|--------|------------------|
| خودرو کارکرده | گروه کالا ∈ {CAR-DOM,…} | سبد از گروه HOME است |
| لوازم دیجیتال | گروه کالا = DIGITAL | سبد از گروه HOME است |
| تجهیزات پزشکی | گروه کالا = MEDICAL | سبد از گروه HOME است |

### ۲.۴ انتخاب طرح توسط مشتری

```sql
UPDATE FacilityRequests
SET SelectedPlanId = (SELECT Id FROM FacilityPlans WHERE Code = 'HOME-12-36'),
    InterestRate = 26,
    InstallmentCount = 24,
    RequestedAmount = 377356000, -- مثلاً ۷۰٪ فاکتور
    FacilityAmountRial = 377356000,
    RemainingPayableRial = 539080000 - 377356000,
    UpdatedAt = datetime('now')
WHERE Id = @RequestId;
```

**FacilityRequests بعد از انتخاب طرح:**

| SelectedPlanId | InterestRate | InstallmentCount | FacilityAmountRial | RemainingPayableRial |
|----------------|--------------|------------------|--------------------|----------------------|
| (HOME-12-36) | 26 | 24 | 377356000 | 161724000 |

در همین نقطه جدول اقساط اولیه (`Installments`) با روش PMT قابل تولید است.

---

## گام ۳ — تضامین و وثایق

### ۳.۱ الزامات طرح انتخاب‌شده (`PlanRequiredCollaterals`)

```sql
SELECT c.CollateralType, c.MinCount, c.MaxCount, c.IsMandatory, c.Conditions, c.MinAmountRial
FROM PlanRequiredCollaterals c
JOIN FacilityPlans p ON p.Id = c.PlanId
WHERE p.Code = 'HOME-12-36' AND c.IsDeleted = 0;
```

**خروجی Seed برای HOME-12-36:**

| CollateralType | MinCount | IsMandatory |
|----------------|----------|-------------|
| چک صیادی | 1 | true |

مقایسه با طرح خودرو (اگر انتخاب شده بود):

| Plan | CollateralType | MinCount | Mandatory |
|------|----------------|----------|-----------|
| CAR-USED | ضامن | 2 | true |
| CAR-USED | سند رهنی | 1 | true |
| CAR-ZERO | وثیقه ملکی | 1 | true |
| CAR-ZERO | چک صیادی | 1 | false |

### ۳.۲ وضعیت ثبت مشتری قبل از تکمیل (`RequestCollaterals` / `RequestGuarantors`)

```sql
SELECT CollateralType, Title, Status, EstimatedValue
FROM RequestCollaterals
WHERE RequestId = @RequestId AND IsDeleted = 0;

SELECT g.Status, p.FirstName, p.LastName, p.NationalId
FROM RequestGuarantors g
JOIN Persons p ON p.Id = g.GuarantorId
WHERE g.RequestId = @RequestId AND g.IsDeleted = 0;
```

**قبل:** خالی → دکمه ادامه غیرفعال.

### ۳.۳ پس از ثبت چک صیادی (نمونه)

```sql
INSERT INTO RequestCollaterals (
  Id, RequestId, CollateralType, Title, EstimatedValue, DetailsJson, Status, CreatedAt, IsDeleted
) VALUES (
  lower(hex(randomblob(16))), @RequestId,
  N'چک صیادی', N'چک صیادی شماره 1234567890123456',
  377356000,
  '{"chequeId":"1234567890123456","bank":"ملت","dueDate":"2027-04-15"}',
  'Approved',
  datetime('now'), 0
);
```

**بعد:**

| CollateralType | Title | Status |
|----------------|-------|--------|
| چک صیادی | چک صیادی شماره … | Approved |

اعتبارسنجی مرحله: `COUNT` الزام‌های `IsMandatory` طرح که برایشان رکورد با Status قابل قبول وجود ندارد = 0 → دکمه ادامه فعال.

---

## گام ۴ — مدارک

### ۴.۱ الزامات مدرک طرح (`PlanRequiredDocuments`)

```sql
SELECT DocumentType, MinCount, IsMandatory, Title
FROM PlanRequiredDocuments
WHERE PlanId = (SELECT Id FROM FacilityPlans WHERE Code = 'HOME-12-36')
  AND IsDeleted = 0;
```

اگر در Seed هنوز ردیفی نباشد، UI می‌تواند مجموعه پیش‌فرض طرح (مثلاً تصویر کارت ملی، صفحه اول شناسنامه) را از پیکربندی طرح بخواند. پس از تعریف ادمین، خروجی مثلاً:

| DocumentType | MinCount | IsMandatory |
|--------------|----------|-------------|
| NationalCardFront | 1 | true |
| NationalCardBack | 1 | true |
| ChequeImage | 1 | true |

### ۴.۲ مدارک آپلودشده (`PersonDocuments`)

```sql
SELECT DocumentType, Title, FileUrl, Status
FROM PersonDocuments
WHERE RequestId = @RequestId AND PersonId = @CustomerId AND IsDeleted = 0;
```

**قبل:** خالی / ناقص → ثبت نهایی غیرفعال.

**بعد از آپلود:**

| DocumentType | Title | Status |
|--------------|-------|--------|
| NationalCardFront | روی کارت ملی | Pending |
| NationalCardBack | پشت کارت ملی | Pending |
| ChequeImage | تصویر چک صیادی | Pending |

```sql
-- اعتبارسنجی تعداد
SELECT d.DocumentType, d.MinCount,
       (SELECT COUNT(*) FROM PersonDocuments pd
        WHERE pd.RequestId = @RequestId AND pd.DocumentType = d.DocumentType AND pd.IsDeleted = 0) AS Uploaded
FROM PlanRequiredDocuments d
WHERE d.PlanId = @PlanId AND d.IsMandatory = 1;
```

همه `Uploaded >= MinCount` → مجاز به ثبت نهایی.

---

## گام ۵ — ثبت نهایی، قفل کالا، بررسی انسانی / پرداخت باقیمانده

### ۵.۱ به‌روزرسانی درخواست

برای طرح HOME با `HumanReviewDays = 0`:

```sql
UPDATE FacilityRequests
SET Status = 6, -- Approved (مسیر بدون بررسی انسانی)
    SubmittedAt = datetime('now'),
    ApprovedAt = datetime('now'),
    RemainingPayableRial = CartTotalRial - FacilityAmountRial,
    UpdatedAt = datetime('now')
WHERE Id = @RequestId;

INSERT INTO RequestStatusLogs (Id, RequestId, FromStatus, ToStatus, Description, ChangedBy, CreatedAt, IsDeleted)
VALUES (lower(hex(randomblob(16))), @RequestId, 2, 6,
        N'ثبت نهایی — بدون بررسی انسانی؛ هدایت به پرداخت باقیمانده',
        N'Customer', datetime('now'), 0);
```

اگر طرحی با `HumanReviewDays > 0` بود (مثلاً CAR-USED = 5):

```sql
UPDATE FacilityRequests
SET Status = 5, -- UnderReview
    SubmittedAt = datetime('now'),
    HumanReviewDeadlineAt = datetime('now', '+5 days'),
    UpdatedAt = datetime('now')
WHERE Id = @RequestId;
```

پیام به مشتری: پرونده برای بررسی انسانی ارجاع شد؛ حداکثر تا N روز نتیجه اعلام می‌شود.

### ۵.۲ قفل قطعی کالا (`ProductReservations`)

```sql
UPDATE ProductReservations
SET Status = 1, -- Confirmed
    UpdatedAt = datetime('now')
WHERE RequestId = @RequestId AND Status = 0; -- Held → Confirmed
```

سبد خرید سمت کلاینت خالی می‌شود؛ کالا دیگر قابل خرید مجدد نیست تا آزادسازی صریح.

### ۵.۳ مسیر HumanReviewDays = 0 — پرداخت باقیمانده

| CartTotalRial | FacilityAmountRial | RemainingPayableRial |
|---------------|--------------------|----------------------|
| 539080000 | 377356000 | 161724000 |

پس از پرداخت موفق درگاه:

```sql
INSERT INTO PaymentTransactions (..., RequestId, Amount, Status, TrackingCode, PaidAt, ...)
VALUES (..., @RequestId, 161724000, 'Success', @Track, datetime('now'), ...);

UPDATE FacilityRequests
SET Status = 10, -- Active
    ContractedAt = datetime('now'),
    UpdatedAt = datetime('now')
WHERE Id = @RequestId;
```

اقساط از قبل یا در این لحظه در `Installments` نهایی می‌شوند و در داشبرد مشتری با رنگ‌بندی سررسید نمایش داده می‌شوند.

### ۵.۴ مسیر تأیید انسانی بعدی

کارشناس Approve می‌کند → Status = Approved → در لیست درخواست‌های مشتری دکمه **ادامه خرید** → همان محاسبه باقیمانده و درگاه → Active.

اگر تا `HumanReviewDeadlineAt` determin نشود → `HumanReviewExpired`؛ با دسترسی سطح بالا قابل برگشت به UnderReview.

---

## ذخیره میانی در هر مرحله

```sql
-- فقط به‌روزرسانی فیلدهای همان گام + UpdatedAt؛ Status می‌تواند Draft بماند
UPDATE FacilityRequests SET Notes = N'ذخیره مرحله تضامین', UpdatedAt = datetime('now')
WHERE Id = @RequestId;
```

از لیست درخواست‌ها با دکمه **ادامه**، آخرین گام ناقص از روی وجود `SelectedPlanId`، تعداد `RequestCollaterals`، تعداد `PersonDocuments` و Status تشخیص داده می‌شود.

---

## خلاصه جریان داده بین جداول

```
سبد / گروه کالا
    → FacilityRequests + RequestItems (+ Reservations Held)
    → InquiryDefinitions ⋈ PersonInquiries          [گام اعتبارسنجی]
    → FacilityPlans ⋈ Category ⋈ PlanEligibilityRules [فیلتر طرح]
    → SelectedPlanId
    → PlanRequiredCollaterals → RequestCollaterals / RequestGuarantors
    → PlanRequiredDocuments   → PersonDocuments
    → Submit: Status + HumanReviewDays
    → Reservations Confirmed + (پرداخت باقیمانده | بررسی انسانی)
    → Installments + PaymentTransactions + Status Active
```

---

## مراجع Seed و کد

| منبع | مسیر |
|------|------|
| استعلام‌ها، طرح‌ها، تضامین | `backend/src/Rahkar.Infrastructure/Persistence/DbSeeder.cs` |
| موجودیت‌ها | `backend/src/Rahkar.Domain/Entities/` |
| وضعیت‌ها | `backend/src/Rahkar.Domain/Enums/RequestStatus.cs` |
| قواعد طرح | `PlanEligibilityRules` + `PlanEligibilityService` |

