using System.Text.Json;
using System.Text.Json.Serialization;
using Rahkar.Application;
using Rahkar.Application.Interfaces;
using Rahkar.Domain.Entities;
using Rahkar.Application.Services;
using Rahkar.Infrastructure.Services;
using Rahkar.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Rahkar.Infrastructure;
using Rahkar.Infrastructure.Persistence;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// Prevent circular navigation graphs from breaking JSON / OpenAPI
builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
    o.SerializerOptions.MaxDepth = 32;
    o.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    o.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddOpenApi();
builder.Services.AddCors(o => o.AddPolicy("Frontend", p =>
{
    // Development: allow any localhost / 127.0.0.1 port (incl. Blazor 5006, 5131, Vite 5173)
    p.SetIsOriginAllowed(origin =>
        {
            if (string.IsNullOrEmpty(origin)) return false;
            try
            {
                var uri = new Uri(origin);
                return uri.Host is "localhost" or "127.0.0.1";
            }
            catch { return false; }
        })
     .AllowAnyHeader()
     .AllowAnyMethod()
     .AllowCredentials();
}));

var app = builder.Build();
await DbSeeder.SeedAsync(app.Services);

app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();

app.MapOpenApi();
app.MapScalarApiReference(options => options.WithTitle("Rahkar API"));

// ===== Auth =====
app.MapPost("/api/auth/otp/send", async (OtpRequest req, IAuthService auth) =>
{
    var (ok, msg) = await auth.SendOtpAsync(req.Mobile);
    return ok ? Results.Ok(new { success = true, message = msg }) : Results.BadRequest(new { success = false, message = msg });
}).WithTags("Auth");

app.MapPost("/api/auth/otp/verify", async (OtpVerifyRequest req, IAuthService auth) =>
{
    var (ok, token, msg) = await auth.VerifyOtpAsync(req.Mobile, req.Code, req.RememberMe);
    return ok ? Results.Ok(new { success = true, token, message = msg }) : Results.BadRequest(new { success = false, message = msg });
}).WithTags("Auth");

// ===== Customer Profile =====
app.MapGet("/api/persons/{id:guid}/profile", async (Guid id, ApplicationDbContext db) =>
{
    var p = await db.Persons.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
    if (p is null) return Results.NotFound();
    var identityLocked = p.LastIdentityInquiryId != null;
    return Results.Ok(new
    {
        p.Id,
        p.FirstName,
        p.LastName,
        p.NationalId,
        birthDate = p.BirthOrEstablishmentDate,
        p.MobileNumber,
        p.Email,
        p.Address,
        p.PostalCode,
        p.Iban,
        p.LastIdentityInquiryId,
        identityLocked,
        hasPassword = !string.IsNullOrEmpty(p.PasswordHash)
    });
}).WithTags("Profile");

app.MapPut("/api/persons/{id:guid}/profile", async (Guid id, ProfileUpdateDto dto, ApplicationDbContext db) =>
{
    var p = await db.Persons.FirstOrDefaultAsync(x => x.Id == id);
    if (p is null) return Results.NotFound();
    var locked = p.LastIdentityInquiryId != null;

    if (!locked)
    {
        if (dto.FirstName is not null) p.FirstName = dto.FirstName.Trim();
        if (dto.LastName is not null) p.LastName = dto.LastName.Trim();
        if (dto.NationalId is not null) p.NationalId = dto.NationalId.Trim();
        if (dto.BirthDate is DateOnly bd) p.BirthOrEstablishmentDate = bd;
    }

    if (dto.Email is not null) p.Email = dto.Email.Trim();
    if (dto.Address is not null) p.Address = dto.Address.Trim();
    if (dto.PostalCode is not null) p.PostalCode = dto.PostalCode.Trim();
    if (dto.Iban is not null) p.Iban = dto.Iban.Trim().Replace(" ", "").ToUpperInvariant();

    if (!string.IsNullOrWhiteSpace(dto.NewPassword))
    {
        if (dto.NewPassword.Length < 6)
            return Results.BadRequest(new { message = "رمز عبور حداقل ۶ کاراکتر باشد" });
        p.PasswordHash = Convert.ToBase64String(
            System.Security.Cryptography.SHA256.HashData(
                System.Text.Encoding.UTF8.GetBytes(dto.NewPassword)));
    }

    p.UpdatedAt = DateTime.UtcNow;
    await db.SaveChangesAsync();
    return Results.Ok(new
    {
        message = "پروفایل ذخیره شد",
        identityLocked = locked,
        displayName = string.Join(" ", new[] { p.FirstName, p.LastName }.Where(s => !string.IsNullOrWhiteSpace(s))).Trim()
    });
}).WithTags("Profile");

// ===== Contracts / Installments / Payments for customer =====
app.MapGet("/api/persons/{id:guid}/contracts", async (Guid id, ApplicationDbContext db) =>
{
    var list = await db.FacilityRequests.AsNoTracking()
        .Where(r => r.CustomerId == id &&
                    (r.Status == RequestStatus.Active || r.Status == RequestStatus.Contracted ||
                     r.Status == RequestStatus.Settled || r.Status == RequestStatus.Overdue ||
                     r.Status == RequestStatus.Approved))
        .OrderByDescending(r => r.ContractedAt ?? r.ApprovedAt ?? r.CreatedAt)
        .Select(r => new
        {
            r.Id,
            r.RequestNumber,
            status = r.Status.ToString(),
            contractDate = r.ContractedAt ?? r.ApprovedAt,
            r.RequestedAmount,
            r.ApprovedAmount,
            r.FacilityAmountRial,
            r.InstallmentCount,
            r.InterestRate
        })
        .ToListAsync();
    return Results.Ok(list);
}).WithTags("Contracts");

app.MapGet("/api/requests/{id:guid}/installments", async (Guid id, ApplicationDbContext db) =>
{
    var rows = await db.Installments.AsNoTracking()
        .Where(i => i.RequestId == id)
        .OrderBy(i => i.InstallmentNumber)
        .Select(i => new
        {
            i.Id,
            i.InstallmentNumber,
            dueDate = i.DueDate,
            i.PrincipalAmount,
            i.InterestAmount,
            i.TotalAmount,
            i.PaidAmount,
            i.PenaltyAmount,
            status = i.Status.ToString(),
            i.PaidAt
        })
        .ToListAsync();
    return Results.Ok(rows);
}).WithTags("Contracts");

app.MapGet("/api/requests/{id:guid}/payments", async (Guid id, ApplicationDbContext db) =>
{
    var rows = await db.PaymentTransactions.AsNoTracking()
        .Where(p => p.RequestId == id)
        .OrderByDescending(p => p.PaidAt ?? p.CreatedAt)
        .Select(p => new
        {
            p.Id,
            p.RequestId,
            p.InstallmentId,
            p.Amount,
            p.Status,
            p.TrackingCode,
            paidAt = p.PaidAt ?? p.CreatedAt,
            p.Description,
            purpose = p.Purpose.ToString(),
            methodType = p.MethodType.ToString(),
            chequeStatus = p.ChequeStatus.HasValue ? p.ChequeStatus.Value.ToString() : null,
            p.ChequeNumber,
            p.DaysLate,
            p.PenaltyCalculated
        })
        .ToListAsync();
    return Results.Ok(rows);
}).WithTags("Contracts");

// همه پرداخت‌های مشتری (داشبورد → پرداخت‌ها)
app.MapGet("/api/persons/{personId:guid}/payments", async (Guid personId, ApplicationDbContext db) =>
{
    var rows = await db.PaymentTransactions.AsNoTracking()
        .Where(p => p.PersonId == personId || (p.RequestId != null && db.FacilityRequests.Any(r => r.Id == p.RequestId && r.CustomerId == personId)))
        .OrderByDescending(p => p.PaidAt ?? p.CreatedAt)
        .Select(p => new
        {
            p.Id,
            p.RequestId,
            requestNumber = db.FacilityRequests.Where(r => r.Id == p.RequestId).Select(r => r.RequestNumber).FirstOrDefault(),
            p.InstallmentId,
            installmentNumber = p.InstallmentId == null ? (int?)null : db.Installments.Where(i => i.Id == p.InstallmentId).Select(i => (int?)i.InstallmentNumber).FirstOrDefault(),
            p.Amount,
            p.Status,
            p.TrackingCode,
            paidAt = p.PaidAt ?? p.CreatedAt,
            p.Description,
            purpose = p.Purpose.ToString(),
            methodType = p.MethodType.ToString(),
            chequeStatus = p.ChequeStatus.HasValue ? p.ChequeStatus.Value.ToString() : null,
            p.ChequeNumber,
            p.DaysLate,
            p.PenaltyCalculated
        })
        .ToListAsync();
    return Results.Ok(rows);
}).WithTags("Payments");

// پیش‌نمایش پرداخت قسط + جریمه دیرکرد
app.MapGet("/api/installments/{id:guid}/pay-preview", async (Guid id, ApplicationDbContext db) =>
{
    var inst = await db.Installments.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id);
    if (inst is null) return Results.NotFound();
    var req = await db.FacilityRequests.AsNoTracking().FirstOrDefaultAsync(r => r.Id == inst.RequestId);
    var today = DateOnly.FromDateTime(DateTime.Today);
    var daysLate = Math.Max(0, today.DayNumber - inst.DueDate.DayNumber);
    var rate = (double)(req?.InterestRate ?? 23m);
    // جریمه روزانه ≈ مبلغ قسط × (نرخ تسهیلات%/100) × 1.5 / 365
    var daily = (double)inst.TotalAmount * (rate / 100.0) * 1.5 / 365.0;
    var penalty = daysLate <= 0 ? 0m : Math.Round((decimal)(daily * daysLate), 0);
    var remain = Math.Max(0, inst.TotalAmount - inst.PaidAmount);
    var due = remain + penalty;
    return Results.Ok(new
    {
        installmentId = inst.Id,
        inst.InstallmentNumber,
        inst.DueDate,
        inst.TotalAmount,
        inst.PaidAmount,
        remain,
        daysLate,
        penalty,
        payable = due,
        interestRate = rate,
        formula = "مانده قسط + (مبلغ قسط × نرخ × 1.5 / 365 × روز تأخیر)"
    });
}).WithTags("Payments");

// ثبت پرداخت قسط (شبیه‌سازی موفق درگاه / صندوق)
app.MapPost("/api/installments/{id:guid}/pay", async (Guid id, InstallmentPayDto dto, ApplicationDbContext db) =>
{
    var inst = await db.Installments.FirstOrDefaultAsync(i => i.Id == id);
    if (inst is null) return Results.NotFound();
    var req = await db.FacilityRequests.FirstOrDefaultAsync(r => r.Id == inst.RequestId);
    if (req is null) return Results.NotFound();

    var today = DateOnly.FromDateTime(DateTime.Today);
    var daysLate = Math.Max(0, today.DayNumber - inst.DueDate.DayNumber);
    var rate = (double)(req.InterestRate ?? 23m);
    var daily = (double)inst.TotalAmount * (rate / 100.0) * 1.5 / 365.0;
    var penalty = daysLate <= 0 ? 0m : Math.Round((decimal)(daily * daysLate), 0);
    var remain = Math.Max(0, inst.TotalAmount - inst.PaidAmount);
    var payable = remain + penalty;
    var payAmount = dto.Amount > 0 ? dto.Amount : payable;
    if (payAmount <= 0) return Results.BadRequest(new { message = "مبلغ قابل پرداخت صفر است." });

    var method = Enum.TryParse<PaymentMethodType>(dto.MethodType ?? "OnlineGateway", true, out var mt) ? mt : PaymentMethodType.OnlineGateway;
    var track = string.IsNullOrWhiteSpace(dto.TrackingCode)
        ? $"PAY-{DateTime.Now:yyMMddHHmmss}{Random.Shared.Next(100,999)}"
        : dto.TrackingCode!;

    // تخصیص: ابتدا جریمه سپس اصل قسط
    var appliedPenalty = Math.Min(penalty, payAmount);
    var appliedInstallment = Math.Min(remain, payAmount - appliedPenalty);

    inst.PenaltyAmount = Math.Max(inst.PenaltyAmount, penalty);
    inst.PaidAmount += appliedInstallment;
    if (inst.PaidAmount >= inst.TotalAmount)
    {
        inst.Status = InstallmentStatus.Paid;
        inst.PaidAt = DateTime.UtcNow;
        inst.PaymentTrackingCode = track;
    }
    else if (inst.PaidAmount > 0)
        inst.Status = InstallmentStatus.Partial;
    else if (daysLate > 0)
        inst.Status = InstallmentStatus.Overdue;

    var pay = new PaymentTransaction
    {
        PersonId = req.CustomerId,
        RequestId = req.Id,
        InstallmentId = inst.Id,
        Amount = payAmount,
        Status = "Success",
        TrackingCode = track,
        Description = dto.Description ?? $"پرداخت قسط {inst.InstallmentNumber}" + (appliedPenalty > 0 ? $" + جریمه {appliedPenalty:N0}" : ""),
        PaidAt = DateTime.UtcNow,
        Purpose = appliedPenalty > 0 && appliedInstallment <= 0 ? PaymentPurpose.Penalty : PaymentPurpose.Installment,
        MethodType = method,
        DaysLate = daysLate,
        PenaltyCalculated = appliedPenalty,
        ChequeStatus = method == PaymentMethodType.Cheque
            ? (Enum.TryParse<ChequeStatus>(dto.ChequeStatus ?? "AtCashDesk", true, out var cs) ? cs : ChequeStatus.AtCashDesk)
            : null,
        ChequeNumber = dto.ChequeNumber,
        ChequeBankName = dto.ChequeBankName,
        ChequeDueDate = dto.ChequeDueDate
    };
    db.PaymentTransactions.Add(pay);
    await db.SaveChangesAsync();

    return Results.Ok(new
    {
        paymentId = pay.Id,
        track,
        payAmount,
        appliedInstallment,
        appliedPenalty,
        installmentStatus = inst.Status.ToString(),
        inst.PaidAmount
    });
}).WithTags("Payments");

// پیام‌های داشبورد مشتری
app.MapGet("/api/persons/{personId:guid}/messages", async (Guid personId, ApplicationDbContext db) =>
{
    var rows = await db.CustomerMessages.AsNoTracking()
        .Where(m => m.PersonId == personId)
        .OrderByDescending(m => m.CreatedAt)
        .Select(m => new
        {
            m.Id, m.RequestId, m.MessageType, m.Title, m.Body,
            m.IsRead, m.ReadAt, m.ActionUrl, m.CreatedAt
        })
        .ToListAsync();
    return Results.Ok(rows);
}).WithTags("Messages");

app.MapPost("/api/messages/{id:guid}/read", async (Guid id, ApplicationDbContext db) =>
{
    var m = await db.CustomerMessages.FirstOrDefaultAsync(x => x.Id == id);
    if (m is null) return Results.NotFound();
    m.IsRead = true;
    m.ReadAt = DateTime.UtcNow;
    await db.SaveChangesAsync();
    return Results.Ok();
}).WithTags("Messages");

// قراردادهای PDF با امضای الکترونیک
app.MapGet("/api/requests/{id:guid}/contracts", async (Guid id, ApplicationDbContext db) =>
{
    var rows = await db.ContractDocuments.AsNoTracking()
        .Where(c => c.RequestId == id)
        .Select(c => new
        {
            c.Id, c.Title, c.FileUrl, c.ContentType, c.FileSizeBytes,
            c.IsElectronicallySigned, c.SignatureProvider, c.SignatureTrackingCode,
            c.SignedAtUtc, c.SignerFullName, c.SignerNationalId
        })
        .ToListAsync();
    return Results.Ok(rows);
}).WithTags("Contracts");

// بسته‌های اعتبارسنجی برای ادمین
app.MapGet("/api/admin/packages", async (ApplicationDbContext db) =>
{
    var list = await db.InquiryPackages.AsNoTracking()
        .Where(p => p.IsActive)
        .OrderBy(p => p.DisplayOrder)
        .Select(p => new
        {
            p.Id, p.Code, p.Title, p.Description, p.IsActive, p.DisplayOrder,
            itemCount = p.Items.Count,
            ruleCount = p.Rules.Count,
            items = p.Items.OrderBy(i => i.DisplayOrder).Select(i => new
            {
                i.InquiryDefinitionId,
                code = i.InquiryDefinition != null ? i.InquiryDefinition.Code : null,
                title = i.InquiryDefinition != null ? i.InquiryDefinition.Title : null
            })
        })
        .ToListAsync();
    return Results.Ok(list);
}).WithTags("Admin");

// ثبت / ویرایش کالای خودرو برای درخواست (فرم مالک)
app.MapPut("/api/requests/{id:guid}/vehicle-goods", async (Guid id, VehicleGoodsDto dto, ApplicationDbContext db) =>
{
    var req = await db.FacilityRequests.Include(r => r.Items).FirstOrDefaultAsync(r => r.Id == id);
    if (req is null) return Results.NotFound();
    var details = System.Text.Json.JsonSerializer.Serialize(new
    {
        dto.Brand, dto.Model, dto.Year, dto.Color, dto.Chassis,
        dto.OwnerName, dto.OwnerMobile, dto.OwnerPriceRial, dto.City, dto.Notes
    });
    var item = req.Items.FirstOrDefault();
    if (item is null)
    {
        item = new RequestItem { RequestId = id, Quantity = 1, IsApproximate = true };
        db.RequestItems.Add(item);
    }
    item.Title = $"{dto.Brand} {dto.Model} — مدل {dto.Year}";
    item.Description = details;
    item.UnitPrice = dto.OwnerPriceRial;
    item.IsApproximate = true;
    req.GoodsAmountRial = (long)dto.OwnerPriceRial;
    req.GoodsAmountIsApproximate = true;
    req.WizardStep = "GoodsRegistration";
    req.UpdatedAt = DateTime.UtcNow;
    await db.SaveChangesAsync();
    return Results.Ok(new { req.Id, item.Title, req.GoodsAmountRial });
}).WithTags("Requests");


// ذخیره مرحله ویزارد
app.MapPut("/api/requests/{id:guid}/wizard-step", async (Guid id, WizardStepDto dto, ApplicationDbContext db) =>
{
    var req = await db.FacilityRequests.FirstOrDefaultAsync(r => r.Id == id);
    if (req is null) return Results.NotFound();
    req.WizardStep = string.IsNullOrWhiteSpace(dto.StepName) ? dto.Step.ToString() : dto.StepName;
    req.UpdatedAt = DateTime.UtcNow;
    await db.SaveChangesAsync();
    return Results.Ok(new { req.Id, req.WizardStep });
}).WithTags("Requests");

// چاپ قرارداد: پر کردن قالب طرح با داده درخواست
app.MapGet("/api/requests/{id:guid}/contract-print", async (Guid id, ApplicationDbContext db) =>
{
    var req = await db.FacilityRequests.AsNoTracking()
        .Include(r => r.Customer)
        .Include(r => r.SelectedPlan)
        .FirstOrDefaultAsync(r => r.Id == id);
    if (req is null) return Results.NotFound();

    var plan = req.SelectedPlan;
    var body = plan?.ContractTemplateBody;
    if (string.IsNullOrWhiteSpace(body))
    {
        var tpl = await db.ContractTemplates.AsNoTracking()
            .Where(t => t.IsActive && (t.PlanId == req.SelectedPlanId || t.PlanId == null))
            .OrderByDescending(t => t.PlanId == req.SelectedPlanId)
            .FirstOrDefaultAsync();
        body = tpl?.BodyTemplate;
    }
    if (string.IsNullOrWhiteSpace(body))
        body = "قرارداد تسهیلات {{PlanTitle}}\nمشتری: {{CustomerName}}\nکد ملی: {{NationalId}}\nمبلغ: {{FacilityAmount}}\nاقساط: {{InstallmentCount}}\nنرخ: {{InterestRate}}\nشماره درخواست: {{RequestNumber}}\nتاریخ: {{ContractDate}}";

    var customerName = $"{req.Customer?.FirstName} {req.Customer?.LastName}".Trim();
    var amount = req.FacilityAmountRial ?? (long?)(req.ApprovedAmount) ?? (long?)(req.RequestedAmount) ?? 0;
    var instCount = req.InstallmentCount ?? plan?.MinInstallments ?? 0;
    var rate = req.InterestRate ?? plan?.InterestRate ?? 0;
    var contractDate = req.ContractedAt ?? req.ApprovedAt ?? req.CreatedAt;
    var firstInst = await db.Installments.AsNoTracking()
        .Where(i => i.RequestId == id)
        .OrderBy(i => i.InstallmentNumber)
        .FirstOrDefaultAsync();
    var instAmount = firstInst?.TotalAmount ?? 0m;

    string R(string key, string val) => body = body!.Replace("{{" + key + "}}", val, StringComparison.OrdinalIgnoreCase);
    R("CustomerName", customerName);
    R("NationalId", req.Customer?.NationalId ?? "");
    R("Mobile", req.Customer?.MobileNumber ?? "");
    R("RequestNumber", req.RequestNumber ?? "");
    R("FacilityAmount", amount.ToString("N0"));
    R("InstallmentCount", instCount.ToString());
    R("InterestRate", rate.ToString("0.##"));
    R("PlanTitle", plan?.Title ?? plan?.CustomerDisplayTitle ?? "");
    R("ContractDate", contractDate.ToString("yyyy/MM/dd"));
    R("FirstDueDate", firstInst != null ? firstInst.DueDate.ToString("yyyy/MM/dd") : "");
    R("InstallmentAmount", instAmount.ToString("N0"));

    return Results.Ok(new {
        requestId = req.Id,
        requestNumber = req.RequestNumber,
        contentType = "text/plain",
        body,
        parameters = new {
            customerName,
            nationalId = req.Customer?.NationalId,
            mobile = req.Customer?.MobileNumber,
            facilityAmount = amount,
            installmentCount = instCount,
            interestRate = rate,
            planTitle = plan?.Title,
            contractDate,
            installmentAmount = instAmount
        }
    });
}).WithTags("Contracts");

// ===== Catalog (flat DTOs — no navigation cycles) =====
app.MapGet("/api/categories", async (IProductCategoryService svc) =>
{
    var list = await svc.GetRootCategoriesAsync();
    return Results.Ok(list.Select(MapCategory));
}).WithTags("Catalog");

app.MapGet("/api/plans", async (Guid? categoryId, IFacilityPlanService svc) =>
{
    var list = await svc.GetActivePlansAsync(categoryId);
    return Results.Ok(list.Select(MapPlan));
}).WithTags("Catalog");

app.MapGet("/api/plans/{id:guid}", async (Guid id, IFacilityPlanService svc) =>
{
    var p = await svc.GetByIdAsync(id);
    return p is null ? Results.NotFound() : Results.Ok(MapPlan(p));
}).WithTags("Catalog");


// ===== Products & Attributes =====
app.MapGet("/api/products", async (
    Guid? categoryId, string? categoryCode, string? search, string? sort,
    int? skip, int? take, string? filters, IProductService svc) =>
{
    Dictionary<string, string>? filterDict = null;
    if (!string.IsNullOrWhiteSpace(filters))
    {
        // filters format: code1:value1|code2:value2
        filterDict = filters.Split('|', StringSplitOptions.RemoveEmptyEntries)
            .Select(p => p.Split(':', 2))
            .Where(a => a.Length == 2)
            .ToDictionary(a => a[0], a => a[1]);
    }
    var req = new ProductFilterRequest(categoryId, categoryCode, search, sort, skip ?? 0, take ?? 12, filterDict);
    var (items, total) = await svc.SearchAsync(req);
    return Results.Ok(new { total, items });
}).WithTags("Products");

app.MapGet("/api/products/{id:guid}", async (Guid id, IProductService svc) =>
{
    var p = await svc.GetByIdAsync(id);
    return p is null ? Results.NotFound() : Results.Ok(p);
}).WithTags("Products");

app.MapGet("/api/product-attributes", async (Guid? categoryId, bool? filterableOnly, IProductService svc) =>
{
    var list = await svc.GetAttributeDefinitionsAsync(categoryId, filterableOnly ?? false);
    return Results.Ok(list);
}).WithTags("Products");

// ===== Requests =====
app.MapGet("/api/requests/customer/{customerId:guid}", async (Guid customerId, IFacilityRequestService svc) =>
{
    var list = await svc.GetByCustomerAsync(customerId);
    return Results.Ok(list.Select(MapRequest));
}).WithTags("Requests");

app.MapPost("/api/requests", async (CreateRequestDto dto, IFacilityRequestService svc) =>
{
    var r = await svc.CreateDraftAsync(dto.CustomerId);
    return Results.Created($"/api/requests/{r.Id}", MapRequest(r));
}).WithTags("Requests");

app.MapGet("/api/requests/{id:guid}", async (Guid id, IFacilityRequestService svc) =>
{
    var r = await svc.GetByIdAsync(id);
    return r is null ? Results.NotFound() : Results.Ok(MapRequest(r));
}).WithTags("Requests");

app.MapGet("/api/requests/by-number/{number}", async (string number, IFacilityRequestService svc) =>
{
    var r = await svc.GetByNumberAsync(number);
    return r is null ? Results.NotFound() : Results.Ok(MapRequest(r));
}).WithTags("Requests");

app.MapPost("/api/requests/{id:guid}/submit", async (Guid id, SubmitBody? body, IFacilityRequestService svc, IProductReservationService reservations) =>
{
    var result = await svc.SubmitAsync(id, body?.CartTotalRial, body?.FacilityAmountRial);
    // قفل قطعی کالاهای رزرو شده این درخواست (Held → Confirmed)
    var (ok, msg) = await reservations.ConfirmForRequestAsync(id);
    return Results.Ok(new
    {
        message = result.CustomerMessage,
        reservation = msg,
        reservationOk = ok,
        result.RequestNumber,
        result.Status,
        result.HumanReviewDays,
        result.HumanReviewDeadlineAt,
        result.CartTotalRial,
        result.FacilityAmountRial,
        result.RemainingPayableRial,
        result.RequiresHumanReview,
        result.RequiresImmediatePayment
    });
}).WithTags("Requests");

app.MapPost("/api/requests/expire-human-reviews", async (IFacilityRequestService svc) =>
{
    var n = await svc.ExpireHumanReviewsAsync();
    return Results.Ok(new { expired = n });
}).WithTags("Requests");

app.MapPost("/api/requests/{id:guid}/reopen-human-review", async (Guid id, IFacilityRequestService svc) =>
{
    await svc.ReopenHumanReviewAsync(id, "admin");
    return Results.Ok(new { message = "به وضعیت در حال بررسی منتقل شد" });
}).WithTags("Requests");

app.MapPost("/api/requests/{id:guid}/finalize-after-payment", async (Guid id, FinalizePayBody? body, IFacilityRequestService svc) =>
{
    await svc.FinalizeContractAfterPaymentAsync(id, body?.TrackingCode);
    return Results.Ok(new { message = "قرارداد جاری شد" });
}).WithTags("Requests");

// ===== Installments PMT =====
app.MapPost("/api/installments/calculate", (PmtRequest req, IInstallmentService svc) =>
{
    var schedule = svc.CalculatePmtSchedule(req.Principal, req.AnnualRatePercent, req.Count,
        req.FirstDueDate ?? DateOnly.FromDateTime(DateTime.Today.AddMonths(1)));
    return Results.Ok(schedule);
}).WithTags("Installments");

app.MapGet("/api/installments/{requestId:guid}", async (Guid requestId, IInstallmentService svc) =>
{
    var list = await svc.GetByRequestAsync(requestId);
    return Results.Ok(list.Select(i => new
    {
        i.Id,
        i.RequestId,
        i.InstallmentNumber,
        i.DueDate,
        i.PrincipalAmount,
        i.InterestAmount,
        i.TotalAmount,
        i.PaidAmount,
        i.PenaltyAmount,
        status = i.Status.ToString(),
        i.PaidAt,
        i.PaymentTrackingCode
    }));
}).WithTags("Installments");

app.MapPost("/api/installments/{requestId:guid}/generate", async (Guid requestId, PmtRequest req, IInstallmentService svc) =>
{
    var list = await svc.GenerateAndSaveAsync(requestId, req.Principal, req.AnnualRatePercent, req.Count,
        req.FirstDueDate ?? DateOnly.FromDateTime(DateTime.Today.AddMonths(1)));
    return Results.Ok(list.Select(i => new
    {
        i.InstallmentNumber,
        i.DueDate,
        i.PrincipalAmount,
        i.InterestAmount,
        i.TotalAmount
    }));
}).WithTags("Installments");

// ===== Admin (request/response DTOs only) =====
app.MapGet("/api/admin/plans", async (IAdminPlanService svc) =>
{
    var list = await svc.GetAllAsync();
    return Results.Ok(list.Select(MapPlan));
}).WithTags("Admin");

app.MapPost("/api/admin/plans", async (PlanWriteDto dto, IAdminPlanService svc) =>
{
    var plan = new FacilityPlan
    {
        Code = dto.Code,
        Title = dto.Title,
        Description = dto.Description,
        IsActive = dto.IsActive,
        IsNegotiableRate = dto.IsNegotiableRate,
        InterestRate = dto.InterestRate,
        MinAmount = dto.MinAmount,
        MaxAmount = dto.MaxAmount,
        MaxPercentageOfInvoice = dto.MaxPercentageOfInvoice,
        MinInstallments = dto.MinInstallments,
        MaxInstallments = dto.MaxInstallments,
        InstallmentIntervalMonths = dto.InstallmentIntervalMonths <= 0 ? 1 : dto.InstallmentIntervalMonths,
        PaymentMethod = dto.PaymentMethod,
        InquiryPackageId = dto.InquiryPackageId,
        ProductCategoryId = dto.ProductCategoryId
    };
    var created = await svc.CreateAsync(plan);
    return Results.Ok(MapPlan(created));
}).WithTags("Admin");

app.MapPut("/api/admin/plans/{id:guid}", async (Guid id, PlanWriteDto dto, IAdminPlanService svc) =>
{
    var plan = new FacilityPlan
    {
        Id = id,
        Code = dto.Code,
        Title = dto.Title,
        Description = dto.Description,
        IsActive = dto.IsActive,
        IsNegotiableRate = dto.IsNegotiableRate,
        InterestRate = dto.InterestRate,
        MinAmount = dto.MinAmount,
        MaxAmount = dto.MaxAmount,
        MaxPercentageOfInvoice = dto.MaxPercentageOfInvoice,
        MinInstallments = dto.MinInstallments,
        MaxInstallments = dto.MaxInstallments,
        InstallmentIntervalMonths = dto.InstallmentIntervalMonths <= 0 ? 1 : dto.InstallmentIntervalMonths,
        PaymentMethod = dto.PaymentMethod,
        InquiryPackageId = dto.InquiryPackageId,
        ProductCategoryId = dto.ProductCategoryId
    };
    var updated = await svc.UpdateAsync(plan);
    return Results.Ok(MapPlan(updated));
}).WithTags("Admin");

app.MapDelete("/api/admin/plans/{id:guid}", async (Guid id, IAdminPlanService svc) =>
{
    await svc.DeleteAsync(id);
    return Results.NoContent();
}).WithTags("Admin");

app.MapPost("/api/admin/plans/{id:guid}/toggle", async (Guid id, IAdminPlanService svc) =>
{
    await svc.ToggleActiveAsync(id);
    return Results.Ok(new { success = true });
}).WithTags("Admin");

app.MapGet("/api/admin/categories", async (IAdminCategoryService svc) =>
{
    var list = await svc.GetAllAsync();
    return Results.Ok(list.Select(MapCategory));
}).WithTags("Admin");

app.MapPost("/api/admin/categories", async (CategoryWriteDto dto, IAdminCategoryService svc) =>
{
    var cat = new ProductCategory
    {
        Title = dto.Title,
        Code = dto.Code,
        ParentId = dto.ParentId,
        IsLeaf = dto.IsLeaf,
        DisplayOrder = dto.DisplayOrder,
        IsActive = dto.IsActive,
        ImageUrl = dto.ImageUrl
    };
    var created = await svc.CreateAsync(cat);
    return Results.Ok(MapCategory(created));
}).WithTags("Admin");

app.MapGet("/api/admin/inquiries", async (IAdminInquiryService svc) =>
{
    var list = await svc.GetAllAsync();
    return Results.Ok(list.Select(d => new
    {
        d.Id,
        d.Code,
        d.Title,
        d.ApiUrl,
        d.ResultType,
        d.ValidityMinutes,
        d.IsActive,
        d.IsInternal,
        d.Cost,
        d.OwnerOrganization
    }));
}).WithTags("Admin");

// ===== Payment =====
app.MapGet("/api/payment/gateways", () => Results.Ok(new[]
{
    new { code = "Mellat", title = "بانک ملت" },
    new { code = "Parsian", title = "بانک پارسیان" },
    new { code = "Melli", title = "بانک ملی" }
})).WithTags("Payment");

app.MapPost("/api/payment/pay", (PayRequest req) =>
{
    var tracking = Random.Shared.Next(100000000, 999999999).ToString();
    return Results.Ok(new { success = true, trackingCode = tracking, message = "پرداخت شبیه‌سازی‌شده موفق" });
}).WithTags("Payment");


// ===== استعلام‌های نمونه (نتایج تصادفی واقعی‌نما) =====
app.MapPost("/api/inquiries/credit-grade", (InquiryPersonReq req) =>
{
    var grades = new[] { "A++", "A+", "A", "B+", "B", "C", "D" };
    var g = grades[Random.Shared.Next(grades.Length)];
    return Results.Ok(new
    {
        inquiryCode = "CREDIT_GRADE",
        source = "بانک مرکزی",
        nationalId = req.NationalId,
        grade = g,
        score = g switch { "A++" => 920, "A+" => 880, "A" => 840, "B+" => 780, "B" => 720, "C" => 640, _ => 500 },
        outputs = new { CreditGrade = g }
    });
}).WithTags("Inquiries");

app.MapPost("/api/inquiries/facility-summary", (InquiryPersonReq req) =>
{
    var facilities = new List<object>();
    var n = Random.Shared.Next(0, 6);
    long overdueAmt = 0; int overdueCnt = 0; int currentCnt = 0;
    for (var i = 0; i < n; i++)
    {
        var overdue = Random.Shared.NextDouble() < 0.35;
        var amount = Random.Shared.Next(50, 800) * 10_000_000L;
        var inst = amount / Random.Shared.Next(12, 48);
        if (overdue) { overdueCnt++; overdueAmt += amount; }
        else currentCnt++;
        facilities.Add(new
        {
            status = overdue ? "Overdue" : "Current",
            amount,
            installmentAmount = inst
        });
    }
    return Results.Ok(new
    {
        inquiryCode = "FACILITY_SUMMARY",
        source = "بانک مرکزی",
        nationalId = req.NationalId,
        facilities,
        outputs = new
        {
            OverdueCount = overdueCnt,
            OverdueAmount = overdueAmt,
            CurrentCount = currentCnt,
            OpenFacilityCount = n
        }
    });
}).WithTags("Inquiries");

app.MapPost("/api/inquiries/shahkar", (InquiryShahkarReq req) =>
{
    var match = string.IsNullOrWhiteSpace(req.Mobile) || string.IsNullOrWhiteSpace(req.NationalId)
        ? false
        : Random.Shared.NextDouble() > 0.15;
    return Results.Ok(new
    {
        inquiryCode = "SHAHKAR",
        source = "سامانه CRA / شاهکار",
        match,
        mobile = req.Mobile,
        nationalId = req.NationalId,
        outputs = new { MobileNationalMatch = match }
    });
}).WithTags("Inquiries");

app.MapPost("/api/inquiries/civil-registry", (InquiryPersonReq req) =>
{
    var first = new[] { "علی", "رضا", "مریم", "زهرا", "حسین", "سارا" }[Random.Shared.Next(6)];
    var last = new[] { "محمدی", "حسینی", "رضایی", "کریمی", "موسوی" }[Random.Shared.Next(5)];
    return Results.Ok(new
    {
        inquiryCode = "CIVIL_REGISTRY",
        source = "ثبت احوال",
        nationalId = req.NationalId,
        firstName = first,
        lastName = last,
        fatherName = "محمد",
        birthDate = req.BirthDate ?? "1370/01/01",
        photoUrl = (string?)null,
        isAlive = true,
        outputs = new { FirstName = first, LastName = last, IsAlive = true }
    });
}).WithTags("Inquiries");

app.MapPost("/api/inquiries/bounced-cheque", (InquiryPersonReq req) =>
{
    var count = Random.Shared.Next(0, 3);
    var amount = count == 0 ? 0 : Random.Shared.Next(5, 80) * 1_000_000L;
    return Results.Ok(new
    {
        inquiryCode = "BOUNCED_CHEQUE",
        source = "صیاد / بانک مرکزی",
        nationalId = req.NationalId,
        bouncedCount = count,
        bouncedAmount = amount,
        outputs = new { BouncedChequeCount = count, BouncedChequeAmount = amount }
    });
}).WithTags("Inquiries");

app.MapPost("/api/inquiries/property-value", (InquiryPropertyReq req) =>
{
    var baseVal = Random.Shared.Next(3, 40) * 1_000_000_000L;
    return Results.Ok(new
    {
        inquiryCode = "PROPERTY_VALUE",
        source = "کارشناسی ملک (نمونه)",
        address = req.Address,
        postalCode = req.PostalCode,
        estimatedValueRial = baseVal,
        areaSqm = Random.Shared.Next(60, 220),
        outputs = new { EstimatedValueRial = baseVal }
    });
}).WithTags("Inquiries");

app.MapPost("/api/inquiries/internal-leasing", (InquiryPersonReq req) =>
{
    var open = Random.Shared.NextDouble() < 0.2;
    return Results.Ok(new
    {
        inquiryCode = "INTERNAL_LEASING",
        source = "لیزینگ داخلی",
        hasOpenCase = open,
        openCaseCount = open ? Random.Shared.Next(1, 3) : 0,
        outputs = new { HasOpenLeasingCase = open }
    });
}).WithTags("Inquiries");



// —— صیاد بانک مرکزی ——
app.MapPost("/api/sayyad/inquire", async (SayyadInquireDto dto, ISayyadService sayyad) =>
{
    var r = await sayyad.InquireAsync(dto.SayyadId ?? "", dto.NationalId);
    return Results.Ok(r);
}).WithTags("Sayyad");

app.MapPost("/api/sayyad/register-receipt", async (SayyadRegisterRequest dto, ISayyadService sayyad) =>
{
    var r = await sayyad.RegisterReceiptAsync(dto);
    return r.Success ? Results.Ok(r) : Results.BadRequest(r);
}).WithTags("Sayyad");

app.MapPost("/api/sayyad/transfer", async (SayyadTransferDto dto, ISayyadService sayyad) =>
{
    var r = await sayyad.RegisterTransferAsync(dto.SayyadId ?? "", dto.FromNationalId ?? "", dto.ToNationalId ?? "");
    return r.Success ? Results.Ok(r) : Results.BadRequest(r);
}).WithTags("Sayyad");

// اعتبارسنجی تضامین درخواست در برابر طرح
app.MapPost("/api/requests/{id:guid}/collaterals/validate", async (Guid id, ApplicationDbContext db) =>
{
    var req = await db.FacilityRequests.FirstOrDefaultAsync(r => r.Id == id);
    if (req is null) return Results.NotFound();
    if (req.SelectedPlanId is null) return Results.BadRequest(new { message = "طرح انتخاب نشده" });
    var plan = await db.FacilityPlans.FirstOrDefaultAsync(p => p.Id == req.SelectedPlanId);
    if (plan is null) return Results.BadRequest(new { message = "طرح یافت نشد" });
    var required = await db.PlanRequiredCollaterals.AsNoTracking().Where(c => c.PlanId == plan.Id).ToListAsync();
    var groupReqs = await db.PlanGroupRequirements.AsNoTracking().Where(g => g.PlanId == plan.Id).ToListAsync();
    var submitted = await db.RequestCollaterals.AsNoTracking().Where(c => c.RequestId == id).ToListAsync();
    var facility = (decimal)(req.FacilityAmountRial ?? (long?)(req.ApprovedAmount ?? req.RequestedAmount) ?? 0);
    // اصل+فرع تقریبی: تسهیلات × (1 + نرخ/100)
    var rate = (plan.InterestRate ?? 0) / 100m;
    var principalInterest = facility * (1 + rate);
    var result = CollateralValidationService.Validate(plan, required, groupReqs, submitted, principalInterest);
    return Results.Ok(result);
}).WithTags("Collaterals");

// ثبت/به‌روزرسانی تضامین درخواست + استعلام صیاد برای چک
app.MapPost("/api/requests/{id:guid}/collaterals", async (Guid id, RequestCollateralUpsertDto dto, ApplicationDbContext db, ISayyadService sayyad) =>
{
    var req = await db.FacilityRequests.FirstOrDefaultAsync(r => r.Id == id);
    if (req is null) return Results.NotFound();

    RequestCollateral entity;
    if (dto.Id is Guid existingId)
    {
        entity = await db.RequestCollaterals.FirstOrDefaultAsync(c => c.Id == existingId && c.RequestId == id)
                 ?? new RequestCollateral { Id = Guid.NewGuid(), RequestId = id, CreatedAt = DateTime.UtcNow };
        if (entity.RequestId != id) { entity.RequestId = id; db.RequestCollaterals.Add(entity); }
    }
    else
    {
        entity = new RequestCollateral { Id = Guid.NewGuid(), RequestId = id, CreatedAt = DateTime.UtcNow };
        db.RequestCollaterals.Add(entity);
    }

    entity.CollateralType = dto.CollateralType ?? entity.CollateralType;
    entity.Title = dto.Title ?? entity.Title;
    entity.GroupCode = dto.GroupCode;
    entity.Weight = dto.Weight ?? entity.Weight;
    entity.EstimatedValue = dto.EstimatedValue;
    entity.DetailsJson = dto.DetailsJson;
    entity.Status = dto.Status ?? "Submitted";
    entity.ChequeSerial = dto.ChequeSerial;
    entity.ChequeBankCode = dto.ChequeBankCode;
    entity.ChequeDueDate = dto.ChequeDueDate;
    entity.ChequeAmountRial = dto.ChequeAmountRial;
    entity.GuarantorPersonId = dto.GuarantorPersonId;
    entity.GuarantorPackagePassed = dto.GuarantorPackagePassed ?? false;
    entity.UpdatedAt = DateTime.UtcNow;

    // یکپارچه‌سازی صیاد برای چک
    var isCheque = (entity.CollateralType ?? "").Contains("چک") || (entity.CollateralType ?? "").Contains("صیاد");
    if (isCheque && !string.IsNullOrWhiteSpace(dto.SayyadId))
    {
        var inquiry = await sayyad.InquireAsync(dto.SayyadId, dto.IssuerNationalId);
        entity.SayyadId = inquiry.SayyadId ?? dto.SayyadId;
        entity.SayyadStatus = inquiry.Status;
        entity.SayyadInquiredAt = DateTime.UtcNow;
        entity.SayyadResponseJson = inquiry.RawJson;
        if (inquiry.AmountRial is long amt) entity.ChequeAmountRial ??= amt;
        if (inquiry.DueDate is DateOnly dd) entity.ChequeDueDate ??= dd;
        if (inquiry.Success && inquiry.Status is "Accepted" or "Registered")
        {
            // ثبت دریافت در صیاد به نام شرکت
            var reg = await sayyad.RegisterReceiptAsync(new SayyadRegisterRequest
            {
                SayyadId = entity.SayyadId!,
                ReceiverNationalId = dto.ReceiverNationalId ?? "14000000000",
                ReceiverName = dto.ReceiverName ?? "شرکت لیزینگ راهکار",
                AmountRial = entity.ChequeAmountRial ?? 0,
                DueDate = entity.ChequeDueDate ?? DateOnly.FromDateTime(DateTime.Today.AddMonths(1)),
                Description = $"تضمین درخواست {req.RequestNumber}"
            });
            if (reg.Success)
            {
                entity.SayyadStatus = "Registered";
                entity.Status = "Verified";
            }
            else
            {
                entity.Status = "Rejected";
                entity.SayyadStatus = reg.Status ?? "Rejected";
            }
        }
        else
        {
            entity.Status = "Rejected";
        }
    }

    await db.SaveChangesAsync();
    return Results.Ok(new
    {
        entity.Id, entity.CollateralType, entity.Title, entity.Status,
        entity.SayyadId, entity.SayyadStatus, entity.ChequeAmountRial, entity.ChequeDueDate,
        entity.GuarantorPackagePassed
    });
}).WithTags("Collaterals");

app.MapGet("/api/requests/{id:guid}/collaterals", async (Guid id, ApplicationDbContext db) =>
{
    var rows = await db.RequestCollaterals.AsNoTracking().Where(c => c.RequestId == id)
        .Select(c => new {
            c.Id, c.CollateralType, c.Title, c.GroupCode, c.Weight, c.EstimatedValue, c.Status,
            c.SayyadId, c.SayyadStatus, c.SayyadInquiredAt, c.ChequeSerial, c.ChequeAmountRial, c.ChequeDueDate,
            c.GuarantorPersonId, c.GuarantorPackagePassed
        }).ToListAsync();
    return Results.Ok(rows);
}).WithTags("Collaterals");


app.MapGet("/api/health", () => Results.Ok(new { status = "ok", app = "Rahkar API", time = DateTime.UtcNow }));


// —— رزرو / قفل کالا (Soft Hold) ——
app.MapPost("/api/reservations/hold", async (HoldRequest body, IProductReservationService svc) =>
{
    var (ok, msg, items) = await svc.HoldCartAsync(body.RequestId, body.CustomerId, body.Items);
    return ok ? Results.Ok(new { message = msg, items }) : Results.BadRequest(new { message = msg });
}).WithTags("Reservations");

app.MapGet("/api/reservations/by-request/{requestId:guid}", async (Guid requestId, IProductReservationService svc) =>
{
    var items = await svc.GetByRequestAsync(requestId);
    return Results.Ok(items);
}).WithTags("Reservations");

app.MapPost("/api/reservations/{id:guid}/release", async (Guid id, ReleaseRequest body, IProductReservationService svc) =>
{
    var (ok, msg) = await svc.ReleaseAsync(id, body.Reason ?? "manual");
    return ok ? Results.Ok(new { message = msg }) : Results.BadRequest(new { message = msg });
}).WithTags("Reservations");

/// <summary>وب‌هوک پارتنر: وقتی کالا از قفل خارج شد این endpoint را صدا می‌زند</summary>
app.MapPost("/api/reservations/partner-unlock", async (PartnerUnlockRequest body, IProductReservationService svc) =>
{
    var (ok, msg) = await svc.PartnerUnlockAsync(body.UnlockToken, body.PartnerRef);
    return ok ? Results.Ok(new { message = msg }) : Results.BadRequest(new { message = msg });
}).WithTags("Reservations");

app.MapGet("/api/products/{id:guid}/availability", async (Guid id, int? qty, IProductReservationService svc) =>
{
    var (available, message) = await svc.IsProductAvailableAsync(id, qty ?? 1);
    return Results.Ok(new { available, message });
}).WithTags("Products");

app.MapPost("/api/reservations/expire-overdue", async (IProductReservationService svc) =>
{
    var n = await svc.ExpireOverdueAsync();
    return Results.Ok(new { expired = n });
}).WithTags("Reservations");

app.MapPost("/api/products/validate-unique-attributes", async (UniqueAttrRequest body, IProductAttributeUniquenessService svc) =>
{
    var dict = body.Values?.ToDictionary(x => x.AttributeDefinitionId, x => x.Value) ?? new();
    var (ok, err) = await svc.ValidateUniqueAttributesAsync(body.ProductId, dict);
    return ok ? Results.Ok(new { ok = true }) : Results.BadRequest(new { ok = false, message = err });
}).WithTags("Products");


// —— ارزیابی قواعد احراز طرح ——
app.MapPost("/api/plans/{planId:guid}/eligibility", async (Guid planId, EligibilityRequest body, IPlanEligibilityService svc) =>
{
    var result = await svc.EvaluatePlanAsync(planId, body.PersonId);
    return Results.Ok(result);
}).WithTags("PlanEligibility");

app.MapPost("/api/plans/filter-eligible", async (FilterEligibleRequest body, IPlanEligibilityService svc) =>
{
    var ids = await svc.FilterEligiblePlanIdsAsync(body.PlanIds, body.PersonId);
    return Results.Ok(ids);
}).WithTags("PlanEligibility");


// ========== Admin extended APIs ==========
app.MapGet("/api/admin/requests", async (ApplicationDbContext db,
    Guid? categoryId, Guid? planId, string? status, DateTime? from, DateTime? to,
    decimal? minAmount, decimal? maxAmount, string? q, bool? needsReview, bool? contracted) =>
{
    var query = db.FacilityRequests.AsNoTracking().AsQueryable();
    if (categoryId is Guid c) query = query.Where(r => r.ProductCategoryId == c);
    if (planId is Guid p) query = query.Where(r => r.SelectedPlanId == p);
    if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<RequestStatus>(status, true, out var st))
        query = query.Where(r => r.Status == st);
    if (from is DateTime f) query = query.Where(r => r.CreatedAt >= f);
    if (to is DateTime tt) query = query.Where(r => r.CreatedAt <= tt);
    if (minAmount is decimal mn) query = query.Where(r => (r.RequestedAmount ?? 0) >= mn);
    if (maxAmount is decimal mx) query = query.Where(r => (r.RequestedAmount ?? 0) <= mx);
    if (needsReview == true) query = query.Where(r => r.Status == RequestStatus.UnderReview);
    if (contracted == true)
        query = query.Where(r => r.Status == RequestStatus.Active || r.Status == RequestStatus.Contracted || r.Status == RequestStatus.Settled);
    else
    {
        // لیست درخواست‌های ادمین: قراردادشده/جاری/تسویه نمایش داده نشوند
        var excludeContracted = new[] { RequestStatus.Active, RequestStatus.Contracted, RequestStatus.Settled };
        query = query.Where(r => !excludeContracted.Contains(r.Status));
    }
    if (!string.IsNullOrWhiteSpace(q))
        query = query.Where(r => r.RequestNumber.Contains(q) || (r.Notes != null && r.Notes.Contains(q)));

    var list = await query.OrderByDescending(r => r.CreatedAt).Take(500)
        .Select(r => new {
            r.Id, r.RequestNumber, StatusRaw = r.Status, r.CreatedAt, r.SubmittedAt, r.ContractedAt,
            r.RequestedAmount, r.ApprovedAmount, r.FacilityAmountRial, r.InstallmentCount, r.InterestRate,
            r.ProductCategoryId, r.SelectedPlanId, r.WizardStep, r.CustomerId,
            customerName = db.Persons.Where(p => p.Id == r.CustomerId).Select(p => p.FirstName + " " + p.LastName).FirstOrDefault(),
            customerMobile = db.Persons.Where(p => p.Id == r.CustomerId).Select(p => p.MobileNumber).FirstOrDefault(),
            planTitle = db.FacilityPlans.Where(p => p.Id == r.SelectedPlanId).Select(p => p.Title).FirstOrDefault(),
            categoryTitle = db.ProductCategories.Where(c => c.Id == r.ProductCategoryId).Select(c => c.Title).FirstOrDefault(),
            needsReview = r.Status == RequestStatus.UnderReview
        }).ToListAsync();
    var rows = list.Select(r => new {
        r.Id, r.RequestNumber, status = r.StatusRaw.ToString(), r.CreatedAt, r.SubmittedAt, r.ContractedAt,
        r.RequestedAmount, r.ApprovedAmount, r.FacilityAmountRial, r.InstallmentCount, r.InterestRate,
        r.ProductCategoryId, r.SelectedPlanId, r.WizardStep, r.CustomerId,
        r.customerName, r.customerMobile, r.planTitle, r.categoryTitle, r.needsReview
    });
    return Results.Ok(rows);
}).WithTags("Admin");

app.MapGet("/api/admin/contracts", async (ApplicationDbContext db,
    Guid? planId, string? status, DateTime? from, DateTime? to) =>
{
    var allowed = new[] { RequestStatus.Active, RequestStatus.Contracted, RequestStatus.Settled, RequestStatus.Approved };
    var query = db.FacilityRequests.AsNoTracking().Where(r => allowed.Contains(r.Status));
    if (planId is Guid p) query = query.Where(r => r.SelectedPlanId == p);
    if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<RequestStatus>(status, true, out var st))
        query = query.Where(r => r.Status == st);
    if (from is DateTime f) query = query.Where(r => (r.ContractedAt ?? r.CreatedAt) >= f);
    if (to is DateTime tt) query = query.Where(r => (r.ContractedAt ?? r.CreatedAt) <= tt);
    var list = await query.OrderByDescending(r => r.ContractedAt ?? r.CreatedAt).Take(500)
        .Select(r => new {
            r.Id, r.RequestNumber, StatusRaw = r.Status, contractDate = r.ContractedAt ?? r.ApprovedAt,
            r.FacilityAmountRial, r.InstallmentCount, r.InterestRate,
            customerName = db.Persons.Where(p => p.Id == r.CustomerId).Select(p => p.FirstName + " " + p.LastName).FirstOrDefault(),
            planTitle = db.FacilityPlans.Where(p => p.Id == r.SelectedPlanId).Select(p => p.Title).FirstOrDefault(),
            paidInstallments = db.Installments.Count(i => i.RequestId == r.Id && i.Status == InstallmentStatus.Paid),
            totalInstallments = db.Installments.Count(i => i.RequestId == r.Id),
            overdueCount = db.Installments.Count(i => i.RequestId == r.Id && i.Status == InstallmentStatus.Overdue)
        }).ToListAsync();
    var rows = list.Select(r => new {
        r.Id, r.RequestNumber, status = r.StatusRaw.ToString(), r.contractDate,
        r.FacilityAmountRial, r.InstallmentCount, r.InterestRate,
        r.customerName, r.planTitle, r.paidInstallments, r.totalInstallments, r.overdueCount
    });
    return Results.Ok(rows);
}).WithTags("Admin");

app.MapPost("/api/admin/requests/{id:guid}/review", async (Guid id, AdminReviewDto dto, ApplicationDbContext db) =>
{
    var req = await db.FacilityRequests.FirstOrDefaultAsync(r => r.Id == id);
    if (req is null) return Results.NotFound();
    var from = req.Status;
    if (dto.Approve)
    {
        req.Status = RequestStatus.Approved;
        req.ApprovedAt = DateTime.UtcNow;
        req.ApprovedAmount = dto.FinalGoodsAmountRial.HasValue ? dto.FinalGoodsAmountRial : req.ApprovedAmount;
        if (dto.FinalGoodsAmountRial is long amt) req.FacilityAmountRial = amt;
    }
    else
    {
        req.Status = RequestStatus.Rejected;
        req.Notes = (req.Notes ?? "") + " | رد کارشناس: " + (dto.Note ?? "");
    }
    if (!string.IsNullOrWhiteSpace(dto.ExpertNote))
        req.Notes = (req.Notes ?? "") + " | " + dto.ExpertNote;
    db.RequestStatusLogs.Add(new RequestStatusLog
    {
        RequestId = id, FromStatus = from, ToStatus = req.Status,
        Description = dto.Note ?? (dto.Approve ? "تأیید کارشناس" : "رد کارشناس"),
        ChangedBy = dto.Reviewer ?? "admin"
    });
    await db.SaveChangesAsync();
    return Results.Ok(new { req.Id, status = req.Status.ToString() });
}).WithTags("Admin");

// SMS templates CRUD
app.MapGet("/api/admin/sms-templates", async (ApplicationDbContext db) =>
    Results.Ok(await db.SmsTemplates.AsNoTracking().OrderBy(x => x.Title).ToListAsync())).WithTags("Admin");

app.MapPost("/api/admin/sms-templates", async (SmsTemplate body, ApplicationDbContext db) =>
{
    body.Id = Guid.NewGuid();
    body.CreatedAt = DateTime.UtcNow;
    db.SmsTemplates.Add(body);
    await db.SaveChangesAsync();
    return Results.Ok(body);
}).WithTags("Admin");

app.MapPut("/api/admin/sms-templates/{id:guid}", async (Guid id, SmsTemplate body, ApplicationDbContext db) =>
{
    var e = await db.SmsTemplates.FirstOrDefaultAsync(x => x.Id == id);
    if (e is null) return Results.NotFound();
    e.Code = body.Code; e.Title = body.Title; e.IsActive = body.IsActive;
    e.BodyTemplate = body.BodyTemplate; e.Description = body.Description;
    e.UpdatedAt = DateTime.UtcNow;
    await db.SaveChangesAsync();
    return Results.Ok(e);
}).WithTags("Admin");

app.MapDelete("/api/admin/sms-templates/{id:guid}", async (Guid id, ApplicationDbContext db) =>
{
    var e = await db.SmsTemplates.FirstOrDefaultAsync(x => x.Id == id);
    if (e is null) return Results.NotFound();
    e.IsDeleted = true; e.UpdatedAt = DateTime.UtcNow;
    await db.SaveChangesAsync();
    return Results.Ok();
}).WithTags("Admin");

app.MapPost("/api/admin/sms/send", async (AdminSmsSendDto dto, ApplicationDbContext db) =>
{
    var tpl = await db.SmsTemplates.AsNoTracking().FirstOrDefaultAsync(t => t.Id == dto.TemplateId && t.IsActive);
    if (tpl is null) return Results.BadRequest(new { message = "الگو یافت نشد" });
    var sent = new List<object>();
    foreach (var personId in dto.PersonIds ?? new List<Guid>())
    {
        var person = await db.Persons.AsNoTracking().FirstOrDefaultAsync(p => p.Id == personId);
        if (person is null) continue;
        var text = tpl.BodyTemplate
            .Replace("{{CustomerName}}", $"{person.FirstName} {person.LastName}".Trim())
            .Replace("{{Mobile}}", person.MobileNumber ?? "")
            .Replace("{{Today}}", DateTime.Now.ToString("yyyy/MM/dd"))
            .Replace("{{UserText}}", dto.UserText ?? "")
            .Replace("{{RequestNumber}}", dto.RequestNumber ?? "")
            .Replace("{{WizardStep}}", dto.WizardStep ?? "")
            .Replace("{{Amount}}", dto.Amount ?? "");
        // شبیه‌سازی ارسال
        sent.Add(new { personId, mobile = person.MobileNumber, text });
        db.CustomerMessages.Add(new CustomerMessage
        {
            PersonId = personId,
            RequestId = dto.RequestId,
            MessageType = "Sms",
            Title = tpl.Title,
            Body = text,
            CreatedAt = DateTime.UtcNow
        });
    }
    await db.SaveChangesAsync();
    return Results.Ok(new { count = sent.Count, items = sent });
}).WithTags("Admin");

// Cheque management
app.MapGet("/api/admin/cheques", async (ApplicationDbContext db, string? status, DateOnly? from, DateOnly? to) =>
{
    var q = db.PaymentTransactions.AsNoTracking()
        .Where(p => p.MethodType == PaymentMethodType.Cheque);
    if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<ChequeStatus>(status, true, out var st))
        q = q.Where(p => p.ChequeStatus == st);
    if (from is DateOnly f) q = q.Where(p => p.ChequeDueDate >= f);
    if (to is DateOnly tt) q = q.Where(p => p.ChequeDueDate <= tt);
    var rows = await q.OrderByDescending(p => p.PaidAt ?? p.CreatedAt).Take(500)
        .Select(p => new {
            p.Id, p.Amount, p.Status, p.TrackingCode, p.ChequeNumber, p.ChequeBankName,
            p.ChequeDueDate, chequeStatus = p.ChequeStatus.HasValue ? p.ChequeStatus.Value.ToString() : null,
            p.RequestId, p.PersonId, p.PaidAt,
            requestNumber = db.FacilityRequests.Where(r => r.Id == p.RequestId).Select(r => r.RequestNumber).FirstOrDefault(),
            customerNationalId = db.Persons.Where(x => x.Id == p.PersonId).Select(x => x.NationalId).FirstOrDefault(),
            customerName = db.Persons.Where(x => x.Id == p.PersonId).Select(x => x.FirstName + " " + x.LastName).FirstOrDefault()
        }).ToListAsync();
    return Results.Ok(rows);
}).WithTags("Admin");

// انتقال وضعیت مجاز چک
static bool CanTransitionCheque(ChequeStatus? from, ChequeStatus to) => (from, to) switch
{
    (null, _) => true,
    (ChequeStatus.AtCashDesk, ChequeStatus.AtBank) => true,
    (ChequeStatus.AtCashDesk, ChequeStatus.Returned) => true,
    (ChequeStatus.AtBank, ChequeStatus.Collected) => true,
    (ChequeStatus.AtBank, ChequeStatus.Bounced) => true,
    (ChequeStatus.Bounced, ChequeStatus.AtCashDesk) => true,
    (ChequeStatus.Bounced, ChequeStatus.Legal) => true,
    (ChequeStatus.AtCashDesk, ChequeStatus.Legal) => false,
    (ChequeStatus.AtBank, ChequeStatus.Returned) => false, // ابتدا باید برگشت
    (ChequeStatus.AtCashDesk, ChequeStatus.Collected) => false,
    (ChequeStatus.AtCashDesk, ChequeStatus.Bounced) => false,
    _ when from == to => true,
    _ => false
};

app.MapPost("/api/admin/cheques/change-status", async (ChequeStatusChangeDto dto, ApplicationDbContext db) =>
{
    if (!Enum.TryParse<ChequeStatus>(dto.ToStatus, true, out var to))
        return Results.BadRequest(new { message = "وضعیت نامعتبر" });
    var ids = dto.PaymentIds ?? new List<Guid>();
    var list = await db.PaymentTransactions.Where(p => ids.Contains(p.Id) && p.MethodType == PaymentMethodType.Cheque).ToListAsync();
    var results = new List<object>();
    foreach (var p in list)
    {
        if (!CanTransitionCheque(p.ChequeStatus, to))
        {
            results.Add(new { p.Id, ok = false, message = $"انتقال از {p.ChequeStatus} به {to} مجاز نیست" });
            continue;
        }
        var from = p.ChequeStatus;
        p.ChequeStatus = to;
        p.UpdatedAt = DateTime.UtcNow;
        db.ChequeStatusHistories.Add(new ChequeStatusHistory
        {
            PaymentTransactionId = p.Id,
            FromStatus = from,
            ToStatus = to,
            Note = dto.Note,
            ChangedBy = dto.ChangedBy ?? "admin",
            ChangedAt = DateTime.UtcNow
        });
        results.Add(new { p.Id, ok = true, from = from?.ToString(), to = to.ToString() });
    }
    await db.SaveChangesAsync();
    return Results.Ok(results);
}).WithTags("Admin");

app.MapPost("/api/admin/cheques/bank-dispatch", async (ChequeBankDispatchDto dto, ApplicationDbContext db) =>
{
    var ids = dto.PaymentIds ?? new List<Guid>();
    var list = await db.PaymentTransactions.Where(p => ids.Contains(p.Id) && p.MethodType == PaymentMethodType.Cheque).ToListAsync();
    var ok = new List<object>();
    foreach (var p in list)
    {
        if (!CanTransitionCheque(p.ChequeStatus, ChequeStatus.AtBank))
            continue;
        var from = p.ChequeStatus;
        p.ChequeStatus = ChequeStatus.AtBank;
        p.Description = (p.Description ?? "") + $" | ارسال به بانک {dto.BankAccountIban}";
        db.ChequeStatusHistories.Add(new ChequeStatusHistory
        {
            PaymentTransactionId = p.Id, FromStatus = from, ToStatus = ChequeStatus.AtBank,
            Note = $"ارسال به حساب {dto.BankAccountIban}", ChangedBy = dto.ChangedBy ?? "admin", ChangedAt = DateTime.UtcNow
        });
        ok.Add(new { p.Id, p.ChequeNumber, p.Amount });
    }
    await db.SaveChangesAsync();
    return Results.Ok(new { bankAccountIban = dto.BankAccountIban, count = ok.Count, items = ok });
}).WithTags("Admin");

app.MapPost("/api/admin/cheques/import-status", async (ChequeImportDto dto, ApplicationDbContext db) =>
{
    if (!Enum.TryParse<ChequeStatus>(dto.TargetStatus, true, out var to))
        return Results.BadRequest(new { message = "وضعیت نامعتبر" });
    var updated = 0; var rejected = new List<string>();
    foreach (var row in dto.Rows ?? new())
    {
        var q = db.PaymentTransactions.Where(p => p.MethodType == PaymentMethodType.Cheque);
        if (!string.IsNullOrWhiteSpace(row.ChequeNumber))
            q = q.Where(p => p.ChequeNumber == row.ChequeNumber);
        if (!string.IsNullOrWhiteSpace(row.NationalId))
            q = q.Where(p => db.Persons.Any(x => x.Id == p.PersonId && x.NationalId == row.NationalId));
        if (!string.IsNullOrWhiteSpace(row.RequestNumber))
            q = q.Where(p => db.FacilityRequests.Any(r => r.Id == p.RequestId && r.RequestNumber == row.RequestNumber));
        var pmt = await q.FirstOrDefaultAsync();
        if (pmt is null) { rejected.Add(row.ChequeNumber ?? "?"); continue; }
        if (!CanTransitionCheque(pmt.ChequeStatus, to)) { rejected.Add(pmt.ChequeNumber ?? pmt.Id.ToString()); continue; }
        var from = pmt.ChequeStatus;
        pmt.ChequeStatus = to;
        db.ChequeStatusHistories.Add(new ChequeStatusHistory
        {
            PaymentTransactionId = pmt.Id, FromStatus = from, ToStatus = to,
            Note = $"ورود از فایل {row.StatusDate}", ChangedBy = "import", ChangedAt = DateTime.UtcNow
        });
        updated++;
    }
    await db.SaveChangesAsync();
    return Results.Ok(new { updated, rejected });
}).WithTags("Admin");

// Packages CRUD detail
app.MapGet("/api/admin/packages/{id:guid}", async (Guid id, ApplicationDbContext db) =>
{
    var pkg = await db.InquiryPackages.AsNoTracking()
        .Include(p => p.Items).ThenInclude(i => i.InquiryDefinition)
        .Include(p => p.Rules)
        .FirstOrDefaultAsync(p => p.Id == id);
    if (pkg is null) return Results.NotFound();
    return Results.Ok(new {
        pkg.Id, pkg.Code, pkg.Title, pkg.Description, pkg.IsActive, pkg.DisplayOrder,
        items = pkg.Items.OrderBy(i => i.DisplayOrder).Select(i => new {
            i.Id, i.InquiryDefinitionId,
            inquiryTitle = i.InquiryDefinition != null ? i.InquiryDefinition.Title : null,
            inquiryCode = i.InquiryDefinition != null ? i.InquiryDefinition.Code : null,
            isRequired = i.IsMandatory,
            i.IsMandatory,
            i.DisplayOrder
        }),
        rules = pkg.Rules.OrderBy(r => r.DisplayOrder).Select(r => new {
            r.Id, r.InquiryCode, r.OutputKey, operatorName = r.Operator.ToString(),
            r.ExpectedValue, r.ExpectedValueTo, r.Description, r.IsMandatory, r.IsActive
        })
    });
}).WithTags("Admin");

app.MapPost("/api/admin/packages", async (InquiryPackage body, ApplicationDbContext db) =>
{
    body.Id = body.Id == Guid.Empty ? Guid.NewGuid() : body.Id;
    body.CreatedAt = DateTime.UtcNow;
    db.InquiryPackages.Add(body);
    await db.SaveChangesAsync();
    return Results.Ok(body);
}).WithTags("Admin");

app.MapPut("/api/admin/packages/{id:guid}", async (Guid id, InquiryPackage body, ApplicationDbContext db) =>
{
    var e = await db.InquiryPackages.FirstOrDefaultAsync(x => x.Id == id);
    if (e is null) return Results.NotFound();
    e.Code = body.Code; e.Title = body.Title; e.Description = body.Description;
    e.IsActive = body.IsActive; e.DisplayOrder = body.DisplayOrder; e.UpdatedAt = DateTime.UtcNow;
    await db.SaveChangesAsync();
    return Results.Ok(e);
}).WithTags("Admin");

// Finance KPIs
app.MapGet("/api/admin/finance/summary", async (ApplicationDbContext db) =>
{
    var inst = await db.Installments.AsNoTracking().ToListAsync();
    var pays = await db.PaymentTransactions.AsNoTracking().Where(p => p.Status == "Success").ToListAsync();
    var today = DateOnly.FromDateTime(DateTime.Today);
    return Results.Ok(new {
        totalFacility = await db.FacilityRequests.Where(r => r.FacilityAmountRial != null).SumAsync(r => (long?)r.FacilityAmountRial) ?? 0,
        totalPrincipal = inst.Sum(i => i.PrincipalAmount),
        totalInterest = inst.Sum(i => i.InterestAmount),
        totalPenalty = inst.Sum(i => i.PenaltyAmount),
        paidAmount = pays.Sum(p => p.Amount),
        overdueCount = inst.Count(i => i.Status == InstallmentStatus.Overdue || (i.DueDate < today && i.Status != InstallmentStatus.Paid)),
        overdueAmount = inst.Where(i => i.Status == InstallmentStatus.Overdue || (i.DueDate < today && i.Status != InstallmentStatus.Paid))
            .Sum(i => Math.Max(0, i.TotalAmount - i.PaidAmount)),
        dueThisMonth = inst.Where(i => i.DueDate.Month == today.Month && i.DueDate.Year == today.Year).Sum(i => i.TotalAmount),
        prepayments = pays.Where(p => p.Purpose == PaymentPurpose.Prepayment).Sum(p => p.Amount)
    });
}).WithTags("Admin");

// ----- Mapping (no navigation properties) -----
static object MapCategory(ProductCategory c) => new
{
    c.Id,
    c.Code,
    c.Title,
    c.ParentId,
    c.IsLeaf,
    c.DisplayOrder,
    c.IsActive,
    c.ImageUrl
};
static object MapPlan(FacilityPlan p) => new
{
    p.Id,
    p.Code,
    p.Title,
    p.Description,
    p.IsActive,
    p.IsCustomizable,
    p.MinAmount,
    p.MaxAmount,
    p.MaxPercentageOfInvoice,
    p.InterestRate,
    p.IsNegotiableRate,
    p.MinInstallments,
    p.MaxInstallments,
    p.InstallmentIntervalMonths,
    p.ProductCategoryId,
    p.SupplierId,
    p.InquiryPackageId,
    p.AmountBasis,
    p.PaymentMethod,
    p.LatePaymentPenaltyFormula,
    p.InterestRateSecondary,
    p.PenaltyRate,
    p.HumanReviewDays,
    p.CustomerDisplayTitle,
    p.AllowedCategoryCodes,
    p.ContractTemplateBody,
    p.DocumentGroupMode,
    p.DocumentMinTotalWeight,
    p.CollateralGroupMode,
    p.CollateralMinTotalWeight,
    collateralCount = p.RequiredCollaterals?.Count ?? 0,
    documentCount = p.RequiredDocuments?.Count ?? 0,
    collaterals = (p.RequiredCollaterals ?? new List<PlanRequiredCollateral>()).Select(c => new {
        c.Id, c.CollateralType, c.MinCount, c.MaxCount, c.Title, c.GroupCode, c.Weight,
        c.MultiplierOfFacility, c.RequiredInquiryPackageId, c.IsMandatory,
        c.AlternativeGroupCode, c.MinAmountRial, c.Conditions, c.GuidanceText
    }),
    documents = (p.RequiredDocuments ?? new List<PlanRequiredDocument>()).Select(d => new {
        d.Id, d.DocumentType, d.Title, d.IsMandatory, d.GroupCode, d.Weight, d.Description
    }),
    groupRequirements = (p.GroupRequirements ?? new List<PlanGroupRequirement>()).Select(g => new {
        g.Id, g.Kind, g.GroupCode, g.MinCount, g.Description
    })
};
static object MapRequest(FacilityRequest r) => new
{
    r.Id,
    r.RequestNumber,
    r.CustomerId,
    r.SelectedPlanId,
    r.ProductCategoryId,
    status = r.Status.ToString(),
    r.RequestedAmount,
    r.ApprovedAmount,
    r.InstallmentCount,
    r.InterestRate,
    r.CreatedAt,
    r.SubmittedAt,
    r.HumanReviewDeadlineAt,
    r.CartTotalRial,
    r.FacilityAmountRial,
    r.RemainingPayableRial
};


// ===== Admin Products =====
app.MapGet("/api/admin/products", async (ApplicationDbContext db, int? take) =>
{
    var n = take ?? 200;
    var rows = await db.Products.AsNoTracking()
        .OrderByDescending(p => p.CreatedAt)
        .Take(n)
        .Select(p => new {
            p.Id, p.Title, p.Code, p.Brand, p.Price,
            categoryId = p.ProductCategoryId,
            categoryCode = db.ProductCategories.Where(c => c.Id == p.ProductCategoryId).Select(c => c.Code).FirstOrDefault(),
            p.IsActive, p.ModelYear, p.ColorName, p.StockQuantity
        })
        .ToListAsync();
    return Results.Ok(rows);
}).WithTags("Admin");

app.MapPost("/api/admin/products", async (ProductWriteDto dto, ApplicationDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(dto.Title) || dto.ProductCategoryId == Guid.Empty)
        return Results.BadRequest(new { message = "عنوان و گروه کالا الزامی است." });
    var entity = new Product
    {
        Id = Guid.NewGuid(),
        Title = dto.Title.Trim(),
        Code = dto.Code,
        Brand = dto.Brand,
        ProductCategoryId = dto.ProductCategoryId,
        Price = dto.Price,
        ModelYear = int.TryParse(dto.ModelYear, out var y) ? y : null,
        ColorName = dto.ColorName,
        Description = dto.Description,
        IsActive = true,
        StockQuantity = dto.StockQuantity ?? 1,
        CreatedAt = DateTime.UtcNow
    };
    db.Products.Add(entity);
    if (!string.IsNullOrWhiteSpace(dto.ImageUrl))
    {
        db.Set<ProductMedia>().Add(new ProductMedia
        {
            Id = Guid.NewGuid(),
            ProductId = entity.Id,
            Url = dto.ImageUrl!,
            MediaType = "Image",
            IsPrimary = true,
            DisplayOrder = 0,
            CreatedAt = DateTime.UtcNow
        });
    }
    await db.SaveChangesAsync();
    return Results.Ok(new { entity.Id, entity.Title, entity.Code });
}).WithTags("Admin");



// ===== Admin plan children: collaterals, documents, package items =====
app.MapGet("/api/admin/plans/{id:guid}", async (Guid id, IAdminPlanService svc) =>
{
    var p = await svc.GetByIdAsync(id);
    return p is null ? Results.NotFound() : Results.Ok(MapPlan(p));
}).WithTags("Admin");

app.MapPost("/api/admin/plans/{id:guid}/collaterals", async (Guid id, PlanCollateralWriteDto dto, ApplicationDbContext db) =>
{
    var plan = await db.FacilityPlans.FirstOrDefaultAsync(p => p.Id == id);
    if (plan is null) return Results.NotFound();
    var e = new PlanRequiredCollateral
    {
        Id = Guid.NewGuid(), PlanId = id,
        CollateralType = dto.CollateralType ?? "Guarantor",
        Title = dto.Title ?? dto.CollateralType,
        MinCount = dto.MinCount ?? 1,
        GroupCode = dto.GroupCode, Weight = dto.Weight ?? 1,
        MultiplierOfFacility = dto.MultiplierOfPrincipalAndInterest,
        RequiredInquiryPackageId = dto.RequiredInquiryPackageId,
        CreatedAt = DateTime.UtcNow
    };
    db.Set<PlanRequiredCollateral>().Add(e);
    await db.SaveChangesAsync();
    return Results.Ok(new { e.Id, e.Title, e.CollateralType });
}).WithTags("Admin");

app.MapDelete("/api/admin/plans/{planId:guid}/collaterals/{itemId:guid}", async (Guid planId, Guid itemId, ApplicationDbContext db) =>
{
    var e = await db.Set<PlanRequiredCollateral>().FirstOrDefaultAsync(x => x.Id == itemId && x.PlanId == planId);
    if (e is null) return Results.NotFound();
    db.Remove(e);
    await db.SaveChangesAsync();
    return Results.Ok();
}).WithTags("Admin");

app.MapPost("/api/admin/plans/{id:guid}/documents", async (Guid id, PlanDocumentWriteDto dto, ApplicationDbContext db) =>
{
    var plan = await db.FacilityPlans.FirstOrDefaultAsync(p => p.Id == id);
    if (plan is null) return Results.NotFound();
    var e = new PlanRequiredDocument
    {
        Id = Guid.NewGuid(), PlanId = id,
        DocumentType = dto.DocumentType ?? "Other",
        Title = dto.Title ?? dto.DocumentType ?? "مدرک",
        IsMandatory = dto.IsMandatory ?? true,
        GroupCode = dto.GroupCode ?? "A", Weight = dto.Weight ?? 1,
        Description = dto.HelpText,
        CreatedAt = DateTime.UtcNow
    };
    db.Set<PlanRequiredDocument>().Add(e);
    await db.SaveChangesAsync();
    return Results.Ok(new { e.Id, e.Title, e.DocumentType });
}).WithTags("Admin");

app.MapDelete("/api/admin/plans/{planId:guid}/documents/{itemId:guid}", async (Guid planId, Guid itemId, ApplicationDbContext db) =>
{
    var e = await db.Set<PlanRequiredDocument>().FirstOrDefaultAsync(x => x.Id == itemId && x.PlanId == planId);
    if (e is null) return Results.NotFound();
    db.Remove(e);
    await db.SaveChangesAsync();
    return Results.Ok();
}).WithTags("Admin");

app.MapPost("/api/admin/packages/{id:guid}/items", async (Guid id, PackageItemWriteDto dto, ApplicationDbContext db) =>
{
    var pkg = await db.Set<InquiryPackage>().FirstOrDefaultAsync(p => p.Id == id);
    if (pkg is null) return Results.NotFound();
    if (dto.InquiryDefinitionId == Guid.Empty) return Results.BadRequest(new { message = "استعلام الزامی است" });
    var e = new InquiryPackageItem
    {
        Id = Guid.NewGuid(), PackageId = id,
        InquiryDefinitionId = dto.InquiryDefinitionId,
        IsMandatory = dto.IsRequired ?? true,
        DisplayOrder = dto.DisplayOrder ?? 0,
        CreatedAt = DateTime.UtcNow
    };
    db.Set<InquiryPackageItem>().Add(e);
    await db.SaveChangesAsync();
    return Results.Ok(new { e.Id, e.InquiryDefinitionId });
}).WithTags("Admin");

app.MapDelete("/api/admin/packages/{pkgId:guid}/items/{itemId:guid}", async (Guid pkgId, Guid itemId, ApplicationDbContext db) =>
{
    var e = await db.Set<InquiryPackageItem>().FirstOrDefaultAsync(x => x.Id == itemId && x.PackageId == pkgId);
    if (e is null) return Results.NotFound();
    db.Remove(e);
    await db.SaveChangesAsync();
    return Results.Ok();
}).WithTags("Admin");

app.MapPut("/api/admin/plans/{id:guid}/contract-template", async (Guid id, ContractTemplateDto dto, ApplicationDbContext db) =>
{
    var plan = await db.FacilityPlans.FirstOrDefaultAsync(p => p.Id == id);
    if (plan is null) return Results.NotFound();
    plan.ContractTemplateBody = dto.Body;
    plan.UpdatedAt = DateTime.UtcNow;
    await db.SaveChangesAsync();
    return Results.Ok(new { plan.Id, saved = true });
}).WithTags("Admin");



// بسته اعتبارسنجی برای مشتری (متصل به طرح)
app.MapGet("/api/inquiry-packages/{id:guid}", async (Guid id, ApplicationDbContext db) =>
{
    var pkg = await db.InquiryPackages.AsNoTracking()
        .Include(p => p.Items).ThenInclude(i => i.InquiryDefinition)
        .Include(p => p.Rules)
        .FirstOrDefaultAsync(p => p.Id == id && p.IsActive);
    if (pkg is null) return Results.NotFound();
    return Results.Ok(new {
        pkg.Id, pkg.Code, pkg.Title, pkg.Description,
        items = pkg.Items.OrderBy(i => i.DisplayOrder).Select(i => new {
            i.Id, i.InquiryDefinitionId,
            code = i.InquiryDefinition != null ? i.InquiryDefinition.Code : null,
            title = i.InquiryDefinition != null ? (i.InquiryDefinition.CustomerDisplayTitle ?? i.InquiryDefinition.Title) : null,
            cost = i.InquiryDefinition != null ? i.InquiryDefinition.Cost : null,
            ownerOrganization = i.InquiryDefinition != null ? i.InquiryDefinition.OwnerOrganization : null,
            apiUrl = i.InquiryDefinition != null ? i.InquiryDefinition.ApiUrl : null,
            validityMinutes = i.InquiryDefinition != null ? i.InquiryDefinition.ValidityMinutes : 0,
            i.IsMandatory, i.DisplayOrder
        }),
        rules = pkg.Rules.Where(r => r.IsActive).OrderBy(r => r.DisplayOrder).Select(r => new {
            r.Id, r.InquiryCode, r.OutputKey, r.ValueType, operatorName = r.Operator.ToString(),
            r.ExpectedValue, r.ExpectedValueTo, r.ExpectedValuesCsv, r.FailIfMissing, r.IsMandatory, r.Description
        })
    });
}).WithTags("Catalog");

app.MapPost("/api/admin/plans/{id:guid}/group-requirements", async (Guid id, GroupRequirementWriteDto dto, ApplicationDbContext db) =>
{
    var plan = await db.FacilityPlans.FirstOrDefaultAsync(p => p.Id == id);
    if (plan is null) return Results.NotFound();
    var e = new PlanGroupRequirement
    {
        Id = Guid.NewGuid(), PlanId = id,
        Kind = dto.Kind ?? "Document",
        GroupCode = dto.GroupCode ?? "A",
        MinCount = dto.MinCount ?? 1,
        Description = dto.Description,
        CreatedAt = DateTime.UtcNow
    };
    db.Set<PlanGroupRequirement>().Add(e);
    await db.SaveChangesAsync();
    return Results.Ok(new { e.Id, e.Kind, e.GroupCode, e.MinCount });
}).WithTags("Admin");

app.MapDelete("/api/admin/plans/{planId:guid}/group-requirements/{itemId:guid}", async (Guid planId, Guid itemId, ApplicationDbContext db) =>
{
    var e = await db.Set<PlanGroupRequirement>().FirstOrDefaultAsync(x => x.Id == itemId && x.PlanId == planId);
    if (e is null) return Results.NotFound();
    db.Remove(e);
    await db.SaveChangesAsync();
    return Results.Ok();
}).WithTags("Admin");

app.MapPut("/api/admin/plans/{id:guid}/requirement-policy", async (Guid id, RequirementPolicyDto dto, ApplicationDbContext db) =>
{
    var plan = await db.FacilityPlans.FirstOrDefaultAsync(p => p.Id == id);
    if (plan is null) return Results.NotFound();
    if (!string.IsNullOrWhiteSpace(dto.DocumentGroupMode) && Enum.TryParse<RequirementGroupMode>(dto.DocumentGroupMode, true, out var dm))
        plan.DocumentGroupMode = dm;
    if (!string.IsNullOrWhiteSpace(dto.CollateralGroupMode) && Enum.TryParse<RequirementGroupMode>(dto.CollateralGroupMode, true, out var cm))
        plan.CollateralGroupMode = cm;
    plan.DocumentMinTotalWeight = dto.DocumentMinTotalWeight;
    plan.CollateralMinTotalWeight = dto.CollateralMinTotalWeight;
    plan.UpdatedAt = DateTime.UtcNow;
    await db.SaveChangesAsync();
    return Results.Ok(new { plan.Id, plan.DocumentGroupMode, plan.CollateralGroupMode });
}).WithTags("Admin");


app.Run();

record GroupRequirementWriteDto(string? Kind, string? GroupCode, int? MinCount, string? Description);
record RequirementPolicyDto(string? DocumentGroupMode, string? CollateralGroupMode, int? DocumentMinTotalWeight, int? CollateralMinTotalWeight);
record PlanCollateralWriteDto(string? CollateralType, string? Title, int? MinCount, string? GroupCode, int? Weight, decimal? MultiplierOfPrincipalAndInterest, Guid? RequiredInquiryPackageId, bool RequireSayyadVerification = false);
record PlanDocumentWriteDto(string? DocumentType, string? Title, bool? IsMandatory, int? MinCount, string? GroupCode, int? Weight, string? HelpText);
record PackageItemWriteDto(Guid InquiryDefinitionId, bool? IsRequired = true, int? DisplayOrder = 0);
record ContractTemplateDto(string? Body, string? Path);
record ProductWriteDto(string Title, Guid ProductCategoryId, string? Code = null, string? Brand = null, decimal? Price = null, string? ModelYear = null, string? ColorName = null, string? Description = null, string? ImageUrl = null, string? ChassisNo = null, int? StockQuantity = null);
record AdminReviewDto(bool Approve, string? Note, string? ExpertNote, string? Reviewer, long? FinalGoodsAmountRial);
record AdminSmsSendDto(Guid TemplateId, List<Guid>? PersonIds, Guid? RequestId, string? RequestNumber, string? UserText, string? WizardStep, string? Amount);
record ChequeStatusChangeDto(List<Guid>? PaymentIds, string ToStatus, string? Note, string? ChangedBy);
record ChequeBankDispatchDto(List<Guid>? PaymentIds, string BankAccountIban, string? ChangedBy);
record ChequeImportDto(string TargetStatus, List<ChequeImportRow>? Rows);
record ChequeImportRow(string? StatusDate, string? ChequeNumber, string? NationalId, string? RequestNumber);



record SayyadInquireDto(string? SayyadId, string? NationalId);
record SayyadTransferDto(string? SayyadId, string? FromNationalId, string? ToNationalId);
record RequestCollateralUpsertDto(
    Guid? Id, string? CollateralType, string? Title, string? GroupCode, int? Weight,
    decimal? EstimatedValue, string? DetailsJson, string? Status,
    string? SayyadId, string? ChequeSerial, string? ChequeBankCode, DateOnly? ChequeDueDate, long? ChequeAmountRial,
    string? IssuerNationalId, string? ReceiverNationalId, string? ReceiverName,
    Guid? GuarantorPersonId, bool? GuarantorPackagePassed);






// ----- Request DTOs -----
record VehicleGoodsDto(
    string Brand,
    string Model,
    int Year,
    string? Color,
    string? Chassis,
    string OwnerName,
    string OwnerMobile,
    decimal OwnerPriceRial,
    string? City,
    string? Notes);
record WizardStepDto(int Step, string? StepName = null);
record InstallmentPayDto(decimal Amount = 0, string? MethodType = null, string? TrackingCode = null, string? Description = null, string? ChequeStatus = null, string? ChequeNumber = null, string? ChequeBankName = null, DateOnly? ChequeDueDate = null);
record OtpRequest(string Mobile);
record OtpVerifyRequest(string Mobile, string Code, bool RememberMe = false);
record CreateRequestDto(Guid CustomerId);
record PmtRequest(decimal Principal, decimal AnnualRatePercent, int Count, DateOnly? FirstDueDate = null);
record PayRequest(string GatewayCode, decimal Amount, string? CardNumber = null);
record PlanWriteDto(
    string Code,
    string Title,
    string? Description,
    bool IsActive = true,
    bool IsNegotiableRate = false,
    decimal? InterestRate = null,
    decimal? MinAmount = null,
    decimal? MaxAmount = null,
    decimal? MaxPercentageOfInvoice = null,
    int MinInstallments = 1,
    int MaxInstallments = 36,
    int InstallmentIntervalMonths = 1,
    string? PaymentMethod = null,
    Guid? InquiryPackageId = null,
    Guid? ProductCategoryId = null);
record CategoryWriteDto(
    string Title,
    string? Code,
    Guid? ParentId,
    bool IsLeaf = true,
    int DisplayOrder = 0,
    bool IsActive = true,
    string? ImageUrl = null);

file record HoldRequest(Guid RequestId, Guid CustomerId, List<ReservationItemDto> Items);
file record ReleaseRequest(string? Reason);
file record PartnerUnlockRequest(string UnlockToken, string? PartnerRef);
file record UniqueAttrRequest(Guid ProductId, List<UniqueAttrValue>? Values);
file record UniqueAttrValue(Guid AttributeDefinitionId, string Value);

file record EligibilityRequest(Guid PersonId);
file record FilterEligibleRequest(Guid PersonId, List<Guid> PlanIds);


record InquiryPersonReq(string? NationalId, string? BirthDate, string? Mobile);
record InquiryShahkarReq(string? NationalId, string? Mobile);
record InquiryPropertyReq(string? Address, string? PostalCode, string? Plate);

record SubmitBody(long? CartTotalRial, long? FacilityAmountRial);
record FinalizePayBody(string? TrackingCode);

record ProfileUpdateDto(
    string? FirstName,
    string? LastName,
    string? NationalId,
    DateOnly? BirthDate,
    string? Email,
    string? Address,
    string? PostalCode,
    string? Iban,
    string? NewPassword);
