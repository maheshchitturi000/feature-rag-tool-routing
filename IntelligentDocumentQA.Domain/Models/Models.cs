namespace IntelligentDocumentQA.Domain.Models;

public sealed record DocumentUpload(Guid DocumentId, string UserId, string DocumentName, string FilePath, string FileType);
public sealed record ConversationSummary(Guid ConversationId, string ConversationTitle, DateTime CreatedDate);
public sealed record SourceReference(string DocumentName, int? PageNumber, string Excerpt);
public sealed record AnswerResult(string Answer, IReadOnlyList<SourceReference> Sources, Guid? ConversationId);
public sealed record RetrievedChunk(Guid ChunkId, Guid DocumentId, string UserId, string DocumentName, int PageNumber, int ChunkIndex, string Text, float Score);
public sealed record PdfPageText(int PageNumber, string Text);
