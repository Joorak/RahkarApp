namespace Rahkar.UI.Services;

/// <summary>
/// قلم سبد ورودی ویزارد تسهیلات.
/// شناسه کالا اختیاری است (کالای خارجی / دستی در فاز بعد).
/// قیمت‌ها به تومان در UI؛ در صورت نیاز به API به ریال تبدیل می‌شود.
/// </summary>
public sealed class WizardCartItem
{
    /// <summary>شناسه کالا در کاتالوگ (اختیاری)</summary>
    public Guid? ProductId { get; set; }
    /// <summary>کد گروه کالا برای فیلتر طرح‌ها</summary>
    public string? CategoryCode { get; set; }
    public string Title { get; set; } = "";
    public string? Brand { get; set; }
    public string? ModelYear { get; set; }
    public string? Color { get; set; }
    /// <summary>قیمت واحد قبل از تخفیف (تومان)</summary>
    public long UnitPriceToman { get; set; }
    /// <summary>درصد تخفیف ۰ تا ۱۰۰</summary>
    public int DiscountPercent { get; set; }
    public int Quantity { get; set; } = 1;
    public string? ImageUrl { get; set; }
    public string? ExternalUrl { get; set; }

    public long LineFinalToman =>
        UnitPriceToman * (100 - Math.Clamp(DiscountPercent, 0, 100)) / 100 * Math.Max(1, Quantity);
}

/// <summary>
/// سبد ورودی ویزارد — از صفحه سبد یا مسیرهای دیگر پر می‌شود.
/// سبد خالی فعلاً مسدود است؛ پشتیبانی از سبد خالی فاز بعد.
/// </summary>
public sealed class WizardCart
{
    public List<WizardCartItem> Items { get; set; } = new();
    public long TotalFinalToman => Items.Sum(i => i.LineFinalToman);
    public int TotalQuantity => Items.Sum(i => i.Quantity);
    public bool IsEmpty => Items.Count == 0;

    public static WizardCart FromCartService(CartService cart)
    {
        var w = new WizardCart();
        foreach (var (p, qty) in cart.Items)
        {
            w.Items.Add(new WizardCartItem
            {
                ProductId = p.Id == Guid.Empty ? null : p.Id,
                CategoryCode = p.CategoryCode,
                Title = p.Title,
                Brand = p.Brand,
                ModelYear = p.ModelYear,
                Color = p.Color,
                UnitPriceToman = p.PriceToman,
                DiscountPercent = p.DiscountPercent,
                Quantity = qty,
                ImageUrl = p.ImageUrls.FirstOrDefault(),
                ExternalUrl = p.ExternalUrl
            });
        }
        return w;
    }
}
