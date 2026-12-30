using System.Text;
using Documents.Domain;
using Documents.Domain.Entities;
using Documents.Domain.Models;
using Microsoft.Extensions.Configuration;

namespace Documents.Application;

public sealed class DocumentService(
    IDocumentRepository documents,
    IDocumentStorage storage,
    IRagClient rag,
    IConfiguration configuration) : IDocumentService
{
    public async Task<UploadResult> UploadAsync(
        string userId, string fileName, Stream content, long length, CancellationToken cancellationToken)
    {
        if (!Path.GetExtension(fileName).Equals(".pdf", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Upload a PDF.");

        var maxBytes = configuration.GetValue<long>("Upload:MaxBytes", 20 * 1024 * 1024);
        if (length <= 0 || length > maxBytes)
            throw new ArgumentException("PDF is empty or exceeds the 20 MB upload limit.");

        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);
        var bytes = buffer.ToArray();
        if (bytes.Length < 5 || Encoding.ASCII.GetString(bytes, 0, 5) != "%PDF-")
            throw new ArgumentException("The uploaded file does not have a valid PDF header.");

        var documentId = Guid.NewGuid();
        buffer.Position = 0;
        var path = await storage.SaveAsync(documentId, Path.GetFileName(fileName), buffer, cancellationToken);
        try
        {
            await documents.AddQueuedAsync(
                new DocumentUpload(documentId, userId, Path.GetFileName(fileName), path, "application/pdf"),
                cancellationToken);
        }
        catch
        {
            await storage.DeleteAsync(path, cancellationToken);
            throw;
        }

        return new UploadResult(documentId, "Queued");
    }

    public Task<IReadOnlyList<Document>> ListAsync(string userId, CancellationToken cancellationToken) =>
        documents.ListForUserAsync(userId, cancellationToken);

    public Task<Document?> GetAsync(Guid documentId, string userId, CancellationToken cancellationToken) =>
        documents.FindForUserAsync(documentId, userId, cancellationToken);

    public async Task<bool> DeleteAsync(Guid documentId, string userId, CancellationToken cancellationToken)
    {
        var document = await documents.FindForUserAsync(documentId, userId, cancellationToken);
        if (document is null)
            return false;

        await rag.DeleteDocumentAsync(documentId, userId, cancellationToken);

        // From here on finish the job even if the client disconnects, so nothing is left half deleted.
        var deleted = await documents.DeleteForUserAsync(documentId, userId, CancellationToken.None);
        // Ingestion may have written vectors between the first delete and the row disappearing. Later writes
        // are removed by the ingestion worker, which checks that the row still exists.
        if (document.ProcessingStatus != "Ready")
            await rag.DeleteDocumentAsync(documentId, userId, CancellationToken.None);
        await storage.DeleteAsync(document.FilePath, CancellationToken.None);
        return deleted;
    }
}
