using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Rag.Domain;

namespace Rag.Infrastructure;

public static class Registration
{
    public static IServiceCollection AddRagInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpClient<IEmbeddingGenerator, OllamaEmbeddingGenerator>(client =>
        {
            client.BaseAddress = new Uri(configuration["Ollama:Url"] ?? "http://localhost:11434");
            client.Timeout = TimeSpan.FromMinutes(3);
        });
        services.AddHttpClient<IAnswerGenerator, OllamaAnswerGenerator>(client =>
        {
            client.BaseAddress = new Uri(configuration["Ollama:Url"] ?? "http://localhost:11434");
            client.Timeout = TimeSpan.FromMinutes(3);
        });
        services.AddHttpClient<IVectorStore, QdrantVectorStore>(client =>
        {
            client.BaseAddress = new Uri(configuration["Qdrant:Url"] ?? throw new InvalidOperationException("Qdrant:Url is not configured."));
            var apiKey = configuration["Qdrant:ApiKey"];
            if (!string.IsNullOrWhiteSpace(apiKey))
                client.DefaultRequestHeaders.Add("api-key", apiKey);
            client.Timeout = TimeSpan.FromSeconds(30);
        });
        return services;
    }
}
