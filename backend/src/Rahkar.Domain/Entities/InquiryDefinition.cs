using Rahkar.Domain.Common;

namespace Rahkar.Domain.Entities;

/// <summary>
/// تعریف استعلامات (APIهای درون و برون سازمانی)
/// </summary>
public class InquiryDefinition : BaseEntity
{
    public string Code { get; set; } = string.Empty;          // شناسه یکتا
    public string Title { get; set; } = string.Empty;         // عنوان
    public string? ApiUrl { get; set; }                       // آدرس API
    public string ResultType { get; set; } = "Json";          // نوع نتیجه: Number, Boolean, Json, Object
    public int ValidityMinutes { get; set; } = 1440;          // مدت اعتبار نتیجه به دقیقه
    public string? RequiredParameters { get; set; }           // پارامترهای مورد نیاز (JSON)
    public string? AuthTokenConfig { get; set; }              // تنظیمات توکن احراز هویت
    public bool IsActive { get; set; } = true;
    public bool IsInternal { get; set; } = false;             // درون سازمانی یا third-party
    public decimal? Cost { get; set; }                        // هزینه استعلام
    public string? OwnerOrganization { get; set; }            // سازمان مالک API
}
