using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Rahkar.Application.Interfaces;
using Rahkar.Domain.Entities;
using Rahkar.Infrastructure.Persistence;

namespace Rahkar.Infrastructure.Services;

/// <summary>
/// رزرو نرم (Soft Hold) کالا — الگوی رایج در لیزینگ و مارکت‌پلیس:
/// 1) در شروع درخواست، اقلام برای N روز قفل می‌شوند
/// 2) برای پارتنر کد وضعیت Pending + UnlockToken ارسال می‌شود
/// 3) انقضای TTL یا وب‌هوک پارتنر قفل را برمی‌دارد
/// 4) با عقد قرارداد، وضعیت Confirmed می‌شود
/// </summary>
public class ProductReservationService(ApplicationDbContext db, IConfiguration config) : IProductReservationService
{
    private int HoldDays => Math.Max(1, config.GetValue("Reservation:HoldDays", 3));

    public async Task<(bool Ok, string Message, List<ReservationDto> Items)> HoldCartAsync(
        Guid requestId, Guid customerId, IReadOnlyList<ReservationItemDto> items, CancellationToken ct = default)
    {
        await ExpireOverdueAsync(ct);

        if (items.Count == 0)
            return (false, "سبد خالی است", new());

        var expires = DateTime.UtcNow.AddDays(HoldDays);
        var created = new List<ProductReservation>();

        foreach (var item in items)
        {
            if (item.ProductId is Guid pid)
            {
                // قبلاً به‌صورت قطعی فروخته/تخصیص شده؟
                var alreadySold = await db.ProductReservations.AnyAsync(r =>
                    r.ProductId == pid && r.Status == ReservationStatus.Confirmed, ct);
                if (alreadySold)
                    return (false, $"کالای «{item.Title}» قبلاً در تسهیلات دیگری قطعی شده و قابل رزرو نیست.", new());

                var product = await db.Products.FirstOrDefaultAsync(p => p.Id == pid, ct);
                if (product is not null)
                {
                    var available = product.StockQuantity - product.HeldQuantity;
                    if (available < item.Quantity)
                        return (false, $"موجودی کافی نیست برای «{product.Title}» (آزاد: {available})", new());
                    product.HeldQuantity += item.Quantity;
                }

                // جلوگیری از قفل مضاعف فعال روی همین درخواست+کالا
                var exists = await db.ProductReservations.AnyAsync(r =>
                    r.RequestId == requestId && r.ProductId == pid && r.Status == ReservationStatus.Held, ct);
                if (exists) continue;

                var res = new ProductReservation
                {
                    RequestId = requestId,
                    CustomerId = customerId,
                    ProductId = pid,
                    ExternalItemCode = pid.ToString("N"),
                    Source = product is null ? ReservationSource.Partner : ReservationSource.OwnInventory,
                    Status = ReservationStatus.Held,
                    Title = product?.Title ?? item.Title,
                    Quantity = item.Quantity,
                    UnitPriceRial = item.UnitPriceRial > 0 ? item.UnitPriceRial : (long)(product?.Price ?? 0),
                    HeldAtUtc = DateTime.UtcNow,
                    ExpiresAtUtc = expires,
                    PartnerStatusCode = product is null ? "Pending" : null
                };
                db.ProductReservations.Add(res);
                created.Add(res);
            }
            else
            {
                // کالای پارتنر — قفل منطقی + کد Pending برای سیستم ثالث
                var res = new ProductReservation
                {
                    RequestId = requestId,
                    CustomerId = customerId,
                    ExternalItemCode = item.ExternalItemCode,
                    PartnerId = item.PartnerId,
                    Source = ReservationSource.Partner,
                    Status = ReservationStatus.Held,
                    Title = item.Title,
                    Quantity = item.Quantity,
                    UnitPriceRial = item.UnitPriceRial,
                    HeldAtUtc = DateTime.UtcNow,
                    ExpiresAtUtc = expires,
                    PartnerStatusCode = "Pending"
                };
                db.ProductReservations.Add(res);
                created.Add(res);
            }
        }

        await db.SaveChangesAsync(ct);
        return (true, $"قفل {HoldDays} روزه ثبت شد", created.Select(Map).ToList());
    }

    public async Task<(bool Ok, string Message)> ReleaseAsync(Guid reservationId, string reason, CancellationToken ct = default)
    {
        var r = await db.ProductReservations.FirstOrDefaultAsync(x => x.Id == reservationId, ct);
        if (r is null) return (false, "رزرو یافت نشد");
        if (r.Status != ReservationStatus.Held) return (false, "رزرو فعال نیست");

        await ReleaseCore(r, reason.Contains("partner", StringComparison.OrdinalIgnoreCase)
            ? ReservationStatus.ReleasedByPartner
            : ReservationStatus.ReleasedManual, ct);
        await db.SaveChangesAsync(ct);
        return (true, "قفل برداشته شد");
    }

    public async Task<(bool Ok, string Message)> PartnerUnlockAsync(string unlockToken, string? partnerRef, CancellationToken ct = default)
    {
        var r = await db.ProductReservations.FirstOrDefaultAsync(x => x.UnlockToken == unlockToken, ct);
        if (r is null) return (false, "توکن نامعتبر");
        if (r.Status != ReservationStatus.Held) return (true, "قبلاً آزاد شده");

        r.Notes = (r.Notes ?? "") + $" | partnerRef={partnerRef}";
        await ReleaseCore(r, ReservationStatus.ReleasedByPartner, ct);
        await db.SaveChangesAsync(ct);
        return (true, "قفل پارتنر آزاد شد");
    }

    public async Task<int> ExpireOverdueAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var list = await db.ProductReservations
            .Where(r => r.Status == ReservationStatus.Held && r.ExpiresAtUtc < now)
            .ToListAsync(ct);
        foreach (var r in list)
            await ReleaseCore(r, ReservationStatus.ReleasedExpired, ct);
        if (list.Count > 0) await db.SaveChangesAsync(ct);
        return list.Count;
    }

    public async Task<List<ReservationDto>> GetByRequestAsync(Guid requestId, CancellationToken ct = default)
    {
        await ExpireOverdueAsync(ct);
        var list = await db.ProductReservations.Where(r => r.RequestId == requestId).ToListAsync(ct);
        return list.Select(Map).ToList();
    }


    public async Task<(bool Ok, string Message)> ConfirmForRequestAsync(Guid requestId, CancellationToken ct = default)
    {
        var list = await db.ProductReservations
            .Where(r => r.RequestId == requestId && r.Status == ReservationStatus.Held)
            .ToListAsync(ct);

        if (list.Count == 0)
            return (true, "رزرو فعالی برای تأیید نبود (احتمالاً سبد خالی یا قبلاً تأیید شده)");

        foreach (var r in list)
        {
            if (r.ProductId is Guid pid)
            {
                var product = await db.Products.FirstOrDefaultAsync(x => x.Id == pid, ct);
                if (product is not null)
                {
                    // موجودی قفل‌شده را به فروش قطعی تبدیل کن
                    product.HeldQuantity = Math.Max(0, product.HeldQuantity - r.Quantity);
                    product.StockQuantity = Math.Max(0, product.StockQuantity - r.Quantity);
                }
            }
            r.Status = ReservationStatus.Confirmed;
            r.ReleasedAtUtc = null;
            r.ExpiresAtUtc = DateTime.UtcNow.AddYears(50); // دیگر منقضی نشود
            if (r.Source == ReservationSource.Partner)
                r.PartnerStatusCode = "Sold";
            r.Notes = (r.Notes ?? "") + " | Confirmed on final submit";
        }

        await db.SaveChangesAsync(ct);
        return (true, $"{list.Count} قلم کالا به‌صورت قطعی قفل/فروش شد");
    }

    public async Task<(bool Available, string Message)> IsProductAvailableAsync(
        Guid productId, int quantity = 1, CancellationToken ct = default)
    {
        await ExpireOverdueAsync(ct);

        // اگر رزرو Confirmed روی این کالا باشد → غیرقابل فروش
        var confirmed = await db.ProductReservations.AnyAsync(r =>
            r.ProductId == productId && r.Status == ReservationStatus.Confirmed, ct);
        if (confirmed)
            return (false, "این کالا در فرآیند تسهیلات به مشتری دیگری تخصیص یافته و قابل خرید نیست.");

        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == productId, ct);
        if (product is null)
            return (true, "کالای دمو (خارج از انبار سیستم) — محدودیت موجودی اعمال نشد");

        if (product.StockQuantity <= 0)
            return (false, "کالا ناموجود است.");

        var free = product.StockQuantity - product.HeldQuantity;
        if (free < quantity)
            return (false, $"موجودی آزاد کافی نیست (آزاد: {free}).");

        return (true, "موجود");
    }

    private async Task ReleaseCore(ProductReservation r, ReservationStatus status, CancellationToken ct)
    {
        if (r.Status != ReservationStatus.Held) return; // Confirmed را هرگز آزاد نکن
        if (r.ProductId is Guid pid)
        {
            var p = await db.Products.FirstOrDefaultAsync(x => x.Id == pid, ct);
            if (p is not null)
                p.HeldQuantity = Math.Max(0, p.HeldQuantity - r.Quantity);
        }
        r.Status = status;
        r.ReleasedAtUtc = DateTime.UtcNow;
        if (r.Source == ReservationSource.Partner)
            r.PartnerStatusCode = status == ReservationStatus.Confirmed ? "Sold" : "Released";
    }

    private static ReservationDto Map(ProductReservation r) => new(
        r.Id, r.RequestId, r.ProductId, r.ExternalItemCode, r.Title, r.Quantity,
        r.Status.ToString(), r.HeldAtUtc, r.ExpiresAtUtc, r.PartnerStatusCode, r.UnlockToken);
}

public class ProductAttributeUniquenessService(ApplicationDbContext db) : IProductAttributeUniquenessService
{
    public async Task<(bool Ok, string? Error)> ValidateUniqueAttributesAsync(
        Guid productId, IReadOnlyDictionary<Guid, string> attributeValues, CancellationToken ct = default)
    {
        if (attributeValues.Count == 0) return (true, null);

        var defIds = attributeValues.Keys.ToList();
        var uniqueDefs = await db.ProductAttributeDefinitions
            .Where(d => defIds.Contains(d.Id) && d.IsUnique && d.IsActive)
            .ToListAsync(ct);

        foreach (var def in uniqueDefs)
        {
            if (!attributeValues.TryGetValue(def.Id, out var val) || string.IsNullOrWhiteSpace(val))
                continue;

            var conflict = await db.ProductAttributeValues
                .Where(v => v.AttributeDefinitionId == def.Id
                            && v.ProductId != productId
                            && (v.ValueText == val || v.ValueLookupKey == val))
                .Select(v => v.ProductId)
                .FirstOrDefaultAsync(ct);

            if (conflict != Guid.Empty)
                return (false, $"مقدار «{val}» برای خصوصیت یکتای «{def.Title}» قبلاً برای کالای دیگری ثبت شده است.");
        }
        return (true, null);
    }
}
