namespace Rahkar.Domain.Enums;

[Flags]
public enum PersonRole
{
    None = 0,
    Customer = 1,          // مشتری
    Guarantor = 2,         // ضامن
    Supplier = 4,          // تامین کننده
    Agent = 8,             // نماینده
    User = 16,             // کاربر سیستم
    Admin = 32
}
