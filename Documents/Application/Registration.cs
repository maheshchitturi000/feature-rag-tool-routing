using Microsoft.Extensions.DependencyInjection;

namespace Documents.Application;

public static class Registration
{
    public static IServiceCollection AddDocumentsApplication(this IServiceCollection services)
    {
        services.AddScoped<IDocumentService, DocumentService>();
        services.AddScoped<IChatService, ChatService>();
        return services;
    }
}
