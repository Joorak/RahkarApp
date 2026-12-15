namespace Rahkar.UI.Services;

/// <summary>
/// تعریف کامل طرح برای فیلتر ویزارد و تعیین مراحل بعد (تضامین / مدارک).
/// </summary>
public sealed class PlanDefinition
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Code { get; set; } = "";
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public decimal? InterestRate { get; set; }
    public bool IsNegotiableRate { get; set; }
    public decimal? MaxAmount { get; set; }
    public decimal? MaxPercentageOfInvoice { get; set; }
    public int? MinInstallments { get; set; }
    public int? MaxInstallments { get; set; }
    public string? PaymentMethod { get; set; }

    /// <summary>روز بررسی انسانی؛ 0 = پرداخت فوری باقیمانده</summary>
    public int HumanReviewDays { get; set; } = 3;

    /// <summary>کدهای گروه کالای مجاز مثلاً CAR-USED, CAR-DOM</summary>
    public List<string> AllowedCategoryCodes { get; set; } = new();

    // شرایط احراز از استعلام
    public string? MinCreditScore { get; set; }
    public int? MaxOverdueFacilityCount { get; set; }
    public long? MaxOverdueAmountRial { get; set; }
    public bool RequireNoOpenLeasingCase { get; set; }
    public bool RequireNoBouncedCheque { get; set; }

    public List<PlanCollateralRule> Collaterals { get; set; } = new();
    public List<PlanDocumentRequirement> Documents { get; set; } = new();
    /// <summary>قواعد احراز بر اساس خروجی استعلام (عدد/متن/آبجکت/لیست)</summary>
    public List<EligRule> EligibilityRules { get; set; } = new();
    public List<PlanGroupRequirementView> GroupRequirements { get; set; } = new();
    public Guid? InquiryPackageId { get; set; }
    public string DocumentGroupMode { get; set; } = "PerGroupMinCount";
    public int? DocumentMinTotalWeight { get; set; }
    public string CollateralGroupMode { get; set; } = "PerGroupMinCount";
    public int? CollateralMinTotalWeight { get; set; }

    public static PlanDefinition FromApi(PlanDto p)
    {
        var def = new PlanDefinition
        {
            Id = p.Id,
            Code = p.Code ?? "",
            Title = p.CustomerDisplayTitle ?? p.Title ?? "",
            Description = p.Description,
            InterestRate = p.InterestRate,
            IsNegotiableRate = p.IsNegotiableRate,
            MaxAmount = p.MaxAmount,
            MaxPercentageOfInvoice = p.MaxPercentageOfInvoice,
            MinInstallments = p.MinInstallments,
            MaxInstallments = p.MaxInstallments,
            PaymentMethod = p.PaymentMethod,
            HumanReviewDays = p.HumanReviewDays,
            InquiryPackageId = p.InquiryPackageId,
            DocumentGroupMode = p.DocumentGroupMode ?? "PerGroupMinCount",
            DocumentMinTotalWeight = p.DocumentMinTotalWeight,
            CollateralGroupMode = p.CollateralGroupMode ?? "PerGroupMinCount",
            CollateralMinTotalWeight = p.CollateralMinTotalWeight,
            AllowedCategoryCodes = string.IsNullOrWhiteSpace(p.AllowedCategoryCodes)
                ? new List<string>()
                : p.AllowedCategoryCodes.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList()
        };
        foreach (var c in p.Collaterals ?? new())
        {
            def.Collaterals.Add(new PlanCollateralRule
            {
                CollateralType = c.CollateralType ?? c.Title ?? "",
                Title = c.Title,
                MinCount = c.MinCount,
                MaxCount = c.MaxCount,
                IsMandatory = c.IsMandatory,
                GroupCode = c.GroupCode ?? "A",
                Weight = c.Weight,
                MultiplierOfFacility = c.MultiplierOfFacility,
                AlternativeGroupCode = c.AlternativeGroupCode,
                MinAmountRial = c.MinAmountRial,
                Conditions = c.Conditions
            });
        }
        foreach (var d in p.Documents ?? new())
        {
            def.Documents.Add(new PlanDocumentRequirement
            {
                DocumentType = d.DocumentType ?? d.Title ?? "",
                Title = d.Title ?? d.DocumentType ?? "",
                IsMandatory = d.IsMandatory,
                GroupCode = d.GroupCode ?? "A",
                Weight = d.Weight,
                HelpText = d.Description
            });
        }
        foreach (var g in p.GroupRequirements ?? new())
        {
            def.GroupRequirements.Add(new PlanGroupRequirementView
            {
                Kind = g.Kind ?? "Document",
                GroupCode = g.GroupCode ?? "A",
                MinCount = g.MinCount,
                Description = g.Description
            });
        }
        return def;
    }

    public PlanDto ToDto() => new()
    {
        Id = Id, Code = Code, Title = Title, Description = Description,
        InterestRate = InterestRate, IsActive = true, IsNegotiableRate = IsNegotiableRate,
        MaxAmount = MaxAmount, MaxPercentageOfInvoice = MaxPercentageOfInvoice,
        MinInstallments = MinInstallments, MaxInstallments = MaxInstallments,
        PaymentMethod = PaymentMethod
    };
}

public sealed class PlanCollateralRule
{
    public string CollateralType { get; set; } = "";
    public string? Title { get; set; }
    public int MinCount { get; set; } = 1;
    public int? MaxCount { get; set; }
    public bool IsMandatory { get; set; } = true;
    public string? Conditions { get; set; }
    public long? MinAmountRial { get; set; }
    public long? MaxAmountRial { get; set; }
    public string GroupCode { get; set; } = "A";
    public int Weight { get; set; } = 1;
    public decimal? MultiplierOfFacility { get; set; }
    public string? AlternativeGroupCode { get; set; }
}

public sealed class PlanGroupRequirementView
{
    public string Kind { get; set; } = "Document";
    public string GroupCode { get; set; } = "A";
    public int MinCount { get; set; } = 1;
    public string? Description { get; set; }
}

/// <summary>خلاصه نتایج استعلام برای فیلتر طرح</summary>
public sealed class CreditSnapshot
{
    /// <summary>رتبه اعتباری مثلاً A, B+, C</summary>
    public string? CreditScore { get; set; }
    /// <summary>تعداد تسهیلات معوق</summary>
    public int OverdueFacilityCount { get; set; }
    /// <summary>مبلغ معوق ریال</summary>
    public long OverdueAmountRial { get; set; }
    public bool HasOpenLeasingCase { get; set; }
    public bool HasBouncedCheque { get; set; }
    public bool InquiriesCompleted { get; set; }
}

/// <summary>
/// کاتالوگ طرح‌ها + موتور فیلتر بر اساس سبد و نتایج استعلام.
/// </summary>
public class PlanCatalog
{
    private readonly List<PlanDefinition> _all;

    public PlanCatalog() => _all = BuildDemo();

    public IReadOnlyList<PlanDefinition> All => _all;

    public PlanDefinition? Get(Guid id) => _all.FirstOrDefault(p => p.Id == id);

    /// <summary>
    /// طرح‌هایی که با گروه کالای سبد و نتایج استعلام سازگارند.
    /// </summary>
    public List<PlanDefinition> Filter(IEnumerable<string> categoryCodes, CreditSnapshot? credit)
    {
        var cats = categoryCodes
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c.Trim().ToUpperInvariant())
            .ToHashSet();

        return _all.Where(p => MatchesCategory(p, cats) && MatchesCredit(p, credit)).ToList();
    }

    /// <summary>فیلتر همراه با دلایل رد برای نمایش جدول عدم انطباق</summary>
    public (List<PlanDefinition> Accepted, List<PlanRejectInfo> Rejected) FilterWithReasons(
        IEnumerable<string> categoryCodes, CreditSnapshot? credit, long? cartTotalRial = null)
    {
        var cats = categoryCodes
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c.Trim().ToUpperInvariant())
            .ToHashSet();
        var accepted = new List<PlanDefinition>();
        var rejected = new List<PlanRejectInfo>();
        foreach (var p in _all)
        {
            var reasons = new List<string>();
            if (!MatchesCategory(p, cats))
            {
                var need = p.AllowedCategoryCodes.Count == 0 ? "عمومی" : string.Join("، ", p.AllowedCategoryCodes);
                reasons.Add($"گروه کالا: مجاز [{need}] — انتخاب شما: [{string.Join("، ", cats)}]");
            }
            if (p.MaxAmount is decimal maxA && cartTotalRial is long cart && cart > (long)maxA)
                reasons.Add($"سقف مبلغ طرح {maxA:N0} ریال کمتر از جمع سبد {cart:N0} ریال است");
            if (p.MaxPercentageOfInvoice is decimal maxPct && cartTotalRial is long)
            {
                // informational only
            }
            // credit
            if (credit is not null && credit.InquiriesCompleted)
            {
                if (p.EligibilityRules.Count > 0)
                {
                    var bags = SnapshotToBags(credit);
                    var (ok, details) = PlanEligibilityEngine.Evaluate(p.EligibilityRules, bags);
                    if (!ok)
                        reasons.AddRange(details.Where(d => !d.Passed).Select(d => d.Message ?? "رد قاعده استعلام"));
                }
                else
                {
                    if (p.RequireNoBouncedCheque && credit.HasBouncedCheque)
                        reasons.Add("وجود چک برگشتی در حالی که طرح فاقد چک برگشتی می‌خواهد");
                    if (p.RequireNoOpenLeasingCase && credit.HasOpenLeasingCase)
                        reasons.Add("پرونده باز لیزینگ موجود است");
                    if (p.MaxOverdueFacilityCount is int maxCnt && credit.OverdueFacilityCount > maxCnt)
                        reasons.Add($"تعداد معوق {credit.OverdueFacilityCount} بیشتر از سقف {maxCnt}");
                    if (p.MaxOverdueAmountRial is long maxAmt && credit.OverdueAmountRial > maxAmt)
                        reasons.Add($"مبلغ معوق {credit.OverdueAmountRial:N0} بیشتر از سقف {maxAmt:N0}");
                    if (!string.IsNullOrWhiteSpace(p.MinCreditScore) &&
                        !string.IsNullOrWhiteSpace(credit.CreditScore) &&
                        CreditRank(credit.CreditScore) < CreditRank(p.MinCreditScore!))
                        reasons.Add($"رتبه اعتباری {credit.CreditScore} کمتر از حداقل {p.MinCreditScore}");
                }
            }
            if (reasons.Count == 0) accepted.Add(p);
            else rejected.Add(new PlanRejectInfo
            {
                PlanTitle = p.Title,
                PlanCode = p.Code,
                RulesSummary = BuildRulesSummary(p),
                RejectReasons = string.Join("؛ ", reasons)
            });
        }
        return (accepted, rejected);
    }

    private static string BuildRulesSummary(PlanDefinition p)
    {
        var parts = new List<string>();
        if (p.AllowedCategoryCodes.Count > 0)
            parts.Add("گروه: " + string.Join("/", p.AllowedCategoryCodes));
        else
            parts.Add("گروه: همه");
        if (!string.IsNullOrEmpty(p.MinCreditScore)) parts.Add("رتبه ≥ " + p.MinCreditScore);
        if (p.MaxOverdueFacilityCount is int c) parts.Add($"معوق ≤ {c}");
        if (p.MaxOverdueAmountRial is long a) parts.Add($"مبلغ معوق ≤ {a:N0}");
        if (p.RequireNoBouncedCheque) parts.Add("بدون چک برگشتی");
        if (p.RequireNoOpenLeasingCase) parts.Add("بدون پرونده باز");
        return string.Join(" · ", parts);
    }

    private static bool MatchesCategory(PlanDefinition p, HashSet<string> cats)
    {
        if (p.AllowedCategoryCodes.Count == 0) return true; // عمومی
        if (cats.Count == 0) return true;
        return p.AllowedCategoryCodes.Any(a => cats.Contains(a.ToUpperInvariant()));
    }

    private static bool MatchesCredit(PlanDefinition p, CreditSnapshot? c)
    {
        // قواعد ساختاریافته (PlanEligibilityRule) اگر تعریف شده باشند اولویت دارند
        if (p.EligibilityRules.Count > 0 && c is not null && c.InquiriesCompleted)
        {
            var bags = SnapshotToBags(c);
            var (ok, _) = PlanEligibilityEngine.Evaluate(p.EligibilityRules, bags);
            return ok;
        }

        if (c is null || !c.InquiriesCompleted) return true;

        if (p.RequireNoBouncedCheque && c.HasBouncedCheque) return false;
        if (p.RequireNoOpenLeasingCase && c.HasOpenLeasingCase) return false;
        if (p.MaxOverdueFacilityCount is int maxCnt && c.OverdueFacilityCount > maxCnt) return false;
        if (p.MaxOverdueAmountRial is long maxAmt && c.OverdueAmountRial > maxAmt) return false;
        if (!string.IsNullOrWhiteSpace(p.MinCreditScore) &&
            !string.IsNullOrWhiteSpace(c.CreditScore) &&
            CreditRank(c.CreditScore) < CreditRank(p.MinCreditScore))
            return false;
        return true;
    }

    /// <summary>تبدیل CreditSnapshot به کیسه‌های JSON برای موتور قواعد</summary>
    private static List<InquiryResultBag> SnapshotToBags(CreditSnapshot c)
    {
        var bags = new List<InquiryResultBag>();
        // استعلام تسهیلات بانک مرکزی — آبجکت + آرایه نمونه
        var cbiRaw = System.Text.Json.JsonSerializer.Serialize(new
        {
            facilities = Enumerable.Range(0, Math.Max(0, c.OverdueFacilityCount)).Select(i => new
            {
                status = "Overdue",
                amount = c.OverdueFacilityCount > 0 ? c.OverdueAmountRial / c.OverdueFacilityCount : 0
            }).Concat(new[] { new { status = "Current", amount = 50_000_000L } }),
            summary = new { overdueCount = c.OverdueFacilityCount, overdueAmountRial = c.OverdueAmountRial }
        });
        var cbiNorm = System.Text.Json.JsonSerializer.Serialize(new
        {
            OverdueCount = c.OverdueFacilityCount,
            OverdueAmountRial = c.OverdueAmountRial
        });
        bags.Add(new InquiryResultBag
        {
            InquiryCode = "CBI_FACILITIES",
            NormalizedJson = cbiNorm,
            RawJson = cbiRaw
        });

        bags.Add(new InquiryResultBag
        {
            InquiryCode = "CREDIT_SCORE",
            NormalizedJson = System.Text.Json.JsonSerializer.Serialize(new { Score = c.CreditScore ?? "C" }),
            RawJson = System.Text.Json.JsonSerializer.Serialize(new { score = c.CreditScore ?? "C", source = "demo" })
        });

        bags.Add(new InquiryResultBag
        {
            InquiryCode = "BOUNCED_CHEQUE",
            NormalizedJson = System.Text.Json.JsonSerializer.Serialize(new { HasBounced = c.HasBouncedCheque }),
            RawJson = System.Text.Json.JsonSerializer.Serialize(new { hasBouncedCheque = c.HasBouncedCheque })
        });

        bags.Add(new InquiryResultBag
        {
            InquiryCode = "LEASING_CASE",
            NormalizedJson = System.Text.Json.JsonSerializer.Serialize(new { HasOpenCase = c.HasOpenLeasingCase }),
            RawJson = System.Text.Json.JsonSerializer.Serialize(new { openCase = c.HasOpenLeasingCase })
        });

        return bags;
    }

    /// <summary>رتبه عددی برای مقایسه (بالاتر = بهتر)</summary>
    private static int CreditRank(string score)
    {
        var s = score.Trim().ToUpperInvariant().Replace(" ", "");
        return s switch
        {
            "A++" => 12, "A+" => 11, "A" => 10, "A-" => 9,
            "B+" => 8, "B" => 7, "B-" => 6,
            "C+" => 5, "C" => 4, "C-" => 3,
            "D" => 1, _ => 0
        };
    }

    /// <summary>ساخت ردیف‌های تضامین از قوانین طرح</summary>
    public static List<CollateralRow> BuildCollateralRows(PlanDefinition plan)
    {
        var rows = new List<CollateralRow>();
        foreach (var rule in plan.Collaterals.OrderBy(c => c.CollateralType))
        {
            var count = Math.Max(1, rule.MinCount);
            for (var i = 0; i < count; i++)
            {
                rows.Add(new CollateralRow
                {
                    Type = rule.CollateralType,
                    Title = "",
                    Status = "ثبت‌نشده",
                    Result = rule.Conditions ?? "در انتظار ثبت",
                    IsComplete = false
                });
            }
        }
        if (rows.Count == 0)
            rows = new List<CollateralRow>();
        return rows;
    }

    private static List<PlanDefinition> BuildDemo()
    {
        // طرح A — خودرو دست‌دوم با شرایط سخت استعلام (مثال کاربر)
        var planA = new PlanDefinition
        {
            Code = "PLAN-A-USED",
            HumanReviewDays = 5,
            Title = "خودرو کارکرده - شرایط استاندارد",
            Description = "ویژه خودرو دست‌دوم؛ حداکثر ۳ معوق بانکی، حداکثر ۳۰ میلیون تومان معوق، بدون پرونده باز لیزینگ، حداقل رتبه B+",
            InterestRate = 23,
            MaxAmount = 5_000_000_000,
            MaxPercentageOfInvoice = 50,
            MinInstallments = 12,
            MaxInstallments = 36,
            PaymentMethod = "۲ ضامن معتبر + چک",
            AllowedCategoryCodes = { "CAR-USED", "CAR-DOM", "CAR-WORK" },
            MinCreditScore = "B+",
            MaxOverdueFacilityCount = 3,
            MaxOverdueAmountRial = 300_000_000, // ۳۰ میلیون تومان = ۳۰۰ میلیون ریال
            RequireNoOpenLeasingCase = true,
            RequireNoBouncedCheque = true,
            Collaterals =
            {
                new() { CollateralType = "ضامن", MinCount = 2, Conditions = "ضامن با رتبه حداقل B" },
                new() { CollateralType = "چک صیادی", MinCount = 1, MinAmountRial = 50_000_000, Conditions = "چک صیادی به نام شرکت" }
            },
            Documents =
            {
                new() { DocumentType = "NationalCard", Title = "کارت ملی متقاضی", IsMandatory = true },
                new() { DocumentType = "IdBook", Title = "شناسنامه", IsMandatory = true },
                new() { DocumentType = "GuarantorId", Title = "مدارک هویتی ضامنین", IsMandatory = true },
                new() { DocumentType = "Cheque", Title = "تصویر چک صیادی", IsMandatory = true }
            },
            EligibilityRules =
            {
                // تعداد معوق از آرایه facilities با فیلتر status=Overdue
                new EligRule
                {
                    InquiryCode = "CBI_FACILITIES", OutputKey = "OverdueCount",
                    JsonPath = "facilities", ArrayFilter = "status=Overdue",
                    Aggregation = EligAggregation.Count, ValueType = EligValueType.Number,
                    Operator = EligOperator.LessOrEqual, ExpectedValue = "3",
                    Description = "حداکثر ۳ معوق بانک مرکزی"
                },
                // جمع مبلغ معوق از آرایه
                new EligRule
                {
                    InquiryCode = "CBI_FACILITIES", OutputKey = "OverdueAmountRial",
                    JsonPath = "facilities", ArrayFilter = "status=Overdue",
                    ArrayValueField = "amount", Aggregation = EligAggregation.Sum,
                    ValueType = EligValueType.Number,
                    Operator = EligOperator.LessOrEqual, ExpectedValue = "300000000",
                    Description = "حداکثر ۳۰ میلیون تومان معوق"
                },
                // رتبه از آبجکت
                new EligRule
                {
                    InquiryCode = "CREDIT_SCORE", OutputKey = "Score",
                    JsonPath = "score", ValueType = EligValueType.CreditGrade,
                    Operator = EligOperator.GreaterOrEqual, ExpectedValue = "B+",
                    Description = "حداقل رتبه B+"
                },
                new EligRule
                {
                    InquiryCode = "LEASING_CASE", OutputKey = "HasOpenCase",
                    ValueType = EligValueType.Boolean, Operator = EligOperator.IsFalse,
                    Description = "بدون پرونده باز لیزینگ"
                },
                new EligRule
                {
                    InquiryCode = "BOUNCED_CHEQUE", OutputKey = "HasBounced",
                    ValueType = EligValueType.Boolean, Operator = EligOperator.IsFalse,
                    Description = "بدون چک برگشتی"
                }
            }
        };

        var planZero = new PlanDefinition
        {
            Code = "PLAN-ZERO",
            Title = "خودرو صفر - ایران‌خودرو",
            Description = "ویژه خودرو صفر؛ رتبه حداقل B؛ بدون چک برگشتی",
            InterestRate = 26,
            MaxAmount = 10_000_000_000,
            MinInstallments = 12,
            MaxInstallments = 48,
            PaymentMethod = "چک صیادی / وثیقه",
            AllowedCategoryCodes = { "CAR-DOM", "CAR-NEW" },
            MinCreditScore = "B",
            MaxOverdueFacilityCount = 1,
            MaxOverdueAmountRial = 100_000_000,
            RequireNoBouncedCheque = true,
            RequireNoOpenLeasingCase = false,
            Collaterals =
            {
                new() { CollateralType = "چک صیادی", MinCount = 1, Conditions = "بدون ضامن با چک صیادی" }
            },
            Documents =
            {
                new() { DocumentType = "NationalCard", Title = "کارت ملی", IsMandatory = true },
                new() { DocumentType = "IdBook", Title = "شناسنامه", IsMandatory = true },
                new() { DocumentType = "Cheque", Title = "تصویر چک", IsMandatory = true }
            }
        };

        var planPremium = new PlanDefinition
        {
            Code = "PLAN-PREMIUM",
            Title = "خودرو صفر پرمیوم - وثیقه ملکی",
            Description = "سقف بالا؛ نیازمند وثیقه ملکی و رتبه A",
            IsNegotiableRate = true,
            MaxAmount = 15_000_000_000,
            MinInstallments = 6,
            MaxInstallments = 48,
            PaymentMethod = "وثیقه ملکی + ۱ ضامن",
            AllowedCategoryCodes = { "CAR-DOM", "CAR-FOR", "CAR-NEW" },
            MinCreditScore = "A",
            MaxOverdueFacilityCount = 0,
            MaxOverdueAmountRial = 0,
            RequireNoOpenLeasingCase = true,
            RequireNoBouncedCheque = true,
            Collaterals =
            {
                new() { CollateralType = "وثیقه ملکی", MinCount = 1, Conditions = "سند شش‌دانگ" },
                new() { CollateralType = "ضامن", MinCount = 1, Conditions = "ضامن رسمی" }
            },
            Documents =
            {
                new() { DocumentType = "NationalCard", Title = "کارت ملی", IsMandatory = true },
                new() { DocumentType = "Deed", Title = "سند ملک", IsMandatory = true },
                new() { DocumentType = "IdBook", Title = "شناسنامه", IsMandatory = true }
            }
        };

        var planHome = new PlanDefinition
        {
            Code = "PLAN-HOME",
            Title = "لوازم خانگی اقساطی",
            Description = "ویژه گروه لوازم خانگی؛ رتبه حداقل C+",
            InterestRate = 22,
            MaxPercentageOfInvoice = 80,
            MinInstallments = 6,
            MaxInstallments = 24,
            PaymentMethod = "۱ ضامن",
            AllowedCategoryCodes = { "HOME" },
            MinCreditScore = "C+",
            MaxOverdueFacilityCount = 5,
            RequireNoBouncedCheque = false,
            Collaterals =
            {
                new() { CollateralType = "ضامن", MinCount = 1, Conditions = "یک ضامن" }
            },
            Documents =
            {
                new() { DocumentType = "NationalCard", Title = "کارت ملی", IsMandatory = true },
                new() { DocumentType = "IdBook", Title = "شناسنامه", IsMandatory = false }
            }
        };

        var planDigital = new PlanDefinition
        {
            Code = "PLAN-DIGITAL",
            Title = "دیجیتال اعتباری",
            Description = "ویژه کالای دیجیتال",
            InterestRate = 24,
            MaxPercentageOfInvoice = 70,
            MinInstallments = 6,
            MaxInstallments = 18,
            PaymentMethod = "چک صیادی",
            AllowedCategoryCodes = { "DIGITAL" },
            MinCreditScore = "B-",
            MaxOverdueFacilityCount = 2,
            RequireNoBouncedCheque = true,
            Collaterals =
            {
                new() { CollateralType = "چک صیادی", MinCount = 1, MinAmountRial = 20_000_000 }
            },
            Documents =
            {
                new() { DocumentType = "NationalCard", Title = "کارت ملی", IsMandatory = true },
                new() { DocumentType = "Cheque", Title = "تصویر چک", IsMandatory = true }
            }
        };

        var planGold = new PlanDefinition
        {
            Code = "PLAN-GOLD",
            Title = "طلا و جواهر اقساطی",
            Description = "ویژه گروه طلا و جواهر",
            InterestRate = 20,
            MaxPercentageOfInvoice = 60,
            MinInstallments = 6,
            MaxInstallments = 24,
            PaymentMethod = "چک / سفته",
            AllowedCategoryCodes = { "GOLD" },
            MinCreditScore = "B",
            MaxOverdueFacilityCount = 2,
            Collaterals = { new() { CollateralType = "چک صیادی", MinCount = 1 } },
            Documents =
            {
                new() { DocumentType = "NationalCard", Title = "کارت ملی", IsMandatory = true },
                new() { DocumentType = "Cheque", Title = "تصویر چک", IsMandatory = true }
            }
        };
        var planWork = new PlanDefinition
        {
            Code = "PLAN-WORK",
            Title = "خودرو کار و تجاری",
            Description = "ویژه کامیون و خودرو کار",
            InterestRate = 24,
            MaxAmount = 20_000_000_000,
            MinInstallments = 12,
            MaxInstallments = 48,
            PaymentMethod = "وثیقه + ضامن",
            AllowedCategoryCodes = { "CAR-WORK" },
            MinCreditScore = "B",
            MaxOverdueFacilityCount = 2,
            Collaterals =
            {
                new() { CollateralType = "ضامن", MinCount = 1 },
                new() { CollateralType = "وثیقه ملکی", MinCount = 1 }
            },
            Documents =
            {
                new() { DocumentType = "NationalCard", Title = "کارت ملی", IsMandatory = true },
                new() { DocumentType = "Deed", Title = "سند / مدارک خودرو", IsMandatory = true }
            }
        };
        var planGeneral = new PlanDefinition
        {
            Code = "PLAN-GENERAL-MULTI",
            HumanReviewDays = 0,
            Title = "طرح عمومی چندگروهی",
            Description = "برای سبدهای ترکیبی / بدون محدودیت گروه کالا — پوشش تا ۶۰٪",
            InterestRate = 28,
            MaxPercentageOfInvoice = 60,
            MaxAmount = 5_000_000_000,
            MinInstallments = 6,
            MaxInstallments = 36,
            PaymentMethod = "چک صیادی",
            // AllowedCategoryCodes خالی = همه گروه‌ها
            MinCreditScore = "C",
            MaxOverdueFacilityCount = 5,
            MaxOverdueAmountRial = 500_000_000,
            Collaterals = { new() { CollateralType = "چک صیادی", MinCount = 1, IsMandatory = true } },
            Documents =
            {
                new() { DocumentType = "NationalCard", Title = "کارت ملی", IsMandatory = true },
                new() { DocumentType = "Cheque", Title = "تصویر چک", IsMandatory = true }
            }
        };
        var planCarStrict = new PlanDefinition
        {
            Code = "PLAN-CAR-STRICT",
            HumanReviewDays = 7,
            Title = "خودرو سواری — شرایط سخت",
            Description = "نیاز به رتبه A++، حداقل ۱۰ تسهیلات جاری، قسط جاری زیر ۲۰۰ میلیون ریال؛ وثیقه ملکی یا ضمانتنامه بانکی",
            InterestRate = 18,
            MaxPercentageOfInvoice = 70,
            MaxAmount = 15_000_000_000,
            MinInstallments = 12,
            MaxInstallments = 60,
            PaymentMethod = "وثیقه ملکی / ضمانتنامه بانکی",
            AllowedCategoryCodes = { "CAR-DOM", "CAR-FOR", "CAR-NEW" },
            MinCreditScore = "A++",
            MaxOverdueFacilityCount = 0,
            MaxOverdueAmountRial = 0,
            RequireNoBouncedCheque = true,
            RequireNoOpenLeasingCase = true,
            Collaterals =
            {
                new() { CollateralType = "وثیقه ملکی", MinCount = 1, MinAmountRial = 5_000_000_000, IsMandatory = true },
                new() { CollateralType = "ضمانتنامه بانکی", MinCount = 1, MinAmountRial = 2_000_000_000, IsMandatory = false }
            },
            Documents =
            {
                new() { DocumentType = "NationalCard", Title = "کارت ملی", IsMandatory = true },
                new() { DocumentType = "Deed", Title = "سند ملک", IsMandatory = true },
                new() { DocumentType = "BankGuarantee", Title = "ضمانتنامه بانکی", IsMandatory = false }
            }
        };
        var planHomeDigitalSoft = new PlanDefinition
        {
            Code = "PLAN-HOME-DIGITAL-75",
            HumanReviewDays = 0,
            Title = "لوازم خانگی و دیجیتال — پوشش ۷۵٪",
            Description = "سبد زیر ۳ میلیارد ریال؛ رتبه حداقل B؛ معوق حداکثر ۱۰۰ میلیون ریال؛ بازپرداخت تا ۲۴ ماه",
            InterestRate = 24,
            MaxPercentageOfInvoice = 75,
            MaxAmount = 3_000_000_000,
            MinInstallments = 6,
            MaxInstallments = 24,
            PaymentMethod = "چک صیادی یا ۱ ضامن",
            AllowedCategoryCodes = { "HOME", "DIGITAL" },
            MinCreditScore = "B",
            MaxOverdueFacilityCount = 2,
            MaxOverdueAmountRial = 100_000_000,
            Collaterals =
            {
                new() { CollateralType = "چک صیادی", MinCount = 1, IsMandatory = true },
                new() { CollateralType = "ضامن", MinCount = 1, IsMandatory = false }
            },
            Documents =
            {
                new() { DocumentType = "NationalCard", Title = "کارت ملی", IsMandatory = true },
                new() { DocumentType = "Cheque", Title = "تصویر چک", IsMandatory = true }
            }
        };
        var planOffice = new PlanDefinition
        {
            Code = "PLAN-OFFICE",
            Title = "تجهیزات اداری اقساطی",
            Description = "ویژه میز، صندلی و تجهیزات دفتر",
            InterestRate = 25,
            MaxPercentageOfInvoice = 80,
            MaxAmount = 2_000_000_000,
            MinInstallments = 6,
            MaxInstallments = 24,
            AllowedCategoryCodes = { "OFFICE" },
            MinCreditScore = "C",
            MaxOverdueFacilityCount = 3,
            Collaterals = { new() { CollateralType = "چک صیادی", MinCount = 1 } },
            Documents =
            {
                new() { DocumentType = "NationalCard", Title = "کارت ملی", IsMandatory = true },
                new() { DocumentType = "Cheque", Title = "تصویر چک", IsMandatory = true }
            }
        };
        var planEasy = new PlanDefinition
        {
            Code = "PLAN-EASY-START",
            Title = "شروع آسان (رتبه C به بالا)",
            Description = "شرایط ملایم برای مشتریان تازه‌وارد — پوشش تا ۵۰٪",
            InterestRate = 30,
            MaxPercentageOfInvoice = 50,
            MaxAmount = 1_500_000_000,
            MinInstallments = 3,
            MaxInstallments = 18,
            MinCreditScore = "C",
            MaxOverdueFacilityCount = 4,
            MaxOverdueAmountRial = 200_000_000,
            Collaterals = { new() { CollateralType = "سفته", MinCount = 1 } },
            Documents =
            {
                new() { DocumentType = "NationalCard", Title = "کارت ملی", IsMandatory = true },
                new() { DocumentType = "PromissoryNote", Title = "سفته", IsMandatory = true }
            }
        };
        return new List<PlanDefinition>
        {
            planGeneral, planCarStrict, planHomeDigitalSoft, planOffice, planEasy,
            planA, planZero, planPremium, planHome, planDigital, planGold, planWork
        };
    }
}


/// <summary>طرح ردشده در فیلتر با دلیل</summary>
public sealed class PlanRejectInfo
{
    public string PlanTitle { get; set; } = "";
    public string PlanCode { get; set; } = "";
    public string RulesSummary { get; set; } = "";
    public string RejectReasons { get; set; } = "";
}
