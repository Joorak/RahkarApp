namespace Rahkar.UI.Services;

public enum InquiryValidity
{
    NotDone = 0,
    Valid = 1,
    Expired = 2,
    Failed = 3
}

public sealed class CreditInquiryStatus
{
    public string Code { get; set; } = "";
    public string Title { get; set; } = "";
    public string Source { get; set; } = "";
    public InquiryValidity Validity { get; set; } = InquiryValidity.NotDone;
    public DateTime? CompletedAt { get; set; }
    public string? ResultSummary { get; set; }

    public string ValidityFa => Validity switch
    {
        InquiryValidity.Valid => "معتبر",
        InquiryValidity.Expired => "منقضی",
        InquiryValidity.Failed => "ناموفق",
        _ => "انجام‌نشده"
    };
}

/// <summary>
/// سوابق اعتبارسنجی کاربر در کلاینت (پس از اجرای موفق استعلامات ذخیره می‌شود).
/// در محیط واقعی از API خوانده می‌شود.
/// </summary>
public class CreditHistoryService
{
    private readonly List<CreditInquiryStatus> _items =
    [
        new() { Code = "IDENTITY", Title = "هویت ثبت احوال", Source = "ثبت احوال" },
        new() { Code = "SHAHKAR", Title = "شاهکار", Source = "اپراتور" },
        new() { Code = "FACILITIES", Title = "تسهیلات و تعهدات", Source = "بانک مرکزی" },
        new() { Code = "CHEQUE", Title = "چک برگشتی", Source = "صیاد" },
        new() { Code = "CREDIT", Title = "رتبه اعتباری", Source = "اعتبارسنجی ایرانیان" },
    ];

    public IReadOnlyList<CreditInquiryStatus> Items => _items;

    public bool AllValid => _items.All(x => x.Validity == InquiryValidity.Valid);

    public bool HasAnyHistory => _items.Any(x => x.Validity != InquiryValidity.NotDone);

    public void MarkAllValid()
    {
        foreach (var x in _items)
        {
            x.Validity = InquiryValidity.Valid;
            x.CompletedAt = DateTime.UtcNow;
            x.ResultSummary = "تأیید شده";
        }
    }

    public void MarkCompleted(IEnumerable<string> codesSucceeded)
    {
        var set = codesSucceeded.ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var x in _items)
        {
            if (set.Contains(x.Code) || set.Contains(x.Title))
            {
                x.Validity = InquiryValidity.Valid;
                x.CompletedAt = DateTime.UtcNow;
                x.ResultSummary = "تأیید شده";
            }
        }
    }

    /// <summary>برای دمو: اگر موبایل به 9 ختم شود همه معتبر؛ اگر 5 بعضی منقضی؛ در غیر این صورت خالی.</summary>
    public void ApplyDemoProfile(string? mobile)
    {
        if (string.IsNullOrEmpty(mobile) || mobile.Length < 2) return;
        var last = mobile[^1];
        if (last == '9')
        {
            MarkAllValid();
            return;
        }
        if (last is '5' or '7')
        {
            _items[0].Validity = InquiryValidity.Valid;
            _items[0].CompletedAt = DateTime.UtcNow.AddDays(-2);
            _items[0].ResultSummary = "تأیید";
            _items[1].Validity = InquiryValidity.Valid;
            _items[1].CompletedAt = DateTime.UtcNow.AddDays(-2);
            _items[2].Validity = InquiryValidity.Expired;
            _items[2].CompletedAt = DateTime.UtcNow.AddDays(-40);
            _items[2].ResultSummary = "منقضی شده";
            _items[3].Validity = InquiryValidity.NotDone;
            _items[4].Validity = InquiryValidity.NotDone;
        }
    }
}
