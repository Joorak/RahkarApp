namespace Rahkar.UI.Services;

/// <summary>
/// تعریف یک استعلام در پارامتر ورودی کامپوننت اعتبارسنجی اشخاص.
/// </summary>
public sealed class InquiryDefinitionItem
{
    /// <summary>کد یکتا (مثلاً IDENTITY، SHAHKAR)</summary>
    public string Code { get; set; } = "";

    /// <summary>عنوان نمایشی</summary>
    public string Title { get; set; } = "";

    /// <summary>منبع / سازمان</summary>
    public string Source { get; set; } = "";

    /// <summary>هزینه به ریال — فقط برای استعلام‌های غیرمعتبر/انجام‌نشده در جمع پرداخت لحاظ می‌شود</summary>
    public long CostRial { get; set; }

    /// <summary>وضعیت فعلی نسبت به سابقه مشتری</summary>
    public InquiryValidity Validity { get; set; } = InquiryValidity.NotDone;

    /// <summary>نتیجه خلاصه قبلی (در صورت وجود)</summary>
    public string? PreviousResult { get; set; }

    /// <summary>تاریخ انجام قبلی</summary>
    public DateTime? CompletedAt { get; set; }

    /// <summary>
    /// نوع فراخوانی نمونه:
    /// NationalIdCheck | Agify | Genderize | Nationalize | HttpBin | Placeholder
    /// </summary>
    public string ApiKind { get; set; } = "HttpBin";

    public string ValidityFa => Validity switch
    {
        InquiryValidity.Valid => "معتبر",
        InquiryValidity.Expired => "منقضی",
        InquiryValidity.Failed => "ناموفق",
        _ => "انجام‌نشده"
    };

    /// <summary>آیا برای این استعلام باید هزینه پرداخت / اجرای مجدد شود؟</summary>
    public bool NeedsAction => Validity is InquiryValidity.NotDone or InquiryValidity.Expired or InquiryValidity.Failed;
}

/// <summary>نتیجه اجرای یک استعلام در حلقه</summary>
public sealed class InquiryRunResult
{
    public string Code { get; set; } = "";
    public string Title { get; set; } = "";
    public string Status { get; set; } = "صف";
    public int Percent { get; set; }
    public string Result { get; set; } = "—";
    public bool Success { get; set; }
}

/// <summary>خروجی نهایی کامپوننت اعتبارسنجی</summary>
public sealed class PersonCreditCheckResult
{
    public string NationalId { get; set; } = "";
    public string BirthDate { get; set; } = "";
    public string Mobile { get; set; } = "";
    public bool PaymentSkipped { get; set; }
    public bool PaymentSucceeded { get; set; }
    public string? PaymentTrackingCode { get; set; }
    public long AmountPaidRial { get; set; }
    public List<InquiryRunResult> Runs { get; set; } = new();
    public bool AllSucceeded => Runs.Count > 0 && Runs.All(r => r.Success);
}
