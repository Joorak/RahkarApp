using Microsoft.EntityFrameworkCore.Diagnostics;
using System.Text;
using Rahkar.Application.Common;
using Rahkar.Application.Interfaces;
using Rahkar.Infrastructure.Persistence;
using Rahkar.Infrastructure.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Rahkar.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var dbProvider = configuration.GetValue<string>("Database:Provider") ?? "Sqlite";
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Data Source=facility.db";

        services.AddDbContext<ApplicationDbContext>(options =>
        {
            switch (dbProvider.ToLowerInvariant())
            {
                case "sqlserver":
                    options.UseSqlServer(connectionString);
                    break;
                case "sqlite":
                    options.UseSqlite(connectionString);
                    options.ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning));
                    break;
                case "inmemory":
                    options.UseInMemoryDatabase("Rahkar");
                    break;
                default:
                    options.UseSqlite(connectionString);
                    break;
            }
        });

        // JWT Settings
        services.Configure<JwtSettings>(configuration.GetSection(JwtSettings.SectionName));
        var jwtSettings = configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>() ?? new JwtSettings();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtSettings.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtSettings.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SecretKey)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(1)
                };
            });
        services.AddAuthorization();

        // Application Services
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IPersonService, PersonService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IFacilityRequestService, FacilityRequestService>();
        services.AddScoped<IFacilityPlanService, FacilityPlanService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IProductCategoryService, ProductCategoryService>();
        services.AddScoped<IInquiryService, InquiryService>();
        services.AddScoped<IInstallmentService, InstallmentService>();
        services.AddScoped<IProductReservationService, ProductReservationService>();
        services.AddScoped<IProductAttributeUniquenessService, ProductAttributeUniquenessService>();
        services.AddScoped<IInquiryValueExtractor, InquiryValueExtractor>();
        services.AddScoped<IPlanEligibilityService, PlanEligibilityService>();

        // Admin Services
        services.AddScoped<IAdminPlanService, AdminPlanService>();
        services.AddScoped<IAdminCategoryService, AdminCategoryService>();
        services.AddScoped<IAdminInquiryService, AdminInquiryDefService>();
        services.AddScoped<ISayyadService, SayyadService>();

        return services;
    }
}
