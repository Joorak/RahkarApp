namespace Rahkar.Domain.Enums;

/// <summary>
/// وضعیت انطباق نتیجه استعلام نسبت به قواعد بسته اعتبارسنجی طرح.
/// رنگ UI: سبز / قرمز / زرد / سفید
/// </summary>
public enum InquiryComplianceStatus
{
    /// <summary>انجام نشده — سفید</summary>
    NotRun = 0,

    /// <summary>انجام‌شده و در محدوده مجاز — سبز</summary>
    InRange = 1,

    /// <summary>انجام‌شده و خارج از محدوده مجاز — قرمز</summary>
    OutOfRange = 2,

    /// <summary>انجام‌شده بدون نتیجه معتبر (خطا / قطع سامانه) — زرد</summary>
    NoResult = 3
}
