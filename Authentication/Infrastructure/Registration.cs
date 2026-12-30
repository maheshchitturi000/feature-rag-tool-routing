using Authentication.Application;
using Authentication.Domain;
using Microsoft.Extensions.DependencyInjection;

namespace Authentication.Infrastructure;

public static class Registration
{
    public static IServiceCollection AddAuthenticationInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<AuthenticationDbConnectionFactory>();
        services.AddScoped<IUserRepository, SqlUserRepository>();
        services.AddScoped<IPasswordResetRepository, SqlPasswordResetRepository>();
        services.AddSingleton<IPasswordResetSender, PasswordResetSender>();
        return services;
    }
}
