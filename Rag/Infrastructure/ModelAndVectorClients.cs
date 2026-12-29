using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using BuildingBlocks.Contracts;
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

public sealed partial class OllamaAnswerGenerator(HttpClient client, IConfiguration configuration) : IAnswerGenerator
{
    public async Task<string> GenerateAsync(
        string instructions, IReadOnlyList<ChatTurn> history, string prompt, CancellationToken cancellationToken)
    {
        var messages = new List<object> { new { role = "system", content = instructions } };
        foreach (var turn in history)
        {
            messages.Add(new { role = "user", content = turn.Question });
            messages.Add(new { role = "assistant", content = turn.Answer });
        }
        messages.Add(new { role = "user", content = prompt });

        using var response = await client.PostAsJsonAsync(
            "/api/chat",
            new
            {
                model = configuration["Ollama:ChatModel"] ?? "qwen3:4b",
                messages,
                stream = false,
                // With think=false qwen3:4b writes its reasoning into the answer. With think=true Ollama
                // returns it in a separate field, which is ignored here.
                think = configuration.GetValue("Ollama:Think", true),
                options = new { num_predict = configuration.GetValue("Ollama:MaxTokens", 2048) }
            },
            cancellationToken);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var json = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        var content = json.RootElement.GetProperty("message").GetProperty("content").GetString() ?? string.Empty;
        return InlineThinking().Replace(content, string.Empty).Trim();
    }

    [GeneratedRegex(@"\A.*?</think>", RegexOptions.Singleline)]
    private static partial Regex InlineThinking();
}

public sealed class QdrantVectorStore(HttpClient client, IConfiguration configuration) : IVectorStore
{
    private string Collection => configuration["Qdrant:Collection"] ?? "document_chunks";

    public async Task EnsureCollectionAsync(CancellationToken cancellationToken)
    {
        using var check = await client.GetAsync($"/collections/{Collection}", cancellationToken);
        if (check.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            using var create = await client.PutAsJsonAsync(
                $"/collections/{Collection}",
                new { vectors = new { size = configuration.GetValue("Qdrant:VectorSize", 768), distance = "Cosine" } },
                cancellationToken);
            create.EnsureSuccessStatusCode();
        }
        else
        {
            check.EnsureSuccessStatusCode();
        }

        // Qdrant Cloud can reject filters on fields without a payload index. Creating an existing index is a no-op.
        foreach (var field in new[] { "userId", "documentId" })
        {
            using var index = await client.PutAsJsonAsync(
                $"/collections/{Collection}/index?wait=true",
                new { field_name = field, field_schema = "keyword" },
                cancellationToken);
            index.EnsureSuccessStatusCode();
        }
    }

    public async Task UpsertAsync(
        IReadOnlyList<IndexChunk> chunks, IReadOnlyList<float[]> vectors, CancellationToken cancellationToken)
    {
        var points = chunks.Select((chunk, index) => new
        {
            id = chunk.ChunkId.ToString(),
            vector = vectors[index],
            payload = new
            {
                documentId = chunk.DocumentId.ToString(),
                userId = chunk.UserId,
                documentName = chunk.DocumentName,
                pageNumber = chunk.PageNumber,
                chunkIndex = chunk.ChunkIndex,
                text = chunk.Text
            }
        }).ToArray();
        using var response = await client.PutAsJsonAsync(
            $"/collections/{Collection}/points?wait=true", new { points }, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task<IReadOnlyList<RetrievedChunk>> SearchAsync(
        string userId, float[] vector, int limit, float minScore, CancellationToken cancellationToken)
    {
        using var response = await client.PostAsJsonAsync(
            $"/collections/{Collection}/points/query",
            new
            {
                query = vector,
                limit,
                with_payload = true,
                score_threshold = minScore,
                filter = new { must = new[] { new { key = "userId", match = new { value = userId } } } }
            },
            cancellationToken);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var json = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        return json.RootElement.GetProperty("result").GetProperty("points").EnumerateArray().Select(point =>
        {
            var payload = point.GetProperty("payload");
            return new RetrievedChunk(
                Guid.Parse(point.GetProperty("id").GetString()!),
                Guid.Parse(payload.GetProperty("documentId").GetString()!),
                payload.GetProperty("userId").GetString()!,
                payload.GetProperty("documentName").GetString()!,
                payload.GetProperty("pageNumber").GetInt32(),
                payload.GetProperty("chunkIndex").GetInt32(),
                payload.GetProperty("text").GetString() ?? string.Empty,
                point.GetProperty("score").GetSingle());
        }).ToArray();
    }

    public async Task DeleteDocumentAsync(Guid documentId, string userId, CancellationToken cancellationToken)
    {
        var filter = new
        {
            filter = new
            {
                must = new object[]
                {
                    new { key = "documentId", match = new { value = documentId.ToString() } },
                    new { key = "userId", match = new { value = userId } }
                }
            }
        };
        using var response = await client.PostAsJsonAsync(
            $"/collections/{Collection}/points/delete?wait=true", filter, cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}
