using Rahkar.Application.Interfaces;
using Rahkar.Domain.Entities;
using Rahkar.Domain.Enums;
using Rahkar.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Rahkar.Infrastructure.Services;

public class PersonService : IPersonService
{
    private readonly ApplicationDbContext _db;

    public PersonService(ApplicationDbContext db) => _db = db;

    public async Task<Person?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _db.Persons.FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<Person?> GetByMobileAsync(string mobile, CancellationToken ct = default)
        => await _db.Persons.FirstOrDefaultAsync(p => p.MobileNumber == mobile, ct);

    public async Task<Person?> GetByNationalIdAsync(string nationalId, CancellationToken ct = default)
        => await _db.Persons.FirstOrDefaultAsync(p => p.NationalId == nationalId, ct);

    public async Task<bool> ExistsByMobileAsync(string mobile, CancellationToken ct = default)
        => await _db.Persons.AnyAsync(p => p.MobileNumber == mobile, ct);

    public async Task<IReadOnlyList<Person>> GetByRoleAsync(PersonRole role, CancellationToken ct = default)
        => await _db.Persons.Where(p => (p.Roles & role) == role).ToListAsync(ct);

    public async Task<Person> CreateOrUpdateAsync(Person person, CancellationToken ct = default)
    {
        var existing = await _db.Persons.FirstOrDefaultAsync(p => p.Id == person.Id, ct);
        if (existing is null)
        {
            _db.Persons.Add(person);
        }
        else
        {
            existing.FirstName = person.FirstName;
            existing.LastName = person.LastName;
            existing.MobileNumber = person.MobileNumber;
            existing.NationalId = person.NationalId;
            existing.BirthOrEstablishmentDate = person.BirthOrEstablishmentDate;
            existing.Email = person.Email;
            existing.Roles = person.Roles;
            existing.ProfileImageUrl = person.ProfileImageUrl;
            existing.UpdatedAt = DateTime.UtcNow;
        }
        await _db.SaveChangesAsync(ct);
        return person;
    }
}
