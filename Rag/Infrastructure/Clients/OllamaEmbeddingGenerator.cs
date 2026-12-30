using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Rag.Domain;

namespace Rag.Infrastructure;

public sealed class OllamaEmbeddingGenerator(HttpClient client, IConfiguration configuration) : IEmbeddingGenerator
{
    private string Model => configuration["Ollama:EmbeddingModel"] ?? "nomic-embed-text";

    public Task<IReadOnlyList<float[]>> EmbedDocumentsAsync(IReadOnlyList<string> texts, CancellationToken cancellationToken) =>
        EmbedAsync("search_document: ", texts, cancellationToken);

    public Task<IReadOnlyList<float[]>> EmbedQueriesAsync(IReadOnlyList<string> texts, CancellationToken cancellationToken) =>
        EmbedAsync("search_query: ", texts, cancellationToken);

    private async Task<IReadOnlyList<float[]>> EmbedAsync(
        string taskPrefix, IReadOnlyList<string> texts, CancellationToken cancellationToken)
    {
        // nomic-embed-text is trained with task prefixes; other models would treat them as content.
        var input = Model.StartsWith("nomic-embed-text", StringComparison.OrdinalIgnoreCase)
            ? texts.Select(text => taskPrefix + text).ToArray()
            : texts;
        using var response = await client.PostAsJsonAsync("/api/embed", new { model = Model, input }, cancellationToken);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var json = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        return json.RootElement.GetProperty("embeddings").EnumerateArray()
            .Select(vector => vector.EnumerateArray().Select(value => value.GetSingle()).ToArray())
            .ToArray();
    }
}
