using ReportsPortal.Core.Entities;

namespace ReportsPortal.Core;

public static class Roles
{
    public const string Admin = "Admin";
    public const string User = "User";
}

/// <summary>Central business rules for who may view or modify a title.</summary>
public static class TitlePermissions
{
    public static bool CanView(Title title, string userId, bool isAdmin) =>
        isAdmin
        || title.OwnerId == userId
        || title.Visibility == TitleVisibility.AllUsers
        || (title.Visibility == TitleVisibility.SelectedUsers && title.Shares.Any(s => s.UserId == userId));

    public static bool CanEdit(Title title, string userId, bool isAdmin) =>
        isAdmin || title.OwnerId == userId;

    public static bool CanDelete(Title title, string userId, bool isAdmin) =>
        isAdmin || title.OwnerId == userId;
}
