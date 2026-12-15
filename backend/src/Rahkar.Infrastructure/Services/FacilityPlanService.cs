using Rahkar.Application.Interfaces;
using Rahkar.Domain.Entities;
using Rahkar.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Rahkar.Infrastructure.Services;

public class FacilityPlanService : IFacilityPlanService
{
    private readonly ApplicationDbContext _db;

    public FacilityPlanService(ApplicationDbContext db) => _db = db;

    public async Task<FacilityPlan?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _db.FacilityPlans
            .Include(p => p.RequiredCollaterals)
            .Include(p => p.RequiredDocuments)
            .Include(p => p.GroupRequirements)
            .Include(p => p.InquiryPackage!)
                .ThenInclude(pkg => pkg!.Items)
            .Include(p => p.InquiryPackage!)
                .ThenInclude(pkg => pkg!.Rules)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<IReadOnlyList<FacilityPlan>> GetActivePlansAsync(Guid? categoryId = null, Guid? supplierId = null, CancellationToken ct = default)
    {
        var query = _db.FacilityPlans
            .AsNoTracking()
            .Include(p => p.RequiredCollaterals)
            .Include(p => p.RequiredDocuments)
            .Where(p => p.IsActive);
        if (categoryId.HasValue)
            query = query.Where(p => p.ProductCategoryId == null || p.ProductCategoryId == categoryId);
        if (supplierId.HasValue)
            query = query.Where(p => p.SupplierId == null || p.SupplierId == supplierId);
        return await query.OrderBy(p => p.Title).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<FacilityPlan>> GetPlansForProductAsync(Guid productCategoryId, CancellationToken ct = default)
        => await _db.FacilityPlans
            .AsNoTracking()
            .Include(p => p.RequiredCollaterals)
            .Include(p => p.RequiredDocuments)
            .Where(p => p.IsActive && (p.ProductCategoryId == null || p.ProductCategoryId == productCategoryId))
            .OrderBy(p => p.Title)
            .ToListAsync(ct);
}
