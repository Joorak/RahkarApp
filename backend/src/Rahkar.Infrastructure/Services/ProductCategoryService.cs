using Rahkar.Application.Interfaces;
using Rahkar.Domain.Entities;
using Rahkar.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Rahkar.Infrastructure.Services;

public class ProductCategoryService : IProductCategoryService
{
    private readonly ApplicationDbContext _db;

    public ProductCategoryService(ApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<ProductCategory>> GetRootCategoriesAsync(CancellationToken ct = default)
        => await _db.ProductCategories
            .Where(c => c.ParentId == null && c.IsActive)
            .OrderBy(c => c.DisplayOrder)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<ProductCategory>> GetChildrenAsync(Guid parentId, CancellationToken ct = default)
        => await _db.ProductCategories
            .Where(c => c.ParentId == parentId && c.IsActive)
            .OrderBy(c => c.DisplayOrder)
            .ToListAsync(ct);

    public async Task<ProductCategory?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _db.ProductCategories.FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task<IReadOnlyList<ProductCategory>> GetAllLeafAsync(CancellationToken ct = default)
        => await _db.ProductCategories
            .Where(c => c.IsLeaf && c.IsActive)
            .OrderBy(c => c.DisplayOrder)
            .ToListAsync(ct);
}
