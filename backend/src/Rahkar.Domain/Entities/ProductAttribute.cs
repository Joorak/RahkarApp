using Rahkar.Domain.Common;
using Rahkar.Domain.Enums;

namespace Rahkar.Domain.Entities;

/// <summary>
/// تعریف خصوصیت کالا / گروه کالا (متادیتا).
/// اگر Scope=Category و ProductCategoryId مقدار داشته باشد، خصوصیت برای همه کالاهای آن گروه است.
/// اگر Scope=ProductOnly، تعریف فقط برای اتصال به کالاهای مشخص از طریق مقادیر استفاده می‌شود.
/// </summary>
public class ProductAttributeDefinition : BaseEntity
{
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }

    public AttributeScope Scope { get; set; } = AttributeScope.Category;
    /// <summary>گروه کالایی که این خصوصیت به آن تعلق دارد (برای Scope=Category الزامی است)</summary>
    public Guid? ProductCategoryId { get; set; }

    public AttributeValueType ValueType { get; set; } = AttributeValueType.Text;

    /// <summary>برای ValueType=Lookup</summary>
    public string? LookupTableName { get; set; }
    public string? LookupDataMember { get; set; }
    public string? LookupDisplayMember { get; set; }

    /// <summary>برای ValueType=FormulaParameter — شناسه پارامتر در جدول پارامترهای فرمول</summary>
    public Guid? FormulaParameterId { get; set; }

    public bool IsFilterable { get; set; }
    public bool IsSortable { get; set; }
    public bool IsRequired { get; set; }
    /// <summary>
    /// اگر true باشد مقدار این خصوصیت در کل سیستم (یا حداقل در گروه کالا) یکتا است
    /// مثلاً شماره شاسی — هنگام ثبت/ویرایش کالا توسط ادمین کنترل می‌شود.
    /// </summary>
    public bool IsUnique { get; set; }
    public bool IsActive { get; set; } = true;
    public int DisplayOrder { get; set; }
    /// <summary>واحد نمایش (مثلاً سال، سی‌سی، کیلوگرم)</summary>
    public string? Unit { get; set; }
    /// <summary>برای Number: حداقل/حداکثر مجاز</summary>
    public decimal? MinValue { get; set; }
    public decimal? MaxValue { get; set; }

    public virtual ProductCategory? ProductCategory { get; set; }
    public virtual ICollection<ProductAttributeValue> Values { get; set; } = new List<ProductAttributeValue>();
}

/// <summary>
/// مقدار خصوصیت روی یک کالا.
/// مقدار اصلی به‌صورت تایپ‌شده ذخیره می‌شود تا فیلتر و سورت کارآمد باشد؛
/// ValueJson برای ساختارهای پیچیده‌تر (آرایه گزینه‌ها و غیره) اختیاری است.
/// </summary>
public class ProductAttributeValue : BaseEntity
{
    public Guid ProductId { get; set; }
    public Guid AttributeDefinitionId { get; set; }

    public string? ValueText { get; set; }
    public decimal? ValueNumber { get; set; }
    public bool? ValueBoolean { get; set; }
    public DateTime? ValueDate { get; set; }
    /// <summary>کلید/شناسه سطر Lookup یا مقدار خام JSON</summary>
    public string? ValueLookupKey { get; set; }
    /// <summary>ذخیره سندپایه اختیاری برای مقادیر ترکیبی</summary>
    public string? ValueJson { get; set; }

    public virtual Product? Product { get; set; }
    public virtual ProductAttributeDefinition? AttributeDefinition { get; set; }
}
