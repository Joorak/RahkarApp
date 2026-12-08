using Microsoft.Extensions.DependencyInjection;

namespace Rahkar.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // در آینده MediatR یا Validation اینجا اضافه می‌شود
        return services;
    }
}
