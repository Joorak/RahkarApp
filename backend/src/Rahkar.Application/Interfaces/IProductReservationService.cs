namespace Rahkar.Application.Interfaces;

public record ReservationItemDto(
    Guid? ProductId,
    string? ExternalItemCode,
    string Title,
    int Quantity,
    long UnitPriceRial,
    bool IsPartner,
    Guid? PartnerId);

public record ReservationDto(
    Guid Id,
    Guid? RequestId,
    Guid? ProductId,
    string? ExternalItemCode,
    string Title,
    int Quantity,
    string Status,
    DateTime HeldAtUtc,
    DateTime ExpiresAtUtc,
    string? PartnerStatusCode,
    string UnlockToken);

public interface IProductReservationService
{
    /// <summary>قفل سبد برای درخواست — TTL از تنظیمات (پیش‌فرض N روز)</summary>
    Task<(bool Ok, string Message, List<ReservationDto> Items)> HoldCartAsync(
        Guid requestId, Guid customerId, IReadOnlyList<ReservationItemDto> items, CancellationToken ct = default);

    Task<(bool Ok, string Message)> ReleaseAsync(Guid reservationId, string reason, CancellationToken ct = default);

    /// <summary>وب‌هوک پارتنر برای اعلام آزاد شدن کالا</summary>
    Task<(bool Ok, string Message)> PartnerUnlockAsync(string unlockToken, string? partnerRef, CancellationToken ct = default);

    /// <summary>انقضای خودکار قفل‌های گذشته</summary>
    Task<int> ExpireOverdueAsync(CancellationToken ct = default);

    Task<List<ReservationDto>> GetByRequestAsync(Guid requestId, CancellationToken ct = default);

    /// <summary>پس از ثبت نهایی درخواست: Held → Confirmed و کاهش موجودی قطعی</summary>
    Task<(bool Ok, string Message)> ConfirmForRequestAsync(Guid requestId, CancellationToken ct = default);

    /// <summary>آیا کالا برای فروش آزاد است؟</summary>
    Task<(bool Available, string Message)> IsProductAvailableAsync(Guid productId, int quantity = 1, CancellationToken ct = default);
}


public interface IProductAttributeUniquenessService
{
    /// <summary>بررسی یکتایی مقدار خصوصیت‌های IsUnique هنگام ثبت/ویرایش کالا</summary>
    Task<(bool Ok, string? Error)> ValidateUniqueAttributesAsync(
        Guid productId, IReadOnlyDictionary<Guid, string> attributeValues, CancellationToken ct = default);
}
