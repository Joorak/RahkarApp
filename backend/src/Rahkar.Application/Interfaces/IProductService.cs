using Rahkar.Domain.Enums;

namespace Rahkar.Application.Interfaces;

public record ProductListItemDto(
    Guid Id,
    string Title,
    string? Code,
    string? Brand,
    decimal? Price,
    int? ModelYear,
    string? ColorName,
    Guid CategoryId,
    string? CategoryCode,
    string? PrimaryImageUrl,
    string? ExternalUrl,
    bool IsAmazing,
    bool IsForYou,
    bool IsClearance);

public record ProductMediaDto(Guid Id, string Url, string MediaType, string? Title, int DisplayOrder, bool IsPrimary);

public record ProductAttributeDto(
    Guid DefinitionId,
    string Code,
    string Title,
    string ValueType,
    string? Unit,
    bool IsFilterable,
    bool IsSortable,
    string? DisplayValue,
    string? ValueText,
    decimal? ValueNumber,
    bool? ValueBoolean,
    DateTime? ValueDate,
    string? ValueLookupKey,
    string? LookupTableName);

public record ProductDetailDto(
    Guid Id,
    string Title,
    string? Code,
    string? Description,
    string? Brand,
    decimal? Price,
    int? ModelYear,
    string? ColorName,
    Guid CategoryId,
    string? CategoryCode,
    string? CategoryTitle,
    string? ExternalUrl,
    bool IsAmazing,
    bool IsForYou,
    bool IsClearance,
    IReadOnlyList<ProductMediaDto> Media,
    IReadOnlyList<ProductAttributeDto> Attributes);

public record AttributeDefinitionDto(
    Guid Id,
    string Code,
    string Title,
    string Scope,
    Guid? ProductCategoryId,
    string ValueType,
    string? LookupTableName,
    string? LookupDataMember,
    string? LookupDisplayMember,
    Guid? FormulaParameterId,
    bool IsFilterable,
    bool IsSortable,
    bool IsRequired,
    int DisplayOrder,
    string? Unit,
    decimal? MinValue,
    decimal? MaxValue);

public record ProductFilterRequest(
    Guid? CategoryId,
    string? CategoryCode,
    string? Search,
    string? Sort,
    int Skip = 0,
    int Take = 12,
    /// <summary>فیلترهای دینامیک: کد خصوصیت → مقدار متنی یا عددی</summary>
    Dictionary<string, string>? Filters = null);

public interface IProductService
{
    Task<(IReadOnlyList<ProductListItemDto> Items, int Total)> SearchAsync(ProductFilterRequest request, CancellationToken ct = default);
    Task<ProductDetailDto?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<AttributeDefinitionDto>> GetAttributeDefinitionsAsync(Guid? categoryId = null, bool onlyFilterable = false, CancellationToken ct = default);
}
