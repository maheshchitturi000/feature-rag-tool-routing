using IntelligentDocumentQA.Domain.Abstractions;
using IntelligentDocumentQA.Infrastructure.Database;
using IntelligentDocumentQA.Infrastructure.Http;
using IntelligentDocumentQA.Infrastructure.Repositories;
using IntelligentDocumentQA.Infrastructure.Storage;
using IntelligentDocumentQA.Services.Abstractions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace IntelligentDocumentQA.Infrastructure.DependencyInjection;

public static class InfrastructureRegistration
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration config,
        IHostEnvironment environment)
    {
        services.AddSingleton<IDbConnectionFactory, SqlConnectionFactory>();
        services.AddScoped<IDocumentRepository, DocumentRepository>();
        services.AddScoped<IConversationRepository, ConversationRepository>();
        services.AddSingleton<IIngestionQueue, SqlIngestionQueue>();

        var storage = Path.GetFullPath(
            config["Storage:Path"] ?? "./data/documents",
            environment.ContentRootPath);
        services.AddSingleton<IDocumentStorage>(new LocalDocumentStorage(storage));

        services.AddSingleton<IPdfTextExtractor, PdfPigTextExtractor>();
        services.AddHttpClient<IRagClient, RagHttpClient>(client =>
            client.BaseAddress = new Uri(config["Services:Rag"] ?? "http://localhost:5083"));
        services.AddHttpClient<IRagIndexer, RagHttpClient>(client =>
            client.BaseAddress = new Uri(config["Services:Rag"] ?? "http://localhost:5083"));
        services.AddHttpClient<IEmbeddingGenerator, OllamaEmbeddingGenerator>(client =>
        {
            client.BaseAddress = new Uri(config["Ollama:Url"] ?? "http://localhost:11434");
            client.Timeout = TimeSpan.FromMinutes(3);
        });
        services.AddHttpClient<IAnswerGenerator, OllamaAnswerGenerator>(client =>
        {
            client.BaseAddress = new Uri(config["Ollama:Url"] ?? "http://localhost:11434");
            client.Timeout = TimeSpan.FromMinutes(3);
        });
        services.AddHttpClient<IVectorStore, QdrantVectorStore>(client =>
        {
            client.BaseAddress = new Uri(config["Qdrant:Url"] ?? "http://localhost:6333");
            client.Timeout = TimeSpan.FromSeconds(30);
        });
        return services;
    }
}
