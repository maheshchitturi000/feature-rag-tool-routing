using BuildingBlocks.Contracts;
using Microsoft.Extensions.Configuration;
using Rag.Application;
using Rag.Domain;

namespace Backend.Tests;

public sealed class RagServiceTests
{
    private readonly Embeddings embeddings = new();
    private readonly Vectors vectors = new();
    private readonly Answers answers = new();

    private Task<AnswerResult> AskAsync(params ChatTurn[] history) =>
        new RagService(embeddings, vectors, answers, new ConfigurationBuilder().Build())
            .AskAsync(new RagAskCommand("user-1", "What about it?", History: history), CancellationToken.None);

    [Fact]
    public async Task Long_document_answers_are_returned_unchanged()
    {
        var answer = "Step by step, the user must register. " + new string('x', 900);
        answers.Replies.Enqueue(answer);
        var result = await AskAsync();
        Assert.Equal(answer, result.Answer);
        Assert.Single(result.Sources);
        Assert.Equal("user-1", vectors.UserId);
    }

    [Fact]
    public async Task Falls_back_to_a_general_answer_without_sources_when_excerpts_do_not_help()
    {
        answers.Replies.Enqueue(RagService.NotInDocuments);
        answers.Replies.Enqueue("general");
        var result = await AskAsync();
        Assert.Equal("general", result.Answer);
        Assert.Empty(result.Sources);
    }

    [Fact]
    public async Task Skips_the_document_prompt_when_nothing_relevant_is_found()
    {
        vectors.Empty = true;
        answers.Replies.Enqueue("general");
        var result = await AskAsync();
        Assert.Equal("general", result.Answer);
        Assert.Empty(answers.Replies);
    }

    [Fact]
    public async Task Follow_ups_search_with_the_previous_question_and_do_not_repeat_sources()
    {
        answers.Replies.Enqueue("answer");
        var result = await AskAsync(new ChatTurn("What is the travel policy?", "..."));
        Assert.Equal(["What about it?", "What is the travel policy? What about it?"], embeddings.Queries);
        Assert.Single(result.Sources);
        Assert.Single(answers.History);
    }

    private sealed class Embeddings : IEmbeddingGenerator
    {
        public IReadOnlyList<string> Queries { get; private set; } = [];
        public Task<IReadOnlyList<float[]>> EmbedDocumentsAsync(IReadOnlyList<string> texts, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
        public Task<IReadOnlyList<float[]>> EmbedQueriesAsync(IReadOnlyList<string> texts, CancellationToken cancellationToken)
        {
            Queries = texts;
            return Task.FromResult<IReadOnlyList<float[]>>(texts.Select(_ => new float[768]).ToArray());
        }
    }

    private sealed class Vectors : IVectorStore
    {
        private static readonly RetrievedChunk Chunk = new(Guid.NewGuid(), Guid.NewGuid(), "user-1", "a.pdf", 1, 0, "text", .8f);
        public bool Empty { get; set; }
        public string? UserId { get; private set; }
        public Task EnsureCollectionAsync(CancellationToken cancellationToken) => Task.CompletedTask;
        public Task UpsertAsync(IReadOnlyList<IndexChunk> chunks, IReadOnlyList<float[]> values, CancellationToken cancellationToken) =>
            Task.CompletedTask;
        public Task<IReadOnlyList<RetrievedChunk>> SearchAsync(
            string userId, float[] vector, int limit, float minScore, CancellationToken cancellationToken)
        {
            UserId = userId;
            return Task.FromResult<IReadOnlyList<RetrievedChunk>>(Empty ? [] : [Chunk]);
        }
        public Task DeleteDocumentAsync(Guid documentId, string userId, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class Answers : IAnswerGenerator
    {
        public Queue<string> Replies { get; } = new();
        public IReadOnlyList<ChatTurn> History { get; private set; } = [];
        public Task<string> GenerateAsync(
            string instructions, IReadOnlyList<ChatTurn> history, string prompt, CancellationToken cancellationToken)
        {
            History = history;
            return Task.FromResult(Replies.Dequeue());
        }
    }
}
