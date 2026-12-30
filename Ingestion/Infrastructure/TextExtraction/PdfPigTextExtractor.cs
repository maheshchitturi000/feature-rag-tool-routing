using Ingestion.Domain;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace Ingestion.Infrastructure;

public sealed class PdfPigTextExtractor : IPdfTextExtractor
{
    public Task<IReadOnlyList<PdfPageText>> ExtractAsync(string path, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var pdf = PdfDocument.Open(path);
        IReadOnlyList<PdfPageText> pages = pdf.GetPages()
            .Select(page => new PdfPageText(page.Number, ContentOrderTextExtractor.GetText(page)))
            .ToArray();
        return Task.FromResult(pages);
    }
}
