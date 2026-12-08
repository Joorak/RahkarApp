using Microsoft.Extensions.DependencyInjection;
using Rahkar.Admin.UI.Services;

namespace Rahkar.Admin.UI;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddRahkarAdminUi(this IServiceCollection services, string apiBaseUrl)
    {
        services.AddBootstrapBlazor();
        services.AddScoped<AdminAuthState>();
        services.AddSingleton(new AdminSettings { ApiBaseUrl = apiBaseUrl });
        services.AddScoped(sp =>
        {
            var settings = sp.GetRequiredService<AdminSettings>();
            var http = new HttpClient { BaseAddress = new Uri(settings.ApiBaseUrl.TrimEnd('/') + "/") };
            return new AdminApiClient(http);
        });
        return services;
    }
}
