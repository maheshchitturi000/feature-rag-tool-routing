namespace Documents.Domain.Models;

public sealed record DocumentUpload(Guid DocumentId, string UserId, string DocumentName, string FilePath, string FileType);
public sealed record ConversationSummary(Guid ConversationId, string ConversationTitle, DateTime CreatedDate);
public sealed record ConversationSearchResult(Guid ConversationId, string ConversationTitle, DateTime CreatedDate, string Snippet);
public sealed record UploadResult(Guid DocumentId, string Status);
public sealed record AskCommand(string UserId, string Question, Guid? ConversationId = null, int? TopK = null);
