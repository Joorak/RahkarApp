namespace Rahkar.Domain.Enums;

public enum RequestStatus
{
    Draft = 0,                 // پیش نویس
    Submitted = 1,             // ثبت شده
    CreditChecking = 2,        // در حال اعتبارسنجی
    PendingGuarantor = 3,      // در انتظار ضامن
    PendingDocuments = 4,      // در انتظار مدارک
    UnderReview = 5,           // در حال بررسی
    Approved = 6,              // تایید شده
    Rejected = 7,              // رد شده
    Cancelled = 8,             // لغو شده
    Contracted = 9,            // قرارداد منعقد شده
    Active = 10,               // فعال (در حال بازپرداخت)
    Settled = 11,              // تسویه شده
    Overdue = 12,              // معوق
    /// <summary>مهلت بررسی انسانی بدون تأیید/رد کارشناس منقضی شد</summary>
    HumanReviewExpired = 13
}

