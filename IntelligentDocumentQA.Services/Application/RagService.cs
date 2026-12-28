using System.Text.RegularExpressions;
using IntelligentDocumentQA.Domain.Models;
using IntelligentDocumentQA.Services.Abstractions;
using IntelligentDocumentQA.Services.Models;
using Microsoft.Extensions.Configuration;

namespace IntelligentDocumentQA.Services.Application;

public sealed class RagService(IEmbeddingGenerator embeddings, IVectorStore vectors, IAnswerGenerator answers, IConfiguration config) : IRagService
{
    public Task EnsureCollectionAsync(CancellationToken ct) => vectors.EnsureCollectionAsync(ct);

    public async Task IndexAsync(IReadOnlyList<IndexChunk> chunks, CancellationToken ct)
    {
        var values = new List<float[]>(chunks.Count);
        foreach (var chunk in chunks)
            values.Add(await embeddings.EmbedAsync(chunk.Text, ct));

        var size = config.GetValue("Qdrant:VectorSize", 768);
        if (values.Any(value => value.Length != size))
            throw new InvalidOperationException($"Embedding size does not match configured Qdrant size {size}.");

        await vectors.UpsertAsync(chunks, values, ct);
    }

    public async Task<AnswerResult> AskAsync(RagAskCommand request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Question))
            throw new ArgumentException("Question is required.");

        var question = request.Question.Trim();
        var route = await answers.GenerateAsync($"[[ROUTE]]\nQUESTION: {question}", ct);
        if (!route.Trim().StartsWith("DOCUMENT", StringComparison.OrdinalIgnoreCase))
        {
            var answer = await answers.GenerateAsync($"[[GENERAL]]\nQUESTION: {question}", ct);
            return new AnswerResult(answer.Trim(), Array.Empty<SourceReference>(), request.ConversationId);
        }

        var query = await embeddings.EmbedAsync(question, ct);
        var expected = config.GetValue("Qdrant:VectorSize", 768);
        if (query.Length != expected)
            throw new InvalidOperationException($"Embedding size does not match configured Qdrant size {expected}.");

        var results = await vectors.SearchAsync(
            request.UserId,
            query,
            Math.Clamp(request.TopK ?? 5, 1, 20),
            config.GetValue<float>("Retrieval:MinScore", .35f),
            ct);

        var sources = results.Select(result => new SourceReference(result.DocumentName, result.PageNumber, result.Text)).ToArray();
        if (results.Count == 0)
            return new AnswerResult("I could not find enough information in your uploaded documents to answer that question.", sources, request.ConversationId);

        var context = string.Join(Environment.NewLine, results.Select(result =>
            $"[{result.DocumentName}, page {result.PageNumber}] {result.Text}"));
        var prompt = $"[[DOCUMENTS]]\nAnswer using only the source excerpts. If they do not support an answer, say the documents do not contain enough information. Cite source names and page numbers.\n\nSOURCES:\n{context}\nQUESTION: {question}";
        var documentAnswer = await answers.GenerateAsync(prompt, ct);
        if (ContainsInternalReasoning(documentAnswer))
            documentAnswer = RecoverUserFacingAnswer(documentAnswer, results);

        return new AnswerResult(documentAnswer, sources, request.ConversationId);
    }

    public Task DeleteDocumentAsync(Guid id, string userId, CancellationToken ct) => vectors.DeleteDocumentAsync(id, userId, ct);

    private static bool ContainsInternalReasoning(string answer) =>
        answer.Length > 500 || Regex.IsMatch(answer,
            @"(?i)\b(the user|we are given|looking at|the question asks|I need to|I should|we must|my analysis|chain of thought|step by step)\b");

    private static string RecoverUserFacingAnswer(string answer, IReadOnlyList<RetrievedChunk> results)
    {
        var matches = Regex.Matches(answer,
            @"(?i)\b(?:therefore[, ]*)?(?:the )?answer is\s+([^.!?\r\n]{1,160})[.!?]");
        var citations = string.Join("; ", results.Take(3).Select(result =>
            $"{result.DocumentName}, page {result.PageNumber}"));

        if (matches.Count > 0)
        {
            var candidate = matches[matches.Count - 1].Groups[1].Value.Trim().Trim('"');
            if (candidate.Length > 0)
                return $"{candidate}. (Source: {citations})";
        }

        var source = results[0];
        return $"Relevant passage: \"{source.Text.Trim()}\" (Source: {source.DocumentName}, page {source.PageNumber}).";
    }
}

public interface IRagService
{
    Task EnsureCollectionAsync(CancellationToken cancellationToken);
    Task IndexAsync(IReadOnlyList<IndexChunk> chunks, CancellationToken cancellationToken);
    Task<AnswerResult> AskAsync(RagAskCommand request, CancellationToken cancellationToken);
    Task DeleteDocumentAsync(Guid documentId, string userId, CancellationToken cancellationToken);
}
