using System.Globalization;

namespace Rahkar.UI.Services;

/// <summary>
/// قالب‌بندی و پارس تاریخ شمسی در کل UI.
/// ذخیره‌سازی همچنان DateTime/DateOnly میلادی در API/DB است؛ فقط نمایش و ورودی شمسی است.
/// </summary>
public static class JalaliDate
{
    private static readonly PersianCalendar Pc = new();
    private static readonly CultureInfo Fa = CultureInfo.GetCultureInfo("fa-IR");

    public static string Format(DateTime dt, bool withTime = false)
    {
        var local = dt.Kind == DateTimeKind.Utc ? dt.ToLocalTime() : dt;
        var s = $"{Pc.GetYear(local):0000}/{Pc.GetMonth(local):00}/{Pc.GetDayOfMonth(local):00}";
        if (withTime)
            s += $" {local:HH:mm}";
        return s;
    }

    public static string Format(DateTime? dt, bool withTime = false)
        => dt is null ? "—" : Format(dt.Value, withTime);

    public static string Format(DateOnly d)
        => Format(d.ToDateTime(TimeOnly.MinValue));

    public static string Format(DateOnly? d)
        => d is null ? "—" : Format(d.Value);

    /// <summary>رشته yyyy/MM/dd شمسی → DateOnly میلادی (در صورت خطا null)</summary>
    public static DateOnly? TryParse(string? jalali)
    {
        if (string.IsNullOrWhiteSpace(jalali)) return null;
        var parts = jalali.Trim().Replace('-', '/').Split('/');
        if (parts.Length < 3) return null;
        if (!int.TryParse(parts[0], out var y) || !int.TryParse(parts[1], out var m) || !int.TryParse(parts[2], out var d))
            return null;
        try
        {
            var g = Pc.ToDateTime(y, m, d, 0, 0, 0, 0);
            return DateOnly.FromDateTime(g);
        }
        catch { return null; }
    }

    public static string ToJalaliString(DateOnly? d)
        => d is null ? "" : Format(d.Value);

    public static string Today()
        => Format(DateTime.Now);
}
