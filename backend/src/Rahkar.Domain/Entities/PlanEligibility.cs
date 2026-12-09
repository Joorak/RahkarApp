using Rahkar.Domain.Common;
using Rahkar.Domain.Enums;

namespace Rahkar.Domain.Entities;

/// <summary>
/// کاتالوگ خروجی‌های قابل استفاده یک استعلام.
/// ادمین هنگام تعریف قاعده بسته از این کلیدها انتخاب می‌کند.
/// </summary>
public class InquiryOutputDefinition : BaseEntity
{
    public Guid InquiryDefinitionId { get; set; }
    /// <summary>کلید منطقی مثلاً OverdueCount</summary>
    public string OutputKey { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public EligibilityValueType ValueType { get; set; } = EligibilityValueType.Number;
    /// <summary>مسیر استخراج از Raw JSON</summary>
    public string? JsonPath { get; set; }
    public EligibilityAggregation DefaultAggregation { get; set; } = EligibilityAggregation.None;
    public string? ArrayFilter { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;

    public virtual InquiryDefinition? InquiryDefinition { get; set; }
}

// PlanEligibilityRule حذف شد — قواعد در InquiryPackageRule (بسته اعتبارسنجی) تعریف می‌شوند.
// PlanInquiryRequirement حذف شد — آیتم‌های بسته در InquiryPackageItem تعریف می‌شوند.
