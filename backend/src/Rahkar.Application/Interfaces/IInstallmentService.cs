using Rahkar.Domain.Entities;

namespace Rahkar.Application.Interfaces;

public interface IInstallmentService
{
    /// <summary>
    /// محاسبه جدول اقساط با فرمول PMT
    /// PMT = P × r × (1+r)^n / ((1+r)^n − 1)
    /// r = نرخ ماهانه، n = تعداد اقساط، P = اصل تسهیلات
    /// </summary>
    IReadOnlyList<InstallmentScheduleItem> CalculatePmtSchedule(
        decimal principal,
        decimal annualInterestRatePercent,
        int numberOfInstallments,
        DateOnly firstDueDate);

    Task<IReadOnlyList<Installment>> GenerateAndSaveAsync(
        Guid requestId,
        decimal principal,
        decimal annualInterestRatePercent,
        int numberOfInstallments,
        DateOnly firstDueDate,
        CancellationToken ct = default);

    Task<IReadOnlyList<Installment>> GetByRequestAsync(Guid requestId, CancellationToken ct = default);
}

public class InstallmentScheduleItem
{
    public int Number { get; set; }
    public DateOnly DueDate { get; set; }
    public decimal Principal { get; set; }
    public decimal Interest { get; set; }
    public decimal Payment { get; set; }      // PMT
    public decimal RemainingPrincipal { get; set; }
}
