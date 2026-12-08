using Microsoft.Extensions.DependencyInjection;
using Rahkar.UI.Services;

namespace Rahkar.UI;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// ثبت سرویس‌های UI. apiBaseAddress مثلاً http://localhost:5080
    /// </summary>
    public static IServiceCollection AddRahkarUi(this IServiceCollection services, string apiBaseAddress)
    {
        var baseUri = new Uri(apiBaseAddress.TrimEnd('/') + "/");

        services.AddScoped<AuthState>();
        services.AddSingleton<ProductCatalog>();
        services.AddSingleton<PlanCatalog>();
        services.AddSingleton<CategoryCatalog>();
        services.AddScoped<CartService>();
        services.AddScoped<CreditHistoryService>();
        services.AddScoped<WizardProgressService>();

        // استعلام‌ها و API اصلی هر دو باید BaseAddress داشته باشند (مسیر نسبی /api/...)
        services.AddHttpClient<InquiryApiRunner>(c =>
        {
            c.BaseAddress = baseUri;
            c.Timeout = TimeSpan.FromSeconds(45);
            c.DefaultRequestHeaders.UserAgent.ParseAdd("Rahkar/1.0");
        });
        services.AddHttpClient<RahkarApiClient>(c =>
        {
            c.BaseAddress = baseUri;
            c.Timeout = TimeSpan.FromSeconds(45);
        });

        return services;
    }
}
