namespace ReportsPortal.Core.Interfaces;

public record FileValidationResult(bool IsValid, string? Error, string? Extension, string? ContentType);

public interface IFileValidator
{
    /// <summary>Validates extension (.html/.htm/.pdf), size limit and file content (magic bytes / sniffing).</summary>
    FileValidationResult Validate(string fileName, long sizeBytes, Stream content);
}
