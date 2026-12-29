namespace ReportsPortal.Core.Entities;

public enum TitleType
{
    Link = 0,
    File = 1
}

public enum TitleVisibility
{
    Private = 0,
    AllUsers = 1,
    SelectedUsers = 2,
    /// <summary>Visible to everyone, including visitors without an account.</summary>
    Public = 3
}

public class Title
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? CategoryId { get; set; }
    public Category? Category { get; set; }
    public TitleType Type { get; set; }
    public string? Url { get; set; }

    /// <summary>True when the server-side header check found the link blocks iframe embedding.</summary>
    public bool IframeBlocked { get; set; }
    public string? IframeCheckDetail { get; set; }

    /// <summary>Stored file name of the optional banner image shown on the home page card.</summary>
    public string? BannerFileName { get; set; }

    public TitleVisibility Visibility { get; set; } = TitleVisibility.Private;
    public string OwnerId { get; set; } = string.Empty;
    public ApplicationUser? Owner { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<TitleShare> Shares { get; set; } = new List<TitleShare>();
    public ICollection<FileVersion> FileVersions { get; set; } = new List<FileVersion>();
}
