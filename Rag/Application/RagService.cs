using System.Text.RegularExpressions;
using BuildingBlocks.Contracts;
using Microsoft.Extensions.Configuration;
using Rag.Domain;

namespace Rag.Application;

public interface IRagService
{
    Task EnsureCollectionAsync(CancellationToken cancellationToken);
    Task IndexAsync(IReadOnlyList<IndexChunk> chunks, CancellationToken cancellationToken);
    Task<AnswerResult> AskAsync(RagAskCommand request, CancellationToken cancellationToken);
    Task DeleteDocumentAsync(Guid documentId, string userId, CancellationToken cancellationToken);
}

public sealed class RagService(
    IEmbeddingGenerator embeddings,
    IVectorStore vectors,
    IAnswerGenerator answers,
    IConfiguration configuration) : IRagService
{
    public Task EnsureCollectionAsync(CancellationToken cancellationToken) =>
        vectors.EnsureCollectionAsync(cancellationToken);

    public async Task IndexAsync(IReadOnlyList<IndexChunk> chunks, CancellationToken cancellationToken)
    {
        var values = new List<float[]>(chunks.Count);
        foreach (var chunk in chunks)
            values.Add(await embeddings.EmbedAsync(chunk.Text, cancellationToken));

        var size = configuration.GetValue("Qdrant:VectorSize", 768);
        if (values.Any(value => value.Length != size))
            throw new InvalidOperationException($"Embedding size does not match configured Qdrant size {size}.");

        await vectors.UpsertAsync(chunks, values, cancellationToken);
    }

    public async Task<AnswerResult> AskAsync(RagAskCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Question))
            throw new ArgumentException("Question is required.");

        var question = request.Question.Trim();

        var route = await answers.GenerateAsync($"[[ROUTE]]\nQUESTION: {question}", cancellationToken);
        if (!route.Trim().StartsWith("DOCUMENT", StringComparison.OrdinalIgnoreCase))
        {
            var directAnswer = await answers.GenerateAsync($"[[GENERAL]]\nQUESTION: {question}", cancellationToken);
            if (ContainsInternalReasoning(directAnswer))
                directAnswer = await answers.GenerateAsync($"[[GENERAL_FINAL]]\nQUESTION: {question}\nReturn only the final answer, with no explanation of your process.", cancellationToken);
            if (ContainsInternalReasoning(directAnswer))
                directAnswer = ExtractProposedAnswer(directAnswer) ?? "I could not produce a clean answer. Please try again.";
            return new AnswerResult(directAnswer.Trim(), Array.Empty<SourceReference>(), request.ConversationId);
        }

        var query = await embeddings.EmbedAsync(question, cancellationToken);
        var expected = configuration.GetValue("Qdrant:VectorSize", 768);
        if (query.Length != expected)
            throw new InvalidOperationException($"Query embedding size does not match configured Qdrant size {expected}.");

        var results = await vectors.SearchAsync(
            request.UserId,
            query,
            Math.Clamp(request.TopK ?? 5, 1, 20),
            configuration.GetValue<float>("Retrieval:MinScore", .35f),
            cancellationToken);
        var sources = results.Select(result =>
            new SourceReference(result.DocumentName, result.PageNumber, result.Text)).ToArray();
        if (results.Count == 0)
            return new AnswerResult("I could not find enough information in your uploaded documents to answer that question.", sources, request.ConversationId);

        var context = string.Join(Environment.NewLine, results.Select(result =>
            $"[{result.DocumentName}, page {result.PageNumber}] {result.Text}"));
        var prompt = $"[[DOCUMENTS]]\nAnswer using only the source excerpts. If they do not support an answer, say the documents do not contain enough information. Cite source names and page numbers.\n\nSOURCES:\n{context}\nQUESTION: {question}";
        var answer = await answers.GenerateAsync(prompt, cancellationToken);
        if (ContainsInternalReasoning(answer))
            answer = RecoverUserFacingAnswer(answer, results);

        return new AnswerResult(answer, sources, request.ConversationId);
    }

    public Task DeleteDocumentAsync(Guid documentId, string userId, CancellationToken cancellationToken) =>
        vectors.DeleteDocumentAsync(documentId, userId, cancellationToken);

    private static string? ExtractProposedAnswer(string answer)
    {
        var match = Regex.Match(answer, @"(?is)(?:something like|respond with|say|go with)\s*[""“]([^""”\r\n]{1,180})[""”]");
        return match.Success ? match.Groups[1].Value.Trim() : null;
    }
    private static bool ContainsInternalReasoning(string answer) =>
        answer.Length > 500 || Regex.IsMatch(answer,
            @"(?i)\b(the user|we are given|looking at|the question asks|I need to|I should|we must|my analysis|chain of thought|step by step|the user asked|the user said|instructions say|the instructions|let me think|i will go with|i should just)\b");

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








