namespace Rahkar.UI.Services;

public sealed record InquiryInfo(string Title, string Source, long Cost, string? Note = null);

public sealed class InquiryRun
{
    public string Title { get; set; } = "";
    public string Source { get; set; } = "";
    public string Status { get; set; } = "Queued";
    public int Percent { get; set; }
    public string Result { get; set; } = "—";
}

public sealed class CollateralRow
{
    public string Type { get; set; } = "";
    public string Title { get; set; } = "";
    public string Status { get; set; } = "";
    public string Result { get; set; } = "";
    public bool IsComplete { get; set; }
    // وثیقه ملکی
    public string? PostalCode { get; set; }
    public string? Address { get; set; }
    public bool AddressVerified { get; set; }
    public bool DeedVerified { get; set; }
    // چک / صیاد
    public string? ChequeFileName { get; set; }
    public string? SayyadId { get; set; }
    public string? SayyadStatus { get; set; }
}


public sealed class PlanDocumentRequirement
{
    public string DocumentType { get; set; } = "";
    public string Title { get; set; } = "";
    public bool IsMandatory { get; set; } = true;
    public bool Uploaded { get; set; }
    public string? FileName { get; set; }
}

public static class WizardDefaults
{
    /// <summary>
    /// مراحل ویزارد (معماری ساده‌شده):
    /// ۱ انتخاب طرح (گروه کالا مشخص) · ۲ اعتبارسنجی بسته طرح · ۳ تضامین · ۴ مدارک
    /// </summary>
    public static readonly string[] StepTitles =
    {
        "انتخاب طرح", "اعتبارسنجی", "تضامین", "مدارک"
    };

    public static List<InquiryInfo> InquiryCatalog { get; } =
    [
        new("هویت ثبت احوال", "ثبت احوال", 0, "تطبیق کد ملی"),
        new("شاهکار", "اپراتور", 0, "مالکیت خط"),
        new("تسهیلات و تعهدات", "بانک مرکزی", 15_000, "مانده تسهیلات"),
        new("چک برگشتی", "صیاد", 10_000, "وضعیت چک"),
        new("رتبه اعتباری", "اعتبارسنجی ایرانیان", 25_000, "امتیاز")
    ];

    public static List<CollateralRow> DefaultCollaterals() =>
    [
        new() { Type = "ضامن", Result = "در انتظار ثبت" },
        new() { Type = "ضامن", Result = "در انتظار ثبت" },
        new() { Type = "وثیقه ملکی", Result = "در انتظار ثبت" },
        new() { Type = "چک صیادی", Result = "در انتظار ثبت" }
    ];

    public static List<PlanDto> DemoPlans() =>
    [
        new(Guid.NewGuid(), "P1", "ایران خودرو - نقدی اعتباری", "بدون ضامن با چک صیادی", 26, true, false, null, 60, 12, 36, "چک صیادی", null),
        new(Guid.NewGuid(), "P2", "خودرو کارکرده - ایران‌خودرو", "تا سقف ۵ میلیارد", 23, true, false, 5_000_000_000, 50, 12, 36, "۲ ضامن معتبر", null),
        new(Guid.NewGuid(), "P3", "خودرو صفر - تا ۱۰ میلیارد ریال", "نرخ و بازپرداخت توافقی", null, true, true, 10_000_000_000, null, 6, 48, "وثیقه ملکی / چک", null),
        new(Guid.NewGuid(), "P4", "ایران خودرو - خودروهای فرسوده", "نیاز به تاییدیه اسقاط", 18, true, false, null, 70, 12, 36, "۱ ضامن رسمی", null),
        new(Guid.NewGuid(), "H1", "لوازم خانگی اقساطی", "ویژه گروه لوازم خانگی", 22, true, false, null, 80, 6, 24, "۱ ضامن", null),
        new(Guid.NewGuid(), "D1", "دیجیتال اعتباری", "ویژه کالای دیجیتال", 24, true, false, null, 70, 6, 18, "چک صیادی", null)
    ];

    /// <summary>فیلتر طرح بر اساس کد گروه کالای سبد</summary>
    public static List<PlanDto> DemoPlansForCategories(IEnumerable<string> categoryCodes)
    {
        var set = categoryCodes.Select(c => c.ToUpperInvariant()).ToHashSet();
        var all = DemoPlans();
        if (set.Count == 0) return all;
        bool isCar = set.Any(c => c.StartsWith("CAR"));
        bool isHome = set.Contains("HOME");
        bool isDigital = set.Contains("DIGITAL");
        return all.Where(p =>
        {
            var t = (p.Title ?? "") + (p.Description ?? "") + (p.Code ?? "");
            if (isCar && (t.Contains("خودرو") || t.Contains("ایران خودرو") || p.Code!.StartsWith("P"))) return true;
            if (isHome && t.Contains("خانگی")) return true;
            if (isDigital && t.Contains("دیجیتال")) return true;
            return false;
        }).ToList();
    }

    public static List<PlanDocumentRequirement> DocumentsForPlan(string? planTitle)
    {
        // معادل PlanRequiredDocument
        var list = new List<PlanDocumentRequirement>
        {
            new() { DocumentType = "NationalCard", Title = "تصویر کارت ملی", IsMandatory = true },
            new() { DocumentType = "IdBook", Title = "شناسنامه (صفحه اول)", IsMandatory = true },
        };
        if (planTitle?.Contains("ملک") == true || planTitle?.Contains("وثیقه") == true)
            list.Add(new() { DocumentType = "Deed", Title = "سند ملک", IsMandatory = true });
        if (planTitle?.Contains("چک") == true)
            list.Add(new() { DocumentType = "Cheque", Title = "تصویر چک صیادی", IsMandatory = true });
        list.Add(new() { DocumentType = "Other", Title = "سایر مدارک", IsMandatory = false });
        return list;
    }
}

