using Rahkar.Domain.Common;

namespace Rahkar.Domain.Entities;

/// <summary>
/// پیام اطلاع‌رسانی داشبورد مشتری (وضعیت درخواست، سررسید قسط، …)
/// </summary>
public class CustomerMessage : BaseEntity
{
    public Guid PersonId { get; set; }
    public Guid? RequestId { get; set; }
    public Guid? InstallmentId { get; set; }

    /// <summary>RequestStatus | InstallmentDue | System | Contract</summary>
    public string MessageType { get; set; } = "System";
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTime? ReadAt { get; set; }
    public string? ActionUrl { get; set; }

    public virtual Person? Person { get; set; }
    public virtual FacilityRequest? Request { get; set; }
}
