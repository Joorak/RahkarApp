using Rahkar.Domain.Common;
using Rahkar.Domain.Enums;

namespace Rahkar.Domain.Entities;

/// <summary>
/// بسته اعتبارسنجی — موجودیت مستقل قابل تعریف توسط راهبر.
/// هر طرح دقیقاً یک بسته را انتخاب می‌کند.
/// بسته شامل چند استعلام (آیتم) و چند قاعده روی خروجی‌هاست.
/// </summary>
public class InquiryPackage : BaseEntity
{
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public int DisplayOrder { get; set; }

    public virtual ICollection<InquiryPackageItem> Items { get; set; } = new List<InquiryPackageItem>();
    public virtual ICollection<InquiryPackageRule> Rules { get; set; } = new List<InquiryPackageRule>();
    public virtual ICollection<FacilityPlan> Plans { get; set; } = new List<FacilityPlan>();
}

/// <summary>یک استعلام داخل بسته (ترتیب اجرا و الزام)</summary>
public class InquiryPackageItem : BaseEntity
{
    public Guid PackageId { get; set; }
    public Guid InquiryDefinitionId { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsMandatory { get; set; } = true;
    public string? Notes { get; set; }

    public virtual InquiryPackage? Package { get; set; }
    public virtual InquiryDefinition? InquiryDefinition { get; set; }
}

/// <summary>
/// قاعده ارزیابی خروجی استعلام در سطح بسته (جایگزین PlanEligibilityRule).
/// </summary>
public class InquiryPackageRule : BaseEntity
{
    public Guid PackageId { get; set; }

    public Guid? InquiryDefinitionId { get; set; }
    public string InquiryCode { get; set; } = string.Empty;
    public string OutputKey { get; set; } = string.Empty;
    public string? JsonPathOverride { get; set; }

    public EligibilityValueType ValueType { get; set; } = EligibilityValueType.Number;
    public EligibilityOperator Operator { get; set; } = EligibilityOperator.LessOrEqual;
    public EligibilityAggregation Aggregation { get; set; } = EligibilityAggregation.None;

    public string? ArrayFilter { get; set; }
    public string? ArrayValueField { get; set; }

    public string ExpectedValue { get; set; } = string.Empty;
    public string? ExpectedValueTo { get; set; }
    public string? ExpectedValuesCsv { get; set; }

    public bool FailIfMissing { get; set; } = true;
    public bool FailIfExpired { get; set; } = true;
    public bool IsMandatory { get; set; } = true;
    public int DisplayOrder { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;

    public virtual InquiryPackage? Package { get; set; }
    public virtual InquiryDefinition? InquiryDefinition { get; set; }
}
