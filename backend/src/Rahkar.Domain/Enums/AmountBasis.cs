namespace Rahkar.Domain.Enums;

/// <summary>نحوه تعیین مبلغ تسهیلات طرح</summary>
public enum AmountBasis
{
    /// <summary>مبلغ ثابت در بازه Min/Max</summary>
    FixedRange = 0,

    /// <summary>درصدی از مبلغ کالا / فاکتور (MaxPercentageOfInvoice)</summary>
    PercentageOfGoods = 1,

    /// <summary>ترکیبی یا قابل مذاکره</summary>
    Negotiable = 2
}
