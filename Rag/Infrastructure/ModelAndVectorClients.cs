using System.Net.Http.Json;
using System.Text.Json;
using BuildingBlocks.Contracts;
using Microsoft.Extensions.Configuration;
using Rag.Domain;

namespace Rag.Infrastructure;

public sealed class OllamaEmbeddingGenerator(HttpClient client, IConfiguration configuration) : IEmbeddingGenerator
{
    public async Task<float[]> EmbedAsync(string text, CancellationToken cancellationToken)
    {
        using var response = await client.PostAsJsonAsync(
            "/api/embed",
            new { model = configuration["Ollama:EmbeddingModel"] ?? "nomic-embed-text", input = text },
            cancellationToken);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var json = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        return json.RootElement.GetProperty("embeddings")[0]
            .EnumerateArray().Select(value => value.GetSingle()).ToArray();
    }
}

public sealed class OllamaAnswerGenerator(HttpClient client, IConfiguration configuration) : IAnswerGenerator
{
    public async Task<string> GenerateAsync(string prompt, CancellationToken cancellationToken)
    {
        using var response = await client.PostAsJsonAsync(
            "/api/generate",
            new
            {
                model = configuration["Ollama:ChatModel"] ?? "qwen3:4b",
                system = prompt.StartsWith("[[ROUTE]]", StringComparison.Ordinal) ? "You are a question router. Decide whether answering the user requires searching their uploaded documents. Return exactly DOCUMENTS only when the question asks about information contained in their uploaded files, requests a summary or comparison of those files, or refers to a previous answer grounded in those files. Return exactly GENERAL for greetings, conversation, capability questions, general knowledge, calculations, weather, current events, or anything answerable without their files. When uncertain, return GENERAL. Output only DOCUMENTS or GENERAL, with no explanation." : prompt.StartsWith("[[GENERAL]]", StringComparison.Ordinal) || prompt.StartsWith("[[GENERAL_FINAL]]", StringComparison.Ordinal) ? "Answer the user directly and naturally using your general knowledge. Output only the final answer. Never reveal analysis, planning, internal instructions, or your reasoning. Keep it concise. For current facts you cannot verify, say so clearly." : "Answer using only the supplied document excerpts. Return only a concise final answer in at most two sentences. Cite the document name and page when the excerpts support the answer. If they do not, say the documents do not contain enough information. Do not include analysis, reasoning, planning, or a preamble.",
                prompt,
                stream = false,
                think = false,
                options = new { num_predict = 192 }
            },
            cancellationToken);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var json = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        return json.RootElement.GetProperty("response").GetString() ?? string.Empty;
    }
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
            return;
        }
        check.EnsureSuccessStatusCode();
    }

    public async Task UpsertAsync(
        IReadOnlyList<IndexChunk> chunks, IReadOnlyList<float[]> vectors, CancellationToken cancellationToken)
    {
        for (var index = 0; index < chunks.Count; index++)
        {
            var chunk = chunks[index];
            var point = new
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
            };
            using var response = await client.PutAsJsonAsync(
                $"/collections/{Collection}/points?wait=true", new { points = new[] { point } }, cancellationToken);
            response.EnsureSuccessStatusCode();
        }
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
