using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text.Json;
using BuildingBlocks.Contracts;
using Documents.Application;

namespace Documents.Infrastructure;

public sealed class RagHttpClient(HttpClient client) : IRagClient
{
    public async IAsyncEnumerable<AnswerEvent> AskAsync(
        RagAskCommand request, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, "/internal/ask") { Content = JsonContent.Create(request) };
        using var response = await client.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();
        using var reader = new StreamReader(await response.Content.ReadAsStreamAsync(cancellationToken));
        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            var item = JsonSerializer.Deserialize<AnswerEvent>(line, JsonSerializerOptions.Web)
                ?? throw new HttpRequestException("RAG sent an empty line.");
            if (item.Type == AnswerEvent.ErrorType)
                throw new HttpRequestException($"RAG failed while answering: {item.Text}");
            yield return item;
            if (item.Type == AnswerEvent.DoneType)
                yield break;
        }
        throw new HttpRequestException("RAG closed the connection before the answer was complete.");
    }

    public async Task DeleteDocumentAsync(Guid documentId, string userId, CancellationToken cancellationToken)
    {
        using var response = await client.DeleteAsync(
            $"/internal/index/{documentId}?userId={Uri.EscapeDataString(userId)}",
            cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}
