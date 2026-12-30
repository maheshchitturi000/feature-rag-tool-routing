using System.Runtime.CompilerServices;
using System.Text;
using BuildingBlocks.Contracts;
using Documents.Domain;
using Documents.Domain.Entities;
using Documents.Domain.Models;
using Microsoft.Extensions.Configuration;

namespace Documents.Application;

public sealed class DocumentService(
    IDocumentRepository documents,
    IDocumentStorage storage,
    IRagClient rag,
    IConfiguration configuration) : IDocumentService
{
    public async Task<UploadResult> UploadAsync(
        string userId, string fileName, Stream content, long length, CancellationToken cancellationToken)
    {
        if (!Path.GetExtension(fileName).Equals(".pdf", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Upload a PDF.");

        var maxBytes = configuration.GetValue<long>("Upload:MaxBytes", 20 * 1024 * 1024);
        if (length <= 0 || length > maxBytes)
            throw new ArgumentException("PDF is empty or exceeds the 20 MB upload limit.");

        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);
        var bytes = buffer.ToArray();
        if (bytes.Length < 5 || Encoding.ASCII.GetString(bytes, 0, 5) != "%PDF-")
            throw new ArgumentException("The uploaded file does not have a valid PDF header.");

        var documentId = Guid.NewGuid();
        buffer.Position = 0;
        var path = await storage.SaveAsync(documentId, Path.GetFileName(fileName), buffer, cancellationToken);
        try
        {
            await documents.AddQueuedAsync(
                new DocumentUpload(documentId, userId, Path.GetFileName(fileName), path, "application/pdf"),
                cancellationToken);
        }
        catch
        {
            await storage.DeleteAsync(path, cancellationToken);
            throw;
        }

        return new UploadResult(documentId, "Queued");
    }

    public Task<IReadOnlyList<Document>> ListAsync(string userId, CancellationToken cancellationToken) =>
        documents.ListForUserAsync(userId, cancellationToken);

    public Task<Document?> GetAsync(Guid documentId, string userId, CancellationToken cancellationToken) =>
        documents.FindForUserAsync(documentId, userId, cancellationToken);

    public async Task<bool> DeleteAsync(Guid documentId, string userId, CancellationToken cancellationToken)
    {
        var document = await documents.FindForUserAsync(documentId, userId, cancellationToken);
        if (document is null)
            return false;

        await rag.DeleteDocumentAsync(documentId, userId, cancellationToken);

        // From here on finish the job even if the client disconnects, so nothing is left half deleted.
        var deleted = await documents.DeleteForUserAsync(documentId, userId, CancellationToken.None);
        // Ingestion may have written vectors between the first delete and the row disappearing. Later writes
        // are removed by the ingestion worker, which checks that the row still exists.
        if (document.ProcessingStatus != "Ready")
            await rag.DeleteDocumentAsync(documentId, userId, CancellationToken.None);
        await storage.DeleteAsync(document.FilePath, CancellationToken.None);
        return deleted;
    }
}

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
