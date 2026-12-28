namespace ReportsPortal.Core.Entities;

public class TitleShare
{
    public int TitleId { get; set; }
    public Title? Title { get; set; }
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }
}
