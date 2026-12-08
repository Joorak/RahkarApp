using Rahkar.Domain.Common;
using Rahkar.Domain.Enums;

namespace Rahkar.Domain.Entities;

/// <summary>
/// نتیجه استعلام برای یک فرد
/// </summary>
public class PersonInquiry : BaseEntity
{
    public Guid PersonId { get; set; }
    public Guid InquiryDefinitionId { get; set; }
    public Guid? RequestId { get; set; }                      // اختیاری - می‌تواند به درخواست محدود نباشد
    public PersonRole RoleInContext { get; set; }             // نقش فرد در این استعلام (مشتری/ضامن/...)
    public DateTime InquiryDate { get; set; } = DateTime.UtcNow;
    public DateTime? ExpiresAt { get; set; }
    public string ResultJson { get; set; } = "{}";            // پاسخ خام API
    /// <summary>خروجی نرمال‌شده برای قواعد: {"OverdueCount":2,"Score":"B+"}</summary>
    public string NormalizedJson { get; set; } = "{}";
    /// <summary>متن قابل نمایش به کاربر</summary>
    public string? DisplayText { get; set; }
    public bool IsSuccessful { get; set; }
    public string? ErrorMessage { get; set; }
    public bool IsPaid { get; set; } = false;                 // آیا هزینه پرداخت شده

    // Navigation
    public virtual Person? Person { get; set; }
    public virtual InquiryDefinition? InquiryDefinition { get; set; }
    public virtual FacilityRequest? Request { get; set; }
}
