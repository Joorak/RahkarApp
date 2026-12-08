using Rahkar.Domain.Entities;

namespace Rahkar.Application.Interfaces;

public sealed class EligibilityRuleResult
{
    public Guid RuleId { get; set; }
    public string InquiryCode { get; set; } = "";
    public string OutputKey { get; set; } = "";
    public bool Passed { get; set; }
    public bool Skipped { get; set; }
    public string? ActualValue { get; set; }
    public string? ExpectedSummary { get; set; }
    public string Message { get; set; } = "";
}

public sealed class PlanEligibilityEvaluation
{
    public Guid PlanId { get; set; }
    public bool IsEligible { get; set; }
    public List<EligibilityRuleResult> Rules { get; set; } = new();
    public List<string> RejectReasons => Rules.Where(r => !r.Passed && !r.Skipped).Select(r => r.Message).ToList();
}

public interface IPlanEligibilityService
{
    /// <summary>ارزیابی همه قواعد فعال یک طرح روی نتایج استعلام شخص</summary>
    Task<PlanEligibilityEvaluation> EvaluatePlanAsync(
        Guid planId,
        Guid personId,
        CancellationToken ct = default);

    /// <summary>فیلتر طرح‌های واجد شرایط</summary>
    Task<List<Guid>> FilterEligiblePlanIdsAsync(
        IEnumerable<Guid> planIds,
        Guid personId,
        CancellationToken ct = default);
}

/// <summary>استخراج مقدار از JSON خام / نرمال‌شده</summary>
public interface IInquiryValueExtractor
{
    /// <summary>
    /// مقدار را از normalized یا raw استخراج می‌کند.
    /// پشتیبانی Path نقطه‌ای، فیلتر آرایه، Aggregation.
    /// </summary>
    (bool Found, object? Value, string? Display) Extract(
        string? normalizedJson,
        string? rawJson,
        string outputKey,
        string? jsonPath,
        Domain.Enums.EligibilityAggregation aggregation,
        string? arrayFilter,
        string? arrayValueField);
}
