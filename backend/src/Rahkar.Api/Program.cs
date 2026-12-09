using System.Text.Json;
using System.Text.Json.Serialization;
using Rahkar.Application;
using Rahkar.Application.Interfaces;
using Rahkar.Domain.Entities;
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
        .Where(p => p.RequestId == id && p.Status == "Success")
        .OrderByDescending(p => p.PaidAt ?? p.CreatedAt)
        .Select(p => new
        {
            p.Id,
            p.Amount,
            p.Status,
            p.TrackingCode,
            paidAt = p.PaidAt ?? p.CreatedAt,
            p.Description
        })
        .ToListAsync();
    return Results.Ok(rows);
}).WithTags("Contracts");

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

    var tpl = await db.ContractTemplates.AsNoTracking()
        .Where(t => t.IsActive && (t.PlanId == req.SelectedPlanId || t.PlanId == null))
        .OrderByDescending(t => t.PlanId == req.SelectedPlanId)
        .FirstOrDefaultAsync();

    var body = tpl?.BodyTemplate ?? "<p>قالب قرارداد تعریف نشده است.</p>";
    var customerName = $"{req.Customer?.FirstName} {req.Customer?.LastName}".Trim();
    var sig = await db.ContractDocuments.AsNoTracking()
        .Where(c => c.RequestId == id && c.IsElectronicallySigned)
        .Select(c => c.SignatureTrackingCode)
        .FirstOrDefaultAsync();

    string Rep(string key, string? val) => body = body.Replace("{{" + key + "}}", val ?? "—", StringComparison.OrdinalIgnoreCase);
    Rep("CustomerName", customerName);
    Rep("NationalId", req.Customer?.NationalId);
    Rep("Mobile", req.Customer?.MobileNumber);
    Rep("RequestNumber", req.RequestNumber);
    Rep("PlanTitle", req.SelectedPlan?.Title);
    Rep("FacilityAmount", (req.FacilityAmountRial ?? (long?)(req.ApprovedAmount ?? req.RequestedAmount) ?? 0).ToString("N0"));
    Rep("InstallmentCount", req.InstallmentCount?.ToString());
    Rep("InterestRate", req.InterestRate?.ToString());
    Rep("ContractDate", (req.ContractedAt ?? DateTime.UtcNow).ToLocalTime().ToString("yyyy/MM/dd"));
    Rep("SignatureCode", sig ?? "—");

    return Results.Ok(new
    {
        title = tpl?.Title ?? "قرارداد تسهیلات",
        html = body,
        requestNumber = req.RequestNumber,
        signed = !string.IsNullOrEmpty(sig),
        signatureCode = sig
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

app.Run();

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
    p.LatePaymentPenaltyFormula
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
