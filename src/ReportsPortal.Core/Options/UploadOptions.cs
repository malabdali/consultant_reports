namespace ReportsPortal.Core.Options;

public class UploadOptions
{
    public const string SectionName = "Upload";

    /// <summary>Maximum upload size in megabytes. Default 50.</summary>
    public int MaxFileSizeMb { get; set; } = 50;

    /// <summary>Directory outside wwwroot where uploads are stored.</summary>
    public string StoragePath { get; set; } = "storage/uploads";

    public long MaxFileSizeBytes => (long)MaxFileSizeMb * 1024 * 1024;
}
