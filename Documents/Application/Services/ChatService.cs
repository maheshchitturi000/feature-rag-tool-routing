using System.Runtime.CompilerServices;
using BuildingBlocks.Contracts;
using Documents.Domain;
using Documents.Domain.Entities;
using Documents.Domain.Models;

namespace Documents.Application;

public sealed class ChatService(IRagClient rag, IConversationRepository conversations) : IChatService
{
    private const int HistoryTurns = 4;
    private const int HistoryAnswerLength = 1000;
    private const int MaxSearchLength = 100;

    public async IAsyncEnumerable<AnswerEvent> AskAsync(
        AskCommand command, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.Question))
            throw new ArgumentException("Question is required.");

        var conversationId = command.ConversationId ?? Guid.NewGuid();
        IReadOnlyList<ChatMessage> earlier = command.ConversationId is { } existingId
            ? await conversations.GetMessagesAsync(existingId, command.UserId, cancellationToken)
            : [];
        var history = earlier.TakeLast(HistoryTurns).Select(message => new ChatTurn(
            message.Question,
            message.Answer.Length > HistoryAnswerLength ? message.Answer[..HistoryAnswerLength] : message.Answer)).ToArray();
        var ask = new RagAskCommand(command.UserId, command.Question.Trim(), conversationId, command.TopK, history);
        await foreach (var item in rag.AskAsync(ask, cancellationToken))
        {
            if (item is not { Type: AnswerEvent.DoneType, Result: { } answer })
            {
                yield return item;
                continue;
            }

            // The answer is complete, so keep it even if the user has just closed the page.
            var savedId = await conversations.SaveAnswerAsync(
                command.UserId, ask.Question, answer with { ConversationId = conversationId }, CancellationToken.None);
            yield return AnswerEvent.Done(answer with { ConversationId = savedId });
        }
    }

    public Task<IReadOnlyList<ConversationSummary>> ListConversationsAsync(
        string userId, CancellationToken cancellationToken) =>
        conversations.ListForUserAsync(userId, cancellationToken);

    public async Task<IReadOnlyList<ConversationSearchResult>> SearchAsync(
        string userId, string? query, CancellationToken cancellationToken)
    {
        var text = query?.Trim() ?? string.Empty;
        if (text.Length > MaxSearchLength)
            throw new ArgumentException($"Search for at most {MaxSearchLength} characters.");
        return text.Length == 0 ? [] : await conversations.SearchAsync(userId, text, cancellationToken);
    }

    public Task<IReadOnlyList<ChatMessage>> GetMessagesAsync(
        Guid conversationId, string userId, CancellationToken cancellationToken) =>
        conversations.GetMessagesAsync(conversationId, userId, cancellationToken);
}
