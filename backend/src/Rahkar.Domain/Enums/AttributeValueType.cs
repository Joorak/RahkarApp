namespace Rahkar.Domain.Enums;

/// <summary>
/// نوع مقدار مجاز برای خصوصیت کالا
/// </summary>
public enum AttributeValueType
{
    /// <summary>متن آزاد</summary>
    Text = 0,
    /// <summary>عدد صحیح یا اعشاری</summary>
    Number = 1,
    /// <summary>بولی</summary>
    Boolean = 2,
    /// <summary>تاریخ</summary>
    Date = 3,
    /// <summary>
    /// مقدار از جدول مرجع (Lookup) —
    /// با TableName / DataMember / DisplayMember مشخص می‌شود
    /// </summary>
    Lookup = 4,
    /// <summary>
    /// ارجاع به پارامتر جدول فرمول‌ها
    /// </summary>
    FormulaParameter = 5
}

/// <summary>
/// دامنه اعمال تعریف خصوصیت
/// </summary>
public enum AttributeScope
{
    /// <summary>برای تمام کالاهای یک گروه کالا</summary>
    Category = 0,
    /// <summary>انحصاراً روی یک کالا (بدون اجبار گروهی)</summary>
    ProductOnly = 1
}
