using IntelligentDocumentQA.Domain.Abstractions;
namespace IntelligentDocumentQA.Infrastructure.Storage;
public sealed class LocalDocumentStorage(string root) : IDocumentStorage
{
    public async Task<string> SaveAsync(Guid id,string fileName,Stream content,CancellationToken ct)
    {
        Directory.CreateDirectory(root);var path=Path.GetFullPath(Path.Combine(root,$"{id}{Path.GetExtension(fileName)}"));await using var output=File.Create(path);await content.CopyToAsync(output,ct);return path;
    }
    public Task DeleteAsync(string path,CancellationToken ct)
    {
        if(File.Exists(path))File.Delete(path);return Task.CompletedTask;
    }
}
