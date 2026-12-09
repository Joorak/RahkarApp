using Rahkar.Domain.Common;

namespace Rahkar.Domain.Entities;

/// <summary>
/// قالب چاپی قرارداد برای طرح (متن با جاهای خالی مثل {{CustomerName}}).
/// راهبر از پنل ادمین ویرایش می‌کند؛ هنگام چاپ با داده درخواست پر می‌شود.
/// </summary>
public class ContractTemplate : BaseEntity
{
    public Guid? PlanId { get; set; }
    public string Code { get; set; } = "DEFAULT";
    public string Title { get; set; } = "قرارداد تسهیلات";
    /// <summary>بدنه HTML یا متن ساده با توکن‌های {{Name}}</summary>
    public string BodyTemplate { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public virtual FacilityPlan? Plan { get; set; }
}
