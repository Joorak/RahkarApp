using Rahkar.Domain.Common;
using Rahkar.Domain.Enums;

namespace Rahkar.Domain.Entities;

/// <summary>
/// جدول فرد - هر شخصی که با سیستم ارتباط دارد (مشتری، ضامن، تامین‌کننده، نماینده، کاربر و ...)
/// </summary>
public class Person : BaseEntity
{
    /// <summary>
    /// نام اول / نام شرکت
    /// </summary>
    public string FirstName { get; set; } = string.Empty;

    /// <summary>
    /// نام خانوادگی (برای حقیقی)
    /// </summary>
    public string? LastName { get; set; }

    /// <summary>
    /// نوع شخص: حقیقی یا حقوقی
    /// </summary>
    public PersonType Type { get; set; } = PersonType.Natural;

    /// <summary>
    /// کد ملی / شناسه ملی
    /// </summary>
    public string NationalId { get; set; } = string.Empty;

    /// <summary>
    /// تاریخ تولد / تاریخ تاسیس
    /// </summary>
    public DateOnly? BirthOrEstablishmentDate { get; set; }

    /// <summary>
    /// شماره موبایل (الزامی)
    /// </summary>
    public string MobileNumber { get; set; } = string.Empty;

    /// <summary>
    /// تصویر پروفایل / لوگو
    /// </summary>
    public string? ProfileImageUrl { get; set; }

    /// <summary>
    /// نقش‌های فرد (می‌تواند چند نقش داشته باشد)
    /// </summary>
    public PersonRole Roles { get; set; } = PersonRole.None;

    /// <summary>
    /// ایمیل
    /// </summary>
    public string? Email { get; set; }

    /// <summary>
    /// آیا فعال است
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>رمز عبور هش‌شده برای ورود بدون OTP (اختیاری)</summary>
    public string? PasswordHash { get; set; }

    /// <summary>آدرس پستی</summary>
    public string? Address { get; set; }

    /// <summary>کد پستی</summary>
    public string? PostalCode { get; set; }

    /// <summary>شماره شبا حساب بانکی (IR...)</summary>
    public string? Iban { get; set; }

    /// <summary>
    /// شناسه آخرین استعلام هویتی موفق.
    /// تا وقتی null است فیلدهای هویتی (نام، نام‌خانوادگی، کدملی، تاریخ تولد) قابل ویرایش‌اند.
    /// </summary>
    public Guid? LastIdentityInquiryId { get; set; }

    // Navigation properties
    public virtual ICollection<PersonAttribute> Attributes { get; set; } = new List<PersonAttribute>();
    public virtual ICollection<PersonInquiry> Inquiries { get; set; } = new List<PersonInquiry>();
    public virtual ICollection<PersonDocument> Documents { get; set; } = new List<PersonDocument>();
}
