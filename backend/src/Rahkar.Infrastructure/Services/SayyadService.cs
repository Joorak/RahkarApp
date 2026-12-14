using System.Text.Json;

namespace Rahkar.Infrastructure.Services;

/// <summary>
/// یکپارچه‌سازی با سامانه صیاد بانک مرکزی (شبیه‌سازی واقعی برای محیط توسعه).
/// در production با سرویس بانکی/API رسمی جایگزین می‌شود.
/// </summary>
public interface ISayyadService
{
    Task<SayyadInquiryResult> InquireAsync(string sayyadId, string? nationalId, CancellationToken ct = default);
    Task<SayyadRegisterResult> RegisterReceiptAsync(SayyadRegisterRequest req, CancellationToken ct = default);
    Task<SayyadTransferResult> RegisterTransferAsync(string sayyadId, string fromNationalId, string toNationalId, CancellationToken ct = default);
}

public sealed class SayyadInquiryResult
{
    public bool Success { get; set; }
    public string? SayyadId { get; set; }
    public string? Status { get; set; } // Registered | Accepted | Rejected | Bounced | Locked
    public string? IssuerName { get; set; }
    public string? IssuerNationalId { get; set; }
    public long? AmountRial { get; set; }
    public DateOnly? DueDate { get; set; }
    public string? BankName { get; set; }
    public string? BankCode { get; set; }
    public string? Serial { get; set; }
    public string? Message { get; set; }
    public string? RawJson { get; set; }
}

public sealed class SayyadRegisterRequest
{
    public string SayyadId { get; set; } = "";
    public string ReceiverNationalId { get; set; } = "";
    public string? ReceiverName { get; set; }
    public long AmountRial { get; set; }
    public DateOnly DueDate { get; set; }
    public string? Description { get; set; }
}

public sealed class SayyadRegisterResult
{
    public bool Success { get; set; }
    public string? TrackingCode { get; set; }
    public string? Status { get; set; }
    public string? Message { get; set; }
}

public sealed class SayyadTransferResult
{
    public bool Success { get; set; }
    public string? TrackingCode { get; set; }
    public string? Message { get; set; }
}

public sealed class SayyadService : ISayyadService
{
    public Task<SayyadInquiryResult> InquireAsync(string sayyadId, string? nationalId, CancellationToken ct = default)
    {
        sayyadId = new string((sayyadId ?? "").Where(char.IsDigit).ToArray());
        if (sayyadId.Length < 16)
        {
            return Task.FromResult(new SayyadInquiryResult
            {
                Success = false,
                Message = "شناسه صیاد باید حداقل ۱۶ رقم باشد.",
                Status = "Rejected"
            });
        }

        // شبیه‌سازی: رقم آخر وضعیت را تعیین می‌کند
        var last = sayyadId[^1] - '0';
        var status = last switch
        {
            0 or 1 => "Bounced",
            2 => "Rejected",
            3 => "Locked",
            _ => "Registered"
        };

        var amount = 10_000_000L + (long)(last + 1) * 5_000_000L;
        var due = DateOnly.FromDateTime(DateTime.Today.AddMonths(1 + last % 3));
        var banks = new[] { ("ملی", "017"), ("ملت", "012"), ("صادرات", "019"), ("پارسیان", "054") };
        var bank = banks[last % banks.Length];

        var result = new SayyadInquiryResult
        {
            Success = status is "Registered" or "Accepted",
            SayyadId = sayyadId,
            Status = status == "Registered" ? "Accepted" : status,
            IssuerName = "صادرکننده نمونه",
            IssuerNationalId = nationalId ?? "0012345678",
            AmountRial = amount,
            DueDate = due,
            BankName = bank.Item1,
            BankCode = bank.Item2,
            Serial = sayyadId[^8..],
            Message = status switch
            {
                "Bounced" => "چک در سامانه صیاد با وضعیت برگشتی ثبت شده است.",
                "Rejected" => "شناسه صیاد معتبر نیست یا رد شده است.",
                "Locked" => "چک در وضعیت مسدود/توقیف است.",
                _ => "استعلام صیاد با موفقیت انجام شد."
            }
        };
        result.RawJson = JsonSerializer.Serialize(result);
        return Task.FromResult(result);
    }

    public Task<SayyadRegisterResult> RegisterReceiptAsync(SayyadRegisterRequest req, CancellationToken ct = default)
    {
        var id = new string((req.SayyadId ?? "").Where(char.IsDigit).ToArray());
        if (id.Length < 16)
            return Task.FromResult(new SayyadRegisterResult { Success = false, Message = "شناسه صیاد نامعتبر" });

        // نمی‌توان چک برگشتی را ثبت وصول کرد
        if (id[^1] is '0' or '1')
            return Task.FromResult(new SayyadRegisterResult
            {
                Success = false,
                Status = "Bounced",
                Message = "ثبت وصول برای چک برگشتی در صیاد مجاز نیست."
            });

        return Task.FromResult(new SayyadRegisterResult
        {
            Success = true,
            Status = "Registered",
            TrackingCode = $"SYD-RCV-{DateTime.Now:yyMMddHHmmss}{Random.Shared.Next(10,99)}",
            Message = "ثبت دریافت در صیاد با موفقیت انجام شد."
        });
    }

    public Task<SayyadTransferResult> RegisterTransferAsync(string sayyadId, string fromNationalId, string toNationalId, CancellationToken ct = default)
    {
        var id = new string((sayyadId ?? "").Where(char.IsDigit).ToArray());
        if (id.Length < 16)
            return Task.FromResult(new SayyadTransferResult { Success = false, Message = "شناسه صیاد نامعتبر" });

        return Task.FromResult(new SayyadTransferResult
        {
            Success = true,
            TrackingCode = $"SYD-TRF-{DateTime.Now:yyMMddHHmmss}",
            Message = "ثبت انتقال در صیاد انجام شد."
        });
    }
}
