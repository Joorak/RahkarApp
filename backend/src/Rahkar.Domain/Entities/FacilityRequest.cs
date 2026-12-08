using Rahkar.Domain.Common;
using Rahkar.Domain.Enums;

namespace Rahkar.Domain.Entities;

/// <summary>
/// درخواست تسهیلات
/// </summary>
public class FacilityRequest : BaseEntity
{
    /// <summary>
    /// شماره درخواست (مثل 14031214-003)
    /// </summary>
    public string RequestNumber { get; set; } = string.Empty;

    public Guid CustomerId { get; set; }
    public Guid? SelectedPlanId { get; set; }
    public Guid? ProductCategoryId { get; set; }

    public RequestStatus Status { get; set; } = RequestStatus.Draft;

    public decimal? RequestedAmount { get; set; }             // مبلغ درخواستی (ریال)
    public decimal? ApprovedAmount { get; set; }
    public int? InstallmentCount { get; set; }
    public decimal? InterestRate { get; set; }

    public DateTime? SubmittedAt { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public DateTime? ContractedAt { get; set; }

    /// <summary>مهلت پایان بررسی انسانی (UTC)</summary>
    public DateTime? HumanReviewDeadlineAt { get; set; }
    /// <summary>جمع سبد خرید در زمان ثبت (ریال)</summary>
    public long? CartTotalRial { get; set; }
    /// <summary>مبلغ تسهیلات مصوب/درخواستی (ریال)</summary>
    public long? FacilityAmountRial { get; set; }
    /// <summary>باقیمانده قابل پرداخت توسط مشتری (ریال) = سبد − تسهیلات</summary>
    public long? RemainingPayableRial { get; set; }

    public string? Notes { get; set; }

    // Navigation
    public virtual Person? Customer { get; set; }
    public virtual FacilityPlan? SelectedPlan { get; set; }
    public virtual ProductCategory? ProductCategory { get; set; }
    public virtual ICollection<RequestItem> Items { get; set; } = new List<RequestItem>();
    public virtual ICollection<RequestGuarantor> Guarantors { get; set; } = new List<RequestGuarantor>();
    public virtual ICollection<RequestCollateral> Collaterals { get; set; } = new List<RequestCollateral>();
    public virtual ICollection<RequestStatusLog> StatusLogs { get; set; } = new List<RequestStatusLog>();
    public virtual ICollection<PersonInquiry> Inquiries { get; set; } = new List<PersonInquiry>();
}

/// <summary>
/// اقلام درخواست (کالاها)
/// </summary>
public class RequestItem : BaseEntity
{
    public Guid RequestId { get; set; }
    public Guid? SupplierId { get; set; }                     // تامین کننده
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal UnitPrice { get; set; }                    // ریال
    public int Quantity { get; set; } = 1;
    public decimal TotalPrice => UnitPrice * Quantity;

    public virtual FacilityRequest? Request { get; set; }
    public virtual Person? Supplier { get; set; }
}

/// <summary>
/// ضامن‌های درخواست
/// </summary>
public class RequestGuarantor : BaseEntity
{
    public Guid RequestId { get; set; }
    public Guid GuarantorId { get; set; }
    public string Status { get; set; } = "Pending";           // Pending, Approved, Rejected
    public string? Notes { get; set; }

    public virtual FacilityRequest? Request { get; set; }
    public virtual Person? Guarantor { get; set; }
}

/// <summary>
/// وثایق / تضامین درخواست
/// </summary>
public class RequestCollateral : BaseEntity
{
    public Guid RequestId { get; set; }
    public string CollateralType { get; set; } = string.Empty; // ملک، چک صیادی، سند رهنی و ...
    public string Title { get; set; } = string.Empty;
    public decimal? EstimatedValue { get; set; }
    public string? DetailsJson { get; set; }                  // جزئیات اضافی
    public string Status { get; set; } = "Pending";

    public virtual FacilityRequest? Request { get; set; }
}

/// <summary>
/// لاگ وضعیت درخواست
/// </summary>
public class RequestStatusLog : BaseEntity
{
    public Guid RequestId { get; set; }
    public RequestStatus FromStatus { get; set; }
    public RequestStatus ToStatus { get; set; }
    public string? Description { get; set; }
    public string? ChangedBy { get; set; }

    public virtual FacilityRequest? Request { get; set; }
}
