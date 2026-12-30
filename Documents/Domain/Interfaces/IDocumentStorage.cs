namespace Documents.Domain;

public interface IDocumentStorage
{
    Task<string> SaveAsync(Guid documentId, string fileName, Stream content, CancellationToken cancellationToken);
    Task DeleteAsync(string path, CancellationToken cancellationToken);
}
