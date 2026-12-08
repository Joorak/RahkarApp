using Rahkar.Domain.Common;

namespace Rahkar.Domain.Entities;

/// <summary>
/// کالای قابل فروش / تسهیلات‌پذیر
/// </summary>
public class Product : BaseEntity
{
    public Guid ProductCategoryId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Code { get; set; }
    /// <summary>توضیحات کامل صفحه اختصاصی</summary>
    public string? Description { get; set; }
    /// <summary>قیمت به ریال</summary>
    public decimal? Price { get; set; }
    public string? Brand { get; set; }
    public string? ExternalUrl { get; set; }
    public bool IsActive { get; set; } = true;
    /// <summary>تعداد فعلاً قفل‌شده در رزروهای فعال</summary>
    public int StockQuantity { get; set; } = 1;
    /// <summary>تعداد فعلاً قفل‌شده در رزروهای فعال</summary>
    public int HeldQuantity { get; set; }
    /// <summary>موجودی قابل تخصیص جدید</summary>
    public int AvailableQuantity => Math.Max(0, StockQuantity - HeldQuantity);
    public bool IsAmazing { get; set; }
    public bool IsForYou { get; set; }
    public bool IsClearance { get; set; }
    public int DisplayOrder { get; set; }
    /// <summary>برای فیلتر/مرتب‌سازی سریع بدون join به attributes</summary>
    public int? ModelYear { get; set; }
    public string? ColorName { get; set; }

    public virtual ProductCategory? ProductCategory { get; set; }
    public virtual ICollection<ProductMedia> Media { get; set; } = new List<ProductMedia>();
    public virtual ICollection<ProductAttributeValue> AttributeValues { get; set; } = new List<ProductAttributeValue>();
}

/// <summary>
/// رسانه کالا (عکس / ویدئو)
/// </summary>
public class ProductMedia : BaseEntity
{
    public Guid ProductId { get; set; }
    public string Url { get; set; } = string.Empty;
    /// <summary>Image | Video</summary>
    public string MediaType { get; set; } = "Image";
    public string? Title { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsPrimary { get; set; }

    public virtual Product? Product { get; set; }
}
