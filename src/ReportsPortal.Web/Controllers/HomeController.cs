using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ReportsPortal.Core;
using ReportsPortal.Core.Entities;
using ReportsPortal.Infrastructure.Data;
using ReportsPortal.Web.Authorization;
using ReportsPortal.Web.Models;

namespace ReportsPortal.Web.Controllers;

public class HomeController(
    AppDbContext db,
    UserManager<ApplicationUser> userManager,
    IAuthorizationService authorizationService) : Controller
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Index(string? search, TitleType? type, int? categoryId, string? ownerId, int? id, int? versionId)
    {
        var userId = userManager.GetUserId(User);
        var isAuthenticated = userId is not null;
        var isAdmin = User.IsInRole(Roles.Admin);

        // Anonymous visitors see only public titles.
        var visible = db.Titles.AsNoTracking()
            .Where(t => t.Visibility == TitleVisibility.Public
                        || (isAuthenticated
                            && (isAdmin
                                || t.OwnerId == userId
                                || t.Visibility == TitleVisibility.AllUsers
                                || (t.Visibility == TitleVisibility.SelectedUsers && t.Shares.Any(s => s.UserId == userId)))));

        var filtered = visible;
        if (!string.IsNullOrWhiteSpace(search))
            filtered = filtered.Where(t => t.Name.Contains(search) || (t.Description != null && t.Description.Contains(search)));
        if (type is not null) filtered = filtered.Where(t => t.Type == type);
        if (categoryId is not null) filtered = filtered.Where(t => t.CategoryId == categoryId);
        if (!string.IsNullOrWhiteSpace(ownerId)) filtered = filtered.Where(t => t.OwnerId == ownerId);

        var items = await filtered
            .Select(t => new TitleListItem
            {
                Id = t.Id,
                Name = t.Name,
                Description = t.Description,
                HasBanner = t.BannerFileName != null,
                Type = t.Type,
                CategoryId = t.CategoryId,
                CategoryName = t.Category != null ? t.Category.Name : null,
                OwnerId = t.OwnerId,
                OwnerName = t.Owner != null ? t.Owner.FullName : "",
                Visibility = t.Visibility,
                UpdatedAt = t.UpdatedAt,
                CanEdit = isAuthenticated && (isAdmin || t.OwnerId == userId),
                Versions = t.FileVersions
                    .OrderByDescending(v => v.VersionNumber)
                    .Select(v => new VersionListEntry(v.Id, v.VersionNumber, v.OriginalFileName, v.UploadedAt, v.IsCurrent))
                    .ToList()
            })
            .OrderBy(t => t.Name)
            .ToListAsync();

        var model = new HomeViewModel
        {
            Search = search,
            FilterType = type,
            FilterCategoryId = categoryId,
            FilterOwnerId = ownerId,
            Groups = items.GroupBy(t => t.CategoryName ?? "").OrderBy(g => g.Key == "").ThenBy(g => g.Key).ToList(),
            Categories = await db.Categories.AsNoTracking().OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name)
                .Select(c => new SelectListItem(c.Name, c.Id.ToString())).ToListAsync(),
            Owners = await visible.Select(t => t.Owner!).Distinct().OrderBy(u => u.FullName)
                .Select(u => new SelectListItem(u.FullName, u.Id)).ToListAsync()
        };

        if (id is not null)
        {
            var title = await db.Titles.AsNoTracking()
                .Include(t => t.Shares).Include(t => t.Category)
                .Include(t => t.FileVersions)
                .FirstOrDefaultAsync(t => t.Id == id);
            if (title is null) return NotFound();

            var auth = await authorizationService.AuthorizeAsync(User, title, TitleOperations.PolicyPrefix + "View");
            if (!auth.Succeeded) return Forbid();

            var selectedVersion = versionId is null
                ? title.FileVersions.FirstOrDefault(v => v.IsCurrent)
                : title.FileVersions.FirstOrDefault(v => v.Id == versionId);
            if (versionId is not null && selectedVersion is null) return NotFound();

            model.Selected = new TitleViewerViewModel
            {
                Title = title,
                CurrentFile = selectedVersion,
                SelectedVersionId = versionId,
                ViewingOldVersion = selectedVersion is { IsCurrent: false },
                CanEdit = isAuthenticated && TitlePermissions.CanEdit(title, userId!, isAdmin),
                HttpOnHttpsWarning = Request.IsHttps && title.Type == TitleType.Link
                                     && title.Url?.StartsWith("http://", StringComparison.OrdinalIgnoreCase) == true
            };
        }

        return View(model);
    }

    // No verb constraint and no antiforgery: the status-code pages middleware re-executes
    // failed requests (including POSTs, e.g. antiforgery 400s) against this action.
    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    public IActionResult Error(int? statusCode = null)
    {
        ViewBag.StatusCode = statusCode;
        return View();
    }
}
