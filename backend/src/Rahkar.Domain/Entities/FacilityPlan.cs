using Rahkar.Domain.Common;
using Rahkar.Domain.Enums;

namespace Rahkar.Domain.Entities;

/// <summary>
/// طرح تسهیلات (ساده‌شده).
/// — اعتبارسنجی: فقط از طریق یک InquiryPackage
/// — مدارک و تضامین: وابسته به طرح با گروه/تراز (AND/OR وزنی)
/// — مبلغ: ثابت یا درصدی از کالا
/// </summary>
public class FacilityPlan : BaseEntity
{
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    /// <summary>عنوان نمایشی برای مشتری (در ویزارد)</summary>
    public string? CustomerDisplayTitle { get; set; }
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;
    public bool IsCustomizable { get; set; }

    /// <summary>اساس مبلغ: بازه ثابت / درصد کالا / توافقی</summary>
    public AmountBasis AmountBasis { get; set; } = AmountBasis.FixedRange;

    public decimal? MinAmount { get; set; }
    public decimal? MaxAmount { get; set; }
    /// <summary>حداکثر درصد از مبلغ کالا/فاکتور (برای AmountBasis = PercentageOfGoods)</summary>
    public decimal? MaxPercentageOfInvoice { get; set; }

    public decimal? InterestRate { get; set; }
    /// <summary>نرخ دوم / واقعی تسهیلات (برای کارمزد مابه‌التفاوت)</summary>
    public decimal? InterestRateSecondary { get; set; }
    /// <summary>نرخ جریمه تأخیر اقساط (درصد سالانه یا پارامتر فرمول)</summary>
    public decimal? PenaltyRate { get; set; }
    /// <summary>تعداد ارقام رندینگ مبلغ قسط (مثلاً 0=ریال کامل، -3=هزار ریال)</summary>
    public int InstallmentRoundingDigits { get; set; } = 0;
    /// <summary>DeductFromDeposit | SeparateInvoice | AddToNextInstallment</summary>
    public string PenaltyCollectionMode { get; set; } = "DeductFromDeposit";
    public bool IsNegotiableRate { get; set; }

    public int? MinInstallments { get; set; }
    public int? MaxInstallments { get; set; }
    public int InstallmentIntervalMonths { get; set; } = 1;

    /// <summary>گروه کالای اصلی طرح</summary>
    public Guid? ProductCategoryId { get; set; }
    /// <summary>کدهای گروه کالای مجاز (CSV) برای فیلتر سریع</summary>
    public string? AllowedCategoryCodes { get; set; }
    public Guid? SupplierId { get; set; }

    /// <summary>بسته اعتبارسنجی — هر طرح دقیقاً یک بسته</summary>
    public Guid? InquiryPackageId { get; set; }

    public string? LatePaymentPenaltyFormula { get; set; }
    public string? PaymentMethod { get; set; }

    /// <summary>
    /// تعداد روز بررسی انسانی پس از ثبت نهایی.
    /// 0 = بدون بررسی انسانی؛ &gt;0 = ارجاع به کارشناس.
    /// </summary>
    public int HumanReviewDays { get; set; } = 3;
    /// <summary>نیاز به تأیید کارشناس (هم‌ارز HumanReviewDays &gt; 0)</summary>
    public bool RequiresExpertApproval { get; set; } = true;
    /// <summary>TemplateFile | HtmlTemplate | ExternalReportDesigner</summary>
    public string ContractPrintMode { get; set; } = "HtmlTemplate";
    /// <summary>مسیر فایل گزارش / شناسه Report Designer</summary>
    public string? ContractReportPath { get; set; }
    /// <summary>متن قالب قرارداد با توکن‌های {{CustomerName}} و ...</summary>
    public string? ContractTemplateBody { get; set; }
    /// <summary>قواعد ترکیبی تضامین به‌صورت JSON (OR/AND سطح بالا)</summary>
    public string? CollateralRulesJson { get; set; }
    /// <summary>قواعد ترکیبی مدارک به‌صورت JSON</summary>
    public string? DocumentRulesJson { get; set; }

    // —— سیاست گروه‌های مدرک ——
    public RequirementGroupMode DocumentGroupMode { get; set; } = RequirementGroupMode.PerGroupMinCount;
    /// <summary>حداقل جمع وزن مدارک وقتی DocumentGroupMode = TotalWeight</summary>
    public int? DocumentMinTotalWeight { get; set; }

    // —— سیاست گروه‌های تضمین ——
    public RequirementGroupMode CollateralGroupMode { get; set; } = RequirementGroupMode.PerGroupMinCount;
    public int? CollateralMinTotalWeight { get; set; }

    public virtual ProductCategory? ProductCategory { get; set; }
    public virtual Person? Supplier { get; set; }
    public virtual InquiryPackage? InquiryPackage { get; set; }
    public virtual ICollection<PlanRequiredCollateral> RequiredCollaterals { get; set; } = new List<PlanRequiredCollateral>();
    public virtual ICollection<PlanRequiredDocument> RequiredDocuments { get; set; } = new List<PlanRequiredDocument>();
    public virtual ICollection<PlanGroupRequirement> GroupRequirements { get; set; } = new List<PlanGroupRequirement>();
}

/// <summary>
/// تضامین/وثایق موردنیاز طرح.
/// GroupCode + Weight برای منطق AND/OR وزنی.
/// </summary>
public class PlanRequiredCollateral : BaseEntity
{
    public Guid PlanId { get; set; }
    /// <summary>ضامن | وثیقه ملکی | چک صیادی | سفته | سفته الکترونیک | ...</summary>
    public string CollateralType { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;

    /// <summary>گروه/تراز منطقی مثلاً A یا B</summary>
    public string GroupCode { get; set; } = "A";
    /// <summary>وزن این نوع تضمین در ارزیابی گروه یا جمع وزن</summary>
    public int Weight { get; set; } = 1;

    public int MinCount { get; set; } = 1;
    public int? MaxCount { get; set; }
    public bool IsMandatory { get; set; } = true;
    public string? Conditions { get; set; }
    public long? MinAmountRial { get; set; }
    public long? MaxAmountRial { get; set; }
    /// <summary>ضریب ارزش نسبت به اصل+فرع تسهیلات (مثلاً 1.2 = ۱۲۰٪)</summary>
    public decimal? MultiplierOfFacility { get; set; }
    /// <summary>برای ضامن: پکیج اعتبارسنجی الزامی</summary>
    public Guid? RequiredInquiryPackageId { get; set; }
    /// <summary>کد گزینه جایگزین در گروه OR (اقلام با یک AlternativeGroupCode جایگزین هم‌دیگرند)</summary>
    public string? AlternativeGroupCode { get; set; }

    /// <summary>راهنمای بصری (URL تصویر/ویدئو یا کلید محتوا)</summary>
    public string? GuidanceMediaUrl { get; set; }
    public string? GuidanceText { get; set; }

    public int DisplayOrder { get; set; }
    public virtual FacilityPlan? Plan { get; set; }
}

/// <summary>
/// مدارک الزامی طرح با گروه/تراز.
/// مثال: گروه A وزن ۱ (کارت ملی، شناسنامه) — گروه B وزن ۲ (فیش حقوق، اشتغال، گردش حساب).
/// </summary>
public class PlanRequiredDocument : BaseEntity
{
    public Guid PlanId { get; set; }
    public string DocumentType { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;

    public string GroupCode { get; set; } = "A";
    public int Weight { get; set; } = 1;

    public bool IsMandatory { get; set; } = true;
    public int DisplayOrder { get; set; }
    public string? Description { get; set; }

    public string? GuidanceMediaUrl { get; set; }
    public string? GuidanceText { get; set; }

    public virtual FacilityPlan? Plan { get; set; }
}

/// <summary>
/// حداقل نیاز به ازای هر گروه (وقتی Mode = PerGroupMinCount).
/// مثال: گروه A حداقل ۱ مدرک، گروه B حداقل ۲ مدرک.
/// </summary>
public class PlanGroupRequirement : BaseEntity
{
    public Guid PlanId { get; set; }
    /// <summary>Document یا Collateral</summary>
    public string Kind { get; set; } = "Document";
    public string GroupCode { get; set; } = "A";
    /// <summary>حداقل تعداد آیتم از این گروه</summary>
    public int MinCount { get; set; } = 1;
    public string? Description { get; set; }

    public virtual FacilityPlan? Plan { get; set; }
}
