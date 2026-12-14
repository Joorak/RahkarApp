using Rahkar.Domain.Entities;
using Rahkar.Domain.Enums;

namespace Rahkar.Application.Services;

public sealed class CollateralValidationResult
{
    public bool IsValid { get; set; }
    public List<string> Errors { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
    public List<object> GroupSummary { get; set; } = new();
}

/// <summary>
/// اعتبارسنجی تضامین ثبت‌شده درخواست در برابر الزامات طرح
/// (گروه/وزن، ضریب اصل+فرع، پکیج ضامن، صیاد برای چک).
/// </summary>
public static class CollateralValidationService
{
    public static CollateralValidationResult Validate(
        FacilityPlan plan,
        IReadOnlyList<PlanRequiredCollateral> required,
        IReadOnlyList<PlanGroupRequirement> groupReqs,
        IReadOnlyList<RequestCollateral> submitted,
        decimal facilityPrincipalAndInterest)
    {
        var result = new CollateralValidationResult { IsValid = true };
        var complete = submitted.Where(c =>
            c.Status is "Verified" or "Submitted" or "ثبت‌شده" or "تکمیل").ToList();

        if (required.Count == 0)
        {
            result.Warnings.Add("طرح فاقد تضامین تعریف‌شده است.");
            return result;
        }

        var groups = required.GroupBy(r => r.GroupCode ?? "A").ToList();
        foreach (var g in groups)
        {
            var code = g.Key;
            var reqItems = g.ToList();
            var altGroups = reqItems.Where(x => !string.IsNullOrEmpty(x.AlternativeGroupCode))
                .GroupBy(x => x.AlternativeGroupCode!).ToList();

            foreach (var alt in altGroups)
            {
                var anyOk = alt.Any(req => IsRequirementMet(req, complete, facilityPrincipalAndInterest, result));
                if (!anyOk)
                {
                    result.IsValid = false;
                    result.Errors.Add($"گروه جایگزین «{alt.Key}»: هیچ‌یک از گزینه‌های ({string.Join(" / ", alt.Select(a => a.Title))}) تکمیل نشده است.");
                }
            }

            foreach (var req in reqItems.Where(x => string.IsNullOrEmpty(x.AlternativeGroupCode)))
            {
                if (!IsRequirementMet(req, complete, facilityPrincipalAndInterest, result))
                {
                    result.IsValid = false;
                    result.Errors.Add($"تضمین الزامی «{req.Title}» ({req.CollateralType}) تکمیل یا معتبر نیست.");
                }
            }

            var groupReq = groupReqs.FirstOrDefault(r => r.Kind == "Collateral" && r.GroupCode == code);
            if (groupReq is not null)
            {
                var count = complete.Count(c => (c.GroupCode ?? "A") == code);
                if (count < groupReq.MinCount)
                {
                    result.IsValid = false;
                    result.Errors.Add($"گروه {code}: حداقل {groupReq.MinCount} قلم لازم است؛ {count} قلم ثبت شده.");
                }
            }

            result.GroupSummary.Add(new
            {
                groupCode = code,
                requiredCount = reqItems.Sum(x => x.MinCount),
                submittedCount = complete.Count(c => (c.GroupCode ?? "A") == code)
            });
        }

        if (plan.CollateralGroupMode == RequirementGroupMode.TotalWeight &&
            plan.CollateralMinTotalWeight is int minW)
        {
            var weight = complete.Sum(c => c.Weight > 0 ? c.Weight : 1);
            if (weight < minW)
            {
                result.IsValid = false;
                result.Errors.Add($"جمع وزن تضامین ({weight}) کمتر از حداقل طرح ({minW}) است.");
            }
        }

        foreach (var ch in complete.Where(c => IsCheque(c.CollateralType)))
        {
            if (string.IsNullOrWhiteSpace(ch.SayyadId))
            {
                result.IsValid = false;
                result.Errors.Add($"چک «{ch.Title}»: شناسه صیاد ثبت نشده است.");
            }
            else if (ch.SayyadStatus is "Bounced" or "Rejected")
            {
                result.IsValid = false;
                result.Errors.Add($"چک «{ch.Title}»: در صیاد برگشتی/رد شده است.");
            }
            else if (ch.SayyadStatus is not ("Accepted" or "Registered" or "Inquired"))
            {
                result.IsValid = false;
                result.Errors.Add($"چک «{ch.Title}»: استعلام صیاد انجام نشده یا نامعتبر است.");
            }
        }

        foreach (var req in required.Where(r => IsGuarantor(r.CollateralType) && r.RequiredInquiryPackageId is not null))
        {
            var gens = complete.Where(c => MatchType(req.CollateralType, c.CollateralType)).ToList();
            var passed = gens.Count(c => c.GuarantorPackagePassed);
            if (passed < req.MinCount)
            {
                result.IsValid = false;
                result.Errors.Add($"ضامن: حداقل {req.MinCount} نفر باید پکیج اعتبارسنجی را پاس کنند (فعلی: {passed}).");
            }
        }

        return result;
    }

    private static bool IsRequirementMet(
        PlanRequiredCollateral req,
        List<RequestCollateral> complete,
        decimal facilityTotal,
        CollateralValidationResult result)
    {
        var matches = complete.Where(c => MatchType(req.CollateralType, c.CollateralType)).ToList();
        if (matches.Count < req.MinCount) return false;

        if (req.MultiplierOfFacility is decimal mult && mult > 0 && facilityTotal > 0)
        {
            var need = facilityTotal * mult;
            var value = matches.Sum(m => (decimal)(m.EstimatedValue ?? m.ChequeAmountRial ?? 0));
            if (value < need)
            {
                result.Warnings.Add($"«{req.Title}»: ارزش ثبت‌شده ({value:N0}) کمتر از {mult}× تسهیلات ({need:N0}) است.");
                return false;
            }
        }

        if (IsCheque(req.CollateralType))
        {
            if (matches.Any(m => string.IsNullOrWhiteSpace(m.SayyadId) ||
                                 m.SayyadStatus is "Rejected" or "Bounced"))
                return false;
            if (matches.Any(m => m.SayyadStatus is not ("Accepted" or "Registered" or "Inquired")))
                return false;
        }

        if (IsGuarantor(req.CollateralType) && req.RequiredInquiryPackageId is not null)
        {
            if (matches.Count(m => m.GuarantorPackagePassed) < req.MinCount)
                return false;
        }

        return true;
    }

    private static bool MatchType(string required, string actual) =>
        actual.Contains(required, StringComparison.OrdinalIgnoreCase) ||
        required.Contains(actual, StringComparison.OrdinalIgnoreCase);

    private static bool IsCheque(string t) =>
        t.Contains("چک", StringComparison.OrdinalIgnoreCase) ||
        t.Contains("Cheque", StringComparison.OrdinalIgnoreCase) ||
        t.Contains("صیاد", StringComparison.OrdinalIgnoreCase);

    private static bool IsGuarantor(string t) =>
        t.Contains("ضامن", StringComparison.OrdinalIgnoreCase) ||
        t.Contains("Guarantor", StringComparison.OrdinalIgnoreCase);
}
