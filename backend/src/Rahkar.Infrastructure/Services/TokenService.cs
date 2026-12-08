using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Rahkar.Application.Common;
using Rahkar.Application.Interfaces;
using Rahkar.Domain.Entities;
using Rahkar.Domain.Enums;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Rahkar.Infrastructure.Services;

public class TokenService : ITokenService
{
    private readonly JwtSettings _settings;

    public TokenService(IOptions<JwtSettings> settings) => _settings = settings.Value;

    public string GenerateToken(Person person, bool rememberMe = false)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.SecretKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var roles = new List<string>();
        if (person.Roles.HasFlag(PersonRole.Customer)) roles.Add("Customer");
        if (person.Roles.HasFlag(PersonRole.Admin)) roles.Add("Admin");
        if (person.Roles.HasFlag(PersonRole.User)) roles.Add("User");
        if (person.Roles.HasFlag(PersonRole.Agent)) roles.Add("Agent");
        if (person.Roles.HasFlag(PersonRole.Supplier)) roles.Add("Supplier");
        if (person.Roles.HasFlag(PersonRole.Guarantor)) roles.Add("Guarantor");

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, person.Id.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(ClaimTypes.NameIdentifier, person.Id.ToString()),
            new(ClaimTypes.MobilePhone, person.MobileNumber),
            new(ClaimTypes.Name, $"{person.FirstName} {person.LastName}".Trim()),
            new("national_id", person.NationalId ?? "")
        };
        foreach (var role in roles)
            claims.Add(new Claim(ClaimTypes.Role, role));

        var expires = rememberMe
            ? DateTime.UtcNow.AddDays(_settings.RememberMeDays)
            : DateTime.UtcNow.AddMinutes(_settings.ExpirationMinutes);

        var token = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims: claims,
            expires: expires,
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public ClaimsPrincipal? ValidateToken(string token)
    {
        var handler = new JwtSecurityTokenHandler();
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.SecretKey));

        try
        {
            var principal = handler.ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = _settings.Issuer,
                ValidateAudience = true,
                ValidAudience = _settings.Audience,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = key,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromMinutes(1)
            }, out _);
            return principal;
        }
        catch
        {
            return null;
        }
    }

    public Guid? GetPersonId(ClaimsPrincipal principal)
    {
        var sub = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                  ?? principal.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return Guid.TryParse(sub, out var id) ? id : null;
    }

    public bool IsAdmin(ClaimsPrincipal principal)
        => principal.IsInRole("Admin");
}
