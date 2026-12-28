namespace ReportsPortal.Core.Interfaces;

public static class AuditActions
{
    public const string Login = "Login";
    public const string LoginFailed = "LoginFailed";
    public const string Logout = "Logout";
    public const string UserCreated = "UserCreated";
    public const string UserUpdated = "UserUpdated";
    public const string UserDeactivated = "UserDeactivated";
    public const string UserActivated = "UserActivated";
    public const string PasswordReset = "PasswordReset";
    public const string TitleCreated = "TitleCreated";
    public const string TitleUpdated = "TitleUpdated";
    public const string TitleDeleted = "TitleDeleted";
    public const string FileVersionRestored = "FileVersionRestored";
    public const string FileVersionDeleted = "FileVersionDeleted";
}

public interface IAuditService
{
    Task LogAsync(string action, string? userId, string userName, string? entityType = null,
        string? entityId = null, string? details = null, string? ipAddress = null);
}
