using Rahkar.Domain.Entities;
using Rahkar.Domain.Enums;

namespace Rahkar.Application.Interfaces;

public interface IPersonService
{
    Task<Person?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Person?> GetByMobileAsync(string mobile, CancellationToken ct = default);
    Task<Person?> GetByNationalIdAsync(string nationalId, CancellationToken ct = default);
    Task<Person> CreateOrUpdateAsync(Person person, CancellationToken ct = default);
    Task<bool> ExistsByMobileAsync(string mobile, CancellationToken ct = default);
    Task<IReadOnlyList<Person>> GetByRoleAsync(PersonRole role, CancellationToken ct = default);
}
