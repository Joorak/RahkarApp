using Rahkar.Domain.Common;
using Rahkar.Domain.Enums;

namespace Rahkar.Domain.Entities;

/// <summary>
/// کاتالوگ خروجی‌های قابل استفاده یک استعلام.
/// ادمین هنگام تعریف قاعده از این کلیدها انتخاب می‌کند.
/// </summary>
public class InquiryOutputDefinition : BaseEntity
{
    public Guid InquiryDefinitionId { get; set; }
    /// <summary>کلید منطقی مثلاً OverdueCount</summary>
    public string OutputKey { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public EligibilityValueType ValueType { get; set; } = EligibilityValueType.Number;
    /// <summary>
    /// مسیر استخراج از Raw JSON (نقطه‌ای یا ساده).
    /// مثال: summary.score | facilities | facilities.amount
    /// </summary>
    public string? JsonPath { get; set; }
    /// <summary>اگر مسیر به آرایه برسد، قبل از مقایسه تجمیع شود</summary>
    public EligibilityAggregation DefaultAggregation { get; set; } = EligibilityAggregation.None;
    /// <summary>فیلتر روی عناصر آرایه مثلاً status=Overdue</summary>
    public string? ArrayFilter { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;

    public virtual InquiryDefinition? InquiryDefinition { get; set; }
}

/// <summary>
/// قاعده احراز صلاحیت طرح نسبت به خروجی استعلام.
/// پشتیبانی از عدد، متن، بولین، رتبه، آبجکت و لیست آبجکت.
/// </summary>
public class PlanEligibilityRule : BaseEntity
{
    public Guid PlanId { get; set; }

    /// <summary>کد استعلام (یا InquiryDefinitionId)</summary>
    public Guid? InquiryDefinitionId { get; set; }
    public string InquiryCode { get; set; } = string.Empty;

    /// <summary>کلید منطقی خروجی (متناظر InquiryOutputDefinition.OutputKey)</summary>
    public string OutputKey { get; set; } = string.Empty;

    /// <summary>مسیر صریح JSON اگر بخواهیم از کاتالوگ جداگانه override کنیم</summary>
    public string? JsonPathOverride { get; set; }

    public EligibilityValueType ValueType { get; set; } = EligibilityValueType.Number;
    public EligibilityOperator Operator { get; set; } = EligibilityOperator.LessOrEqual;
    public EligibilityAggregation Aggregation { get; set; } = EligibilityAggregation.None;

    /// <summary>فیلتر آرایه: status=Overdue</summary>
    public string? ArrayFilter { get; set; }
    /// <summary>برای Sum/Min/Max روی کدام فیلد عنصر آرایه</summary>
    public string? ArrayValueField { get; set; }

    /// <summary>مقدار مورد انتظار (رشته؛ برای عدد/بولین parse می‌شود)</summary>
    public string ExpectedValue { get; set; } = string.Empty;
    /// <summary>برای Between: کران بالا</summary>
    public string? ExpectedValueTo { get; set; }
    /// <summary>برای In/NotIn: مقادیر CSV یا JSON array</summary>
    public string? ExpectedValuesCsv { get; set; }

    /// <summary>اگر true باشد نبودن نتیجه استعلام = رد قطعی</summary>
    public bool FailIfMissing { get; set; } = true;
    /// <summary>اگر true باشد نتیجه منقضی = رد</summary>
    public bool FailIfExpired { get; set; } = true;

    public bool IsMandatory { get; set; } = true;
    public int DisplayOrder { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;

    public virtual FacilityPlan? Plan { get; set; }
    public virtual InquiryDefinition? InquiryDefinition { get; set; }
}
