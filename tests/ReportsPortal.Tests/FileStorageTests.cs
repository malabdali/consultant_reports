using System.Text;
using ReportsPortal.Core.Options;
using ReportsPortal.Infrastructure.Services;
using Xunit;

namespace ReportsPortal.Tests;

public class FileStorageTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "rp-tests-" + Guid.NewGuid().ToString("N"));
    private readonly LocalFileStorage _storage;

    public FileStorageTests()
    {
        _storage = new LocalFileStorage(Microsoft.Extensions.Options.Options.Create(
            new UploadOptions { StoragePath = _dir }));
    }

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true);
    }

    [Fact]
    public async Task Save_uses_random_name_and_content_round_trips()
    {
        using var content = new MemoryStream(Encoding.UTF8.GetBytes("<html>report</html>"));
        var stored = await _storage.SaveAsync(content, ".html");

        Assert.DoesNotContain("report", stored);
        Assert.EndsWith(".html", stored);

        await using var read = _storage.Open(stored);
        Assert.NotNull(read);
        using var reader = new StreamReader(read!);
        Assert.Equal("<html>report</html>", await reader.ReadToEndAsync());
    }

    [Fact]
    public async Task Files_persist_across_storage_instances()
    {
        using var content = new MemoryStream(Encoding.UTF8.GetBytes("persisted"));
        var stored = await _storage.SaveAsync(content, ".pdf");

        // A new instance simulates an application restart.
        var restarted = new LocalFileStorage(Microsoft.Extensions.Options.Options.Create(
            new UploadOptions { StoragePath = _dir }));
        await using var read = restarted.Open(stored);
        Assert.NotNull(read);
    }

    [Theory]
    [InlineData("../secrets.txt")]
    [InlineData("..%2F..%2Fetc%2Fpasswd")]
    [InlineData("/etc/passwd")]
    public void Open_rejects_path_traversal(string name)
    {
        if (name.Contains('/') || name.Contains('\\'))
        {
            Assert.ThrowsAny<Exception>(() => _storage.Open(name));
        }
        else
        {
            Assert.Null(_storage.Open(name)); // treated as a plain missing file name
        }
    }

    [Fact]
    public async Task Delete_removes_the_file()
    {
        using var content = new MemoryStream(Encoding.UTF8.GetBytes("x"));
        var stored = await _storage.SaveAsync(content, ".html");
        _storage.Delete(stored);
        Assert.Null(_storage.Open(stored));
    }
}
