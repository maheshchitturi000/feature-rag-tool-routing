using IntelligentDocumentQA.Domain.Entities;
using IntelligentDocumentQA.Domain.Models;
using IntelligentDocumentQA.Services.Models;

namespace IntelligentDocumentQA.Services.Abstractions;

public interface IDocumentService
{
    Task<UploadResult> UploadAsync(string userId, string fileName, Stream content, long length, CancellationToken cancellationToken);
    Task<IReadOnlyList<Document>> ListAsync(string userId, CancellationToken cancellationToken);
    Task<Document?> GetAsync(Guid documentId, string userId, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(Guid documentId, string userId, CancellationToken cancellationToken);
}

public interface IChatService
{
    Task<AnswerResult> AskAsync(AskCommand command, CancellationToken cancellationToken);
    Task<IReadOnlyList<ConversationSummary>> ListConversationsAsync(string userId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ChatMessage>> GetMessagesAsync(Guid conversationId, string userId, CancellationToken cancellationToken);
}

public interface IRagClient
{
    Task<AnswerResult> AskAsync(RagAskCommand request, CancellationToken cancellationToken);
    Task DeleteDocumentAsync(Guid documentId, string userId, CancellationToken cancellationToken);
}

public interface IPdfTextExtractor
{
    Task<IReadOnlyList<PdfPageText>> ExtractAsync(string path, CancellationToken cancellationToken);
}

public interface IRagIndexer
{
    Task IndexAsync(IReadOnlyList<IndexChunk> chunks, CancellationToken cancellationToken);
}

public interface IDocumentIngestionProcessor
{
    Task ProcessAsync(IngestionJob job, CancellationToken cancellationToken);
}

public interface IEmbeddingGenerator
{
    Task<float[]> EmbedAsync(string text, CancellationToken cancellationToken);
}

public interface IVectorStore
{
    Task EnsureCollectionAsync(CancellationToken cancellationToken);
    Task UpsertAsync(IReadOnlyList<IndexChunk> chunks, IReadOnlyList<float[]> vectors, CancellationToken cancellationToken);
    Task<IReadOnlyList<RetrievedChunk>> SearchAsync(string userId, float[] vector, int limit, float minScore, CancellationToken cancellationToken);
    Task DeleteDocumentAsync(Guid documentId, string userId, CancellationToken cancellationToken);
}

public interface IAnswerGenerator
{
    Task<string> GenerateAsync(string prompt, CancellationToken cancellationToken);
}
