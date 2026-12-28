using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using ReportsPortal.Core;
using ReportsPortal.Core.Entities;

namespace ReportsPortal.Web.Authorization;

public static class TitleOperations
{
    public const string PolicyPrefix = "Title";

    public static readonly OperationAuthorizationRequirement View = new() { Name = "View" };
    public static readonly OperationAuthorizationRequirement Edit = new() { Name = "Edit" };
    public static readonly OperationAuthorizationRequirement Delete = new() { Name = "Delete" };
}

/// <summary>Resource-based authorization: every title access (view, file, download, edit, delete) goes through here.</summary>
public class TitleAuthorizationHandler : AuthorizationHandler<OperationAuthorizationRequirement, Title>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context,
        OperationAuthorizationRequirement requirement, Title resource)
    {
        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        var isAdmin = context.User.IsInRole(Roles.Admin);
        var allowed = requirement.Name switch
        {
            // View allows anonymous visitors (userId null) for public titles.
            "View" => TitlePermissions.CanView(resource, userId, isAdmin),
            "Edit" => userId is not null && TitlePermissions.CanEdit(resource, userId, isAdmin),
            "Delete" => userId is not null && TitlePermissions.CanDelete(resource, userId, isAdmin),
            _ => false
        };
        if (allowed) context.Succeed(requirement);
        return Task.CompletedTask;
    }
}
