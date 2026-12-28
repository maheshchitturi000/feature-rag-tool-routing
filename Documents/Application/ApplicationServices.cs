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
        await storage.DeleteAsync(document.FilePath, cancellationToken);
        return await documents.DeleteForUserAsync(documentId, userId, cancellationToken);
    }
}

public sealed class ChatService(IRagClient rag, IConversationRepository conversations) : IChatService
{
    public async Task<AnswerResult> AskAsync(AskCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.Question))
            throw new ArgumentException("Question is required.");

        var conversationId = command.ConversationId ?? Guid.NewGuid();
        var answer = await rag.AskAsync(
            new RagAskCommand(command.UserId, command.Question.Trim(), conversationId, command.TopK),
            cancellationToken);
        var savedId = await conversations.SaveAnswerAsync(
            command.UserId,
            command.Question.Trim(),
            answer with { ConversationId = conversationId },
            cancellationToken);
        return answer with { ConversationId = savedId };
    }

    public Task<IReadOnlyList<ConversationSummary>> ListConversationsAsync(
        string userId, CancellationToken cancellationToken) =>
        conversations.ListForUserAsync(userId, cancellationToken);

    public Task<IReadOnlyList<ChatMessage>> GetMessagesAsync(
        Guid conversationId, string userId, CancellationToken cancellationToken) =>
        conversations.GetMessagesAsync(conversationId, userId, cancellationToken);
}
