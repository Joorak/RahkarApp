using Rahkar.Domain.Common;
using Rahkar.Domain.Enums;

namespace Rahkar.Domain.Entities;

/// <summary>
/// نتیجه استعلام برای یک فرد.
/// نتایج معتبر (بر اساس ValidityMinutes تعریف استعلام) قابل استفاده مجدد در درخواست‌های بعدی هستند.
/// </summary>
public class PersonInquiry : BaseEntity
{
    public Guid PersonId { get; set; }
    public Guid InquiryDefinitionId { get; set; }
    public Guid? RequestId { get; set; }
    /// <summary>بسته اعتبارسنجی که در چارچوب آن اجرا شده (اختیاری)</summary>
    public Guid? InquiryPackageId { get; set; }

    public PersonRole RoleInContext { get; set; }
    public DateTime InquiryDate { get; set; } = DateTime.UtcNow;
    public DateTime? ExpiresAt { get; set; }
    public string ResultJson { get; set; } = "{}";
    /// <summary>خروجی نرمال‌شده برای قواعد: {"OverdueCount":2,"grade":"B+"}</summary>
    public string NormalizedJson { get; set; } = "{}";
    public string? DisplayText { get; set; }
    public bool IsSuccessful { get; set; }
    public string? ErrorMessage { get; set; }
    public bool IsPaid { get; set; }

    /// <summary>
    /// انطباق با قواعد بسته در زمان ارزیابی درخواست.
    /// NotRun=سفید، InRange=سبز، OutOfRange=قرمز، NoResult=زرد
    /// </summary>
    public InquiryComplianceStatus ComplianceStatus { get; set; } = InquiryComplianceStatus.NotRun;

    /// <summary>آیا مشتری موافقت کرده از نتیجه قبلی معتبر استفاده شود</summary>
    public bool ReusedFromCache { get; set; }

    public virtual Person? Person { get; set; }
    public virtual InquiryDefinition? InquiryDefinition { get; set; }
    public virtual FacilityRequest? Request { get; set; }
    public virtual InquiryPackage? InquiryPackage { get; set; }
}
