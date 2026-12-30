using System.Net;
using Microsoft.Extensions.Configuration;
using Rag.Infrastructure;

namespace Backend.Tests;

public sealed class OllamaAnswerGeneratorTests
{
    private const string Answer =
        """
        {"message":{"content":"","thinking":"Let me think"}}
        {"message":{"content":"Hel"}}
        {"message":{"content":"lo"},"done":true}
        """;

    [Fact]
    public async Task Tries_again_once_after_a_crash_and_hides_reasoning()
    {
        var ollama = new Ollama((HttpStatusCode.InternalServerError, ""), (HttpStatusCode.OK, Answer));
        Assert.Equal(["Hel", "lo"], await GenerateAsync(ollama));
    }

    [Fact]
    public async Task Gives_up_after_the_second_crash()
    {
        var ollama = new Ollama((HttpStatusCode.InternalServerError, ""), (HttpStatusCode.InternalServerError, ""));
        await Assert.ThrowsAsync<HttpRequestException>(() => GenerateAsync(ollama));
    }

    private static async Task<List<string>> GenerateAsync(Ollama ollama)
    {
        var generator = new OllamaAnswerGenerator(
            new HttpClient(ollama) { BaseAddress = new Uri("http://ollama") }, new ConfigurationBuilder().Build());
        var pieces = new List<string>();
        await foreach (var piece in generator.GenerateAsync("", [], "question", CancellationToken.None))
            pieces.Add(piece);
        return pieces;
    }

    private sealed class Ollama(params (HttpStatusCode Status, string Body)[] replies) : HttpMessageHandler
    {
        private int next;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var (status, body) = replies[next++];
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
        }
    }
}
