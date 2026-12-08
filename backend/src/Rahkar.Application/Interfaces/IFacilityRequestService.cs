using Rahkar.Domain.Entities;
using Rahkar.Domain.Enums;

namespace Rahkar.Application.Interfaces;

public interface IFacilityRequestService
{
    Task<FacilityRequest?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<FacilityRequest?> GetByNumberAsync(string requestNumber, CancellationToken ct = default);
    Task<IReadOnlyList<FacilityRequest>> GetByCustomerAsync(Guid customerId, CancellationToken ct = default);
    Task<FacilityRequest> CreateDraftAsync(Guid customerId, CancellationToken ct = default);
    Task<FacilityRequest> UpdateAsync(FacilityRequest request, CancellationToken ct = default);
    Task ChangeStatusAsync(Guid requestId, RequestStatus newStatus, string? description = null, string? changedBy = null, CancellationToken ct = default);
    Task<string> GenerateRequestNumberAsync(CancellationToken ct = default);

    /// <summary>
    /// ثبت نهایی: محاسبه باقیمانده، تعیین مسیر بررسی انسانی یا پرداخت فوری.
    /// </summary>
    Task<SubmitResult> SubmitAsync(Guid requestId, long? cartTotalRial, long? facilityAmountRial, CancellationToken ct = default);

    /// <summary>انقضای خودکار درخواست‌هایی که مهلت بررسی انسانی‌شان گذشته</summary>
    Task<int> ExpireHumanReviewsAsync(CancellationToken ct = default);

    /// <summary>بازگشت از انقضای مهلت به در حال بررسی (سطح دسترسی بالا)</summary>
    Task ReopenHumanReviewAsync(Guid requestId, string? changedBy = null, CancellationToken ct = default);

    /// <summary>پس از پرداخت باقیمانده سبد: قرارداد جاری</summary>
    Task FinalizeContractAfterPaymentAsync(Guid requestId, string? trackingCode = null, CancellationToken ct = default);
}

public record SubmitResult(
    Guid RequestId,
    string RequestNumber,
    string Status,
    int HumanReviewDays,
    DateTime? HumanReviewDeadlineAt,
    long CartTotalRial,
    long FacilityAmountRial,
    long RemainingPayableRial,
    bool RequiresHumanReview,
    bool RequiresImmediatePayment,
    string CustomerMessage);
