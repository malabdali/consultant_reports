using Microsoft.Extensions.Options;
using ReportsPortal.Core.Interfaces;
using ReportsPortal.Core.Options;

namespace ReportsPortal.Infrastructure.Services;

public class LocalFileStorage : IFileStorage
{
    private readonly string _root;

    public LocalFileStorage(IOptions<UploadOptions> options)
    {
        _root = Path.GetFullPath(options.Value.StoragePath);
        Directory.CreateDirectory(_root);
    }

    public async Task<string> SaveAsync(Stream content, string extension, CancellationToken ct = default)
    {
        var name = $"{Guid.NewGuid():N}{extension}";
        var path = GetSafePath(name);
        await using var fs = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await content.CopyToAsync(fs, ct);
        return name;
    }

    public Stream? Open(string storedFileName)
    {
        var path = GetSafePath(storedFileName);
        return File.Exists(path)
            ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read)
            : null;
    }

    public void Delete(string storedFileName)
    {
        var path = GetSafePath(storedFileName);
        if (File.Exists(path)) File.Delete(path);
    }

    private string GetSafePath(string storedFileName)
    {
        var full = Path.GetFullPath(Path.Combine(_root, storedFileName));
        if (!full.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            throw new InvalidOperationException("Invalid stored file name.");
        return full;
    }
}
