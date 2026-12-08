using Rahkar.Domain.Common;
using Rahkar.Domain.Enums;

namespace Rahkar.Domain.Entities;

/// <summary>
/// تعریف خصوصیات اضافی فرد (عمودی)
/// </summary>
public class PersonAttributeDefinition : BaseEntity
{
    public PersonRole ApplicableRoles { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public bool IsRequired { get; set; }
    public bool IsActive { get; set; } = true;
    public string InputType { get; set; } = "text";           // text, date, select, range, ...
    public string? Source { get; set; }                       // DataEntry یا Inquiry
    public Guid? RelatedInquiryDefinitionId { get; set; }
    public string? JsonPathInInquiryResult { get; set; }      // مسیر در شیء خروجی استعلام
}

/// <summary>
/// مقادیر خصوصیات فرد
/// </summary>
public class PersonAttribute : BaseEntity
{
    public Guid PersonId { get; set; }
    public Guid AttributeDefinitionId { get; set; }
    public string Value { get; set; } = string.Empty;
    public DateTime RecordedAt { get; set; } = DateTime.UtcNow;
    public string Source { get; set; } = "DataEntry";         // DataEntry یا Inquiry

    public virtual Person? Person { get; set; }
    public virtual PersonAttributeDefinition? AttributeDefinition { get; set; }
}
