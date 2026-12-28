using IntelligentDocumentQA.Domain.Models;
using IntelligentDocumentQA.Services.Abstractions;
using UglyToad.PdfPig;
namespace IntelligentDocumentQA.Infrastructure.Storage;
public sealed class PdfPigTextExtractor : IPdfTextExtractor
{
    public Task<IReadOnlyList<PdfPageText>> ExtractAsync(string path,CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();using var pdf=PdfDocument.Open(path);IReadOnlyList<PdfPageText> pages=pdf.GetPages().Select(p=>new PdfPageText(p.Number,p.Text)).ToArray();return Task.FromResult(pages);
    }
}
