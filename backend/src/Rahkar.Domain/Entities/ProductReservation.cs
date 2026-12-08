using Rahkar.Domain.Common;

namespace Rahkar.Domain.Entities;

/// <summary>
/// وضعیت رزرو/قفل کالا در فرآیند تسهیلات (الگوی Soft Hold).
/// مشابه عمل‌کرد فروشگاه‌های بزرگ و لیزینگ: قفل موقت با TTL، آزادسازی خودکار یا دستی.
/// </summary>
public enum ReservationStatus
{
    /// <summary>قفل فعال — کالا برای دیگران قابل فروش قطعی نیست</summary>
    Held = 0,
    /// <summary>تبدیل به فروش قطعی / تخصیص به قرارداد</summary>
    Confirmed = 1,
    /// <summary>آزاد شده توسط سیستم (انقضای TTL)</summary>
    ReleasedExpired = 2,
    /// <summary>آزاد شده توسط مشتری یا اپراتور</summary>
    ReleasedManual = 3,
    /// <summary>آزاد توسط پارتنر (وب‌هوک)</summary>
    ReleasedByPartner = 4,
    /// <summary>لغو درخواست</summary>
    Cancelled = 5
}

/// <summary>
/// منبع کالای رزرو شده
/// </summary>
public enum ReservationSource
{
    /// <summary>کالای موجودی شرکت راهکار</summary>
    OwnInventory = 0,
    /// <summary>کالای شرکت ثالث / فروشگاه پارتنر</summary>
    Partner = 1
}

/// <summary>
/// رکورد قفل/رزرو کالا برای یک درخواست تسهیلات.
/// </summary>
public class ProductReservation : BaseEntity
{
    public Guid? RequestId { get; set; }
    public Guid? CustomerId { get; set; }

    /// <summary>شناسه کالای داخلی (اگر OwnInventory)</summary>
    public Guid? ProductId { get; set; }

    /// <summary>کد یکتای خارجی نزد پارتنر (شاسی، SKU، ...)</summary>
    public string? ExternalItemCode { get; set; }

    /// <summary>شناسه پارتنر / تأمین‌کننده</summary>
    public Guid? PartnerId { get; set; }

    public ReservationSource Source { get; set; } = ReservationSource.OwnInventory;
    public ReservationStatus Status { get; set; } = ReservationStatus.Held;

    public string Title { get; set; } = "";
    public int Quantity { get; set; } = 1;
    public long UnitPriceRial { get; set; }

    /// <summary>شروع قفل</summary>
    public DateTime HeldAtUtc { get; set; } = DateTime.UtcNow;
    /// <summary>پایان قفل (TTL)</summary>
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? ReleasedAtUtc { get; set; }

    /// <summary>کد وضعیت ارسالی به پارتنر (مثلاً Pending)</summary>
    public string? PartnerStatusCode { get; set; }
    /// <summary>توکن یکتا برای وب‌هوک آزادسازی توسط پارتنر</summary>
    public string UnlockToken { get; set; } = Guid.NewGuid().ToString("N");

    public string? Notes { get; set; }

    public virtual FacilityRequest? Request { get; set; }
    public virtual Product? Product { get; set; }
    public virtual Person? Customer { get; set; }
}
