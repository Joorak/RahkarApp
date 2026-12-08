namespace Rahkar.UI.Services;

public record ProductItem(
    Guid Id,
    string CategoryCode,
    string Title,
    string? ModelYear,
    string? Color,
    long PriceToman,
    string[] ImageUrls,
    string? ExternalUrl,
    string? Brand,
    bool IsAmazing = false,
    bool IsForYou = false,
    bool IsClearance = false,
    int DiscountPercent = 0)
{
    public long FinalPriceToman => DiscountPercent > 0
        ? PriceToman * (100 - DiscountPercent) / 100
        : PriceToman;
}

public class ProductCatalog
{
    private const string ImgRoot = "_content/Rahkar.UI/images/products";
    private readonly List<ProductItem> _all;

    public ProductCatalog() => _all = BuildDemo();

    public IReadOnlyList<ProductItem> All => _all;
    public IEnumerable<ProductItem> Amazing() => _all.Where(p => p.IsAmazing);
    public IEnumerable<ProductItem> ForYou() => _all.Where(p => p.IsForYou);
    public IEnumerable<ProductItem> Clearance() => _all.Where(p => p.IsClearance);

    public IEnumerable<ProductItem> Query(string? categoryCode, string? search, string sort, int skip, int take)
    {
        IEnumerable<ProductItem> q = _all;
        if (!string.IsNullOrWhiteSpace(categoryCode))
            q = q.Where(p => p.CategoryCode.Equals(categoryCode, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(p => p.Title.Contains(search, StringComparison.OrdinalIgnoreCase)
                             || (p.Brand?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false)
                             || (p.ModelYear?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false));
        q = sort switch
        {
            "price_asc" => q.OrderBy(p => p.PriceToman),
            "price_desc" => q.OrderByDescending(p => p.PriceToman),
            "year_desc" => q.OrderByDescending(p => p.ModelYear),
            _ => q.OrderBy(p => p.Title)
        };
        return q.Skip(skip).Take(take).ToList();
    }

    public int Count(string? categoryCode, string? search)
    {
        IEnumerable<ProductItem> q = _all;
        if (!string.IsNullOrWhiteSpace(categoryCode))
            q = q.Where(p => p.CategoryCode.Equals(categoryCode, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(p => p.Title.Contains(search, StringComparison.OrdinalIgnoreCase));
        return q.Count();
    }

    public ProductItem? Get(Guid id) => _all.FirstOrDefault(p => p.Id == id);

    private static List<ProductItem> BuildDemo()
    {
        var list = new List<ProductItem>
        {
            Make("DIGITAL", "گوشی سامسونگ", "Galaxy A35", "Samsung", 23_600_000, 11, ImgRoot + "/p1.webp", amazing: true, forYou: true),
            Make("DIGITAL", "لپ‌تاپ اپل", "MacBook Air MXD33 2024 LLA", "Apple", 114_000_000, 5, ImgRoot + "/p2.webp", amazing: true, forYou: true),
            Make("DIGITAL", "ساعت کاسیو", "AEQ-110W-1A3VDF", "Casio", 4_180_000, 8, ImgRoot + "/p3.webp", amazing: true),
            Make("DIGITAL", "PS5", "PlayStation 5 Slim Digital Edition", "Sony", 41_300_000, 6, ImgRoot + "/p4.webp", amazing: true, forYou: true),
            Make("DIGITAL", "مانیتور اداری ۲۴ اینچ میوا", "24HM2FVY-A3", "Meva", 7_500_000, 6, ImgRoot + "/p5.webp", amazing: true),
            Make("DIGITAL", "لپ‌تاپ ایسوس", "TUF Gaming F15", "ASUS", 79_000_000, 6, ImgRoot + "/p6.webp", amazing: true, forYou: true),
            Make("HOME", "ماشین لباسشویی پاکشوما", "TLAB ۱۲۰۱ S", "Pakshoma", 21_500_000, 23, ImgRoot + "/p7.webp", amazing: true, clearance: true),
            Make("HOME", "سرویس چینی زرین ایران", "کواترو ادلین", "Zarin Iran", 7_000_000, 14, ImgRoot + "/p8.webp", amazing: true),
            Make("HOME", "جارو برقی رباتیک شیائومی", "Robot Vacuum X20 Plus", "Xiaomi", 35_000_000, 6, ImgRoot + "/p9.webp", amazing: true, forYou: true),
            Make("HOME", "ماشین ظرفشویی پاکشوما", "PDV 3513 W", "Pakshoma", 43_736_000, 15, ImgRoot + "/p10.webp", amazing: true, clearance: true),
            Make("CAR-DOM", "خودرو تارا", "۱۴۰۳", "ایران‌خودرو", 780_000_000, 0, null, forYou: true),
            Make("CAR-DOM", "پژو ۲۰۷", "۱۴۰۲", "ایران‌خودرو", 620_000_000, 5, null, clearance: true),
            Make("OFFICE", "صندلی اداری ارگونومیک", "مدل E200", "OfficePro", 12_500_000, 10, null, forYou: true)
        };
        return list;
    }

    private static ProductItem Make(
        string cat, string title, string model, string brand, long price, int discount, string? img,
        bool amazing = false, bool forYou = false, bool clearance = false)
    {
        var images = string.IsNullOrEmpty(img)
            ? new[] { "_content/Rahkar.UI/images/categories/default.jpg" }
            : new[] { img };
        // شناسه پایدار تا رزرو/قفل بین ریستارت‌ها و سبد حفظ شود
        var id = StableId(cat, title, model);
        return new ProductItem(
            id, cat, title, model, null, price, images, null, brand,
            amazing, forYou, clearance, discount);
    }

    private static Guid StableId(string cat, string title, string model)
    {
        // هش ساده و سازگار با WASM (بدون MD5)
        var s = $"rahkar|{cat}|{title}|{model}";
        var bytes = System.Text.Encoding.UTF8.GetBytes(s);
        var buf = new byte[16];
        for (var i = 0; i < bytes.Length; i++)
            buf[i % 16] ^= bytes[i];
        // پراکنده‌سازی بیشتر
        for (var i = 0; i < 16; i++)
            buf[i] = (byte)(buf[i] * 31 + i);
        return new Guid(buf);
    }
}
