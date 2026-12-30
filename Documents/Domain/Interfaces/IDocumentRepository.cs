using Documents.Domain.Entities;
using Documents.Domain.Models;

namespace Documents.Domain;

public interface IDocumentRepository
{
    Task AddQueuedAsync(DocumentUpload upload, CancellationToken cancellationToken);
    Task<IReadOnlyList<Document>> ListForUserAsync(string userId, CancellationToken cancellationToken);
    Task<Document?> FindForUserAsync(Guid documentId, string userId, CancellationToken cancellationToken);
    Task<bool> DeleteForUserAsync(Guid documentId, string userId, CancellationToken cancellationToken);
}
