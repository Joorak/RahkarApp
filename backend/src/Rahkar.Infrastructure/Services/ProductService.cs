using Microsoft.EntityFrameworkCore;
using Rahkar.Application.Interfaces;
using Rahkar.Domain.Enums;
using Rahkar.Infrastructure.Persistence;

namespace Rahkar.Infrastructure.Services;

public class ProductService(ApplicationDbContext db) : IProductService
{
    public async Task<(IReadOnlyList<ProductListItemDto> Items, int Total)> SearchAsync(
        ProductFilterRequest request, CancellationToken ct = default)
    {
        var q = db.Products.AsNoTracking().Where(p => p.IsActive);

        if (request.CategoryId is Guid cid)
            q = q.Where(p => p.ProductCategoryId == cid);
        else if (!string.IsNullOrWhiteSpace(request.CategoryCode))
            q = q.Where(p => p.ProductCategory != null && p.ProductCategory.Code == request.CategoryCode);

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var s = request.Search.Trim();
            q = q.Where(p => p.Title.Contains(s) || (p.Brand != null && p.Brand.Contains(s)) || (p.Code != null && p.Code.Contains(s)));
        }

        // Dynamic attribute filters (filterable definitions only)
        if (request.Filters is { Count: > 0 })
        {
            foreach (var (code, raw) in request.Filters)
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;
                var def = await db.ProductAttributeDefinitions.AsNoTracking()
                    .FirstOrDefaultAsync(d => d.Code == code && d.IsActive && d.IsFilterable, ct);
                if (def is null) continue;

                var localCode = code;
                var localRaw = raw;
                q = def.ValueType switch
                {
                    AttributeValueType.Number when decimal.TryParse(localRaw, out var num) =>
                        q.Where(p => p.AttributeValues.Any(v =>
                            v.AttributeDefinition!.Code == localCode && v.ValueNumber == num)),
                    AttributeValueType.Boolean when bool.TryParse(localRaw, out var b) =>
                        q.Where(p => p.AttributeValues.Any(v =>
                            v.AttributeDefinition!.Code == localCode && v.ValueBoolean == b)),
                    AttributeValueType.Lookup =>
                        q.Where(p => p.AttributeValues.Any(v =>
                            v.AttributeDefinition!.Code == localCode &&
                            (v.ValueLookupKey == localRaw || v.ValueText == localRaw))),
                    _ =>
                        q.Where(p => p.AttributeValues.Any(v =>
                            v.AttributeDefinition!.Code == localCode &&
                            v.ValueText != null && v.ValueText.Contains(localRaw)))
                };
            }
        }

        // Sort
        q = (request.Sort ?? "title") switch
        {
            "price_asc" => q.OrderBy(p => p.Price),
            "price_desc" => q.OrderByDescending(p => p.Price),
            "year_desc" => q.OrderByDescending(p => p.ModelYear),
            "newest" => q.OrderByDescending(p => p.CreatedAt),
            _ => q.OrderBy(p => p.DisplayOrder).ThenBy(p => p.Title)
        };

        var total = await q.CountAsync(ct);
        var take = Math.Clamp(request.Take, 1, 100);
        var skip = Math.Max(0, request.Skip);

        var items = await q.Skip(skip).Take(take)
            .Select(p => new ProductListItemDto(
                p.Id,
                p.Title,
                p.Code,
                p.Brand,
                p.Price,
                p.ModelYear,
                p.ColorName,
                p.ProductCategoryId,
                p.ProductCategory != null ? p.ProductCategory.Code : null,
                p.Media.Where(m => m.MediaType == "Image").OrderByDescending(m => m.IsPrimary).ThenBy(m => m.DisplayOrder)
                    .Select(m => m.Url).FirstOrDefault(),
                p.ExternalUrl,
                p.IsAmazing,
                p.IsForYou,
                p.IsClearance))
            .ToListAsync(ct);

        return (items, total);
    }

    public async Task<ProductDetailDto?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var p = await db.Products.AsNoTracking()
            .Include(x => x.ProductCategory)
            .Include(x => x.Media)
            .Include(x => x.AttributeValues).ThenInclude(v => v.AttributeDefinition)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        if (p is null) return null;

        // Category-level definitions (even if value missing) + product values
        var defs = await db.ProductAttributeDefinitions.AsNoTracking()
            .Where(d => d.IsActive && (
                (d.Scope == AttributeScope.Category && d.ProductCategoryId == p.ProductCategoryId) ||
                p.AttributeValues.Select(v => v.AttributeDefinitionId).Contains(d.Id)))
            .OrderBy(d => d.DisplayOrder)
            .ToListAsync(ct);

        var valueMap = p.AttributeValues.ToDictionary(v => v.AttributeDefinitionId);
        var attrs = defs.Select(d =>
        {
            valueMap.TryGetValue(d.Id, out var v);
            var display = FormatDisplay(d.ValueType, v, d.Unit);
            return new ProductAttributeDto(
                d.Id, d.Code, d.Title, d.ValueType.ToString(), d.Unit,
                d.IsFilterable, d.IsSortable, display,
                v?.ValueText, v?.ValueNumber, v?.ValueBoolean, v?.ValueDate, v?.ValueLookupKey,
                d.LookupTableName);
        }).ToList();

        var media = p.Media.OrderByDescending(m => m.IsPrimary).ThenBy(m => m.DisplayOrder)
            .Select(m => new ProductMediaDto(m.Id, m.Url, m.MediaType, m.Title, m.DisplayOrder, m.IsPrimary))
            .ToList();

        return new ProductDetailDto(
            p.Id, p.Title, p.Code, p.Description, p.Brand, p.Price, p.ModelYear, p.ColorName,
            p.ProductCategoryId, p.ProductCategory?.Code, p.ProductCategory?.Title, p.ExternalUrl,
            p.IsAmazing, p.IsForYou, p.IsClearance, media, attrs);
    }

    public async Task<IReadOnlyList<AttributeDefinitionDto>> GetAttributeDefinitionsAsync(
        Guid? categoryId = null, bool onlyFilterable = false, CancellationToken ct = default)
    {
        var q = db.ProductAttributeDefinitions.AsNoTracking().Where(d => d.IsActive);
        if (categoryId is Guid cid)
            q = q.Where(d => d.ProductCategoryId == cid || d.Scope == AttributeScope.ProductOnly);
        if (onlyFilterable)
            q = q.Where(d => d.IsFilterable);

        return await q.OrderBy(d => d.DisplayOrder).Select(d => new AttributeDefinitionDto(
            d.Id, d.Code, d.Title, d.Scope.ToString(), d.ProductCategoryId,
            d.ValueType.ToString(), d.LookupTableName, d.LookupDataMember, d.LookupDisplayMember,
            d.FormulaParameterId, d.IsFilterable, d.IsSortable, d.IsRequired, d.DisplayOrder,
            d.Unit, d.MinValue, d.MaxValue)).ToListAsync(ct);
    }

    private static string? FormatDisplay(AttributeValueType type, Domain.Entities.ProductAttributeValue? v, string? unit)
    {
        if (v is null) return null;
        var core = type switch
        {
            AttributeValueType.Number => v.ValueNumber?.ToString("N0"),
            AttributeValueType.Boolean => v.ValueBoolean == true ? "بله" : v.ValueBoolean == false ? "خیر" : null,
            AttributeValueType.Date => v.ValueDate?.ToString("yyyy/MM/dd"),
            AttributeValueType.Lookup => v.ValueText ?? v.ValueLookupKey,
            _ => v.ValueText
        };
        if (core is null) return null;
        return string.IsNullOrEmpty(unit) ? core : $"{core} {unit}";
    }
}
