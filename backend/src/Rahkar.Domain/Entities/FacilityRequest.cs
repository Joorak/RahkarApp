using Rahkar.Domain.Common;
using Rahkar.Domain.Enums;

namespace Rahkar.Domain.Entities;

/// <summary>
/// درخواست تسهیلات
/// </summary>
public class FacilityRequest : BaseEntity
{
    public string RequestNumber { get; set; } = string.Empty;

    public Guid CustomerId { get; set; }
    public Guid? SelectedPlanId { get; set; }
    public Guid? ProductCategoryId { get; set; }

    public RequestStatus Status { get; set; } = RequestStatus.Draft;

    /// <summary>آخرین گام تکمیل‌شده ویزارد (برای ادامه): Plan / Inquiry / Collateral / Document / Submit</summary>
    public string? WizardStep { get; set; }

    public decimal? RequestedAmount { get; set; }
    public decimal? ApprovedAmount { get; set; }
    public int? InstallmentCount { get; set; }
    public decimal? InterestRate { get; set; }

    /// <summary>
    /// مبلغ کالا/فاکتور مبنا (ریال).
    /// اگر از سبد آمده قطعی است؛ اگر حدودی وارد شده تا تأیید کارشناس Approximate=true می‌ماند.
    /// </summary>
    public long? GoodsAmountRial { get; set; }
    /// <summary>مبلغ کالا هنوز حدودی است و منتظر ثبت/تأیید کارشناس</summary>
    public bool GoodsAmountIsApproximate { get; set; }

    public DateTime? SubmittedAt { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public DateTime? ContractedAt { get; set; }

    public DateTime? HumanReviewDeadlineAt { get; set; }
    public long? CartTotalRial { get; set; }
    public long? FacilityAmountRial { get; set; }
    public long? RemainingPayableRial { get; set; }

    /// <summary>آیا جدول اقساط بر اساس مبلغ حدودی ساخته شده</summary>
    public bool InstallmentsAreApproximate { get; set; }

    public string? Notes { get; set; }

    public virtual Person? Customer { get; set; }
    public virtual FacilityPlan? SelectedPlan { get; set; }
    public virtual ProductCategory? ProductCategory { get; set; }
    public virtual ICollection<RequestItem> Items { get; set; } = new List<RequestItem>();
    public virtual ICollection<RequestGuarantor> Guarantors { get; set; } = new List<RequestGuarantor>();
    public virtual ICollection<RequestCollateral> Collaterals { get; set; } = new List<RequestCollateral>();
    public virtual ICollection<RequestStatusLog> StatusLogs { get; set; } = new List<RequestStatusLog>();
    public virtual ICollection<PersonInquiry> Inquiries { get; set; } = new List<PersonInquiry>();
    public virtual ICollection<Installment> Installments { get; set; } = new List<Installment>();
}

public class RequestItem : BaseEntity
{
    public Guid RequestId { get; set; }
    public Guid? SupplierId { get; set; }
    public Guid? ProductId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; } = 1;
    public decimal TotalPrice => UnitPrice * Quantity;
    /// <summary>آیتم هنوز حدودی / منتظر تأیید کارشناس</summary>
    public bool IsApproximate { get; set; }

    public virtual FacilityRequest? Request { get; set; }
    public virtual Person? Supplier { get; set; }
}

public class RequestGuarantor : BaseEntity
{
    public Guid RequestId { get; set; }
    public Guid GuarantorId { get; set; }
    public string Status { get; set; } = "Pending";
    public string? Notes { get; set; }

    public virtual FacilityRequest? Request { get; set; }
    public virtual Person? Guarantor { get; set; }
}

public class RequestCollateral : BaseEntity
{
    public Guid RequestId { get; set; }
    public string CollateralType { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? GroupCode { get; set; }
    public int Weight { get; set; } = 1;
    public decimal? EstimatedValue { get; set; }
    public string? DetailsJson { get; set; }
    public string Status { get; set; } = "Pending"; // Pending | Submitted | Verified | Rejected

    /// <summary>شناسه یکتای صیاد (۱۶ رقمی)</summary>
    public string? SayyadId { get; set; }
    /// <summary>سریال چک</summary>
    public string? ChequeSerial { get; set; }
    public string? ChequeBankCode { get; set; }
    public DateOnly? ChequeDueDate { get; set; }
    public long? ChequeAmountRial { get; set; }
    /// <summary>Registered | Inquired | Accepted | Rejected | Transferred | Bounced</summary>
    public string? SayyadStatus { get; set; }
    public DateTime? SayyadInquiredAt { get; set; }
    public string? SayyadResponseJson { get; set; }
    /// <summary>برای ضامن: شناسه شخص ضامن</summary>
    public Guid? GuarantorPersonId { get; set; }
    /// <summary>آیا استعلام پکیج ضامن پاس شده</summary>
    public bool GuarantorPackagePassed { get; set; }

    public virtual FacilityRequest? Request { get; set; }
    public virtual Person? GuarantorPerson { get; set; }
}

public class RequestStatusLog : BaseEntity
{
    public Guid RequestId { get; set; }
    public RequestStatus FromStatus { get; set; }
    public RequestStatus ToStatus { get; set; }
    public string? Description { get; set; }
    public string? ChangedBy { get; set; }

    public virtual FacilityRequest? Request { get; set; }
}
