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
    public string GroupCode { get; set; } = "A";
    public int Weight { get; set; } = 1;
    public string? HelpText { get; set; }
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
        new() { Id = Guid.NewGuid(), Code = "P1", Title = "ایران خودرو - نقدی اعتباری", Description = "بدون ضامن با چک صیادی", InterestRate = 26, IsActive = true, MinInstallments = 12, MaxInstallments = 36, PaymentMethod = "چک صیادی" },
        new() { Id = Guid.NewGuid(), Code = "P2", Title = "خودرو کارکرده - ایران‌خودرو", Description = "تا سقف ۵ میلیارد", InterestRate = 23, IsActive = true, MaxAmount = 5_000_000_000, MaxPercentageOfInvoice = 50, MinInstallments = 12, MaxInstallments = 36, PaymentMethod = "۲ ضامن معتبر" },
        new() { Id = Guid.NewGuid(), Code = "P3", Title = "خودرو صفر - تا ۱۰ میلیارد ریال", Description = "نرخ و بازپرداخت توافقی", IsActive = true, IsNegotiableRate = true, MaxAmount = 10_000_000_000, MinInstallments = 6, MaxInstallments = 48, PaymentMethod = "وثیقه ملکی / چک" },
        new() { Id = Guid.NewGuid(), Code = "P4", Title = "ایران خودرو - خودروهای فرسوده", Description = "نیاز به تاییدیه اسقاط", InterestRate = 18, IsActive = true, MaxPercentageOfInvoice = 70, MinInstallments = 12, MaxInstallments = 36, PaymentMethod = "۱ ضامن رسمی" },
        new() { Id = Guid.NewGuid(), Code = "H1", Title = "لوازم خانگی اقساطی", Description = "ویژه گروه لوازم خانگی", InterestRate = 22, IsActive = true, MaxPercentageOfInvoice = 80, MinInstallments = 6, MaxInstallments = 24, PaymentMethod = "۱ ضامن" },
        new() { Id = Guid.NewGuid(), Code = "D1", Title = "دیجیتال اعتباری", Description = "ویژه کالای دیجیتال", InterestRate = 24, IsActive = true, MaxPercentageOfInvoice = 70, MinInstallments = 6, MaxInstallments = 18, PaymentMethod = "چک صیادی" }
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

