namespace Rahkar.Domain.Enums;

/// <summary>نوع مقدار خروجی استعلام / قاعده</summary>
public enum EligibilityValueType
{
    Number = 0,
    Boolean = 1,
    Text = 2,
    /// <summary>رتبه اعتباری A+ … D با مقایسه ترتیبی</summary>
    CreditGrade = 3,
    /// <summary>آبجکت JSON — با Path خوانده می‌شود</summary>
    Object = 4,
    /// <summary>آرایه آبجکت/مقدار — با Path + Aggregation</summary>
    Array = 5,
    /// <summary>تاریخ ISO</summary>
    Date = 6
}

/// <summary>عملگر مقایسه قاعده</summary>
public enum EligibilityOperator
{
    Equal = 0,
    NotEqual = 1,
    LessThan = 2,
    LessOrEqual = 3,
    GreaterThan = 4,
    GreaterOrEqual = 5,
    Between = 6,
    In = 7,
    NotIn = 8,
    Contains = 9,
    NotContains = 10,
    StartsWith = 11,
    EndsWith = 12,
    IsTrue = 13,
    IsFalse = 14,
    Exists = 15,
    NotExists = 16,
    IsNullOrEmpty = 17,
    RegexMatch = 18,
    /// <summary>برای آرایه: آیا عنصری شرط فرعی را دارد</summary>
    Any = 19,
    /// <summary>برای آرایه: همه عناصر شرط فرعی را دارند</summary>
    All = 20
}

/// <summary>تجمیع روی لیست قبل از مقایسه</summary>
public enum EligibilityAggregation
{
    None = 0,
    Count = 1,
    Sum = 2,
    Min = 3,
    Max = 4,
    Avg = 5,
    /// <summary>اولین عنصر</summary>
    First = 6,
    /// <summary>طول رشته / تعداد کلیدهای آبجکت</summary>
    Length = 7
}
