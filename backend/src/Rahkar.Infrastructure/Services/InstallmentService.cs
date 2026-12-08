using Rahkar.Application.Interfaces;
using Rahkar.Domain.Entities;
using Rahkar.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Rahkar.Infrastructure.Services;

public class InstallmentService : IInstallmentService
{
    private readonly ApplicationDbContext _db;

    public InstallmentService(ApplicationDbContext db) => _db = db;

    /// <summary>
    /// فرمول استاندارد PMT (قسط ثابت):
    /// PMT = P * r * (1+r)^n / ((1+r)^n - 1)
    /// اگر r=0 آنگاه PMT = P/n
    /// </summary>
    public IReadOnlyList<InstallmentScheduleItem> CalculatePmtSchedule(
        decimal principal,
        decimal annualInterestRatePercent,
        int numberOfInstallments,
        DateOnly firstDueDate)
    {
        if (principal <= 0 || numberOfInstallments <= 0)
            return Array.Empty<InstallmentScheduleItem>();

        var monthlyRate = annualInterestRatePercent / 100m / 12m;
        decimal pmt;

        if (monthlyRate == 0)
        {
            pmt = Math.Round(principal / numberOfInstallments, 0);
        }
        else
        {
            // (1+r)^n
            var factor = Pow(1m + monthlyRate, numberOfInstallments);
            pmt = Math.Round(principal * monthlyRate * factor / (factor - 1m), 0);
        }

        var schedule = new List<InstallmentScheduleItem>();
        var remaining = principal;

        for (int i = 1; i <= numberOfInstallments; i++)
        {
            var interest = Math.Round(remaining * monthlyRate, 0);
            var principalPart = pmt - interest;

            // آخرین قسط: تسویه باقیمانده
            if (i == numberOfInstallments)
            {
                principalPart = remaining;
                pmt = principalPart + interest;
            }

            remaining -= principalPart;
            if (remaining < 0) remaining = 0;

            schedule.Add(new InstallmentScheduleItem
            {
                Number = i,
                DueDate = firstDueDate.AddMonths(i - 1),
                Principal = principalPart,
                Interest = interest,
                Payment = pmt,
                RemainingPrincipal = remaining
            });
        }

        return schedule;
    }

    public async Task<IReadOnlyList<Installment>> GenerateAndSaveAsync(
        Guid requestId,
        decimal principal,
        decimal annualInterestRatePercent,
        int numberOfInstallments,
        DateOnly firstDueDate,
        CancellationToken ct = default)
    {
        // حذف اقساط قبلی در صورت وجود
        var old = await _db.Set<Installment>().Where(i => i.RequestId == requestId).ToListAsync(ct);
        if (old.Count > 0)
        {
            _db.Set<Installment>().RemoveRange(old);
            await _db.SaveChangesAsync(ct);
        }

        var schedule = CalculatePmtSchedule(principal, annualInterestRatePercent, numberOfInstallments, firstDueDate);
        var entities = schedule.Select(s => new Installment
        {
            RequestId = requestId,
            InstallmentNumber = s.Number,
            DueDate = s.DueDate,
            PrincipalAmount = s.Principal,
            InterestAmount = s.Interest,
            TotalAmount = s.Payment,
            Status = InstallmentStatus.Pending
        }).ToList();

        _db.Set<Installment>().AddRange(entities);
        await _db.SaveChangesAsync(ct);
        return entities;
    }

    public async Task<IReadOnlyList<Installment>> GetByRequestAsync(Guid requestId, CancellationToken ct = default)
        => await _db.Set<Installment>()
            .Where(i => i.RequestId == requestId)
            .OrderBy(i => i.InstallmentNumber)
            .ToListAsync(ct);

    private static decimal Pow(decimal baseVal, int exp)
    {
        decimal result = 1;
        for (int i = 0; i < exp; i++)
            result *= baseVal;
        return result;
    }
}
