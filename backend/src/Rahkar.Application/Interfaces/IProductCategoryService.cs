using Rahkar.Domain.Entities;

namespace Rahkar.Application.Interfaces;

public interface IProductCategoryService
{
    Task<IReadOnlyList<ProductCategory>> GetRootCategoriesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ProductCategory>> GetChildrenAsync(Guid parentId, CancellationToken ct = default);
    Task<ProductCategory?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<ProductCategory>> GetAllLeafAsync(CancellationToken ct = default);
}
