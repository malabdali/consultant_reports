namespace ReportsPortal.Core.Entities;

public class FileVersion
{
    public int Id { get; set; }
    public int TitleId { get; set; }
    public Title? Title { get; set; }

    /// <summary>Random name on disk, never derived from user input.</summary>
    public string StoredFileName { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public int VersionNumber { get; set; }
    public bool IsCurrent { get; set; }
    public string UploadedById { get; set; } = string.Empty;
    public ApplicationUser? UploadedBy { get; set; }
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
}
