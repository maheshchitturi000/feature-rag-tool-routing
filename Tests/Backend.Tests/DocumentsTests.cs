using System.Runtime.CompilerServices;
using BuildingBlocks.Contracts;
using Documents.Application;
using Documents.Domain;
using Documents.Domain.Entities;
using Documents.Domain.Models;
using Microsoft.Extensions.Configuration;

namespace Backend.Tests;

public sealed class DocumentsTests
{
    private readonly List<string> calls = [];

    [Theory]
    [InlineData("Processing", "vectors,row,vectors,file")]
    [InlineData("Ready", "vectors,row,file")]
    public async Task Delete_clears_vectors_again_when_ingestion_may_be_running(string status, string expected)
    {
        var store = new Store(calls, status);
        var service = new DocumentService(store, store, new Rag(calls), new ConfigurationBuilder().Build());
        Assert.True(await service.DeleteAsync(Guid.NewGuid(), "owner", CancellationToken.None));
        Assert.Equal(expected, string.Join(',', calls));
    }

    [Fact]
    public async Task Another_user_cannot_delete_a_document()
    {
        var store = new Store(calls, "Ready");
        var service = new DocumentService(store, store, new Rag(calls), new ConfigurationBuilder().Build());
        Assert.False(await service.DeleteAsync(Guid.NewGuid(), "intruder", CancellationToken.None));
        Assert.Empty(calls);
    }

    [Fact]
    public async Task Only_the_users_own_recent_messages_are_sent_as_history()
    {
        var rag = new Rag(calls);
        var chat = new ChatService(rag, new Conversations());
        var conversation = Guid.NewGuid();

        var events = new List<AnswerEvent>();
        await foreach (var item in chat.AskAsync(new AskCommand("owner", "next", conversation), CancellationToken.None))
            events.Add(item);
        Assert.Equal([AnswerEvent.DeltaType, AnswerEvent.DoneType], events.Select(item => item.Type));
        Assert.Equal(conversation, events[^1].Result!.ConversationId);
        Assert.Equal(["q3", "q4", "q5", "q6"], rag.Asked!.History!.Select(turn => turn.Question));

        await foreach (var _ in chat.AskAsync(new AskCommand("intruder", "next", conversation), CancellationToken.None)) { }
        Assert.Empty(rag.Asked!.History!);
    }

    [Fact]
    public async Task Search_trims_the_text_and_skips_empty_searches()
    {
        var conversations = new Conversations();
        var chat = new ChatService(new Rag(calls), conversations);
        Assert.Empty(await chat.SearchAsync("owner", "  ", CancellationToken.None));
        Assert.Null(conversations.Searched);
        await chat.SearchAsync("owner", " azure ", CancellationToken.None);
        Assert.Equal(("owner", "azure"), conversations.Searched);
        await Assert.ThrowsAsync<ArgumentException>(() =>
            chat.SearchAsync("owner", new string('x', 101), CancellationToken.None));
    }

    private sealed class Rag(List<string> calls) : IRagClient
    {
        public RagAskCommand? Asked { get; private set; }
        public async IAsyncEnumerable<AnswerEvent> AskAsync(
            RagAskCommand request, [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            Asked = request;
            await Task.Yield();
            yield return AnswerEvent.Delta("answer");
            yield return AnswerEvent.Done(new AnswerResult("answer", [], request.ConversationId));
        }
        public Task DeleteDocumentAsync(Guid documentId, string userId, CancellationToken cancellationToken)
        {
            calls.Add("vectors");
            return Task.CompletedTask;
        }
    }

    private sealed class Store(List<string> calls, string status) : IDocumentRepository, IDocumentStorage
    {
        public Task<Document?> FindForUserAsync(Guid documentId, string userId, CancellationToken cancellationToken) =>
            Task.FromResult(userId == "owner"
                ? new Document(documentId, userId, "a.pdf", "a.pdf", "application/pdf", status, null, DateTime.UtcNow)
                : null);
        public Task<bool> DeleteForUserAsync(Guid documentId, string userId, CancellationToken cancellationToken)
        {
            calls.Add("row");
            return Task.FromResult(true);
        }
        public Task DeleteAsync(string path, CancellationToken cancellationToken)
        {
            calls.Add("file");
            return Task.CompletedTask;
        }
        public Task AddQueuedAsync(DocumentUpload upload, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<IReadOnlyList<Document>> ListForUserAsync(string userId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
        public Task<string> SaveAsync(Guid documentId, string fileName, Stream content, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class Conversations : IConversationRepository
    {
        public (string UserId, string Query)? Searched { get; private set; }
        public Task<IReadOnlyList<ConversationSearchResult>> SearchAsync(string userId, string query, CancellationToken cancellationToken)
        {
            Searched = (userId, query);
            return Task.FromResult<IReadOnlyList<ConversationSearchResult>>([]);
        }
        public Task<Guid> SaveAnswerAsync(string userId, string question, AnswerResult answer, CancellationToken cancellationToken) =>
            Task.FromResult(answer.ConversationId!.Value);
        public Task<IReadOnlyList<ConversationSummary>> ListForUserAsync(string userId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
        public Task<IReadOnlyList<ChatMessage>> GetMessagesAsync(Guid conversationId, string userId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ChatMessage>>(userId != "owner" ? [] : Enumerable.Range(1, 6)
                .Select(n => new ChatMessage(Guid.NewGuid(), conversationId, $"q{n}", $"a{n}", null, DateTime.UtcNow)).ToArray());
    }
}
