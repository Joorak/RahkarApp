using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Rahkar.Admin.UI.Services;

public class AdminApiClient
{
    private readonly HttpClient _http;
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public AdminApiClient(HttpClient http) => _http = http;

    public void SetToken(string? token)
    {
        _http.DefaultRequestHeaders.Authorization = string.IsNullOrEmpty(token)
            ? null
            : new AuthenticationHeaderValue("Bearer", token);
    }

    public async Task<(bool Ok, string? Token, string? Msg)> LoginAsync(string mobile, string otp)
    {
        var res = await _http.PostAsJsonAsync("/api/auth/otp/verify", new { mobile, code = otp, rememberMe = true }, JsonOpts);
        if (!res.IsSuccessStatusCode)
            return (false, null, await res.Content.ReadAsStringAsync());
        var body = await res.Content.ReadFromJsonAsync<AuthResult>(JsonOpts);
        return (body?.Token is not null, body?.Token, null);
    }

    public async Task<(bool Ok, string? Msg)> SendOtpAsync(string mobile)
    {
        var res = await _http.PostAsJsonAsync("/api/auth/otp/send", new { mobile }, JsonOpts);
        return (res.IsSuccessStatusCode, res.IsSuccessStatusCode ? null : await res.Content.ReadAsStringAsync());
    }

    public Task<List<ProductAdminDto>?> GetProductsAsync()
        => _http.GetFromJsonAsync<List<ProductAdminDto>>("/api/products?take=200", JsonOpts);

    public Task<List<CategoryDto>?> GetCategoriesAsync()
        => _http.GetFromJsonAsync<List<CategoryDto>>("/api/categories", JsonOpts);

    public Task<List<PlanDto>?> GetPlansAsync()
        => _http.GetFromJsonAsync<List<PlanDto>>("/api/admin/plans", JsonOpts);

    public Task<List<InquiryDefDto>?> GetInquiriesAsync()
        => _http.GetFromJsonAsync<List<InquiryDefDto>>("/api/admin/inquiries", JsonOpts);

    public async Task<(bool Ok, string Msg)> CreateProductAsync(object body)
    {
        var res = await _http.PostAsJsonAsync("/api/admin/products", body, JsonOpts);
        var t = await res.Content.ReadAsStringAsync();
        return (res.IsSuccessStatusCode, t);
    }

    public async Task<(bool Ok, string Msg)> CreatePlanAsync(object body)
    {
        var res = await _http.PostAsJsonAsync("/api/admin/plans", body, JsonOpts);
        return (res.IsSuccessStatusCode, await res.Content.ReadAsStringAsync());
    }

    public async Task<(bool Ok, string Msg)> CreateInquiryAsync(object body)
    {
        var res = await _http.PostAsJsonAsync("/api/admin/inquiries", body, JsonOpts);
        return (res.IsSuccessStatusCode, await res.Content.ReadAsStringAsync());
    }
}

public record AuthResult(string? Token, string? Mobile);
public record CategoryDto(Guid Id, string Code, string Title);
public record ProductAdminDto(Guid Id, string Title, string? Code, string? Brand, decimal? Price, Guid CategoryId, string? CategoryCode);
public record PlanDto(Guid Id, string Code, string Title, string? Description, decimal? InterestRate, bool IsActive,
    bool IsNegotiableRate, decimal? MaxAmount, decimal? MaxPercentageOfInvoice, int? MinInstallments, int? MaxInstallments,
    string? PaymentMethod, Guid? ProductCategoryId);
public record InquiryDefDto(Guid Id, string Code, string Title, string? OwnerOrganization, decimal? Cost, bool IsActive, int ValidityMinutes);
