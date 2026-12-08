using System.ComponentModel.DataAnnotations.Schema;
using Rahkar.Domain.Common;

namespace Rahkar.Domain.Entities;

/// <summary>
/// طبقه‌بندی سلسله‌مراتبی کالاها
/// </summary>
public class ProductCategory : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string? Code { get; set; }
    public Guid? ParentId { get; set; }
    public bool IsLeaf { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;

    /// <summary>تصویر ۱ — اسلاید carousel صفحه اصلی</summary>
    public string? Image1Url { get; set; }
    /// <summary>تصویر ۲ — آیکون دایره‌ای لیست دسته‌ها</summary>
    public string? Image2Url { get; set; }
    /// <summary>متن تبلیغ کوتاه روی carousel</summary>
    public string? PromoText { get; set; }

    /// <summary>سازگاری با کدهای قبلی (ستون جداگانه نیست)</summary>
    [NotMapped]
    public string? ImageUrl
    {
        get => Image1Url;
        set => Image1Url = value;
    }

    public virtual ProductCategory? Parent { get; set; }
    public virtual ICollection<ProductCategory> Children { get; set; } = new List<ProductCategory>();
}
