namespace Documents.Domain.Entities;

public sealed record Document(Guid DocumentId, string UserId, string DocumentName, string FilePath, string FileType, string ProcessingStatus, string? ErrorMessage, DateTime UploadedDate);
