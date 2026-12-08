using Rahkar.Application.Interfaces;
using Rahkar.Domain.Entities;
using Rahkar.Domain.Enums;
using Rahkar.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Rahkar.Infrastructure.Services;

public class InquiryService : IInquiryService
{
    private readonly ApplicationDbContext _db;

    public InquiryService(ApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<InquiryDefinition>> GetActiveDefinitionsAsync(CancellationToken ct = default)
        => await _db.InquiryDefinitions.Where(d => d.IsActive).ToListAsync(ct);

    public async Task<PersonInquiry> RunInquiryAsync(Guid personId, Guid inquiryDefinitionId, Guid? requestId, PersonRole role, CancellationToken ct = default)
    {
        var definition = await _db.InquiryDefinitions.FirstOrDefaultAsync(d => d.Id == inquiryDefinitionId, ct)
            ?? throw new InvalidOperationException("استعلام تعریف نشده");

        // شبیه‌سازی نتیجه استعلام
        var mockResult = new
        {
            Status = "OK",
            CreditScore = "B+",
            HasOverdue = false,
            CheckedAt = DateTime.UtcNow
        };

        var inquiry = new PersonInquiry
        {
            PersonId = personId,
            InquiryDefinitionId = inquiryDefinitionId,
            RequestId = requestId,
            RoleInContext = role,
            InquiryDate = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddMinutes(definition.ValidityMinutes),
            ResultJson = JsonSerializer.Serialize(mockResult),
            IsSuccessful = true,
            IsPaid = definition.Cost is null or 0
        };

        _db.PersonInquiries.Add(inquiry);
        await _db.SaveChangesAsync(ct);
        return inquiry;
    }

    public async Task<IReadOnlyList<PersonInquiry>> GetPersonInquiriesAsync(Guid personId, Guid? requestId = null, CancellationToken ct = default)
    {
        var query = _db.PersonInquiries.Where(i => i.PersonId == personId);
        if (requestId.HasValue)
            query = query.Where(i => i.RequestId == requestId);
        return await query.OrderByDescending(i => i.InquiryDate).ToListAsync(ct);
    }

    public async Task<bool> IsInquiryValidAsync(Guid personId, Guid inquiryDefinitionId, CancellationToken ct = default)
    {
        var latest = await _db.PersonInquiries
            .Where(i => i.PersonId == personId && i.InquiryDefinitionId == inquiryDefinitionId && i.IsSuccessful)
            .OrderByDescending(i => i.InquiryDate)
            .FirstOrDefaultAsync(ct);

        return latest is not null && latest.ExpiresAt > DateTime.UtcNow;
    }
}
