namespace Documents.Domain.Models;

public sealed record DocumentUpload(Guid DocumentId, string UserId, string DocumentName, string FilePath, string FileType);
