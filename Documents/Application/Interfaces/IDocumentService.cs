using Documents.Domain.Entities;
using Documents.Domain.Models;

namespace Documents.Application;

public interface IDocumentService
{
    Task<UploadResult> UploadAsync(string userId, string fileName, Stream content, long length, CancellationToken cancellationToken);
    Task<IReadOnlyList<Document>> ListAsync(string userId, CancellationToken cancellationToken);
    Task<Document?> GetAsync(Guid documentId, string userId, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(Guid documentId, string userId, CancellationToken cancellationToken);
}
