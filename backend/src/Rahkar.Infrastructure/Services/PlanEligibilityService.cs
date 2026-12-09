using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Rahkar.Application.Interfaces;
using Rahkar.Domain.Entities;
using Rahkar.Domain.Enums;
using Rahkar.Infrastructure.Persistence;

namespace Rahkar.Infrastructure.Services;

/// <summary>
/// ارزیابی قواعد احراز طرح روی نتایج استعلام شخص.
/// </summary>
public class PlanEligibilityService(
    ApplicationDbContext db,
    IInquiryValueExtractor extractor) : IPlanEligibilityService
{
    public async Task<PlanEligibilityEvaluation> EvaluatePlanAsync(
        Guid planId, Guid personId, CancellationToken ct = default)
    {
        var packageId = await db.FacilityPlans.AsNoTracking()
            .Where(p => p.Id == planId)
            .Select(p => p.InquiryPackageId)
            .FirstOrDefaultAsync(ct);

        var rules = packageId is null
            ? new List<InquiryPackageRule>()
            : await db.InquiryPackageRules.AsNoTracking()
                .Where(r => r.PackageId == packageId && r.IsActive && !r.IsDeleted)
                .OrderBy(r => r.DisplayOrder)
                .ToListAsync(ct);

        var eval = new PlanEligibilityEvaluation { PlanId = planId };
        if (rules.Count == 0)
        {
            eval.IsEligible = true;
            return eval;
        }

        // آخرین نتیجه موفق هر InquiryCode برای شخص
        var inquiryCodes = rules.Select(r => r.InquiryCode).Distinct().ToList();
        var defIds = await db.InquiryDefinitions.AsNoTracking()
            .Where(d => inquiryCodes.Contains(d.Code))
            .Select(d => new { d.Id, d.Code })
            .ToListAsync(ct);
        var codeToId = defIds.ToDictionary(x => x.Code, x => x.Id, StringComparer.OrdinalIgnoreCase);

        var results = await db.PersonInquiries.AsNoTracking()
            .Where(p => p.PersonId == personId && p.IsSuccessful && !p.IsDeleted)
            .OrderByDescending(p => p.InquiryDate)
            .ToListAsync(ct);

        // output definitions for path defaults
        var outputDefs = await db.InquiryOutputDefinitions.AsNoTracking()
            .Where(o => o.IsActive && !o.IsDeleted)
            .ToListAsync(ct);

        foreach (var rule in rules)
        {
            var rr = EvaluateOne(rule, results, codeToId, outputDefs);
            eval.Rules.Add(rr);
        }

        eval.IsEligible = eval.Rules.Where(r => !r.Skipped).All(r => r.Passed);
        return eval;
    }

    public async Task<List<Guid>> FilterEligiblePlanIdsAsync(
        IEnumerable<Guid> planIds, Guid personId, CancellationToken ct = default)
    {
        var list = new List<Guid>();
        foreach (var id in planIds.Distinct())
        {
            var e = await EvaluatePlanAsync(id, personId, ct);
            if (e.IsEligible) list.Add(id);
        }
        return list;
    }

    private EligibilityRuleResult EvaluateOne(
        InquiryPackageRule rule,
        List<PersonInquiry> results,
        Dictionary<string, Guid> codeToId,
        List<InquiryOutputDefinition> outputDefs)
    {
        var expectedSummary = BuildExpectedSummary(rule);
        var res = new EligibilityRuleResult
        {
            RuleId = rule.Id,
            InquiryCode = rule.InquiryCode,
            OutputKey = rule.OutputKey,
            ExpectedSummary = expectedSummary
        };

        PersonInquiry? hit = null;
        if (codeToId.TryGetValue(rule.InquiryCode, out var defId))
            hit = results.FirstOrDefault(r => r.InquiryDefinitionId == defId);
        hit ??= results.FirstOrDefault(r =>
            r.InquiryDefinition?.Code == rule.InquiryCode); // may be null without include

        if (hit is null)
        {
            if (rule.FailIfMissing && rule.IsMandatory)
            {
                res.Passed = false;
                res.Message = $"نتیجه استعلام «{rule.InquiryCode}» موجود نیست.";
            }
            else
            {
                res.Skipped = true;
                res.Passed = true;
                res.Message = "استعلام موجود نیست — رد نشد (غیراجباری).";
            }
            return res;
        }

        if (rule.FailIfExpired && hit.ExpiresAt is DateTime exp && exp < DateTime.UtcNow)
        {
            res.Passed = false;
            res.Message = $"نتیجه استعلام «{rule.InquiryCode}» منقضی شده است.";
            return res;
        }

        var outDef = outputDefs.FirstOrDefault(o =>
            o.InquiryDefinitionId == hit.InquiryDefinitionId &&
            string.Equals(o.OutputKey, rule.OutputKey, StringComparison.OrdinalIgnoreCase));

        var path = rule.JsonPathOverride ?? outDef?.JsonPath ?? rule.OutputKey;
        var agg = rule.Aggregation != EligibilityAggregation.None
            ? rule.Aggregation
            : (outDef?.DefaultAggregation ?? EligibilityAggregation.None);
        var filter = rule.ArrayFilter ?? outDef?.ArrayFilter;
        var valueField = rule.ArrayValueField;

        var (found, actual, display) = extractor.Extract(
            hit.NormalizedJson, hit.ResultJson,
            rule.OutputKey, path, agg, filter, valueField);

        res.ActualValue = display;

        if (!found || actual is null)
        {
            if (rule.Operator is EligibilityOperator.NotExists or EligibilityOperator.IsNullOrEmpty)
            {
                res.Passed = true;
                res.Message = "مقدار موجود نیست (مطابق قاعده).";
                return res;
            }
            if (rule.Operator == EligibilityOperator.Exists)
            {
                res.Passed = false;
                res.Message = $"خروجی «{rule.OutputKey}» یافت نشد.";
                return res;
            }
            if (rule.FailIfMissing)
            {
                res.Passed = false;
                res.Message = $"خروجی «{rule.OutputKey}» از استعلام «{rule.InquiryCode}» قابل استخراج نیست.";
                return res;
            }
            res.Skipped = true;
            res.Passed = true;
            res.Message = "خروجی یافت نشد — رد نشد.";
            return res;
        }

        if (rule.Operator == EligibilityOperator.Exists)
        {
            res.Passed = true;
            res.Message = "موجود است.";
            return res;
        }

        res.Passed = Compare(actual, rule);
        res.Message = res.Passed
            ? $"قبول: {display} {expectedSummary}"
            : $"رد: مقدار {display} شرط {expectedSummary} را ندارد" +
              (string.IsNullOrEmpty(rule.Description) ? "" : $" ({rule.Description})");
        return res;
    }

    private static string BuildExpectedSummary(InquiryPackageRule rule)
    {
        var op = rule.Operator switch
        {
            EligibilityOperator.Equal => "=",
            EligibilityOperator.NotEqual => "≠",
            EligibilityOperator.LessThan => "<",
            EligibilityOperator.LessOrEqual => "≤",
            EligibilityOperator.GreaterThan => ">",
            EligibilityOperator.GreaterOrEqual => "≥",
            EligibilityOperator.Between => "بین",
            EligibilityOperator.In => "در",
            EligibilityOperator.NotIn => "خارج از",
            EligibilityOperator.Contains => "شامل",
            EligibilityOperator.NotContains => "فاقد",
            EligibilityOperator.IsTrue => "= true",
            EligibilityOperator.IsFalse => "= false",
            EligibilityOperator.Exists => "موجود باشد",
            EligibilityOperator.NotExists => "موجود نباشد",
            EligibilityOperator.Any => "Any",
            EligibilityOperator.All => "All",
            _ => rule.Operator.ToString()
        };
        if (rule.Operator == EligibilityOperator.Between)
            return $"{op} {rule.ExpectedValue} و {rule.ExpectedValueTo}";
        if (rule.Operator is EligibilityOperator.In or EligibilityOperator.NotIn)
            return $"{op} [{rule.ExpectedValuesCsv}]";
        if (rule.Operator is EligibilityOperator.IsTrue or EligibilityOperator.IsFalse
            or EligibilityOperator.Exists or EligibilityOperator.NotExists)
            return op;
        return $"{op} {rule.ExpectedValue}";
    }

    private static bool Compare(object actual, InquiryPackageRule rule)
    {
        switch (rule.Operator)
        {
            case EligibilityOperator.IsTrue:
                return IsTruthy(actual);
            case EligibilityOperator.IsFalse:
                return !IsTruthy(actual);
            case EligibilityOperator.IsNullOrEmpty:
                return actual is string s ? string.IsNullOrWhiteSpace(s) : false;
            case EligibilityOperator.Contains:
                return (Convert.ToString(actual) ?? "").Contains(rule.ExpectedValue, StringComparison.OrdinalIgnoreCase);
            case EligibilityOperator.NotContains:
                return !(Convert.ToString(actual) ?? "").Contains(rule.ExpectedValue, StringComparison.OrdinalIgnoreCase);
            case EligibilityOperator.StartsWith:
                return (Convert.ToString(actual) ?? "").StartsWith(rule.ExpectedValue, StringComparison.OrdinalIgnoreCase);
            case EligibilityOperator.EndsWith:
                return (Convert.ToString(actual) ?? "").EndsWith(rule.ExpectedValue, StringComparison.OrdinalIgnoreCase);
            case EligibilityOperator.RegexMatch:
                return Regex.IsMatch(Convert.ToString(actual) ?? "", rule.ExpectedValue);
            case EligibilityOperator.In:
                return SplitCsv(rule.ExpectedValuesCsv ?? rule.ExpectedValue)
                    .Any(x => StringEquals(actual, x, rule.ValueType));
            case EligibilityOperator.NotIn:
                return !SplitCsv(rule.ExpectedValuesCsv ?? rule.ExpectedValue)
                    .Any(x => StringEquals(actual, x, rule.ValueType));
            case EligibilityOperator.Between:
                {
                    var n = ToDecimal(actual);
                    var a = ToDecimal(rule.ExpectedValue);
                    var b = ToDecimal(rule.ExpectedValueTo);
                    if (n is null || a is null || b is null) return false;
                    return n >= Math.Min(a.Value, b.Value) && n <= Math.Max(a.Value, b.Value);
                }
            case EligibilityOperator.Any:
            case EligibilityOperator.All:
                // مقدار actual اگر لیست رشته‌ای از GetRaw باشد — ساده: contains
                return (Convert.ToString(actual) ?? "").Contains(rule.ExpectedValue, StringComparison.OrdinalIgnoreCase);
        }

        // مقایسه‌های ترتیبی / تساوی
        if (rule.ValueType == EligibilityValueType.CreditGrade)
        {
            var left = CreditRank(Convert.ToString(actual));
            var right = CreditRank(rule.ExpectedValue);
            return rule.Operator switch
            {
                EligibilityOperator.Equal => left == right,
                EligibilityOperator.NotEqual => left != right,
                EligibilityOperator.LessThan => left < right,
                EligibilityOperator.LessOrEqual => left <= right,
                EligibilityOperator.GreaterThan => left > right,
                EligibilityOperator.GreaterOrEqual => left >= right,
                _ => left >= right
            };
        }

        if (rule.ValueType is EligibilityValueType.Number or EligibilityValueType.Date
            || actual is IConvertible && actual is not string)
        {
            var left = ToDecimal(actual);
            var right = ToDecimal(rule.ExpectedValue);
            if (left is null || right is null)
                return StringEquals(actual, rule.ExpectedValue, rule.ValueType);

            return rule.Operator switch
            {
                EligibilityOperator.Equal => left == right,
                EligibilityOperator.NotEqual => left != right,
                EligibilityOperator.LessThan => left < right,
                EligibilityOperator.LessOrEqual => left <= right,
                EligibilityOperator.GreaterThan => left > right,
                EligibilityOperator.GreaterOrEqual => left >= right,
                _ => false
            };
        }

        // متن / پیش‌فرض
        var cmp = string.Compare(Convert.ToString(actual), rule.ExpectedValue, StringComparison.OrdinalIgnoreCase);
        return rule.Operator switch
        {
            EligibilityOperator.Equal => cmp == 0,
            EligibilityOperator.NotEqual => cmp != 0,
            EligibilityOperator.LessThan => cmp < 0,
            EligibilityOperator.LessOrEqual => cmp <= 0,
            EligibilityOperator.GreaterThan => cmp > 0,
            EligibilityOperator.GreaterOrEqual => cmp >= 0,
            _ => cmp == 0
        };
    }

    private static bool IsTruthy(object actual) => actual switch
    {
        bool b => b,
        string s => s is "1" or "true" or "True" or "yes" or "YES",
        int i => i != 0,
        long l => l != 0,
        double d => Math.Abs(d) > double.Epsilon,
        _ => false
    };

    private static bool StringEquals(object actual, string expected, EligibilityValueType type)
    {
        if (type == EligibilityValueType.CreditGrade)
            return CreditRank(Convert.ToString(actual)) == CreditRank(expected);
        return string.Equals(Convert.ToString(actual)?.Trim(), expected.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    private static IEnumerable<string> SplitCsv(string csv)
    {
        if (csv.TrimStart().StartsWith("["))
        {
            try
            {
                var arr = JsonSerializer.Deserialize<List<string>>(csv);
                if (arr is not null) return arr;
            }
            catch { }
        }
        return csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    private static decimal? ToDecimal(object? v) => v switch
    {
        null => null,
        decimal m => m,
        int i => i,
        long l => l,
        double d => (decimal)d,
        float f => (decimal)f,
        string s when decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var m) => m,
        _ => null
    };

    private static int CreditRank(string? score)
    {
        var s = (score ?? "").Trim().ToUpperInvariant().Replace(" ", "");
        return s switch
        {
            "A+" => 10, "A" => 9, "A-" => 8,
            "B+" => 7, "B" => 6, "B-" => 5,
            "C+" => 4, "C" => 3, "C-" => 2,
            "D" => 1, _ => 0
        };
    }
}
