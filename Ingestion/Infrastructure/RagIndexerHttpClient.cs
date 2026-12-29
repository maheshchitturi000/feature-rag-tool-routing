using System.Net.Http.Json;
using BuildingBlocks.Contracts;
using Ingestion.Domain;

namespace Ingestion.Infrastructure;

public sealed class RagIndexerHttpClient(HttpClient client) : IRagIndexer
{
    public async Task IndexAsync(IReadOnlyList<IndexChunk> chunks, CancellationToken cancellationToken)
    {
        using var response = await client.PostAsJsonAsync("/internal/index", new { chunks }, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task DeleteDocumentAsync(Guid documentId, string userId, CancellationToken cancellationToken)
    {
        using var response = await client.DeleteAsync(
            $"/internal/index/{documentId}?userId={Uri.EscapeDataString(userId)}", cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}
