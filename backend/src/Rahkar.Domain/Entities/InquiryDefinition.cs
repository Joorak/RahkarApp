using Rahkar.Domain.Common;

namespace Rahkar.Domain.Entities;

public enum InquiryResultKind
{
    BooleanYesNo = 0,
    Number = 1,
    Text = 2,
    Date = 3,
    JsonObject = 4,
    ListItem = 5
}

public enum ApiCredentialKind
{
    None = 0,
    BearerToken = 1,
    BasicAuth = 2,
    ApiKeyHeader = 3,
    Certificate = 4
}

/// <summary>تعریف استعلامات (APIهای درون و برون سازمانی)</summary>
public class InquiryDefinition : BaseEntity
{
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? CustomerDisplayTitle { get; set; }
    public string? ApiUrl { get; set; }
    public string ResultType { get; set; } = "Json";
    public InquiryResultKind ResultKind { get; set; } = InquiryResultKind.JsonObject;
    public int ValidityMinutes { get; set; } = 1440;
    public string? RequiredParameters { get; set; }
    public string? AuthTokenConfig { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsInternal { get; set; } = false;
    public decimal? Cost { get; set; }
    public string? OwnerOrganization { get; set; }
    public ApiCredentialKind CredentialKind { get; set; } = ApiCredentialKind.None;
    public Guid? CredentialId { get; set; }
    public bool CanReusePreviousResult { get; set; } = true;
    public string HttpMethod { get; set; } = "GET";
    public string? ResultJsonPath { get; set; }
    public virtual ApiCredential? Credential { get; set; }
}

public class ApiCredential : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public ApiCredentialKind Kind { get; set; } = ApiCredentialKind.BearerToken;
    public string? Username { get; set; }
    public string? Secret { get; set; }
    public string? HeaderName { get; set; }
    public bool IsActive { get; set; } = true;
}

public class SmsTemplate : BaseEntity
{
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public string BodyTemplate { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class ChequeStatusHistory : BaseEntity
{
    public Guid PaymentTransactionId { get; set; }
    public ChequeStatus? FromStatus { get; set; }
    public ChequeStatus ToStatus { get; set; }
    public string? Note { get; set; }
    public string? ChangedBy { get; set; }
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
    public virtual PaymentTransaction? Payment { get; set; }
}
