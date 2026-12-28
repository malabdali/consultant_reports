using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using ReportsPortal.Core;
using ReportsPortal.Core.Entities;
using ReportsPortal.Web.Authorization;
using Xunit;

namespace ReportsPortal.Tests;

public class TitlePermissionsTests
{
    private static Title MakeTitle(string ownerId, TitleVisibility visibility, params string[] sharedWith)
    {
        var title = new Title { Id = 1, OwnerId = ownerId, Visibility = visibility };
        foreach (var userId in sharedWith)
            title.Shares.Add(new TitleShare { TitleId = 1, UserId = userId });
        return title;
    }

    [Fact]
    public void Owner_can_view_edit_and_delete_private_title()
    {
        var title = MakeTitle("owner", TitleVisibility.Private);
        Assert.True(TitlePermissions.CanView(title, "owner", isAdmin: false));
        Assert.True(TitlePermissions.CanEdit(title, "owner", isAdmin: false));
        Assert.True(TitlePermissions.CanDelete(title, "owner", isAdmin: false));
    }

    [Fact]
    public void Other_user_cannot_view_private_title()
    {
        var title = MakeTitle("owner", TitleVisibility.Private);
        Assert.False(TitlePermissions.CanView(title, "intruder", isAdmin: false));
    }

    [Fact]
    public void Any_user_can_view_all_users_title_but_not_edit_it()
    {
        var title = MakeTitle("owner", TitleVisibility.AllUsers);
        Assert.True(TitlePermissions.CanView(title, "someone", isAdmin: false));
        Assert.False(TitlePermissions.CanEdit(title, "someone", isAdmin: false));
        Assert.False(TitlePermissions.CanDelete(title, "someone", isAdmin: false));
    }

    [Fact]
    public void Selected_users_visibility_only_allows_listed_users()
    {
        var title = MakeTitle("owner", TitleVisibility.SelectedUsers, "friend");
        Assert.True(TitlePermissions.CanView(title, "friend", isAdmin: false));
        Assert.False(TitlePermissions.CanView(title, "stranger", isAdmin: false));
        Assert.False(TitlePermissions.CanEdit(title, "friend", isAdmin: false));
    }

    [Fact]
    public void Anonymous_can_view_public_title_only()
    {
        Assert.True(TitlePermissions.CanView(MakeTitle("owner", TitleVisibility.Public), null, isAdmin: false));
        Assert.False(TitlePermissions.CanView(MakeTitle("owner", TitleVisibility.Private), null, isAdmin: false));
        Assert.False(TitlePermissions.CanView(MakeTitle("owner", TitleVisibility.AllUsers), null, isAdmin: false));
        Assert.False(TitlePermissions.CanView(MakeTitle("owner", TitleVisibility.SelectedUsers, "friend"), null, isAdmin: false));
    }

    [Fact]
    public void Logged_in_user_can_view_public_title_but_not_edit_it()
    {
        var title = MakeTitle("owner", TitleVisibility.Public);
        Assert.True(TitlePermissions.CanView(title, "someone", isAdmin: false));
        Assert.False(TitlePermissions.CanEdit(title, "someone", isAdmin: false));
    }

    [Fact]
    public void Admin_can_view_edit_and_delete_everything()
    {
        var title = MakeTitle("owner", TitleVisibility.Private);
        Assert.True(TitlePermissions.CanView(title, "admin", isAdmin: true));
        Assert.True(TitlePermissions.CanEdit(title, "admin", isAdmin: true));
        Assert.True(TitlePermissions.CanDelete(title, "admin", isAdmin: true));
    }

    private static ClaimsPrincipal MakeUser(string id, params string[] roles)
    {
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, id) };
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));
    }

    [Theory]
    [InlineData("owner", false, true)]
    [InlineData("intruder", false, false)]
    [InlineData("admin", true, true)]
    public async Task Authorization_handler_enforces_view_on_private_title(string userId, bool isAdmin, bool expected)
    {
        var title = MakeTitle("owner", TitleVisibility.Private);
        var user = isAdmin ? MakeUser(userId, Roles.Admin) : MakeUser(userId);
        var context = new AuthorizationHandlerContext([TitleOperations.View], user, title);

        await new TitleAuthorizationHandler().HandleAsync(context);

        Assert.Equal(expected, context.HasSucceeded);
    }

    [Fact]
    public async Task Authorization_handler_denies_anonymous_user()
    {
        var title = MakeTitle("owner", TitleVisibility.AllUsers);
        var context = new AuthorizationHandlerContext(
            [TitleOperations.View], new ClaimsPrincipal(new ClaimsIdentity()), title);

        await new TitleAuthorizationHandler().HandleAsync(context);

        Assert.False(context.HasSucceeded);
    }
}
