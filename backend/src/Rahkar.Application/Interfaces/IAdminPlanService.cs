using Rahkar.Domain.Entities;

namespace Rahkar.Application.Interfaces;

public interface IAdminPlanService
{
    Task<IReadOnlyList<FacilityPlan>> GetAllAsync(CancellationToken ct = default);
    Task<FacilityPlan?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<FacilityPlan> CreateAsync(FacilityPlan plan, CancellationToken ct = default);
    Task<FacilityPlan> UpdateAsync(FacilityPlan plan, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
    Task ToggleActiveAsync(Guid id, CancellationToken ct = default);
}

public interface IAdminCategoryService
{
    Task<IReadOnlyList<ProductCategory>> GetAllAsync(CancellationToken ct = default);
    Task<ProductCategory> CreateAsync(ProductCategory category, CancellationToken ct = default);
    Task<ProductCategory> UpdateAsync(ProductCategory category, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}

public interface IAdminInquiryService
{
    Task<IReadOnlyList<InquiryDefinition>> GetAllAsync(CancellationToken ct = default);
    Task<InquiryDefinition> CreateAsync(InquiryDefinition def, CancellationToken ct = default);
    Task<InquiryDefinition> UpdateAsync(InquiryDefinition def, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
