using IntelligentDocumentQA.Domain.Entities;
using IntelligentDocumentQA.Domain.Abstractions;
using IntelligentDocumentQA.Services.Abstractions;
using IntelligentDocumentQA.Services.Models;
using IntelligentDocumentQA.Domain.Models;
using Microsoft.Extensions.Configuration;

namespace IntelligentDocumentQA.Services.Application;

public sealed class DocumentService(IDocumentRepository documents, IDocumentStorage storage, IRagClient rag, IConfiguration config) : IDocumentService
{
    public async Task<UploadResult> UploadAsync(string userId, string fileName, Stream content, long length, CancellationToken ct)
    {
        if (!Path.GetExtension(fileName).Equals(".pdf", StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("Upload a PDF.");
        var max = config.GetValue<long>("Upload:MaxBytes", 20 * 1024 * 1024);
        if (length <= 0 || length > max) throw new ArgumentException("PDF is empty or exceeds the 20 MB upload limit.");
        using var buffer = new MemoryStream(); await content.CopyToAsync(buffer, ct);
        var bytes = buffer.ToArray();
        if (bytes.Length < 5 || System.Text.Encoding.ASCII.GetString(bytes, 0, 5) != "%PDF-") throw new ArgumentException("The uploaded file does not have a valid PDF header.");
        var id = Guid.NewGuid(); buffer.Position = 0;
        var path = await storage.SaveAsync(id, Path.GetFileName(fileName), buffer, ct);
        try { await documents.AddQueuedAsync(new DocumentUpload(id, userId, Path.GetFileName(fileName), path, "application/pdf"), ct); }
        catch { await storage.DeleteAsync(path, ct); throw; }
        return new UploadResult(id, "Queued");
    }
    public Task<IReadOnlyList<Document>> ListAsync(string userId, CancellationToken ct) => documents.ListForUserAsync(userId, ct);
    public Task<Document?> GetAsync(Guid documentId, string userId, CancellationToken ct) => documents.FindForUserAsync(documentId, userId, ct);
    public async Task<bool> DeleteAsync(Guid id, string userId, CancellationToken ct)
    {
        var document = await documents.FindForUserAsync(id, userId, ct);
        if (document is null) return false;
        await rag.DeleteDocumentAsync(id, userId, ct);
        await storage.DeleteAsync(document.FilePath, ct);
        return await documents.DeleteForUserAsync(id, userId, ct);
    }
}

public sealed class ChatService(IRagClient rag, IConversationRepository conversations) : IChatService
{
    public async Task<AnswerResult> AskAsync(AskCommand command, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(command.Question)) throw new ArgumentException("Question is required.");
        var conversationId = command.ConversationId ?? Guid.NewGuid();
        var answer = await rag.AskAsync(new RagAskCommand(command.UserId, command.Question.Trim(), conversationId, command.TopK), ct);
        var savedConversationId = await conversations.SaveAnswerAsync(command.UserId, command.Question.Trim(), answer with { ConversationId = conversationId }, ct);
        return answer with { ConversationId = savedConversationId };
    }
    public Task<IReadOnlyList<ConversationSummary>> ListConversationsAsync(string userId, CancellationToken ct) => conversations.ListForUserAsync(userId, ct);
    public Task<IReadOnlyList<ChatMessage>> GetMessagesAsync(Guid id, string userId, CancellationToken ct) => conversations.GetMessagesAsync(id, userId, ct);
}


