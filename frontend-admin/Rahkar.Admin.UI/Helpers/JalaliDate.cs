using System.Globalization;

namespace Rahkar.Admin.UI.Helpers;

/// <summary>نمایش تاریخ شمسی در پنل ادمین</summary>
public static class JalaliDate
{
    private static readonly PersianCalendar Pc = new();

    public static string Format(DateTime? dt, bool withTime = false)
    {
        if (dt is null) return "—";
        var d = dt.Value.Kind == DateTimeKind.Utc ? dt.Value.ToLocalTime() : dt.Value;
        var s = $"{Pc.GetYear(d):0000}/{Pc.GetMonth(d):00}/{Pc.GetDayOfMonth(d):00}";
        if (withTime) s += $" {d:HH:mm}";
        return s;
    }

    public static string Format(DateOnly? d)
    {
        if (d is null) return "—";
        var dt = d.Value.ToDateTime(TimeOnly.MinValue);
        return Format(dt);
    }
}
