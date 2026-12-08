using Rahkar.Domain.Common;
using Rahkar.Domain.Enums;

namespace Rahkar.Domain.Entities;

/// <summary>
/// مدارک آپلود شده فرد
/// </summary>
public class PersonDocument : BaseEntity
{
    public Guid PersonId { get; set; }
    public Guid? RequestId { get; set; }
    public PersonRole RoleInContext { get; set; }
    public string DocumentType { get; set; } = string.Empty;  // کارت ملی، شناسنامه، جواز کسب، سند ملک و ...
    public string FileName { get; set; } = string.Empty;
    public string FileUrl { get; set; } = string.Empty;
    public string? ContentType { get; set; }
    public long FileSize { get; set; }
    public string Status { get; set; } = "Pending";           // Pending, Approved, Rejected

    public virtual Person? Person { get; set; }
    public virtual FacilityRequest? Request { get; set; }
}
