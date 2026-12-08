using Rahkar.Domain.Entities;
using Rahkar.Domain.Enums;

namespace Rahkar.Application.Interfaces;

public interface IInquiryService
{
    Task<IReadOnlyList<InquiryDefinition>> GetActiveDefinitionsAsync(CancellationToken ct = default);
    Task<PersonInquiry> RunInquiryAsync(Guid personId, Guid inquiryDefinitionId, Guid? requestId, PersonRole role, CancellationToken ct = default);
    Task<IReadOnlyList<PersonInquiry>> GetPersonInquiriesAsync(Guid personId, Guid? requestId = null, CancellationToken ct = default);
    Task<bool> IsInquiryValidAsync(Guid personId, Guid inquiryDefinitionId, CancellationToken ct = default);
}
