using Ingestion.Domain;
using Microsoft.Extensions.DependencyInjection;

namespace Ingestion.Application;

public static class Registration
{
    public static IServiceCollection AddIngestionApplication(this IServiceCollection services)
    {
        services.AddScoped<IDocumentIngestionProcessor, DocumentIngestionProcessor>();
        services.AddHostedService<IngestionJobWorker>();
        return services;
    }
}
