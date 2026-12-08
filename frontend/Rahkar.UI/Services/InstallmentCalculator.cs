namespace Rahkar.UI.Services;

public static class InstallmentCalculator
{
    public sealed record Row(
        int Number,
        DateOnly DueDate,
        decimal Payment,
        decimal Interest,
        decimal Principal,
        decimal RemainingPrincipal,
        decimal RemainingInterest);

    /// <summary>جدول اقساط به روش PMT با مانده اصل و فرع.</summary>
    public static List<Row> Build(decimal principal, decimal annualRatePercent, int count, DateOnly? firstDue = null)
    {
        if (count <= 0 || principal <= 0) return [];
        var r = annualRatePercent / 100m / 12m;
        decimal pmt;
        if (r == 0) pmt = Math.Round(principal / count, 0);
        else
        {
            var factor = (decimal)Math.Pow((double)(1 + r), count);
            pmt = Math.Round(principal * (r * factor) / (factor - 1), 0);
        }

        var due = firstDue ?? DateOnly.FromDateTime(DateTime.Today.AddMonths(1));
        var balance = principal;
        var totalInterest = pmt * count - principal;
        var remInt = totalInterest;
        var rows = new List<Row>(count);

        for (var i = 1; i <= count; i++)
        {
            var interest = Math.Round(balance * r, 0);
            var prin = pmt - interest;
            var payment = pmt;
            if (i == count)
            {
                prin = balance;
                payment = prin + interest;
            }
            balance -= prin;
            remInt -= interest;
            rows.Add(new Row(i, due.AddMonths(i - 1), payment, interest, prin, Math.Max(0, balance), Math.Max(0, remInt)));
        }
        return rows;
    }

    public static decimal EstimateUpfrontFee(decimal totalNominalInterest, decimal nominalRate, decimal realRate)
    {
        if (nominalRate <= 0 || realRate >= nominalRate) return 0;
        return Math.Round(totalNominalInterest * (1 - realRate / nominalRate), 0);
    }
}
