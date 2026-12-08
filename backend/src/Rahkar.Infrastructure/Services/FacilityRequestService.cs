using Rahkar.Application.Interfaces;
using Rahkar.Domain.Entities;
using Rahkar.Domain.Enums;
using Rahkar.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Rahkar.Infrastructure.Services;

public class FacilityRequestService : IFacilityRequestService
{
    private readonly ApplicationDbContext _db;

    public FacilityRequestService(ApplicationDbContext db) => _db = db;

    public async Task<FacilityRequest?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _db.FacilityRequests
            .Include(r => r.Items)
            .Include(r => r.Guarantors)
            .Include(r => r.Collaterals)
            .Include(r => r.StatusLogs)
            .FirstOrDefaultAsync(r => r.Id == id, ct);

    public async Task<FacilityRequest?> GetByNumberAsync(string requestNumber, CancellationToken ct = default)
        => await _db.FacilityRequests
            .Include(r => r.Items)
            .FirstOrDefaultAsync(r => r.RequestNumber == requestNumber, ct);

    public async Task<IReadOnlyList<FacilityRequest>> GetByCustomerAsync(Guid customerId, CancellationToken ct = default)
        => await _db.FacilityRequests
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(ct);

    public async Task<string> GenerateRequestNumberAsync(CancellationToken ct = default)
    {
        var today = DateTime.Now;
        // فرمت شمسی تقریبی: YYYYMMDD-XXX
        var prefix = $"{today:yyyyMMdd}";
        var count = await _db.FacilityRequests
            .CountAsync(r => r.RequestNumber.StartsWith(prefix), ct);
        return $"{prefix}-{(count + 1):D3}";
    }

    public async Task<FacilityRequest> CreateDraftAsync(Guid customerId, CancellationToken ct = default)
    {
        var request = new FacilityRequest
        {
            CustomerId = customerId,
            RequestNumber = await GenerateRequestNumberAsync(ct),
            Status = RequestStatus.Draft
        };
        _db.FacilityRequests.Add(request);
        await _db.SaveChangesAsync(ct);
        return request;
    }

    public async Task<FacilityRequest> UpdateAsync(FacilityRequest request, CancellationToken ct = default)
    {
        request.UpdatedAt = DateTime.UtcNow;
        _db.FacilityRequests.Update(request);
        await _db.SaveChangesAsync(ct);
        return request;
    }

    public async Task ChangeStatusAsync(Guid requestId, RequestStatus newStatus, string? description = null, string? changedBy = null, CancellationToken ct = default)
    {
        var request = await _db.FacilityRequests.FirstOrDefaultAsync(r => r.Id == requestId, ct)
            ?? throw new InvalidOperationException("درخواست یافت نشد");

        var log = new RequestStatusLog
        {
            RequestId = requestId,
            FromStatus = request.Status,
            ToStatus = newStatus,
            Description = description,
            ChangedBy = changedBy
        };
        _db.RequestStatusLogs.Add(log);

        request.Status = newStatus;
        request.UpdatedAt = DateTime.UtcNow;

        if (newStatus == RequestStatus.Submitted)
            request.SubmittedAt = DateTime.UtcNow;
        else if (newStatus == RequestStatus.Approved)
            request.ApprovedAt = DateTime.UtcNow;
        else if (newStatus == RequestStatus.Contracted)
            request.ContractedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
    }

    public async Task<SubmitResult> SubmitAsync(Guid requestId, long? cartTotalRial, long? facilityAmountRial, CancellationToken ct = default)
    {
        var req = await _db.FacilityRequests
            .Include(r => r.SelectedPlan)
            .Include(r => r.Items)
            .FirstOrDefaultAsync(r => r.Id == requestId, ct)
            ?? throw new InvalidOperationException("درخواست یافت نشد");

        var plan = req.SelectedPlan;
        if (plan is null && req.SelectedPlanId is Guid pid)
            plan = await _db.FacilityPlans.FirstOrDefaultAsync(p => p.Id == pid, ct);

        var humanDays = plan?.HumanReviewDays ?? 3;

        // مبالغ
        long cart = cartTotalRial ?? req.CartTotalRial ?? 0L;
        if (cart <= 0 && req.Items.Count > 0)
        {
            decimal sum = 0;
            foreach (var i in req.Items)
                sum += i.UnitPrice * (i.Quantity <= 0 ? 1 : i.Quantity);
            cart = (long)sum;
        }
        long facility = facilityAmountRial ?? req.FacilityAmountRial ?? 0L;
        if (facility <= 0)
        {
            var ra = req.RequestedAmount ?? req.ApprovedAmount;
            if (ra is decimal d) facility = (long)d;
        }
        if (facility <= 0 && plan?.MaxPercentageOfInvoice is decimal pct && cart > 0)
            facility = (long)(cart * (pct / 100m));
        if (facility <= 0 && cart > 0)
            facility = (long)(cart * 0.7m);
        if (facility > cart) facility = cart;
        long remaining = Math.Max(0, cart - facility);

        req.CartTotalRial = cart;
        req.FacilityAmountRial = facility;
        req.RemainingPayableRial = remaining;
        req.RequestedAmount = facility;
        req.SubmittedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        bool needsHuman = humanDays > 0;
        if (needsHuman)
        {
            req.HumanReviewDeadlineAt = DateTime.UtcNow.AddDays(humanDays);
            await ChangeStatusAsync(requestId, RequestStatus.UnderReview,
                $"ثبت نهایی — ارجاع به بررسی انسانی (مهلت {humanDays} روز)", ct: ct);
        }
        else
        {
            req.HumanReviewDeadlineAt = null;
            // بدون بررسی انسانی: تأیید سیستمی و انتظار پرداخت باقیمانده
            await ChangeStatusAsync(requestId, RequestStatus.Approved,
                "ثبت نهایی بدون بررسی انسانی — در انتظار پرداخت باقیمانده سبد", ct: ct);
            req.ApprovedAt = DateTime.UtcNow;
            req.ApprovedAmount = facility;
            await _db.SaveChangesAsync(ct);
        }

        // reload status
        await _db.Entry(req).ReloadAsync(ct);

        var msg = needsHuman
            ? $"درخواست شما با موفقیت ثبت شد. پرونده برای کنترل و بررسی انسانی به کارشناس مربوطه ارجاع داده شد. حداکثر تا {humanDays} روز نتیجه مشخص شده و از طریق سامانه/پیامک به اطلاع شما خواهد رسید. شماره پیگیری: {req.RequestNumber}"
            : $"درخواست شما ثبت و به‌صورت سیستمی تأیید شد. مبلغ تسهیلات {facility:N0} ریال از جمع سبد کسر می‌شود. باقیمانده قابل پرداخت: {remaining:N0} ریال. لطفاً همین حالا پرداخت باقیمانده را انجام دهید تا قرارداد جاری شود.";

        return new SubmitResult(
            req.Id, req.RequestNumber, req.Status.ToString(), humanDays,
            req.HumanReviewDeadlineAt, cart, facility, remaining,
            needsHuman, !needsHuman, msg);
    }

    public async Task<int> ExpireHumanReviewsAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var list = await _db.FacilityRequests
            .Where(r => r.Status == RequestStatus.UnderReview
                        && r.HumanReviewDeadlineAt != null
                        && r.HumanReviewDeadlineAt < now)
            .ToListAsync(ct);
        foreach (var r in list)
        {
            await ChangeStatusAsync(r.Id, RequestStatus.HumanReviewExpired,
                "انقضای مهلت بررسی انسانی بدون اقدام کارشناس", "system", ct);
        }
        return list.Count;
    }

    public async Task ReopenHumanReviewAsync(Guid requestId, string? changedBy = null, CancellationToken ct = default)
    {
        var req = await _db.FacilityRequests.Include(r => r.SelectedPlan)
            .FirstOrDefaultAsync(r => r.Id == requestId, ct)
            ?? throw new InvalidOperationException("درخواست یافت نشد");
        if (req.Status != RequestStatus.HumanReviewExpired)
            throw new InvalidOperationException("فقط درخواست با وضعیت انقضای مهلت بررسی قابل بازگشایی است");
        var days = req.SelectedPlan?.HumanReviewDays ?? 3;
        if (days <= 0) days = 3;
        req.HumanReviewDeadlineAt = DateTime.UtcNow.AddDays(days);
        await ChangeStatusAsync(requestId, RequestStatus.UnderReview,
            "بازگشایی بررسی انسانی توسط سطح دسترسی بالا", changedBy, ct);
    }

    public async Task FinalizeContractAfterPaymentAsync(Guid requestId, string? trackingCode = null, CancellationToken ct = default)
    {
        var req = await GetByIdAsync(requestId, ct)
            ?? throw new InvalidOperationException("درخواست یافت نشد");
        if (req.Status is not (RequestStatus.Approved or RequestStatus.Submitted))
            throw new InvalidOperationException("وضعیت درخواست برای انعقاد قرارداد مناسب نیست");
        req.ContractedAt = DateTime.UtcNow;
        req.Notes = (req.Notes ?? "") + $" | پرداخت باقیمانده — پیگیری: {trackingCode}";
        await ChangeStatusAsync(requestId, RequestStatus.Active,
            $"پرداخت باقیمانده سبد انجام شد — قرارداد جاری (پیگیری {trackingCode})", ct: ct);
    }
}
