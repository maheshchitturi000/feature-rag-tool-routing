using System.Net;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text.Json;
using BuildingBlocks.Contracts;
using Microsoft.Extensions.Configuration;
using Rag.Domain;

namespace Rag.Infrastructure;

public sealed class OllamaAnswerGenerator(HttpClient client, IConfiguration configuration) : IAnswerGenerator
{
    private static readonly TimeSpan AnswerTimeout = TimeSpan.FromMinutes(3);

    public async IAsyncEnumerable<string> GenerateAsync(
        string instructions, IReadOnlyList<ChatTurn> history, string prompt,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var messages = new List<object> { new { role = "system", content = instructions } };
        foreach (var turn in history)
        {
            messages.Add(new { role = "user", content = turn.Question });
            messages.Add(new { role = "assistant", content = turn.Answer });
        }
        messages.Add(new { role = "user", content = prompt });

        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(AnswerTimeout);
        var body = new
        {
            model = configuration["Ollama:ChatModel"] ?? "qwen3:4b",
            messages,
            stream = true,
            think = configuration.GetValue("Ollama:Think", true),
            options = new { num_predict = configuration.GetValue("Ollama:MaxTokens", 2048) }
        };

        var attempt = await SendAsync(body, limit.Token);
        if (attempt.StatusCode == HttpStatusCode.InternalServerError)
        {
            attempt.Dispose();
            attempt = await SendAsync(body, limit.Token);
        }
        using var response = attempt;
        response.EnsureSuccessStatusCode();
        using var reader = new StreamReader(await response.Content.ReadAsStreamAsync(limit.Token));
        while (await reader.ReadLineAsync(limit.Token) is { } line)
        {
            if (line.Length == 0)
                continue;
            using var json = JsonDocument.Parse(line);
            if (json.RootElement.TryGetProperty("error", out var error))
                throw new HttpRequestException($"Ollama stopped while answering: {error}");
            var content = json.RootElement.GetProperty("message").GetProperty("content").GetString();
            if (!string.IsNullOrEmpty(content))
                yield return content;
        }
    }

    private async Task<HttpResponseMessage> SendAsync(object body, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/chat") { Content = JsonContent.Create(body) };
        return await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
    }
}
