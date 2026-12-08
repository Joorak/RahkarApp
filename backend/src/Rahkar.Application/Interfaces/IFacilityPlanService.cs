using Rahkar.Domain.Entities;

namespace Rahkar.Application.Interfaces;

public interface IFacilityPlanService
{
    Task<FacilityPlan?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<FacilityPlan>> GetActivePlansAsync(Guid? categoryId = null, Guid? supplierId = null, CancellationToken ct = default);
    Task<IReadOnlyList<FacilityPlan>> GetPlansForProductAsync(Guid productCategoryId, CancellationToken ct = default);
}
