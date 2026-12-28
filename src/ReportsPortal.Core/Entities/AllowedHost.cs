namespace ReportsPortal.Core.Entities;

/// <summary>Hosts an admin has approved for links even if they resolve to private addresses.</summary>
public class AllowedHost
{
    public int Id { get; set; }
    public string Host { get; set; } = string.Empty;
    public string AddedById { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
