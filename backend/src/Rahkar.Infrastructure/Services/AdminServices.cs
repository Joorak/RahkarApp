using Rahkar.Application.Interfaces;
using Rahkar.Domain.Entities;
using Rahkar.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Rahkar.Infrastructure.Services;

public class AdminPlanService : IAdminPlanService
{
    private readonly ApplicationDbContext _db;
    public AdminPlanService(ApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<FacilityPlan>> GetAllAsync(CancellationToken ct = default)
        => await _db.FacilityPlans
            .Include(p => p.ProductCategory)
            .Include(p => p.RequiredCollaterals)
            .Include(p => p.RequiredDocuments)
            .Include(p => p.GroupRequirements)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync(ct);

    public async Task<FacilityPlan?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _db.FacilityPlans
            .Include(p => p.RequiredCollaterals)
            .Include(p => p.RequiredDocuments)
            .Include(p => p.GroupRequirements)
            .Include(p => p.InquiryPackage)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<FacilityPlan> CreateAsync(FacilityPlan plan, CancellationToken ct = default)
    {
        plan.Id = Guid.NewGuid();
        plan.CreatedAt = DateTime.UtcNow;
        _db.FacilityPlans.Add(plan);
        await _db.SaveChangesAsync(ct);
        return plan;
    }

    public async Task<FacilityPlan> UpdateAsync(FacilityPlan plan, CancellationToken ct = default)
    {
        var existing = await _db.FacilityPlans.FirstOrDefaultAsync(p => p.Id == plan.Id, ct)
            ?? throw new InvalidOperationException("طرح یافت نشد");

        existing.Code = plan.Code;
        existing.Title = plan.Title;
        existing.Description = plan.Description;
        existing.IsActive = plan.IsActive;
        existing.IsCustomizable = plan.IsCustomizable;
        existing.MinAmount = plan.MinAmount;
        existing.MaxAmount = plan.MaxAmount;
        existing.MaxPercentageOfInvoice = plan.MaxPercentageOfInvoice;
        existing.InterestRate = plan.InterestRate;
        existing.IsNegotiableRate = plan.IsNegotiableRate;
        existing.MinInstallments = plan.MinInstallments;
        existing.MaxInstallments = plan.MaxInstallments;
        existing.InstallmentIntervalMonths = plan.InstallmentIntervalMonths;
        existing.ProductCategoryId = plan.ProductCategoryId;
        existing.SupplierId = plan.SupplierId;
        existing.InquiryPackageId = plan.InquiryPackageId;
        existing.AmountBasis = plan.AmountBasis;
        existing.AllowedCategoryCodes = plan.AllowedCategoryCodes;
        existing.HumanReviewDays = plan.HumanReviewDays;
        existing.DocumentGroupMode = plan.DocumentGroupMode;
        existing.DocumentMinTotalWeight = plan.DocumentMinTotalWeight;
        existing.CollateralGroupMode = plan.CollateralGroupMode;
        existing.CollateralMinTotalWeight = plan.CollateralMinTotalWeight;
        existing.LatePaymentPenaltyFormula = plan.LatePaymentPenaltyFormula;
        existing.PaymentMethod = plan.PaymentMethod;
        existing.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        return existing;
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var plan = await _db.FacilityPlans.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (plan is null) return;
        plan.IsDeleted = true;
        plan.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    public async Task ToggleActiveAsync(Guid id, CancellationToken ct = default)
    {
        var plan = await _db.FacilityPlans.FirstOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new InvalidOperationException("طرح یافت نشد");
        plan.IsActive = !plan.IsActive;
        plan.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }
}

public class AdminCategoryService : IAdminCategoryService
{
    private readonly ApplicationDbContext _db;
    public AdminCategoryService(ApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<ProductCategory>> GetAllAsync(CancellationToken ct = default)
        => await _db.ProductCategories.OrderBy(c => c.DisplayOrder).ToListAsync(ct);

    public async Task<ProductCategory> CreateAsync(ProductCategory category, CancellationToken ct = default)
    {
        category.Id = Guid.NewGuid();
        category.CreatedAt = DateTime.UtcNow;
        _db.ProductCategories.Add(category);
        await _db.SaveChangesAsync(ct);
        return category;
    }

    public async Task<ProductCategory> UpdateAsync(ProductCategory category, CancellationToken ct = default)
    {
        var existing = await _db.ProductCategories.FirstOrDefaultAsync(c => c.Id == category.Id, ct)
            ?? throw new InvalidOperationException("گروه کالا یافت نشد");
        existing.Title = category.Title;
        existing.Code = category.Code;
        existing.ParentId = category.ParentId;
        existing.IsLeaf = category.IsLeaf;
        existing.DisplayOrder = category.DisplayOrder;
        existing.IsActive = category.IsActive;
        existing.ImageUrl = category.ImageUrl;
        existing.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return existing;
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var cat = await _db.ProductCategories.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (cat is null) return;
        cat.IsDeleted = true;
        await _db.SaveChangesAsync(ct);
    }
}

public class AdminInquiryDefService : IAdminInquiryService
{
    private readonly ApplicationDbContext _db;
    public AdminInquiryDefService(ApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<InquiryDefinition>> GetAllAsync(CancellationToken ct = default)
        => await _db.InquiryDefinitions.OrderBy(d => d.Title).ToListAsync(ct);

    public async Task<InquiryDefinition> CreateAsync(InquiryDefinition def, CancellationToken ct = default)
    {
        def.Id = Guid.NewGuid();
        def.CreatedAt = DateTime.UtcNow;
        _db.InquiryDefinitions.Add(def);
        await _db.SaveChangesAsync(ct);
        return def;
    }

    public async Task<InquiryDefinition> UpdateAsync(InquiryDefinition def, CancellationToken ct = default)
    {
        var existing = await _db.InquiryDefinitions.FirstOrDefaultAsync(d => d.Id == def.Id, ct)
            ?? throw new InvalidOperationException("استعلام یافت نشد");
        existing.Code = def.Code;
        existing.Title = def.Title;
        existing.ApiUrl = def.ApiUrl;
        existing.ResultType = def.ResultType;
        existing.ValidityMinutes = def.ValidityMinutes;
        existing.IsActive = def.IsActive;
        existing.IsInternal = def.IsInternal;
        existing.Cost = def.Cost;
        existing.OwnerOrganization = def.OwnerOrganization;
        existing.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return existing;
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var def = await _db.InquiryDefinitions.FirstOrDefaultAsync(d => d.Id == id, ct);
        if (def is null) return;
        def.IsDeleted = true;
        await _db.SaveChangesAsync(ct);
    }
}
