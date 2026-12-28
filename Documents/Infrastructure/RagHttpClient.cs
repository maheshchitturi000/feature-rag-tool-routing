using System.Net.Http.Json;
using BuildingBlocks.Contracts;
using Documents.Application;

namespace Documents.Infrastructure;

public sealed class RagHttpClient(HttpClient client) : IRagClient
{
    public async Task<AnswerResult> AskAsync(RagAskCommand request, CancellationToken cancellationToken)
    {
        using var response = await client.PostAsJsonAsync(
            "/internal/ask",
            new { request.UserId, request.Question, request.ConversationId, request.TopK },
            cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<AnswerResult>(cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("RAG returned an empty response.");
    }

    public async Task DeleteDocumentAsync(Guid documentId, string userId, CancellationToken cancellationToken)
    {
        using var response = await client.DeleteAsync(
            $"/internal/index/{documentId}?userId={Uri.EscapeDataString(userId)}",
            cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}
