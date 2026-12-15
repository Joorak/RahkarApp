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
        _http.DefaultRequestHeaders.Authorization =
            string.IsNullOrEmpty(token) ? null : new AuthenticationHeaderValue("Bearer", token);
    }

    public async Task<(bool Ok, string? Token, string? Err)> LoginAsync(string mobile, string code)
    {
        var res = await _http.PostAsJsonAsync("/api/auth/otp/verify", new { mobile, code }, JsonOpts);
        var body = await res.Content.ReadFromJsonAsync<AuthResult>(JsonOpts);
        if (body?.Token is not null) { SetToken(body.Token); return (true, body.Token, null); }
        return (false, null, "ورود ناموفق");
    }

    public async Task<(bool Ok, string? Msg)> SendOtpAsync(string mobile)
    {
        var res = await _http.PostAsJsonAsync("/api/auth/otp/send", new { mobile }, JsonOpts);
        return (res.IsSuccessStatusCode, res.IsSuccessStatusCode ? null : await res.Content.ReadAsStringAsync());
    }

    public Task<List<CategoryDto>?> GetCategoriesAsync()
        => _http.GetFromJsonAsync<List<CategoryDto>>("/api/categories", JsonOpts);

    public Task<List<PlanDto>?> GetPlansAsync()
        => _http.GetFromJsonAsync<List<PlanDto>>("/api/admin/plans", JsonOpts);

    public Task<List<InquiryDefDto>?> GetInquiriesAsync()
        => _http.GetFromJsonAsync<List<InquiryDefDto>>("/api/admin/inquiries", JsonOpts);

    public Task<List<PackageDto>?> GetPackagesAsync()
        => _http.GetFromJsonAsync<List<PackageDto>>("/api/admin/packages", JsonOpts);

    public Task<List<AdminRequestDto>?> GetRequestsAsync(string? query = null)
        => _http.GetFromJsonAsync<List<AdminRequestDto>>("/api/admin/requests" + (string.IsNullOrEmpty(query) ? "" : "?" + query), JsonOpts);

    
    public Task<List<AdminInstallmentDto>?> GetRequestInstallmentsAsync(Guid requestId)
        => _http.GetFromJsonAsync<List<AdminInstallmentDto>>($"/api/requests/{requestId}/installments", JsonOpts);

    public Task<List<AdminPaymentDto>?> GetRequestPaymentsAsync(Guid requestId)
        => _http.GetFromJsonAsync<List<AdminPaymentDto>>($"/api/requests/{requestId}/payments", JsonOpts);

    public async Task<(bool Ok, string Msg)> SendSmsAsync(object body)
        => await PostAsync("/api/admin/sms/send", body);

    public Task<List<AdminContractDto>?> GetContractsAsync(string? query = null)
        => _http.GetFromJsonAsync<List<AdminContractDto>>("/api/admin/contracts" + (string.IsNullOrEmpty(query) ? "" : "?" + query), JsonOpts);

    public Task<List<SmsTemplateDto>?> GetSmsTemplatesAsync()
        => _http.GetFromJsonAsync<List<SmsTemplateDto>>("/api/admin/sms-templates", JsonOpts);

    public Task<List<ChequeDto>?> GetChequesAsync(string? query = null)
        => _http.GetFromJsonAsync<List<ChequeDto>>("/api/admin/cheques" + (string.IsNullOrEmpty(query) ? "" : "?" + query), JsonOpts);

    public Task<FinanceSummaryDto?> GetFinanceSummaryAsync()
        => _http.GetFromJsonAsync<FinanceSummaryDto>("/api/admin/finance/summary", JsonOpts);

    public async Task<(bool Ok, string Msg)> PostAsync(string url, object body)
    {
        var res = await _http.PostAsJsonAsync(url.StartsWith("/") ? url : "/" + url, body, JsonOpts);
        return (res.IsSuccessStatusCode, await res.Content.ReadAsStringAsync());
    }

    public async Task<(bool Ok, string Msg)> PutAsync(string url, object body)
    {
        var res = await _http.PutAsJsonAsync(url.StartsWith("/") ? url : "/" + url, body, JsonOpts);
        return (res.IsSuccessStatusCode, await res.Content.ReadAsStringAsync());
    }

    public async Task<(bool Ok, string Msg)> DeleteAsync(string url)
    {
        var res = await _http.DeleteAsync(url.StartsWith("/") ? url : "/" + url);
        return (res.IsSuccessStatusCode, await res.Content.ReadAsStringAsync());
    }

    public Task<List<ProductAdminDto>?> GetProductsAsync()
        => _http.GetFromJsonAsync<List<ProductAdminDto>>("/api/admin/products?take=200", JsonOpts);

    public async Task<(bool Ok, string Msg)> CreateProductAsync(object body)
        => await PostAsync("/api/admin/products", body);

    public async Task<(bool Ok, string Msg)> CreatePlanAsync(object body) => await PostAsync("/api/admin/plans", body);

    public Task<PlanDto?> GetPlanDetailAsync(Guid id)
        => _http.GetFromJsonAsync<PlanDto>($"/api/admin/plans/{id}", JsonOpts);

    public async Task<(bool Ok, string Msg)> AddPlanCollateralAsync(Guid planId, object body)
        => await PostAsync($"/api/admin/plans/{planId}/collaterals", body);

    public async Task<(bool Ok, string Msg)> DeletePlanCollateralAsync(Guid planId, Guid itemId)
        => await DeleteAsync($"/api/admin/plans/{planId}/collaterals/{itemId}");

    public async Task<(bool Ok, string Msg)> AddPlanDocumentAsync(Guid planId, object body)
        => await PostAsync($"/api/admin/plans/{planId}/documents", body);

    public async Task<(bool Ok, string Msg)> DeletePlanDocumentAsync(Guid planId, Guid itemId)
        => await DeleteAsync($"/api/admin/plans/{planId}/documents/{itemId}");

    public Task<PackageDetailDto?> GetPackageDetailAsync(Guid id)
        => _http.GetFromJsonAsync<PackageDetailDto>($"/api/admin/packages/{id}", JsonOpts);

    public async Task<(bool Ok, string Msg)> AddPackageItemAsync(Guid packageId, object body)
        => await PostAsync($"/api/admin/packages/{packageId}/items", body);

    public async Task<(bool Ok, string Msg)> DeletePackageItemAsync(Guid packageId, Guid itemId)
        => await DeleteAsync($"/api/admin/packages/{packageId}/items/{itemId}");

    public async Task<(bool Ok, string Msg)> SaveContractTemplateAsync(Guid planId, object body)
        => await PutAsync($"/api/admin/plans/{planId}/contract-template", body);

    public async Task<(bool Ok, string Msg)> CreateInquiryAsync(object body) => await PostAsync("/api/admin/inquiries", body);
}


public class AuthResult
{
    public string? Token { get; set; }
    public string? Mobile { get; set; }
}

public class CategoryDto
{
    public Guid Id { get; set; }
    public string? Code { get; set; }
    public string? Title { get; set; }
}

public class ProductAdminDto
{
    public Guid Id { get; set; }
    public string? Title { get; set; }
    public string? Code { get; set; }
    public string? Brand { get; set; }
    public decimal? Price { get; set; }
    public Guid CategoryId { get; set; }
    public string? CategoryCode { get; set; }
}

public class PlanCollateralItemDto
{
    public Guid Id { get; set; }
    public string? CollateralType { get; set; }
    public string? Title { get; set; }
    public int MinCount { get; set; }
    public string? GroupCode { get; set; }
    public int Weight { get; set; }
}

public class PlanGroupReqDto
{
    public Guid Id { get; set; }
    public string? Kind { get; set; }
    public string? GroupCode { get; set; }
    public int MinCount { get; set; }
    public string? Description { get; set; }
}

public class PlanDocumentItemDto
{
    public Guid Id { get; set; }
    public string? DocumentType { get; set; }
    public string? Title { get; set; }
    public bool IsMandatory { get; set; }
    public string? GroupCode { get; set; }
    public int Weight { get; set; }
    public string? Description { get; set; }
}

public class PackageDetailDto
{
    public Guid Id { get; set; }
    public string? Code { get; set; }
    public string? Title { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public List<PackageItemDto>? Items { get; set; }
}

public class PackageItemDto
{
    public Guid Id { get; set; }
    public Guid InquiryDefinitionId { get; set; }
    public string? InquiryTitle { get; set; }
    public string? InquiryCode { get; set; }
    public bool IsRequired { get; set; }
    public int DisplayOrder { get; set; }
}

public class PlanDto
{
    public Guid Id { get; set; }
    public string? Code { get; set; }
    public string? Title { get; set; }
    public string? Description { get; set; }
    public decimal? InterestRate { get; set; }
    public bool IsActive { get; set; }
    public bool IsNegotiableRate { get; set; }
    public decimal? MaxAmount { get; set; }
    public decimal? MaxPercentageOfInvoice { get; set; }
    public int? MinInstallments { get; set; }
    public int? MaxInstallments { get; set; }
    public string? PaymentMethod { get; set; }
    public Guid? ProductCategoryId { get; set; }
    public Guid? InquiryPackageId { get; set; }
    public decimal? InterestRateSecondary { get; set; }
    public decimal? PenaltyRate { get; set; }
    public int HumanReviewDays { get; set; }
    public string? CustomerDisplayTitle { get; set; }
    public string? AllowedCategoryCodes { get; set; }
    public string? ContractTemplateBody { get; set; }
    public int CollateralCount { get; set; }
    public int DocumentCount { get; set; }
    public List<PlanCollateralItemDto>? Collaterals { get; set; }
    public List<PlanDocumentItemDto>? Documents { get; set; }
    public List<PlanGroupReqDto>? GroupRequirements { get; set; }
    public string? DocumentGroupMode { get; set; }
    public int? DocumentMinTotalWeight { get; set; }
    public string? CollateralGroupMode { get; set; }
    public int? CollateralMinTotalWeight { get; set; }
}

public class InquiryDefDto
{
    public Guid Id { get; set; }
    public string? Code { get; set; }
    public string? Title { get; set; }
    public string? OwnerOrganization { get; set; }
    public decimal? Cost { get; set; }
    public bool IsActive { get; set; }
    public int ValidityMinutes { get; set; }
    public string? CustomerDisplayTitle { get; set; }
    public string? ApiUrl { get; set; }
    public string? ResultType { get; set; }
    public bool CanReusePreviousResult { get; set; } = true;
    public string? HttpMethod { get; set; }
}

public class PackageDto
{
    public Guid Id { get; set; }
    public string? Code { get; set; }
    public string? Title { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public int DisplayOrder { get; set; }
}

public class AdminRequestDto
{
    public Guid Id { get; set; }
    public string? RequestNumber { get; set; }
    public string? Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public DateTime? ContractedAt { get; set; }
    public decimal? RequestedAmount { get; set; }
    public decimal? ApprovedAmount { get; set; }
    public long? FacilityAmountRial { get; set; }
    public int? InstallmentCount { get; set; }
    public decimal? InterestRate { get; set; }
    public Guid? ProductCategoryId { get; set; }
    public Guid? SelectedPlanId { get; set; }
    public string? WizardStep { get; set; }
    public Guid CustomerId { get; set; }
    public string? CustomerName { get; set; }
    public string? CustomerMobile { get; set; }
    public string? PlanTitle { get; set; }
    public string? CategoryTitle { get; set; }
    public bool NeedsReview { get; set; }
}

public class AdminContractDto
{
    public Guid Id { get; set; }
    public string? RequestNumber { get; set; }
    public string? Status { get; set; }
    public DateTime? ContractDate { get; set; }
    public long? FacilityAmountRial { get; set; }
    public int? InstallmentCount { get; set; }
    public decimal? InterestRate { get; set; }
    public string? CustomerName { get; set; }
    public string? PlanTitle { get; set; }
    public int PaidInstallments { get; set; }
    public int TotalInstallments { get; set; }
    public int OverdueCount { get; set; }
}

public class SmsTemplateDto
{
    public Guid Id { get; set; }
    public string? Code { get; set; }
    public string? Title { get; set; }
    public bool IsActive { get; set; }
    public string? BodyTemplate { get; set; }
    public string? Description { get; set; }
}

public class ChequeDto
{
    public Guid Id { get; set; }
    public decimal Amount { get; set; }
    public string? Status { get; set; }
    public string? TrackingCode { get; set; }
    public string? ChequeNumber { get; set; }
    public string? ChequeBankName { get; set; }
    public DateOnly? ChequeDueDate { get; set; }
    public string? ChequeStatus { get; set; }
    public Guid? RequestId { get; set; }
    public Guid? PersonId { get; set; }
    public DateTime? PaidAt { get; set; }
    public string? RequestNumber { get; set; }
    public string? CustomerNationalId { get; set; }
    public string? CustomerName { get; set; }
}

public class FinanceSummaryDto
{
    public long TotalFacility { get; set; }
    public decimal TotalPrincipal { get; set; }
    public decimal TotalInterest { get; set; }
    public decimal TotalPenalty { get; set; }
    public decimal PaidAmount { get; set; }
    public int OverdueCount { get; set; }
    public decimal OverdueAmount { get; set; }
    public decimal DueThisMonth { get; set; }
    public decimal Prepayments { get; set; }
}

public class AdminInstallmentDto
{
    public Guid Id { get; set; }
    public int InstallmentNumber { get; set; }
    public DateOnly DueDate { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal PrincipalAmount { get; set; }
    public decimal InterestAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal PenaltyAmount { get; set; }
    public string? Status { get; set; }
}

public class AdminPaymentDto
{
    public Guid Id { get; set; }
    public decimal Amount { get; set; }
    public string? Status { get; set; }
    public string? Purpose { get; set; }
    public string? MethodType { get; set; }
    public string? TrackingCode { get; set; }
    public DateTime? PaidAt { get; set; }
    public string? Description { get; set; }
    public Guid? InstallmentId { get; set; }
}
