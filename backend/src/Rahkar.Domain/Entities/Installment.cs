using Rahkar.Domain.Common;

namespace Rahkar.Domain.Entities;

/// <summary>قسط قرارداد / درخواست تسهیلات</summary>
public class Installment : BaseEntity
{
    public Guid RequestId { get; set; }
    public int InstallmentNumber { get; set; }
    public DateOnly DueDate { get; set; }
    public decimal PrincipalAmount { get; set; }
    public decimal InterestAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal PenaltyAmount { get; set; }
    public InstallmentStatus Status { get; set; } = InstallmentStatus.Pending;
    public DateTime? PaidAt { get; set; }
    public string? PaymentTrackingCode { get; set; }

    public virtual FacilityRequest? Request { get; set; }
    public virtual ICollection<PaymentTransaction> Payments { get; set; } = new List<PaymentTransaction>();
}

public enum InstallmentStatus
{
    Pending = 0,
    Due = 1,
    Paid = 2,
    Overdue = 3,
    Partial = 4
}

/// <summary>درگاه پرداخت</summary>
public class PaymentGateway : BaseEntity
{
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? LogoUrl { get; set; }
    public bool IsActive { get; set; } = true;
    public int DisplayOrder { get; set; }
    public string? MerchantId { get; set; }
    public string? TerminalId { get; set; }
}

/// <summary>
/// پرداخت برای (هدف پرداخت)
/// </summary>
public enum PaymentPurpose
{
    Prepayment = 0,   // پیش‌پرداخت
    Installment = 1,  // قسط
    Penalty = 2,      // جریمه
    Settlement = 3,   // تسویه
    InquiryFee = 4,   // هزینه استعلام
    RemainingCart = 5,// مانده سبد خرید
    Other = 99
}

/// <summary>نوع / روش پرداخت</summary>
public enum PaymentMethodType
{
    Receipt = 0,        // فیش
    Cheque = 1,         // چک
    Pos = 2,            // پوز
    OnlineGateway = 3,  // درگاه اینترنتی
    Cash = 4,           // نقد
    BankTransfer = 5    // حواله بانکی
}

/// <summary>وضعیت چک (فقط وقتی نوع پرداخت چک است)</summary>
public enum ChequeStatus
{
    AtCashDesk = 0, // نزد صندوق
    AtBank = 1,     // نزد بانک
    Collected = 2,  // وصول
    Bounced = 3,    // برگشت
    Returned = 4,   // عودت
    Legal = 5       // حقوقی
}

/// <summary>
/// تراکنش / رکورد پرداخت مشتری (قبل و بعد از قرارداد).
/// با پرداخت از نوع قسط، با جدول اقساط از نظر مبلغ/تاریخ منطبق و در صورت دیرکرد جریمه محاسبه می‌شود.
/// </summary>
public class PaymentTransaction : BaseEntity
{
    public Guid? PersonId { get; set; }
    public Guid? RequestId { get; set; }
    public Guid? InstallmentId { get; set; }
    public Guid? GatewayId { get; set; }

    public decimal Amount { get; set; }
    /// <summary>Pending | Success | Failed | Cancelled</summary>
    public string Status { get; set; } = "Pending";
    public string? TrackingCode { get; set; }
    public string? GatewayRefId { get; set; }
    public string? Description { get; set; }
    public DateTime? PaidAt { get; set; }

    public PaymentPurpose Purpose { get; set; } = PaymentPurpose.Other;
    public PaymentMethodType MethodType { get; set; } = PaymentMethodType.OnlineGateway;

    /// <summary>وضعیت چک — فقط برای MethodType=Cheque معنادار است</summary>
    public ChequeStatus? ChequeStatus { get; set; }
    public string? ChequeNumber { get; set; }
    public DateOnly? ChequeDueDate { get; set; }
    public string? ChequeBankName { get; set; }

    /// <summary>تعداد روز تأخیر محاسبه‌شده هنگام تخصیص به قسط</summary>
    public int? DaysLate { get; set; }
    /// <summary>مبلغ جریمه محاسبه‌شده در این پرداخت</summary>
    public decimal PenaltyCalculated { get; set; }

    public virtual Person? Person { get; set; }
    public virtual FacilityRequest? Request { get; set; }
    public virtual Installment? Installment { get; set; }
    public virtual PaymentGateway? Gateway { get; set; }
}
