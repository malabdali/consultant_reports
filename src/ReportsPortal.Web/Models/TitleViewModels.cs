using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using ReportsPortal.Core.Entities;

namespace ReportsPortal.Web.Models;

public class TitleFormViewModel
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "FieldRequired")]
    [StringLength(200)]
    [Display(Name = "Name")]
    public string Name { get; set; } = string.Empty;

    [StringLength(2000)]
    [Display(Name = "Description")]
    public string? Description { get; set; }

    [Display(Name = "Category")]
    public int? CategoryId { get; set; }

    [Display(Name = "Type")]
    public TitleType Type { get; set; }

    [StringLength(2048)]
    [Display(Name = "Url")]
    public string? Url { get; set; }

    [Display(Name = "Visibility")]
    public TitleVisibility Visibility { get; set; }

    [Display(Name = "SharedWith")]
    public List<string> SelectedUserIds { get; set; } = [];

    [Display(Name = "File")]
    public IFormFile? File { get; set; }

    [Display(Name = "Banner")]
    public IFormFile? Banner { get; set; }
    public bool RemoveBanner { get; set; }
    public bool HasBanner { get; set; }

    public bool HasExistingFile { get; set; }
    public string? ExistingFileName { get; set; }
    public string? IframeWarning { get; set; }

    public List<SelectListItem> Categories { get; set; } = [];
    public List<SelectListItem> Users { get; set; } = [];
}

public class TitleListItem
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool HasBanner { get; set; }
    public TitleType Type { get; set; }
    public string? CategoryName { get; set; }
    public int? CategoryId { get; set; }
    public string OwnerName { get; set; } = string.Empty;
    public string OwnerId { get; set; } = string.Empty;
    public TitleVisibility Visibility { get; set; }
    public DateTime UpdatedAt { get; set; }
    public bool CanEdit { get; set; }
    public List<VersionListEntry> Versions { get; set; } = [];
}

public record VersionListEntry(int Id, int VersionNumber, string OriginalFileName, DateTime UploadedAt, bool IsCurrent);

public class HomeViewModel
{
    public string? Search { get; set; }
    public TitleType? FilterType { get; set; }
    public int? FilterCategoryId { get; set; }
    public string? FilterOwnerId { get; set; }

    public List<IGrouping<string, TitleListItem>> Groups { get; set; } = [];
    public List<SelectListItem> Categories { get; set; } = [];
    public List<SelectListItem> Owners { get; set; } = [];

    public TitleViewerViewModel? Selected { get; set; }
}

public class TitleViewerViewModel
{
    public Title Title { get; set; } = null!;
    public FileVersion? CurrentFile { get; set; }

    /// <summary>Set when the user picked an older version from the sidebar subtree.</summary>
    public int? SelectedVersionId { get; set; }
    public bool ViewingOldVersion { get; set; }
    public bool CanEdit { get; set; }
    public bool HttpOnHttpsWarning { get; set; }
}

public class VersionListViewModel
{
    public Title Title { get; set; } = null!;
    public List<FileVersion> Versions { get; set; } = [];
    public bool CanEdit { get; set; }
}
