namespace Rahkar.UI.Services;

/// <summary>گروه کالا برای carousel و لیست دایره‌ای صفحه اصلی</summary>
public sealed class CategoryItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Code { get; set; } = "";
    public string Title { get; set; } = "";
    public string? PromoText { get; set; }
    public string? Image1Url { get; set; }
    public string? Image2Url { get; set; }
    public bool IsActive { get; set; } = true;
    public int DisplayOrder { get; set; }
}

/// <summary>کاتالوگ گروه کالا — مسیر تصاویر برای RCL: _content/Rahkar.UI/...</summary>
public class CategoryCatalog
{
    private const string Img = "_content/Rahkar.UI/images/categories";
    private readonly List<CategoryItem> _items;

    public CategoryCatalog() => _items = Build();

    public IReadOnlyList<CategoryItem> Active =>
        _items.Where(c => c.IsActive).OrderBy(c => c.DisplayOrder).ToList();

    public CategoryItem? Get(Guid id) => _items.FirstOrDefault(c => c.Id == id);
    public CategoryItem? GetByCode(string code) =>
        _items.FirstOrDefault(c => string.Equals(c.Code, code, StringComparison.OrdinalIgnoreCase));

    private static List<CategoryItem> Build() =>
    [
        new()
        {
            Code = "HOME", Title = "لوازم خانگی", DisplayOrder = 1,
            PromoText = "یخچال، اجاق و لوازم آشپزخانه را اقساطی بخرید",
            Image1Url = $"{Img}/home-1.jpg",
            Image2Url = $"{Img}/home-2.jpg"
        },
        new()
        {
            Code = "CAR-DOM", Title = "خودرو سواری", DisplayOrder = 2,
            PromoText = "خودرو صفر و کارکرده با تسهیلات منعطف",
            Image1Url = $"{Img}/car-1.jpg",
            Image2Url = $"{Img}/car-2.jpg"
        },
        new()
        {
            Code = "CAR-WORK", Title = "خودرو کار", DisplayOrder = 3,
            PromoText = "کامیون و خودروهای تجاری برای کسب‌وکار شما",
            Image1Url = $"{Img}/truck-1.jpg",
            Image2Url = $"{Img}/truck-2.jpg"
        },
        new()
        {
            Code = "OFFICE", Title = "تجهیزات اداری", DisplayOrder = 4,
            PromoText = "میز، صندلی و تجهیزات دفتر را قسطی تجهیز کنید",
            Image1Url = $"{Img}/office-1.jpg",
            Image2Url = $"{Img}/office-2.jpg"
        },
        new()
        {
            Code = "DIGITAL", Title = "لوازم دیجیتال", DisplayOrder = 5,
            PromoText = "موبایل، لپ‌تاپ و گجت‌ها با اقساط آسان",
            Image1Url = $"{Img}/digital-1.jpg",
            Image2Url = $"{Img}/digital-2.jpg"
        },
        new()
        {
            Code = "GOLD", Title = "طلا و جواهر", DisplayOrder = 6,
            PromoText = "طلا و جواهرات منتخب با شرایط ویژه",
            Image1Url = $"{Img}/gold-1.jpg",
            Image2Url = $"{Img}/gold-2.jpg"
        }
    ];
}
