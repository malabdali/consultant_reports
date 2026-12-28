namespace ReportsPortal.Core.Interfaces;

public interface IFileStorage
{
    /// <summary>Saves the stream under a new random name and returns that name.</summary>
    Task<string> SaveAsync(Stream content, string extension, CancellationToken ct = default);

    /// <summary>Opens a stored file for reading, or returns null if missing.</summary>
    Stream? Open(string storedFileName);

    void Delete(string storedFileName);
}
