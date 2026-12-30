using Documents.Domain;

namespace Documents.Infrastructure;

public sealed class LocalDocumentStorage(string root) : IDocumentStorage
{
    public async Task<string> SaveAsync(Guid documentId, string fileName, Stream content, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(root);
        var path = Path.GetFullPath(Path.Combine(root, $"{documentId}{Path.GetExtension(fileName)}"));
        await using var output = File.Create(path);
        await content.CopyToAsync(output, cancellationToken);
        return path;
    }

    public Task DeleteAsync(string path, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (File.Exists(path))
            File.Delete(path);
        return Task.CompletedTask;
    }
}
