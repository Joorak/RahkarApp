using System.Net.Http.Json;
using System.Text.Json;

namespace Rahkar.UI.Services;

/// <summary>
/// اجرای استعلام با APIهای رایگان واقعی (بدون کلید) + اعتبارسنجی الگوریتمی کد ملی ایران.
/// APIها:
/// - NationalIdCheck : الگوریتم داخلی کد ملی
/// - Agify           : https://api.agify.io
/// - Genderize       : https://api.genderize.io
/// - Nationalize     : https://api.nationalize.io
/// - RandomUser      : https://randomuser.me/api
/// - RestCountries   : https://restcountries.com
/// - OpenMeteo       : https://geocoding-api.open-meteo.com
/// - JsonPlaceholder : https://jsonplaceholder.typicode.com
/// - HttpBin         : https://httpbin.org
/// </summary>
public class InquiryApiRunner(HttpClient http)
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };


    private string Url(string relative)
    {
        if (string.IsNullOrWhiteSpace(relative)) return relative;
        if (relative.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return relative;
        if (http.BaseAddress is null)
            throw new InvalidOperationException("BaseAddress برای InquiryApiRunner تنظیم نشده. در Program.cs مقدار ApiBaseUrl را بررسی کنید.");
        return relative.StartsWith('/') ? relative.TrimStart('/') : relative;
    }

    public async Task<(bool Ok, string Message)> RunAsync(
        InquiryDefinitionItem def,
        string nationalId,
        string birthDate,
        string mobile,
        IProgress<int>? progress = null,
        CancellationToken ct = default)
    {
        progress?.Report(8);
        await Task.Delay(80, ct);

        try
        {
            var kind = (def.ApiKind ?? "HttpBin").Trim();
            progress?.Report(25);

            (bool ok, string msg) result = kind.ToLowerInvariant() switch
            {
                "nationalidcheck" or "identity" => await RunNationalIdCheck(nationalId, ct),
                "creditgrade" or "credit" => await RunRahkarCreditGrade(nationalId, birthDate, mobile, ct),
                "facilitysummary" or "facilities" => await RunRahkarFacilitySummary(nationalId, birthDate, mobile, ct),
                "shahkar" or "genderize" => await RunRahkarShahkar(nationalId, mobile, ct),
                "civilregistry" => await RunRahkarCivil(nationalId, birthDate, mobile, ct),
                "bouncedcheque" or "cheque" or "nationalize" => await RunRahkarBounced(nationalId, birthDate, mobile, ct),
                "internalleasing" => await RunRahkarInternal(nationalId, birthDate, mobile, ct),
                "agify" => await RunAgify(nationalId, mobile, ct),
                "randomuser" => await RunRandomUser(ct),
                "restcountries" => await RunRestCountries(ct),
                "openmeteo" => await RunOpenMeteo(ct),
                "placeholder" => await RunPlaceholder(ct),
                _ => await RunHttpBin(nationalId, mobile, ct)
            };

            progress?.Report(100);
            return result;
        }
        catch (Exception ex)
        {
            progress?.Report(100);
            return (false, "خطا در فراخوانی سرویس: " + ex.Message);
        }
    }

    private async Task<(bool, string)> RunRahkarCreditGrade(string nationalId, string birthDate, string mobile, CancellationToken ct)
    {
        var res = await http.PostAsJsonAsync(Url("/api/inquiries/credit-grade"), new { nationalId, birthDate, mobile }, ct);
        if (!res.IsSuccessStatusCode) return (false, $"API درجه اعتباری: HTTP {(int)res.StatusCode}");
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
        var grade = doc.RootElement.TryGetProperty("grade", out var g) ? g.GetString() : "?";
        return (true, $"درجه اعتباری بانک مرکزی: {grade}");
    }

    private async Task<(bool, string)> RunRahkarFacilitySummary(string nationalId, string birthDate, string mobile, CancellationToken ct)
    {
        var res = await http.PostAsJsonAsync(Url("/api/inquiries/facility-summary"), new { nationalId, birthDate, mobile }, ct);
        if (!res.IsSuccessStatusCode) return (false, $"API خلاصه تسهیلات: HTTP {(int)res.StatusCode}");
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
        var outputs = doc.RootElement.GetProperty("outputs");
        var oc = outputs.TryGetProperty("OverdueCount", out var a) ? a.GetInt32() : 0;
        var oa = outputs.TryGetProperty("OverdueAmount", out var b) ? b.GetInt64() : 0;
        return (true, $"خلاصه وضعیت: {oc} معوق، مبلغ معوق {oa:N0} ریال");
    }

    private async Task<(bool, string)> RunRahkarShahkar(string nationalId, string mobile, CancellationToken ct)
    {
        var res = await http.PostAsJsonAsync(Url("/api/inquiries/shahkar"), new { nationalId, mobile }, ct);
        if (!res.IsSuccessStatusCode) return (false, $"API شاهکار: HTTP {(int)res.StatusCode}");
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
        var match = doc.RootElement.TryGetProperty("match", out var m) && m.GetBoolean();
        return (match, match ? "انطباق موبایل و کد ملی تأیید شد" : "عدم انطباق موبایل و کد ملی");
    }

    private async Task<(bool, string)> RunRahkarCivil(string nationalId, string birthDate, string mobile, CancellationToken ct)
    {
        var res = await http.PostAsJsonAsync(Url("/api/inquiries/civil-registry"), new { nationalId, birthDate, mobile }, ct);
        if (!res.IsSuccessStatusCode) return (false, $"API ثبت احوال: HTTP {(int)res.StatusCode}");
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
        var fn = doc.RootElement.TryGetProperty("firstName", out var a) ? a.GetString() : "";
        var ln = doc.RootElement.TryGetProperty("lastName", out var b) ? b.GetString() : "";
        return (true, $"ثبت احوال: {fn} {ln}");
    }

    private async Task<(bool, string)> RunRahkarBounced(string nationalId, string birthDate, string mobile, CancellationToken ct)
    {
        var res = await http.PostAsJsonAsync(Url("/api/inquiries/bounced-cheque"), new { nationalId, birthDate, mobile }, ct);
        if (!res.IsSuccessStatusCode) return (false, $"API چک برگشتی: HTTP {(int)res.StatusCode}");
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
        var c = doc.RootElement.TryGetProperty("bouncedCount", out var a) ? a.GetInt32() : 0;
        return (true, c == 0 ? "فاقد چک برگشتی" : $"{c} فقره چک برگشتی");
    }

    private async Task<(bool, string)> RunRahkarInternal(string nationalId, string birthDate, string mobile, CancellationToken ct)
    {
        var res = await http.PostAsJsonAsync(Url("/api/inquiries/internal-leasing"), new { nationalId, birthDate, mobile }, ct);
        if (!res.IsSuccessStatusCode) return (false, $"API داخلی: HTTP {(int)res.StatusCode}");
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
        var open = doc.RootElement.TryGetProperty("hasOpenCase", out var a) && a.GetBoolean();
        return (!open, open ? "پرونده باز لیزینگ دارد" : "فاقد پرونده باز لیزینگ");
    }

    /// <summary>اعتبارسنجی الگوریتمی کد ملی ایران (رایگان، بدون سرویس خارجی)</summary>
    private static Task<(bool, string)> RunNationalIdCheck(string nationalId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(nationalId) || nationalId.Length != 10 || !nationalId.All(char.IsDigit))
            return Task.FromResult((false, "کد ملی نامعتبر (باید ۱۰ رقم باشد)"));

        if (nationalId.Distinct().Count() == 1)
            return Task.FromResult((false, "کد ملی نامعتبر (ارقام یکسان)"));

        var check = nationalId[9] - '0';
        var sum = 0;
        for (var i = 0; i < 9; i++)
            sum += (nationalId[i] - '0') * (10 - i);
        var r = sum % 11;
        var ok = (r < 2 && check == r) || (r >= 2 && check + r == 11);
        return Task.FromResult(ok
            ? (true, $"کد ملی از نظر الگوریتمی معتبر است ({nationalId[..3]}***{nationalId[^2..]})")
            : (false, "رقم کنترل کد ملی نادرست است"));
    }

    private async Task<(bool, string)> RunAgify(string nationalId, string mobile, CancellationToken ct)
    {
        var name = DeriveLatinName(nationalId, mobile, "ali");
        var url = $"https://api.agify.io/?name={Uri.EscapeDataString(name)}";
        var data = await http.GetFromJsonAsync<AgifyDto>(url, JsonOpts, ct);
        if (data?.Age is null) return (false, "سرویس Agify پاسخی نداد");
        return (true, $"Agify: سن برآوردی {data.Age} برای «{data.Name}» (count={data.Count})");
    }

    private async Task<(bool, string)> RunGenderize(string nationalId, string mobile, CancellationToken ct)
    {
        var name = DeriveLatinName(nationalId, mobile, "sara");
        var url = $"https://api.genderize.io/?name={Uri.EscapeDataString(name)}";
        var data = await http.GetFromJsonAsync<GenderizeDto>(url, JsonOpts, ct);
        if (string.IsNullOrEmpty(data?.Gender)) return (false, "سرویس Genderize پاسخی نداد");
        return (true, $"Genderize: {data.Gender} با احتمال {data.Probability:0.00}");
    }

    private async Task<(bool, string)> RunNationalize(string nationalId, string mobile, CancellationToken ct)
    {
        var name = DeriveLatinName(nationalId, mobile, "reza");
        var url = $"https://api.nationalize.io/?name={Uri.EscapeDataString(name)}";
        var data = await http.GetFromJsonAsync<NationalizeDto>(url, JsonOpts, ct);
        var top = data?.Country?.OrderByDescending(c => c.Probability).FirstOrDefault();
        if (top is null) return (false, "سرویس Nationalize پاسخی نداد");
        return (true, $"Nationalize: {top.Country_Id} ({top.Probability:0.00})");
    }

    private async Task<(bool, string)> RunRandomUser(CancellationToken ct)
    {
        var data = await http.GetFromJsonAsync<RandomUserResponse>(
            "https://randomuser.me/api/?nat=us,gb,de", JsonOpts, ct);
        var u = data?.Results?.FirstOrDefault();
        if (u is null) return (false, "RandomUser در دسترس نیست");
        var full = $"{u.Name?.First} {u.Name?.Last}".Trim();
        return (true, $"RandomUser: {full} / {u.Email} / {u.Location?.Country}");
    }

    private async Task<(bool, string)> RunRestCountries(CancellationToken ct)
    {
        var list = await http.GetFromJsonAsync<List<CountryDto>>(
            "https://restcountries.com/v3.1/name/iran?fields=name,population,region", JsonOpts, ct);
        var c = list?.FirstOrDefault();
        if (c?.Name?.Common is null) return (false, "RestCountries در دسترس نیست");
        return (true, $"RestCountries: {c.Name.Common} — جمعیت {c.Population:N0} — {c.Region}");
    }

    private async Task<(bool, string)> RunOpenMeteo(CancellationToken ct)
    {
        // مختصات تقریبی تهران
        var url = "https://api.open-meteo.com/v1/forecast?latitude=35.69&longitude=51.39&current_weather=true";
        var data = await http.GetFromJsonAsync<OpenMeteoDto>(url, JsonOpts, ct);
        if (data?.Current_Weather is null) return (false, "Open-Meteo در دسترس نیست");
        var w = data.Current_Weather;
        return (true, $"Open-Meteo تهران: {w.Temperature}°C باد {w.Windspeed} km/h");
    }

    private async Task<(bool, string)> RunPlaceholder(CancellationToken ct)
    {
        var data = await http.GetFromJsonAsync<PlaceholderUserDto>(
            "https://jsonplaceholder.typicode.com/users/1", JsonOpts, ct);
        if (data is null) return (false, "JSONPlaceholder در دسترس نیست");
        return (true, $"JSONPlaceholder: {data.Name} / {data.Email}");
    }

    private async Task<(bool, string)> RunHttpBin(string nationalId, string mobile, CancellationToken ct)
    {
        var url = $"https://httpbin.org/get?nid={Uri.EscapeDataString(nationalId ?? "")}&m={Uri.EscapeDataString(mobile ?? "")}";
        using var res = await http.GetAsync(url, ct);
        if (!res.IsSuccessStatusCode) return (false, $"HttpBin HTTP {(int)res.StatusCode}");
        return (true, "HttpBin: پاسخ موفق دریافت شد");
    }

    private static string DeriveLatinName(string nationalId, string mobile, string fallback)
    {
        // نام لاتین پایدار از روی ارقام (برای دمو APIهای name-based)
        var seed = (mobile?.Length >= 4 ? mobile[^4..] : null)
                   ?? (nationalId?.Length >= 4 ? nationalId[..4] : null)
                   ?? "1000";
        var names = new[] { "ali", "sara", "reza", "mary", "john", "nina", "amir", "leila" };
        if (int.TryParse(seed, out var n))
            return names[n % names.Length];
        return fallback;
    }

    private sealed record AgifyDto(string? Name, int? Age, int? Count);
    private sealed record GenderizeDto(string? Name, string? Gender, double Probability);
    private sealed record NationalizeDto(string? Name, List<NatCountry>? Country);
    private sealed record NatCountry(string Country_Id, double Probability);
    private sealed record PlaceholderUserDto(string? Name, string? Email);
    private sealed record RandomUserResponse(List<RandomUser>? Results);
    private sealed record RandomUser(RandomName? Name, string? Email, RandomLoc? Location);
    private sealed record RandomName(string? First, string? Last);
    private sealed record RandomLoc(string? Country);
    private sealed record CountryDto(CountryName? Name, long Population, string? Region);
    private sealed record CountryName(string? Common);
    private sealed record OpenMeteoDto(CurrentWeather? Current_Weather);
    private sealed record CurrentWeather(double Temperature, double Windspeed);
}
