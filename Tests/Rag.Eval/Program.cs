// Measures answer quality with the real chunking, embeddings, search, prompts and chat model.
// Usage and scoring are described in the README.md next to this file.
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using BuildingBlocks.Contracts;
using Ingestion.Application;
using Ingestion.Domain;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Rag.Application;
using Rag.Domain;
using Rag.Infrastructure;

const string User = "eval-user";
var searchOnly = args.Contains("--search-only");
var configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json")
    .AddCommandLine(args.Where(arg => arg.Contains('=')).ToArray())
    // Always a collection of its own, so an evaluation never touches real documents.
    .AddInMemoryCollection(new Dictionary<string, string?> { ["Qdrant:Collection"] = "rag_eval" })
    .Build();
using var services = new ServiceCollection()
    .AddSingleton<IConfiguration>(configuration)
    .AddRagInfrastructure(configuration)
    .AddTransient<IRagService, RagService>()
    .BuildServiceProvider();
var rag = services.GetRequiredService<IRagService>();

var documents = Load<Dictionary<string, string[]>>("documents.json");
var only = configuration["only"]?.Split(',');
var cases = Load<EvalCase[]>("cases.json").Where(test => only is null || only.Contains(test.Id)).ToArray();

await rag.EnsureCollectionAsync(CancellationToken.None);
foreach (var (name, pages) in documents)
{
    var id = new Guid(SHA256.HashData(Encoding.UTF8.GetBytes(name)).AsSpan(0, 16));
    await new DocumentIngestionProcessor(new Pages(pages), new Indexer(rag), new States(), configuration)
        .ProcessAsync(new IngestionJob(id, User, name, name, 1), CancellationToken.None);
}

return searchOnly ? await EvaluateSearchAsync() : await EvaluateAnswersAsync();

// Fast: needs only the embedding model. Shows whether the right page is found and where the score cutoff belongs.
async Task<int> EvaluateSearchAsync()
{
    var embeddings = services.GetRequiredService<IEmbeddingGenerator>();
    var vectors = services.GetRequiredService<IVectorStore>();
    var cutoff = configuration.GetValue("Retrieval:MinScore", .45f);
    var tests = cases.Where(test => test.History is null).ToArray();
    var found = 0;
    Console.WriteLine($"{"case",-22}{"rank",5}{"score",8}{"best",8}");
    foreach (var test in tests)
    {
        var vector = (await embeddings.EmbedQueriesAsync([test.Question], CancellationToken.None))[0];
        var results = (await vectors.SearchAsync(User, vector, 5, 0, CancellationToken.None)).ToList();
        var rank = results.FindIndex(result => test.Source == Page(result.DocumentName, result.PageNumber));
        if (rank >= 0 && results[rank].Score >= cutoff) found++;
        Console.WriteLine($"{test.Id,-22}{(test.Source is null ? "n/a" : rank < 0 ? "-" : rank + 1),5}"
            + $"{(rank < 0 ? 0 : results[rank].Score),8:0.000}{results[0].Score,8:0.000}");
    }
    var answerable = tests.Count(test => test.Source is not null);
    Console.WriteLine($"\nRight page in the top 5 and above the {cutoff:0.00} cutoff: {found}/{answerable}");
    return found == answerable ? 0 : 1;
}

async Task<int> EvaluateAnswersAsync()
{
    var outcomes = new List<Outcome>();
    foreach (var test in cases)
    {
        var clock = Stopwatch.StartNew();
        double? firstText = null;
        AnswerResult? result = null;
        string[] problems;
        try
        {
            await foreach (var item in rag.AskAsync(
                new RagAskCommand(User, test.Question, History: test.History), CancellationToken.None))
            {
                if (item.Type == AnswerEvent.DeltaType) firstText ??= clock.Elapsed.TotalSeconds;
                result = item.Result ?? result;
            }
            problems = Problems(test, result!).ToArray();
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException)
        {
            problems = [exception.Message];
        }

        var outcome = new Outcome(test.Id, test.Kind, problems.Length == 0, problems, result?.Answer ?? "",
            Math.Round(firstText ?? 0, 1), Math.Round(clock.Elapsed.TotalSeconds, 1));
        outcomes.Add(outcome);
        Console.WriteLine($"{(outcome.Passed ? "pass" : "FAIL")}  {test.Id,-22}"
            + $"{outcome.FirstTextSeconds,6:0.0}s to first text{outcome.TotalSeconds,7:0.0}s total");
        if (!outcome.Passed)
            Console.WriteLine($"      {string.Join("; ", problems)}\n      answer: {outcome.Answer.ReplaceLineEndings(" ")}");
    }

    Console.WriteLine();
    foreach (var kind in outcomes.GroupBy(outcome => outcome.Kind))
        Console.WriteLine($"{kind.Key,-12}{kind.Count(outcome => outcome.Passed)}/{kind.Count()}");
    Console.WriteLine($"{"total",-12}{outcomes.Count(outcome => outcome.Passed)}/{outcomes.Count}, median "
        + $"{Median(outcomes.Select(outcome => outcome.FirstTextSeconds)):0.0}s to first text, "
        + $"{Median(outcomes.Select(outcome => outcome.TotalSeconds)):0.0}s total");

    if (configuration["save"] is { } path)
        await File.WriteAllTextAsync(path, JsonSerializer.Serialize(
            new { model = configuration["Ollama:ChatModel"], minScore = configuration["Retrieval:MinScore"], outcomes },
            new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true }) + "\n");
    return outcomes.All(outcome => outcome.Passed) ? 0 : 1;
}

static IEnumerable<string> Problems(EvalCase test, AnswerResult result)
{
    var answer = Simplify(result.Answer);
    foreach (var alternatives in test.Expect ?? [])
        if (!alternatives.Any(text => answer.Contains(Simplify(text))))
            yield return $"missing \"{string.Join("\" or \"", alternatives)}\"";
    if (test.Source is null && result.Sources.Count > 0)
        yield return "presented as based on the documents";
    if (test.Source is not null && result.Sources.All(item => test.Source != Page(item.DocumentName, item.PageNumber)))
        yield return result.Sources.Count == 0 ? "answered without the documents" : $"{test.Source} is not among the sources";
}

static string Page(string document, int? page) => $"{document}#{page}";
// Formatting such as **bold**, "1,500" or an unusual space must not decide whether an answer is right.
static string Simplify(string text) => Regex.Replace(
    Regex.Replace(text.ToLowerInvariant().Replace('\u2019', '\''), "[*_`,]", ""), @"[\s\u2010-\u2015-]+", " ");
static double Median(IEnumerable<double> values)
{
    var sorted = values.Order().ToArray();
    return sorted.Length == 0 ? 0 : sorted[sorted.Length / 2];
}
static T Load<T>(string file) => JsonSerializer.Deserialize<T>(
    File.ReadAllText(Path.Combine(AppContext.BaseDirectory, file)), JsonSerializerOptions.Web)!;

/// <param name="Expect">The answer must contain at least one alternative from every group.</param>
/// <param name="Source">The page that holds the answer, as "document#page", or null if no document does.</param>
internal sealed record EvalCase(
    string Id, string Kind, string Question, string[][]? Expect, string? Source, ChatTurn[]? History);
internal sealed record Outcome(
    string Id, string Kind, bool Passed, string[] Problems, string Answer, double FirstTextSeconds, double TotalSeconds);

internal sealed class Pages(string[] pages) : IPdfTextExtractor
{
    public Task<IReadOnlyList<PdfPageText>> ExtractAsync(string path, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PdfPageText>>(pages.Select((text, index) => new PdfPageText(index + 1, text)).ToArray());
}

internal sealed class Indexer(IRagService rag) : IRagIndexer
{
    public Task IndexAsync(IReadOnlyList<IndexChunk> chunks, CancellationToken cancellationToken) =>
        rag.IndexAsync(chunks, cancellationToken);
    public Task DeleteDocumentAsync(Guid documentId, string userId, CancellationToken cancellationToken) =>
        rag.DeleteDocumentAsync(documentId, userId, cancellationToken);
}

internal sealed class States : IDocumentProcessingStateStore
{
    public Task<bool> ExistsAsync(Guid documentId, CancellationToken cancellationToken) => Task.FromResult(true);
    public Task SetStatusAsync(Guid documentId, string status, string? errorMessage, CancellationToken cancellationToken) =>
        Task.CompletedTask;
}
