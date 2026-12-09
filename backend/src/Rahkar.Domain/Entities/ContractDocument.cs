using Rahkar.Domain.Common;

namespace Rahkar.Domain.Entities;

/// <summary>
/// سند قرارداد PDF با امکان امضای الکترونیک
/// </summary>
public class ContractDocument : BaseEntity
{
    public Guid RequestId { get; set; }
    public string Title { get; set; } = "قرارداد تسهیلات";
    /// <summary>مسیر نسبی فایل PDF در wwwroot یا storage</summary>
    public string FileUrl { get; set; } = string.Empty;
    public string? ContentType { get; set; } = "application/pdf";
    public long FileSizeBytes { get; set; }

    public bool IsElectronicallySigned { get; set; }
    public string? SignatureProvider { get; set; }
    public string? SignatureTrackingCode { get; set; }
    public DateTime? SignedAtUtc { get; set; }
    public string? SignerNationalId { get; set; }
    public string? SignerFullName { get; set; }

    public virtual FacilityRequest? Request { get; set; }
}
