using IntelligentDocumentQA.Domain.Models;

namespace IntelligentDocumentQA.Services.Models;

public sealed record UploadResult(Guid DocumentId, string Status);
public sealed record AskCommand(string UserId, string Question, Guid? ConversationId = null, int? TopK = null);
public sealed record IndexChunk(Guid ChunkId, Guid DocumentId, string UserId, string DocumentName, int PageNumber, int ChunkIndex, string Text);
public sealed record RagAskCommand(string UserId, string Question, Guid? ConversationId, int? TopK);
