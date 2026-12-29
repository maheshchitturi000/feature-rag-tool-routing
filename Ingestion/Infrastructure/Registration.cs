using BuildingBlocks.Security;
using Ingestion.Domain;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Ingestion.Infrastructure;

public static class Registration
{
    public static IServiceCollection AddIngestionInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<SqlConnectionFactory>();
        services.AddSingleton<IIngestionQueue, SqlIngestionQueue>();
        services.AddScoped<IDocumentProcessingStateStore, SqlDocumentProcessingStateStore>();
        services.AddSingleton<IPdfTextExtractor, PdfPigTextExtractor>();
        services.AddHttpClient<IRagIndexer, RagIndexerHttpClient>(client =>
        {
            client.BaseAddress = new Uri(configuration["Services:Rag"] ?? "http://localhost:5083");
            client.DefaultRequestHeaders.Add(InternalApiKey.HeaderName, ServiceSecrets.RequireInternalApiKey(configuration));
            // Applies to one batch of chunks, not to the whole document.
            client.Timeout = TimeSpan.FromMinutes(5);
        });
        return services;
    }
}
