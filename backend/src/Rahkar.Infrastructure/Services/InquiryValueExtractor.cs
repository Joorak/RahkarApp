using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Rahkar.Application.Interfaces;
using Rahkar.Domain.Enums;

namespace Rahkar.Infrastructure.Services;

/// <summary>
/// استخراج مقدار از JSON نرمال یا خام.
/// Path ساده با نقطه؛ فیلتر آرایه key=value؛ تجمیع Count/Sum/...
/// </summary>
public class InquiryValueExtractor : IInquiryValueExtractor
{
    public (bool Found, object? Value, string? Display) Extract(
        string? normalizedJson,
        string? rawJson,
        string outputKey,
        string? jsonPath,
        EligibilityAggregation aggregation,
        string? arrayFilter,
        string? arrayValueField)
    {
        // 1) اول Normalized با OutputKey
        if (!string.IsNullOrWhiteSpace(normalizedJson) && normalizedJson != "{}")
        {
            try
            {
                using var doc = JsonDocument.Parse(normalizedJson);
                if (doc.RootElement.ValueKind == JsonValueKind.Object &&
                    doc.RootElement.TryGetProperty(outputKey, out var prop))
                {
                    var v = ElementToObject(prop);
                    return (true, v, FormatDisplay(v));
                }
            }
            catch { /* fall through */ }
        }

        // 2) Raw با Path
        var path = string.IsNullOrWhiteSpace(jsonPath) ? outputKey : jsonPath;
        if (string.IsNullOrWhiteSpace(rawJson) || rawJson == "{}")
            return (false, null, null);

        try
        {
            using var doc = JsonDocument.Parse(rawJson);
            var extracted = Navigate(doc.RootElement, path, arrayFilter);
            if (extracted is null)
                return (false, null, null);

            var value = ApplyAggregation(extracted.Value, aggregation, arrayValueField);
            return (true, value, FormatDisplay(value));
        }
        catch
        {
            // اگر raw متن ساده باشد
            if (!string.IsNullOrWhiteSpace(rawJson) && !rawJson.TrimStart().StartsWith("{") && !rawJson.TrimStart().StartsWith("["))
                return (true, rawJson, rawJson);
            return (false, null, null);
        }
    }

    private static JsonElement? Navigate(JsonElement root, string path, string? arrayFilter)
    {
        if (string.IsNullOrWhiteSpace(path))
            return root;

        var parts = path.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var current = root;
        foreach (var part in parts)
        {
            if (current.ValueKind == JsonValueKind.Object)
            {
                if (!current.TryGetProperty(part, out var next) &&
                    !TryGetPropertyIgnoreCase(current, part, out next))
                    return null;
                current = next;
            }
            else if (current.ValueKind == JsonValueKind.Array)
            {
                // part ممکن است ایندکس باشد
                if (int.TryParse(part, out var idx) && idx >= 0 && idx < current.GetArrayLength())
                    current = current[idx];
                else
                    return null;
            }
            else return null;
        }

        if (current.ValueKind == JsonValueKind.Array && !string.IsNullOrWhiteSpace(arrayFilter))
            return FilterArray(current, arrayFilter);

        return current;
    }

    private static bool TryGetPropertyIgnoreCase(JsonElement obj, string name, out JsonElement value)
    {
        foreach (var p in obj.EnumerateObject())
        {
            if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                value = p.Value;
                return true;
            }
        }
        value = default;
        return false;
    }

    /// <summary>فیلتر status=Overdue یا status==Overdue</summary>
    private static JsonElement FilterArray(JsonElement array, string filter)
    {
        var m = Regex.Match(filter, @"^\s*([A-Za-z0-9_]+)\s*==?\s*(.+)\s*$");
        if (!m.Success) return array;
        var key = m.Groups[1].Value;
        var expected = m.Groups[2].Value.Trim().Trim('"', '\'');

        var list = new List<JsonElement>();
        foreach (var el in array.EnumerateArray())
        {
            if (el.ValueKind != JsonValueKind.Object) continue;
            if (!TryGetPropertyIgnoreCase(el, key, out var prop)) continue;
            var actual = prop.ValueKind == JsonValueKind.String ? prop.GetString() : prop.ToString();
            if (string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase))
                list.Add(el);
        }

        // ساخت آرایه موقت از طریق serialize
        var json = JsonSerializer.Serialize(list.Select(e => JsonSerializer.Deserialize<object>(e.GetRawText())));
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.Clone();
    }

    private static object? ApplyAggregation(JsonElement el, EligibilityAggregation agg, string? valueField)
    {
        if (agg == EligibilityAggregation.None)
            return ElementToObject(el);

        if (el.ValueKind == JsonValueKind.Array)
        {
            var items = el.EnumerateArray().ToList();
            return agg switch
            {
                EligibilityAggregation.Count => (object)items.Count,
                EligibilityAggregation.Length => items.Count,
                EligibilityAggregation.First => items.Count > 0 ? ElementToObject(items[0]) : null,
                EligibilityAggregation.Sum => SumArray(items, valueField),
                EligibilityAggregation.Min => MinMaxArray(items, valueField, min: true),
                EligibilityAggregation.Max => MinMaxArray(items, valueField, min: false),
                EligibilityAggregation.Avg => AvgArray(items, valueField),
                _ => ElementToObject(el)
            };
        }

        if (agg == EligibilityAggregation.Length)
        {
            if (el.ValueKind == JsonValueKind.String) return el.GetString()?.Length ?? 0;
            if (el.ValueKind == JsonValueKind.Object) return el.EnumerateObject().Count();
        }

        return ElementToObject(el);
    }

    private static double SumArray(List<JsonElement> items, string? field)
    {
        double s = 0;
        foreach (var i in items)
            s += GetNumeric(i, field) ?? 0;
        return s;
    }

    private static double? MinMaxArray(List<JsonElement> items, string? field, bool min)
    {
        double? acc = null;
        foreach (var i in items)
        {
            var n = GetNumeric(i, field);
            if (n is null) continue;
            acc = acc is null ? n : (min ? Math.Min(acc.Value, n.Value) : Math.Max(acc.Value, n.Value));
        }
        return acc;
    }

    private static double? AvgArray(List<JsonElement> items, string? field)
    {
        double s = 0; int c = 0;
        foreach (var i in items)
        {
            var n = GetNumeric(i, field);
            if (n is null) continue;
            s += n.Value; c++;
        }
        return c == 0 ? null : s / c;
    }

    private static double? GetNumeric(JsonElement el, string? field)
    {
        if (!string.IsNullOrEmpty(field) && el.ValueKind == JsonValueKind.Object)
        {
            if (TryGetPropertyIgnoreCase(el, field, out var p))
                return ToDouble(ElementToObject(p));
            return null;
        }
        return ToDouble(ElementToObject(el));
    }

    private static object? ElementToObject(JsonElement el) => el.ValueKind switch
    {
        JsonValueKind.String => el.GetString(),
        JsonValueKind.Number when el.TryGetInt64(out var l) => l,
        JsonValueKind.Number => el.GetDouble(),
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        JsonValueKind.Null => null,
        JsonValueKind.Array => el.EnumerateArray().Select(ElementToObject).ToList(),
        JsonValueKind.Object => el.GetRawText(),
        _ => el.ToString()
    };

    private static double? ToDouble(object? v) => v switch
    {
        null => null,
        byte b => b,
        int i => i,
        long l => l,
        float f => f,
        double d => d,
        decimal m => (double)m,
        string s when double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var d) => d,
        _ => null
    };

    private static string? FormatDisplay(object? v) => v switch
    {
        null => null,
        IEnumerable<object> list when v is not string => string.Join(", ", list.Take(5)),
        _ => Convert.ToString(v, CultureInfo.InvariantCulture)
    };
}
