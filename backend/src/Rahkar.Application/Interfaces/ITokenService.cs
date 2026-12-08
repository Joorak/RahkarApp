using Rahkar.Domain.Entities;
using System.Security.Claims;

namespace Rahkar.Application.Interfaces;

public interface ITokenService
{
    string GenerateToken(Person person, bool rememberMe = false);
    ClaimsPrincipal? ValidateToken(string token);
    Guid? GetPersonId(ClaimsPrincipal principal);
    bool IsAdmin(ClaimsPrincipal principal);
}
