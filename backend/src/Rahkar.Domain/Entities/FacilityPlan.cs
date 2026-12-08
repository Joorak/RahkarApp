using Rahkar.Domain.Common;

namespace Rahkar.Domain.Entities;

/// <summary>
/// طرح تسهیلات.
/// فیلتر نمایش در ویزارد بر اساس کالا/گروه کالا و نتایج استعلام‌ها انجام می‌شود.
/// پس از انتخاب طرح، تضامین، چک/سفته و مدارک از روی همین طرح تعیین می‌شوند.
/// </summary>
public class FacilityPlan : BaseEntity
{
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;
    public bool IsCustomizable { get; set; }

    public decimal? MinAmount { get; set; }
    public decimal? MaxAmount { get; set; }
    public decimal? MaxPercentageOfInvoice { get; set; }

    public decimal? InterestRate { get; set; }
    public bool IsNegotiableRate { get; set; }

    public int? MinInstallments { get; set; }
    public int? MaxInstallments { get; set; }
    public int InstallmentIntervalMonths { get; set; } = 1;

    /// <summary>گروه کالای اصلی (مثلاً خودرو دست‌دوم)</summary>
    public Guid? ProductCategoryId { get; set; }
    /// <summary>کدهای گروه کالای مجاز به‌صورت CSV (CAR-DOM,CAR-USED,...) برای فیلتر سریع</summary>
    public string? AllowedCategoryCodes { get; set; }
    public Guid? SupplierId { get; set; }

    // —— شرایط احراز از روی نتایج استعلام (Eligibility) ——
    /// <summary>حداقل رتبه اعتباری مجاز (مثلاً B+). رتبه‌های پایین‌تر رد می‌شوند.</summary>
    public string? MinCreditScore { get; set; }
    /// <summary>حداکثر تعداد تسهیلات معوق مجاز در استعلام بانک مرکزی</summary>
    public int? MaxOverdueFacilityCount { get; set; }
    /// <summary>حداکثر مبلغ معوق مجاز (ریال)</summary>
    public long? MaxOverdueAmountRial { get; set; }
    /// <summary>اگر true باشد داشتن پرونده باز در لیزینگ باعث رد طرح می‌شود</summary>
    public bool RequireNoOpenLeasingCase { get; set; }
    /// <summary>اگر true باشد داشتن چک برگشتی باعث رد طرح می‌شود</summary>
    public bool RequireNoBouncedCheque { get; set; }

    public string? LatePaymentPenaltyFormula { get; set; }
    public string? PaymentMethod { get; set; }

    /// <summary>
    /// تعداد روز بررسی انسانی پس از ثبت نهایی.
    /// 0 = بدون بررسی انسانی؛ پس از ثبت، مشتری مستقیماً باقیمانده سبد را پرداخت می‌کند و قرارداد جاری می‌شود.
    /// &gt;0 = ارجاع به کارشناس؛ مهلت بررسی از زمان ثبت نهایی محاسبه می‌شود.
    /// </summary>
    public int HumanReviewDays { get; set; } = 3;

    public virtual ProductCategory? ProductCategory { get; set; }
    public virtual Person? Supplier { get; set; }
    public virtual ICollection<PlanRequiredCollateral> RequiredCollaterals { get; set; } = new List<PlanRequiredCollateral>();
    public virtual ICollection<PlanInquiryRequirement> InquiryRequirements { get; set; } = new List<PlanInquiryRequirement>();
    public virtual ICollection<PlanRequiredDocument> RequiredDocuments { get; set; } = new List<PlanRequiredDocument>();
    public virtual ICollection<PlanEligibilityRule> EligibilityRules { get; set; } = new List<PlanEligibilityRule>();
}

/// <summary>تضامین/وثایق موردنیاز طرح</summary>
public class PlanRequiredCollateral : BaseEntity
{
    public Guid PlanId { get; set; }
    /// <summary>ضامن | وثیقه ملکی | چک صیادی | سفته | ...</summary>
    public string CollateralType { get; set; } = string.Empty;
    public int MinCount { get; set; } = 1;
    public int? MaxCount { get; set; }
    public bool IsMandatory { get; set; } = true;
    /// <summary>شرایط کیفی مثلاً «ضامن رسمی با رتبه حداقل B»</summary>
    public string? Conditions { get; set; }
    /// <summary>حداقل مبلغ چک/سفته (ریال) در صورت نوع پولی</summary>
    public long? MinAmountRial { get; set; }
    /// <summary>حداکثر مبلغ چک/سفته (ریال)</summary>
    public long? MaxAmountRial { get; set; }

    public virtual FacilityPlan? Plan { get; set; }
}

/// <summary>استعلام‌های مرتبط با طرح (مرحله و مقادیر مجاز)</summary>
public class PlanInquiryRequirement : BaseEntity
{
    public Guid PlanId { get; set; }
    public Guid InquiryDefinitionId { get; set; }
    public string Stage { get; set; } = "CreditCheck";
    public string? AllowedValuesJson { get; set; }

    public virtual FacilityPlan? Plan { get; set; }
    public virtual InquiryDefinition? InquiryDefinition { get; set; }
}

/// <summary>مدارک الزامی طرح (طرح-مدرک) — مرحله آپلود ویزارد</summary>
public class PlanRequiredDocument : BaseEntity
{
    public Guid PlanId { get; set; }
    public string DocumentType { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public bool IsMandatory { get; set; } = true;
    public int DisplayOrder { get; set; }
    public string? Description { get; set; }

    public virtual FacilityPlan? Plan { get; set; }
}
