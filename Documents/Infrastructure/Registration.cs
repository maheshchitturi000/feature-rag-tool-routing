using BuildingBlocks.Security;
using Documents.Application;
using Documents.Domain;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Documents.Infrastructure;

public static class Registration
{
    public static IServiceCollection AddDocumentsInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<SqlConnectionFactory>();
        services.AddScoped<IDocumentRepository, SqlDocumentRepository>();
        services.AddScoped<IConversationRepository, SqlConversationRepository>();
        var storagePath = Path.GetFullPath(configuration["Storage:Path"] ?? "./data/documents");
        services.AddSingleton<IDocumentStorage>(new LocalDocumentStorage(storagePath));
        services.AddHttpClient<IRagClient, RagHttpClient>(client =>
        {
            client.BaseAddress = new Uri(configuration["Services:Rag"] ?? "http://localhost:5083");
            client.DefaultRequestHeaders.Add(InternalApiKey.HeaderName, ServiceSecrets.RequireInternalApiKey(configuration));
            // Covers the search until the answer starts to stream. The Rag service limits the answer itself.
            client.Timeout = TimeSpan.FromMinutes(4);
        });
        return services;
    }
}
