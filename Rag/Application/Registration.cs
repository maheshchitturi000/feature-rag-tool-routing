using Microsoft.Extensions.DependencyInjection;

namespace Rag.Application;

public static class Registration
{
    public static IServiceCollection AddRagApplication(this IServiceCollection services)
    {
        services.AddScoped<IRagService, RagService>();
        return services;
    }
}
