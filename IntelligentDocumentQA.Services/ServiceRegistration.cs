using IntelligentDocumentQA.Services.Abstractions;
using IntelligentDocumentQA.Services.Application;
using IntelligentDocumentQA.Services.Background;
using Microsoft.Extensions.DependencyInjection;

namespace IntelligentDocumentQA.Services;

public static class ServiceRegistration
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<IDocumentService, DocumentService>();
        services.AddScoped<IChatService, ChatService>();
        services.AddScoped<IDocumentIngestionProcessor, DocumentIngestionProcessor>();
        services.AddScoped<IRagService, RagService>();
        return services;
    }

    public static IServiceCollection AddIngestionWorker(this IServiceCollection services)
    {
        services.AddHostedService<IngestionJobWorker>();
        return services;
    }
}
