using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Rahkar.UI.Services;

public enum EligValueType { Number, Boolean, Text, CreditGrade, Object, Array, Date }
public enum EligOperator
{
    Equal, NotEqual, LessThan, LessOrEqual, GreaterThan, GreaterOrEqual,
    Between, In, NotIn, Contains, NotContains, StartsWith, EndsWith,
    IsTrue, IsFalse, Exists, NotExists, IsNullOrEmpty, RegexMatch, Any, All
}
public enum EligAggregation { None, Count, Sum, Min, Max, Avg, First, Length }

/// <summary>قاعده احراز طرح (آینه دامنه)</summary>
public sealed class EligRule
{
    public string InquiryCode { get; set; } = "";
    public string OutputKey { get; set; } = "";
    public string? JsonPath { get; set; }
    public EligValueType ValueType { get; set; } = EligValueType.Number;
    public EligOperator Operator { get; set; } = EligOperator.LessOrEqual;
    public EligAggregation Aggregation { get; set; } = EligAggregation.None;
    public string? ArrayFilter { get; set; }
    public string? ArrayValueField { get; set; }
    public string ExpectedValue { get; set; } = "";
    public string? ExpectedValueTo { get; set; }
    public string? ExpectedValuesCsv { get; set; }
    public bool FailIfMissing { get; set; } = true;
    public string? Description { get; set; }
}

/// <summary>نتیجه یک استعلام نرمال‌شده برای موتور</summary>
public sealed class InquiryResultBag
{
    public string InquiryCode { get; set; } = "";
    public string? NormalizedJson { get; set; }
    public string? RawJson { get; set; }
    public bool IsExpired { get; set; }
}

public sealed class EligEvalResult
{
    public bool Passed { get; set; }
    public string Message { get; set; } = "";
    public string? Actual { get; set; }
}

/// <summary>
/// موتور ارزیابی قواعد روی کلاینت (دمو ویزارد) — هم‌تراز با PlanEligibilityService بک‌اند.
/// </summary>
public static class PlanEligibilityEngine
{
    public static (bool Eligible, List<EligEvalResult> Details) Evaluate(
        IEnumerable<EligRule> rules, IEnumerable<InquiryResultBag> bags)
    {
        var map = bags.GroupBy(b => b.InquiryCode, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        var details = new List<EligEvalResult>();
        foreach (var rule in rules)
        {
            details.Add(EvalOne(rule, map.GetValueOrDefault(rule.InquiryCode)));
        }
        return (details.All(d => d.Passed), details);
    }

    private static EligEvalResult EvalOne(EligRule rule, InquiryResultBag? bag)
    {
        if (bag is null)
        {
            return new EligEvalResult
            {
                Passed = !rule.FailIfMissing,
                Message = rule.FailIfMissing
                    ? $"استعلام {rule.InquiryCode} موجود نیست"
                    : "استعلام موجود نیست (رد نشد)"
            };
        }
        if (bag.IsExpired)
            return new EligEvalResult { Passed = false, Message = $"استعلام {rule.InquiryCode} منقضی است" };

        var (found, actual, display) = Extract(bag.NormalizedJson, bag.RawJson, rule);
        if (!found || actual is null)
        {
            if (rule.Operator is EligOperator.NotExists or EligOperator.IsNullOrEmpty)
                return new EligEvalResult { Passed = true, Message = "موجود نیست (قبول)" };
            if (rule.Operator == EligOperator.Exists)
                return new EligEvalResult { Passed = false, Message = "یافت نشد", Actual = display };
            return new EligEvalResult
            {
                Passed = !rule.FailIfMissing,
                Message = $"خروجی {rule.OutputKey} قابل استخراج نیست",
                Actual = display
            };
        }

        var ok = Compare(actual, rule);
        return new EligEvalResult
        {
            Passed = ok,
            Actual = display,
            Message = ok ? $"قبول ({display})" : $"رد: {display} در برابر {rule.ExpectedValue}" +
                      (string.IsNullOrEmpty(rule.Description) ? "" : $" — {rule.Description}")
        };
    }

    private static (bool Found, object? Value, string? Display) Extract(
        string? normalized, string? raw, EligRule rule)
    {
        if (!string.IsNullOrWhiteSpace(normalized) && normalized != "{}")
        {
            try
            {
                using var doc = JsonDocument.Parse(normalized);
                if (doc.RootElement.ValueKind == JsonValueKind.Object &&
                    doc.RootElement.TryGetProperty(rule.OutputKey, out var p))
                {
                    var v = ElToObj(p);
                    return (true, v, Str(v));
                }
            }
            catch { }
        }

        var path = string.IsNullOrWhiteSpace(rule.JsonPath) ? rule.OutputKey : rule.JsonPath!;
        if (string.IsNullOrWhiteSpace(raw)) return (false, null, null);
        try
        {
            using var doc = JsonDocument.Parse(raw);
            var node = Navigate(doc.RootElement, path, rule.ArrayFilter);
            if (node is null) return (false, null, null);
            var val = Aggregate(node.Value, rule.Aggregation, rule.ArrayValueField);
            return (true, val, Str(val));
        }
        catch
        {
            if (!raw.TrimStart().StartsWith("{") && !raw.TrimStart().StartsWith("["))
                return (true, raw, raw);
            return (false, null, null);
        }
    }

    private static JsonElement? Navigate(JsonElement root, string path, string? arrayFilter)
    {
        var cur = root;
        foreach (var part in path.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (cur.ValueKind == JsonValueKind.Object)
            {
                if (!cur.TryGetProperty(part, out var n) && !TryProp(cur, part, out n)) return null;
                cur = n;
            }
            else if (cur.ValueKind == JsonValueKind.Array && int.TryParse(part, out var i) && i < cur.GetArrayLength())
                cur = cur[i];
            else return null;
        }
        if (cur.ValueKind == JsonValueKind.Array && !string.IsNullOrWhiteSpace(arrayFilter))
            return FilterArray(cur, arrayFilter);
        return cur;
    }

    private static bool TryProp(JsonElement o, string name, out JsonElement v)
    {
        foreach (var p in o.EnumerateObject())
            if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)) { v = p.Value; return true; }
        v = default; return false;
    }

    private static JsonElement FilterArray(JsonElement array, string filter)
    {
        var m = Regex.Match(filter, @"^\s*([A-Za-z0-9_]+)\s*==?\s*(.+)\s*$");
        if (!m.Success) return array;
        var key = m.Groups[1].Value;
        var exp = m.Groups[2].Value.Trim().Trim('"', '\'');
        var list = new List<object?>();
        foreach (var el in array.EnumerateArray())
        {
            if (el.ValueKind != JsonValueKind.Object) continue;
            if (!TryProp(el, key, out var p)) continue;
            var a = p.ValueKind == JsonValueKind.String ? p.GetString() : p.ToString();
            if (string.Equals(a, exp, StringComparison.OrdinalIgnoreCase))
                list.Add(JsonSerializer.Deserialize<object>(el.GetRawText()));
        }
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(list));
        return doc.RootElement.Clone();
    }

    private static object? Aggregate(JsonElement el, EligAggregation agg, string? field)
    {
        if (agg == EligAggregation.None) return ElToObj(el);
        if (el.ValueKind != JsonValueKind.Array)
        {
            if (agg == EligAggregation.Length && el.ValueKind == JsonValueKind.String)
                return el.GetString()?.Length ?? 0;
            return ElToObj(el);
        }
        var items = el.EnumerateArray().ToList();
        return agg switch
        {
            EligAggregation.Count or EligAggregation.Length => items.Count,
            EligAggregation.First => items.Count > 0 ? ElToObj(items[0]) : null,
            EligAggregation.Sum => items.Sum(i => Num(i, field) ?? 0),
            EligAggregation.Min => items.Select(i => Num(i, field)).Where(x => x.HasValue).DefaultIfEmpty(null).Min(),
            EligAggregation.Max => items.Select(i => Num(i, field)).Where(x => x.HasValue).DefaultIfEmpty(null).Max(),
            EligAggregation.Avg => items.Select(i => Num(i, field)).Where(x => x.HasValue).Select(x => x!.Value).DefaultIfEmpty(0).Average(),
            _ => ElToObj(el)
        };
    }

    private static double? Num(JsonElement el, string? field)
    {
        if (!string.IsNullOrEmpty(field) && el.ValueKind == JsonValueKind.Object && TryProp(el, field, out var p))
            return ToDbl(ElToObj(p));
        return ToDbl(ElToObj(el));
    }

    private static object? ElToObj(JsonElement el) => el.ValueKind switch
    {
        JsonValueKind.String => el.GetString(),
        JsonValueKind.Number when el.TryGetInt64(out var l) => l,
        JsonValueKind.Number => el.GetDouble(),
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        JsonValueKind.Null => null,
        JsonValueKind.Array => el.EnumerateArray().Select(ElToObj).ToList(),
        JsonValueKind.Object => el.GetRawText(),
        _ => el.ToString()
    };

    private static bool Compare(object actual, EligRule rule)
    {
        switch (rule.Operator)
        {
            case EligOperator.IsTrue: return Truthy(actual);
            case EligOperator.IsFalse: return !Truthy(actual);
            case EligOperator.Contains:
                return (Convert.ToString(actual) ?? "").Contains(rule.ExpectedValue, StringComparison.OrdinalIgnoreCase);
            case EligOperator.NotContains:
                return !(Convert.ToString(actual) ?? "").Contains(rule.ExpectedValue, StringComparison.OrdinalIgnoreCase);
            case EligOperator.StartsWith:
                return (Convert.ToString(actual) ?? "").StartsWith(rule.ExpectedValue, StringComparison.OrdinalIgnoreCase);
            case EligOperator.EndsWith:
                return (Convert.ToString(actual) ?? "").EndsWith(rule.ExpectedValue, StringComparison.OrdinalIgnoreCase);
            case EligOperator.RegexMatch:
                return Regex.IsMatch(Convert.ToString(actual) ?? "", rule.ExpectedValue);
            case EligOperator.In:
                return Csv(rule.ExpectedValuesCsv ?? rule.ExpectedValue).Any(x => Eq(actual, x, rule.ValueType));
            case EligOperator.NotIn:
                return !Csv(rule.ExpectedValuesCsv ?? rule.ExpectedValue).Any(x => Eq(actual, x, rule.ValueType));
            case EligOperator.Between:
                {
                    var n = ToDec(actual); var a = ToDec(rule.ExpectedValue); var b = ToDec(rule.ExpectedValueTo);
                    return n is not null && a is not null && b is not null &&
                           n >= Math.Min(a.Value, b.Value) && n <= Math.Max(a.Value, b.Value);
                }
        }

        if (rule.ValueType == EligValueType.CreditGrade)
        {
            var l = Rank(Convert.ToString(actual)); var r = Rank(rule.ExpectedValue);
            return rule.Operator switch
            {
                EligOperator.Equal => l == r,
                EligOperator.NotEqual => l != r,
                EligOperator.LessThan => l < r,
                EligOperator.LessOrEqual => l <= r,
                EligOperator.GreaterThan => l > r,
                EligOperator.GreaterOrEqual => l >= r,
                _ => l >= r
            };
        }

        var ld = ToDec(actual); var rd = ToDec(rule.ExpectedValue);
        if (ld is not null && rd is not null)
        {
            return rule.Operator switch
            {
                EligOperator.Equal => ld == rd,
                EligOperator.NotEqual => ld != rd,
                EligOperator.LessThan => ld < rd,
                EligOperator.LessOrEqual => ld <= rd,
                EligOperator.GreaterThan => ld > rd,
                EligOperator.GreaterOrEqual => ld >= rd,
                _ => false
            };
        }

        var cmp = string.Compare(Convert.ToString(actual), rule.ExpectedValue, StringComparison.OrdinalIgnoreCase);
        return rule.Operator switch
        {
            EligOperator.Equal => cmp == 0,
            EligOperator.NotEqual => cmp != 0,
            EligOperator.LessThan => cmp < 0,
            EligOperator.LessOrEqual => cmp <= 0,
            EligOperator.GreaterThan => cmp > 0,
            EligOperator.GreaterOrEqual => cmp >= 0,
            _ => cmp == 0
        };
    }

    private static bool Truthy(object a) => a is bool b ? b :
        a is string s && (s is "1" or "true" or "True") ||
        a is int i && i != 0 || a is long l && l != 0;
    private static bool Eq(object a, string e, EligValueType t) =>
        t == EligValueType.CreditGrade ? Rank(Convert.ToString(a)) == Rank(e)
        : string.Equals(Convert.ToString(a)?.Trim(), e.Trim(), StringComparison.OrdinalIgnoreCase);
    private static IEnumerable<string> Csv(string c) =>
        c.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    private static decimal? ToDec(object? v) => v switch
    {
        null => null, decimal m => m, int i => i, long l => l, double d => (decimal)d,
        string s when decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var m) => m,
        _ => null
    };
    private static double? ToDbl(object? v) => ToDec(v) is decimal m ? (double)m : null;
    private static string? Str(object? v) => v is null ? null : Convert.ToString(v, CultureInfo.InvariantCulture);
    private static int Rank(string? s) => (s ?? "").Trim().ToUpperInvariant() switch
    {
        "A+" => 10, "A" => 9, "A-" => 8, "B+" => 7, "B" => 6, "B-" => 5,
        "C+" => 4, "C" => 3, "C-" => 2, "D" => 1, _ => 0
    };
}
