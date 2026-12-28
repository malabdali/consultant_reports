using Microsoft.AspNetCore.Identity;

namespace ReportsPortal.Core.Entities;

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Title> OwnedTitles { get; set; } = new List<Title>();
}
