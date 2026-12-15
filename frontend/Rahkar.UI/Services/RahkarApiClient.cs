using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Rahkar.UI.Services;

public class RahkarApiClient
{
    private readonly HttpClient _http;
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public RahkarApiClient(HttpClient http) => _http = http;

    public string? Token { get; private set; }

    public void SetToken(string? token)
    {
        Token = token;
        _http.DefaultRequestHeaders.Authorization =
            string.IsNullOrEmpty(token) ? null : new AuthenticationHeaderValue("Bearer", token);
    }

    public async Task<(bool Ok, string Message)> SendOtpAsync(string mobile)
    {
        var res = await _http.PostAsJsonAsync("/api/auth/otp/send", new { mobile });
        var body = await res.Content.ReadFromJsonAsync<ApiMessage>(JsonOpts);
        return (res.IsSuccessStatusCode, body?.Message ?? res.ReasonPhrase ?? "");
    }

    public async Task<(bool Ok, string? Token, string Message)> VerifyOtpAsync(string mobile, string code, bool rememberMe = false)
    {
        var res = await _http.PostAsJsonAsync("/api/auth/otp/verify", new { mobile, code, rememberMe });
        var body = await res.Content.ReadFromJsonAsync<TokenResponse>(JsonOpts);
        if (res.IsSuccessStatusCode && body?.Token is not null)
        {
            SetToken(body.Token);
            return (true, body.Token, body.Message ?? "ورود موفق");
        }
        return (false, null, body?.Message ?? "خطا در ورود");
    }

    public Task<InquiryPackageDetailDto?> GetInquiryPackageAsync(Guid id)
        => _http.GetFromJsonAsync<InquiryPackageDetailDto>($"/api/inquiry-packages/{id}", JsonOpts);

    public Task<PlanDto?> GetPlanAsync(Guid id)
        => _http.GetFromJsonAsync<PlanDto>($"/api/plans/{id}", JsonOpts);

    public Task<List<PlanDto>?> GetPlansAsync(Guid? categoryId = null)
    {
        var q = categoryId is null ? "/api/plans" : $"/api/plans?categoryId={categoryId}";
        return _http.GetFromJsonAsync<List<PlanDto>>(q, JsonOpts);
    }

    public Task<List<CategoryDto>?> GetCategoriesAsync()
        => _http.GetFromJsonAsync<List<CategoryDto>>("/api/categories", JsonOpts);

    
    public Task<ProfileDto?> GetProfileAsync(Guid personId)
        => _http.GetFromJsonAsync<ProfileDto>($"/api/persons/{personId}/profile", JsonOpts);

    public async Task<(bool Ok, string Message, string? DisplayName)> UpdateProfileAsync(Guid personId, ProfileUpdateRequest body)
    {
        var res = await _http.PutAsJsonAsync($"/api/persons/{personId}/profile", body, JsonOpts);
        var json = await res.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>(JsonOpts);
        var msg = json.TryGetProperty("message", out var m) ? m.GetString() ?? "" : "";
        var name = json.TryGetProperty("displayName", out var d) ? d.GetString() : null;
        return (res.IsSuccessStatusCode, msg, name);
    }

    public Task<List<ContractDto>?> GetContractsAsync(Guid personId)
        => _http.GetFromJsonAsync<List<ContractDto>>($"/api/persons/{personId}/contracts", JsonOpts);

    public Task<List<InstallmentRowDto>?> GetRequestInstallmentsAsync(Guid requestId)
        => _http.GetFromJsonAsync<List<InstallmentRowDto>>($"/api/requests/{requestId}/installments", JsonOpts);

    public Task<List<PaymentRowDto>?> GetRequestPaymentsAsync(Guid requestId)
        => _http.GetFromJsonAsync<List<PaymentRowDto>>($"/api/requests/{requestId}/payments", JsonOpts);

    public Task<List<PaymentRowDto>?> GetPersonPaymentsAsync(Guid personId)
        => _http.GetFromJsonAsync<List<PaymentRowDto>>($"/api/persons/{personId}/payments", JsonOpts);

    public Task<InstallmentPayPreviewDto?> GetInstallmentPayPreviewAsync(Guid installmentId)
        => _http.GetFromJsonAsync<InstallmentPayPreviewDto>($"/api/installments/{installmentId}/pay-preview", JsonOpts);

    public async Task<InstallmentPayResultDto?> PayInstallmentAsync(Guid installmentId, object body)
    {
        var res = await _http.PostAsJsonAsync($"/api/installments/{installmentId}/pay", body, JsonOpts);
        if (!res.IsSuccessStatusCode) return null;
        return await res.Content.ReadFromJsonAsync<InstallmentPayResultDto>(JsonOpts);
    }

    public Task<List<CustomerMessageDto>?> GetMessagesAsync(Guid personId)
        => _http.GetFromJsonAsync<List<CustomerMessageDto>>($"/api/persons/{personId}/messages", JsonOpts);

    public Task<List<ContractDocDto>?> GetRequestContractsAsync(Guid requestId)
        => _http.GetFromJsonAsync<List<ContractDocDto>>($"/api/requests/{requestId}/contracts", JsonOpts);

    public async Task<bool> PutJsonAsync(string url, object body)
    {
        var res = await _http.PutAsJsonAsync(url.StartsWith("/") ? url : "/" + url, body, JsonOpts);
        return res.IsSuccessStatusCode;
    }

    public Task<ContractPrintDto?> GetContractPrintAsync(Guid requestId)
        => _http.GetFromJsonAsync<ContractPrintDto>($"/api/requests/{requestId}/contract-print", JsonOpts);

    public Task<List<RequestDto>?> GetCustomerRequestsAsync(Guid customerId)
        => _http.GetFromJsonAsync<List<RequestDto>>($"/api/requests/customer/{customerId}", JsonOpts);

    public async Task<RequestDto?> GetRequestAsync(Guid id)
    {
        var res = await _http.GetAsync($"/api/requests/{id}");
        if (!res.IsSuccessStatusCode) return null;
        return await res.Content.ReadFromJsonAsync<RequestDto>(JsonOpts);
    }

    public async Task<RequestDto?> CreateRequestAsync(Guid customerId)
    {
        var res = await _http.PostAsJsonAsync("/api/requests", new { customerId }, JsonOpts);
        if (!res.IsSuccessStatusCode) return null;
        return await res.Content.ReadFromJsonAsync<RequestDto>(JsonOpts);
    }

    public async Task<SubmitResultDto?> SubmitRequestAsync(Guid requestId, long? cartTotalRial = null, long? facilityAmountRial = null)
    {
        var res = await _http.PostAsJsonAsync($"/api/requests/{requestId}/submit",
            new { cartTotalRial, facilityAmountRial }, JsonOpts);
        if (!res.IsSuccessStatusCode) return null;
        return await res.Content.ReadFromJsonAsync<SubmitResultDto>(JsonOpts);
    }

    public async Task FinalizeAfterPaymentAsync(Guid requestId, string? trackingCode)
        => await _http.PostAsJsonAsync($"/api/requests/{requestId}/finalize-after-payment",
            new { trackingCode }, JsonOpts);


    public async Task<List<InstallmentDto>?> CalculatePmtAsync(decimal principal, decimal rate, int count)
    {
        var res = await _http.PostAsJsonAsync("/api/installments/calculate",
            new { principal, annualRatePercent = rate, count }, JsonOpts);
        if (!res.IsSuccessStatusCode) return null;
        return await res.Content.ReadFromJsonAsync<List<InstallmentDto>>(JsonOpts);
    }

    public Task<List<GatewayDto>?> GetGatewaysAsync()
        => _http.GetFromJsonAsync<List<GatewayDto>>("/api/payment/gateways", JsonOpts);

    public async Task<(bool Ok, string? Tracking, string Message)> PayAsync(string gatewayCode, decimal amount)
    {
        var res = await _http.PostAsJsonAsync("/api/payment/pay", new { gatewayCode, amount }, JsonOpts);
        var body = await res.Content.ReadFromJsonAsync<PayResponse>(JsonOpts);
        return (res.IsSuccessStatusCode, body?.TrackingCode, body?.Message ?? "");
    }

    public Task<List<PlanDto>?> AdminPlansAsync()
        => _http.GetFromJsonAsync<List<PlanDto>>("/api/admin/plans", JsonOpts);

    public Task<List<CategoryDto>?> AdminCategoriesAsync()
        => _http.GetFromJsonAsync<List<CategoryDto>>("/api/admin/categories", JsonOpts);

    public async Task<ProductSearchResult?> GetProductsAsync(
        string? categoryCode = null, Guid? categoryId = null, string? search = null,
        string? sort = null, int skip = 0, int take = 12, string? filters = null)
    {
        var qs = new List<string> { $"skip={skip}", $"take={take}" };
        if (categoryId is Guid cid) qs.Add($"categoryId={cid}");
        if (!string.IsNullOrWhiteSpace(categoryCode)) qs.Add($"categoryCode={Uri.EscapeDataString(categoryCode)}");
        if (!string.IsNullOrWhiteSpace(search)) qs.Add($"search={Uri.EscapeDataString(search)}");
        if (!string.IsNullOrWhiteSpace(sort)) qs.Add($"sort={Uri.EscapeDataString(sort)}");
        if (!string.IsNullOrWhiteSpace(filters)) qs.Add($"filters={Uri.EscapeDataString(filters)}");
        return await _http.GetFromJsonAsync<ProductSearchResult>($"/api/products?{string.Join('&', qs)}", JsonOpts);
    }

    public async Task<ProductDetailDto?> GetProductAsync(Guid id)
    {
        var res = await _http.GetAsync($"/api/products/{id}");
        if (!res.IsSuccessStatusCode) return null;
        return await res.Content.ReadFromJsonAsync<ProductDetailDto>(JsonOpts);
    }
    public async Task<(bool Ok, string Message)> HoldReservationsAsync(Guid requestId, Guid customerId, object items)
    {
        var res = await _http.PostAsJsonAsync("/api/reservations/hold", new
        {
            requestId,
            customerId,
            items
        }, JsonOpts);
        var body = await res.Content.ReadAsStringAsync();
        if (!res.IsSuccessStatusCode)
            return (false, body);
        return (true, body);
    }


    public Task<List<AttributeDefinitionDto>?> GetProductAttributesAsync(Guid? categoryId = null, bool filterableOnly = false)
    {
        var q = $"/api/product-attributes?filterableOnly={filterableOnly}";
        if (categoryId is Guid cid) q += $"&categoryId={cid}";
        return _http.GetFromJsonAsync<List<AttributeDefinitionDto>>(q, JsonOpts);
    }

    private record ApiMessage(string? Message);
    private record TokenResponse(bool Success, string? Token, string? Message);
    private record PayResponse(bool Success, string? TrackingCode, string? Message);

    public Task<SayyadInquiryDto?> SayyadInquireAsync(object body)
        => PostJsonAsync<SayyadInquiryDto>("/api/sayyad/inquire", body);

    public Task<CollateralValidationDto?> ValidateCollateralsAsync(Guid requestId)
        => PostJsonAsync<CollateralValidationDto>($"/api/requests/{requestId}/collaterals/validate", new { });

    public Task<RequestCollateralDto?> UpsertCollateralAsync(Guid requestId, object body)
        => PostJsonAsync<RequestCollateralDto>($"/api/requests/{requestId}/collaterals", body);

    private async Task<T?> PostJsonAsync<T>(string url, object body)
    {
        var res = await _http.PostAsJsonAsync(url, body, JsonOpts);
        if (!res.IsSuccessStatusCode) return default;
        return await res.Content.ReadFromJsonAsync<T>(JsonOpts);
    }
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
    public string? AllowedCategoryCodes { get; set; }
    public string? CustomerDisplayTitle { get; set; }
    public int HumanReviewDays { get; set; }
    public string? DocumentGroupMode { get; set; }
    public int? DocumentMinTotalWeight { get; set; }
    public string? CollateralGroupMode { get; set; }
    public int? CollateralMinTotalWeight { get; set; }
    public List<PlanCollateralApiDto>? Collaterals { get; set; }
    public List<PlanDocumentApiDto>? Documents { get; set; }
    public List<PlanGroupReqApiDto>? GroupRequirements { get; set; }
}

public class PlanCollateralApiDto
{
    public Guid Id { get; set; }
    public string? CollateralType { get; set; }
    public string? Title { get; set; }
    public int MinCount { get; set; } = 1;
    public int? MaxCount { get; set; }
    public string? GroupCode { get; set; }
    public int Weight { get; set; } = 1;
    public bool IsMandatory { get; set; } = true;
    public decimal? MultiplierOfFacility { get; set; }
    public string? AlternativeGroupCode { get; set; }
    public long? MinAmountRial { get; set; }
    public string? Conditions { get; set; }
}

public class PlanDocumentApiDto
{
    public Guid Id { get; set; }
    public string? DocumentType { get; set; }
    public string? Title { get; set; }
    public bool IsMandatory { get; set; } = true;
    public string? GroupCode { get; set; }
    public int Weight { get; set; } = 1;
    public string? Description { get; set; }
}

public class PlanGroupReqApiDto
{
    public Guid Id { get; set; }
    public string? Kind { get; set; }
    public string? GroupCode { get; set; }
    public int MinCount { get; set; }
    public string? Description { get; set; }
}

public class InquiryPackageDetailDto
{
    public Guid Id { get; set; }
    public string? Code { get; set; }
    public string? Title { get; set; }
    public List<InquiryPackageItemApiDto>? Items { get; set; }
    public List<InquiryPackageRuleApiDto>? Rules { get; set; }
}

public class InquiryPackageItemApiDto
{
    public Guid Id { get; set; }
    public Guid InquiryDefinitionId { get; set; }
    public string? Code { get; set; }
    public string? Title { get; set; }
    public decimal? Cost { get; set; }
    public string? OwnerOrganization { get; set; }
    public int ValidityMinutes { get; set; }
    public bool IsMandatory { get; set; }
}

public class InquiryPackageRuleApiDto
{
    public Guid Id { get; set; }
    public string? InquiryCode { get; set; }
    public string? OutputKey { get; set; }
    public string? OperatorName { get; set; }
    public string? ExpectedValue { get; set; }
    public string? ExpectedValueTo { get; set; }
    public string? Description { get; set; }
    public bool IsMandatory { get; set; }
}


public record CategoryDto(Guid Id, string? Code, string? Title, bool IsActive, int DisplayOrder, bool IsLeaf);

public record RequestDto(
    Guid Id, string? RequestNumber, DateTime CreatedAt, decimal? RequestedAmount,
    string? Status, Guid? ProductCategoryId, Guid? SelectedPlanId,
    int? InstallmentCount, decimal? InterestRate,
    DateTime? HumanReviewDeadlineAt = null,
    long? CartTotalRial = null,
    long? FacilityAmountRial = null,
    long? RemainingPayableRial = null);

public record SubmitResultDto(
    string? Message,
    string? RequestNumber,
    string? Status,
    int HumanReviewDays,
    DateTime? HumanReviewDeadlineAt,
    long CartTotalRial,
    long FacilityAmountRial,
    long RemainingPayableRial,
    bool RequiresHumanReview,
    bool RequiresImmediatePayment);

public record InstallmentDto(int Number, DateOnly DueDate, decimal Principal, decimal Interest, decimal Payment, decimal RemainingPrincipal);
public record GatewayDto(string Code, string Title);


public record ProductSearchResult(int Total, List<ProductListItemDto> Items);
public record ProductListItemDto(
    Guid Id, string Title, string? Code, string? Brand, decimal? Price,
    int? ModelYear, string? ColorName, Guid CategoryId, string? CategoryCode,
    string? PrimaryImageUrl, string? ExternalUrl, bool IsAmazing, bool IsForYou, bool IsClearance);
public record ProductMediaDto(Guid Id, string Url, string MediaType, string? Title, int DisplayOrder, bool IsPrimary);
public record ProductAttributeDto(
    Guid DefinitionId, string Code, string Title, string ValueType, string? Unit,
    bool IsFilterable, bool IsSortable, string? DisplayValue,
    string? ValueText, decimal? ValueNumber, bool? ValueBoolean, DateTime? ValueDate,
    string? ValueLookupKey, string? LookupTableName);
public record ProductDetailDto(
    Guid Id, string Title, string? Code, string? Description, string? Brand, decimal? Price,
    int? ModelYear, string? ColorName, Guid CategoryId, string? CategoryCode, string? CategoryTitle,
    string? ExternalUrl, bool IsAmazing, bool IsForYou, bool IsClearance,
    List<ProductMediaDto> Media, List<ProductAttributeDto> Attributes);
public record AttributeDefinitionDto(
    Guid Id, string Code, string Title, string Scope, Guid? ProductCategoryId, string ValueType,
    string? LookupTableName, string? LookupDataMember, string? LookupDisplayMember,
    Guid? FormulaParameterId, bool IsFilterable, bool IsSortable, bool IsRequired,
    int DisplayOrder, string? Unit, decimal? MinValue, decimal? MaxValue);


public record ProfileDto(
    Guid Id, string? FirstName, string? LastName, string? NationalId,
    DateOnly? BirthDate, string? MobileNumber, string? Email,
    string? Address, string? PostalCode, string? Iban,
    Guid? LastIdentityInquiryId, bool IdentityLocked, bool HasPassword);

public record ProfileUpdateRequest(
    string? FirstName, string? LastName, string? NationalId, DateOnly? BirthDate,
    string? Email, string? Address, string? PostalCode, string? Iban, string? NewPassword);

public record ContractDto(
    Guid Id, string? RequestNumber, string? Status, DateTime? ContractDate,
    decimal? RequestedAmount, decimal? ApprovedAmount, long? FacilityAmountRial,
    int? InstallmentCount, decimal? InterestRate);

public record InstallmentRowDto(
    Guid Id, int InstallmentNumber, DateOnly DueDate,
    decimal PrincipalAmount, decimal InterestAmount, decimal TotalAmount,
    decimal PaidAmount, decimal PenaltyAmount, string? Status, DateTime? PaidAt);

public record PaymentRowDto(
    Guid Id, decimal Amount, string? Status, string? TrackingCode,
    DateTime? PaidAt, string? Description,
    Guid? RequestId = null, string? RequestNumber = null,
    Guid? InstallmentId = null, int? InstallmentNumber = null,
    string? Purpose = null, string? MethodType = null,
    string? ChequeStatus = null, string? ChequeNumber = null,
    int? DaysLate = null, decimal PenaltyCalculated = 0);

public record InstallmentPayPreviewDto(
    Guid InstallmentId, int InstallmentNumber, DateOnly DueDate,
    decimal TotalAmount, decimal PaidAmount, decimal Remain,
    int DaysLate, decimal Penalty, decimal Payable, double InterestRate, string? Formula);

public record InstallmentPayResultDto(
    Guid PaymentId, string? Track, decimal PayAmount,
    decimal AppliedInstallment, decimal AppliedPenalty,
    string? InstallmentStatus, decimal PaidAmount);

public record CustomerMessageDto(
    Guid Id, Guid? RequestId, string? MessageType, string? Title, string? Body,
    bool IsRead, DateTime? ReadAt, string? ActionUrl, DateTime CreatedAt);

public record ContractDocDto(
    Guid Id, string? Title, string? FileUrl, string? ContentType, long FileSizeBytes,
    bool IsElectronicallySigned, string? SignatureProvider, string? SignatureTrackingCode,
    DateTime? SignedAtUtc, string? SignerFullName, string? SignerNationalId);

public record ContractPrintDto(
    string? Title, string? Html, string? RequestNumber, bool Signed, string? SignatureCode);

public record SayyadInquiryDto(
    bool Success, string? SayyadId, string? Status, string? IssuerName, string? IssuerNationalId,
    long? AmountRial, DateOnly? DueDate, string? BankName, string? BankCode, string? Serial, string? Message);

public record CollateralValidationDto(bool IsValid, List<string>? Errors, List<string>? Warnings);

public record RequestCollateralDto(
    Guid Id, string? CollateralType, string? Title, string? Status,
    string? SayyadId, string? SayyadStatus, long? ChequeAmountRial, DateOnly? ChequeDueDate,
    bool GuarantorPackagePassed);
