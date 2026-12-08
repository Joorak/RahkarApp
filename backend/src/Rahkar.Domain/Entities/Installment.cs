using Rahkar.Domain.Common;
using Rahkar.Domain.Enums;

namespace Rahkar.Domain.Entities;

/// <summary>
/// قسط قرارداد / درخواست تسهیلات
/// </summary>
public class Installment : BaseEntity
{
    public Guid RequestId { get; set; }
    public int InstallmentNumber { get; set; }
    public DateOnly DueDate { get; set; }
    public decimal PrincipalAmount { get; set; }   // سهم اصل
    public decimal InterestAmount { get; set; }    // سهم سود
    public decimal TotalAmount { get; set; }       // جمع قسط (PMT)
    public decimal PaidAmount { get; set; }
    public decimal PenaltyAmount { get; set; }
    public InstallmentStatus Status { get; set; } = InstallmentStatus.Pending;
    public DateTime? PaidAt { get; set; }
    public string? PaymentTrackingCode { get; set; }

    public virtual FacilityRequest? Request { get; set; }
}

public enum InstallmentStatus
{
    Pending = 0,    // معوق نشده / آینده
    Due = 1,        // سررسید شده
    Paid = 2,       // پرداخت شده
    Overdue = 3,    // معوق
    Partial = 4     // پرداخت ناقص
}

/// <summary>
/// درگاه پرداخت
/// </summary>
public class PaymentGateway : BaseEntity
{
    public string Code { get; set; } = string.Empty;   // Mellat, Parsian, Melli
    public string Title { get; set; } = string.Empty;
    public string? LogoUrl { get; set; }
    public bool IsActive { get; set; } = true;
    public int DisplayOrder { get; set; }
    public string? MerchantId { get; set; }
    public string? TerminalId { get; set; }
}

/// <summary>
/// تراکنش پرداخت
/// </summary>
public class PaymentTransaction : BaseEntity
{
    public Guid? RequestId { get; set; }
    public Guid? InstallmentId { get; set; }
    public Guid? GatewayId { get; set; }
    public decimal Amount { get; set; }
    public string Status { get; set; } = "Pending"; // Pending, Success, Failed, Cancelled
    public string? TrackingCode { get; set; }
    public string? GatewayRefId { get; set; }
    public string? Description { get; set; }
    public DateTime? PaidAt { get; set; }
}
