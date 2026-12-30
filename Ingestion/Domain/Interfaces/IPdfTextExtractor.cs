namespace Ingestion.Domain;

public interface IPdfTextExtractor
{
    Task<IReadOnlyList<PdfPageText>> ExtractAsync(string path, CancellationToken cancellationToken);
}
