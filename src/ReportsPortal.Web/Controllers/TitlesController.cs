using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ReportsPortal.Core;
using ReportsPortal.Core.Entities;
using ReportsPortal.Core.Interfaces;
using ReportsPortal.Infrastructure.Data;
using ReportsPortal.Web.Authorization;
using ReportsPortal.Web.Models;

namespace ReportsPortal.Web.Controllers;

public class TitlesController(
    AppDbContext db,
    UserManager<ApplicationUser> userManager,
    IAuthorizationService authorizationService,
    IFileStorage fileStorage,
    IFileValidator fileValidator,
    ILinkChecker linkChecker,
    IMhtmlConverter mhtmlConverter,
    IAuditService audit) : Controller
{
    private LinkCheckResult? _linkCheck;

    // ---------- Create / Edit ----------

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new TitleFormViewModel();
        await PopulateListsAsync(model);
        return View("Form", model);
    }

    [HttpPost]
    public async Task<IActionResult> Create(TitleFormViewModel model)
    {
        await ValidateFormAsync(model, existing: null);
        if (!ModelState.IsValid)
        {
            await PopulateListsAsync(model);
            return View("Form", model);
        }

        var title = new Title
        {
            OwnerId = userManager.GetUserId(User)!,
            CreatedAt = DateTime.UtcNow
        };
        await ApplyFormAsync(title, model);
        db.Titles.Add(title);
        await db.SaveChangesAsync();

        await audit.LogAsync(AuditActions.TitleCreated, title.OwnerId, User.Identity?.Name ?? "",
            nameof(Title), title.Id.ToString(), title.Name,
            HttpContext.Connection.RemoteIpAddress?.ToString());

        if (title.IframeBlocked && title.Type == TitleType.Link)
            TempData["Warning"] = "IframeBlockedWarning";
        return RedirectToAction("Index", "Home", new { id = title.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var title = await LoadTitleAsync(id);
        if (title is null) return NotFound();
        if (!await AuthorizeAsync(title, TitleOperations.PolicyPrefix + "Edit")) return Forbid();

        var current = title.FileVersions.FirstOrDefault(v => v.IsCurrent);
        var model = new TitleFormViewModel
        {
            Id = title.Id,
            Name = title.Name,
            Description = title.Description,
            CategoryId = title.CategoryId,
            Type = title.Type,
            Url = title.Url,
            Visibility = title.Visibility,
            SelectedUserIds = title.Shares.Select(s => s.UserId).ToList(),
            HasExistingFile = current is not null,
            ExistingFileName = current?.OriginalFileName,
            HasBanner = title.BannerFileName is not null
        };
        await PopulateListsAsync(model);
        return View("Form", model);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, TitleFormViewModel model)
    {
        var title = await LoadTitleAsync(id);
        if (title is null) return NotFound();
        if (!await AuthorizeAsync(title, TitleOperations.PolicyPrefix + "Edit")) return Forbid();

        model.Id = id;
        model.HasExistingFile = title.FileVersions.Any(v => v.IsCurrent);
        await ValidateFormAsync(model, title);
        if (!ModelState.IsValid)
        {
            await PopulateListsAsync(model);
            return View("Form", model);
        }

        await ApplyFormAsync(title, model);
        title.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        await audit.LogAsync(AuditActions.TitleUpdated, userManager.GetUserId(User), User.Identity?.Name ?? "",
            nameof(Title), title.Id.ToString(), title.Name,
            HttpContext.Connection.RemoteIpAddress?.ToString());

        if (title.IframeBlocked && title.Type == TitleType.Link)
            TempData["Warning"] = "IframeBlockedWarning";
        return RedirectToAction("Index", "Home", new { id = title.Id });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var title = await LoadTitleAsync(id);
        if (title is null) return NotFound();
        if (!await AuthorizeAsync(title, TitleOperations.PolicyPrefix + "Delete")) return Forbid();

        var storedFiles = title.FileVersions.Select(v => v.StoredFileName).ToList();
        if (title.BannerFileName is not null) storedFiles.Add(title.BannerFileName);
        db.Titles.Remove(title);
        await db.SaveChangesAsync();
        foreach (var stored in storedFiles) fileStorage.Delete(stored);

        await audit.LogAsync(AuditActions.TitleDeleted, userManager.GetUserId(User), User.Identity?.Name ?? "",
            nameof(Title), id.ToString(), title.Name,
            HttpContext.Connection.RemoteIpAddress?.ToString());

        TempData["Success"] = "TitleDeleted";
        return RedirectToAction("Index", "Home");
    }

    // ---------- File serving (always through resource-based authorization) ----------

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Banner(int id)
    {
        var title = await LoadTitleAsync(id);
        if (title?.BannerFileName is null) return NotFound();
        if (!await AuthorizeAsync(title, TitleOperations.PolicyPrefix + "View")) return Forbid();

        var stream = fileStorage.Open(title.BannerFileName);
        if (stream is null) return NotFound();

        Response.Headers.XContentTypeOptions = "nosniff";
        return File(stream, BannerContentType(Path.GetExtension(title.BannerFileName)));
    }

    private static string BannerContentType(string extension) => extension.ToLowerInvariant() switch
    {
        ".png" => "image/png",
        ".webp" => "image/webp",
        ".gif" => "image/gif",
        _ => "image/jpeg"
    };

    // (extension, magic bytes) pairs accepted for banner images.
    private static readonly (string Extension, byte[] Magic)[] BannerSignatures =
    [
        (".png", [0x89, 0x50, 0x4E, 0x47]),
        (".jpg", [0xFF, 0xD8, 0xFF]),
        (".jpeg", [0xFF, 0xD8, 0xFF]),
        (".webp", [0x52, 0x49, 0x46, 0x46]),
        (".gif", [0x47, 0x49, 0x46, 0x38])
    ];

    private const long MaxBannerBytes = 5 * 1024 * 1024;

    private static string? ValidateBanner(IFormFile banner)
    {
        var extension = Path.GetExtension(banner.FileName).ToLowerInvariant();
        var signature = BannerSignatures.FirstOrDefault(s => s.Extension == extension);
        if (signature.Magic is null) return "InvalidImage";
        if (banner.Length is <= 0 or > MaxBannerBytes) return "FileTooLarge";

        using var stream = banner.OpenReadStream();
        var header = new byte[signature.Magic.Length];
        return stream.Read(header, 0, header.Length) == header.Length && header.SequenceEqual(signature.Magic)
            ? null
            : "InvalidImage";
    }

    [HttpGet]
    [AllowAnonymous] // public titles are viewable without login; the policy check below decides
    public async Task<IActionResult> Content(int id, int? versionId = null)
    {
        var (title, version) = await LoadFileAsync(id, versionId);
        if (title is null || version is null) return NotFound();
        if (!await AuthorizeAsync(title, TitleOperations.PolicyPrefix + "View")) return Forbid();

        var stream = fileStorage.Open(version.StoredFileName);
        if (stream is null) return NotFound();

        if (version.ContentType == "text/html")
        {
            // Sandboxed so uploaded HTML can run its charts but can never touch the user's
            // session, cookies or this origin.
            Response.Headers.ContentSecurityPolicy = "sandbox allow-scripts";
        }
        Response.Headers.XContentTypeOptions = "nosniff";
        Response.Headers["X-Frame-Options"] = "SAMEORIGIN";
        return File(stream, version.ContentType);
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Download(int id, int? versionId = null)
    {
        var (title, version) = await LoadFileAsync(id, versionId);
        if (title is null || version is null) return NotFound();
        if (!await AuthorizeAsync(title, TitleOperations.PolicyPrefix + "View")) return Forbid();

        var stream = fileStorage.Open(version.StoredFileName);
        if (stream is null) return NotFound();
        return File(stream, "application/octet-stream", version.OriginalFileName);
    }

    // ---------- Versions ----------

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Versions(int id)
    {
        var title = await LoadTitleAsync(id);
        if (title is null || title.Type != TitleType.File) return NotFound();
        if (!await AuthorizeAsync(title, TitleOperations.PolicyPrefix + "View")) return Forbid();

        return View(new VersionListViewModel
        {
            Title = title,
            Versions = title.FileVersions.OrderByDescending(v => v.VersionNumber).ToList(),
            CanEdit = await AuthorizeAsync(title, TitleOperations.PolicyPrefix + "Edit")
        });
    }

    [HttpPost]
    public async Task<IActionResult> Restore(int id, int versionId)
    {
        var title = await LoadTitleAsync(id);
        if (title is null) return NotFound();
        if (!await AuthorizeAsync(title, TitleOperations.PolicyPrefix + "Edit")) return Forbid();

        var target = title.FileVersions.FirstOrDefault(v => v.Id == versionId);
        if (target is null) return NotFound();

        foreach (var v in title.FileVersions) v.IsCurrent = v.Id == versionId;
        title.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        await audit.LogAsync(AuditActions.FileVersionRestored, userManager.GetUserId(User), User.Identity?.Name ?? "",
            nameof(Title), title.Id.ToString(), $"Version {target.VersionNumber}",
            HttpContext.Connection.RemoteIpAddress?.ToString());

        TempData["Success"] = "VersionRestored";
        return RedirectToAction(nameof(Versions), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> DeleteVersion(int id, int versionId)
    {
        var title = await LoadTitleAsync(id);
        if (title is null) return NotFound();
        if (!await AuthorizeAsync(title, TitleOperations.PolicyPrefix + "Edit")) return Forbid();

        var target = title.FileVersions.FirstOrDefault(v => v.Id == versionId);
        if (target is null) return NotFound();
        // The current version stays; restore another version first to delete this one.
        if (target.IsCurrent) return BadRequest();

        title.FileVersions.Remove(target);
        db.Remove(target);
        await db.SaveChangesAsync();
        fileStorage.Delete(target.StoredFileName);

        await audit.LogAsync(AuditActions.FileVersionDeleted, userManager.GetUserId(User), User.Identity?.Name ?? "",
            nameof(Title), title.Id.ToString(), $"Version {target.VersionNumber} – {target.OriginalFileName}",
            HttpContext.Connection.RemoteIpAddress?.ToString());

        TempData["Success"] = "VersionDeleted";
        return RedirectToAction(nameof(Versions), new { id });
    }

    // ---------- Helpers ----------

    private Task<Title?> LoadTitleAsync(int id) =>
        db.Titles.Include(t => t.Shares).Include(t => t.FileVersions).Include(t => t.Category)
            .FirstOrDefaultAsync(t => t.Id == id);

    private async Task<(Title?, FileVersion?)> LoadFileAsync(int id, int? versionId)
    {
        var title = await LoadTitleAsync(id);
        if (title is null || title.Type != TitleType.File) return (null, null);
        var version = versionId is null
            ? title.FileVersions.FirstOrDefault(v => v.IsCurrent)
            : title.FileVersions.FirstOrDefault(v => v.Id == versionId);
        return (title, version);
    }

    private async Task<bool> AuthorizeAsync(Title title, string policy) =>
        (await authorizationService.AuthorizeAsync(User, title, policy)).Succeeded;

    private async Task PopulateListsAsync(TitleFormViewModel model)
    {
        model.Categories = await db.Categories.AsNoTracking().OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name)
            .Select(c => new SelectListItem(c.Name, c.Id.ToString())).ToListAsync();
        var currentUserId = userManager.GetUserId(User);
        model.Users = await db.Users.AsNoTracking()
            .Where(u => u.IsActive && u.Id != currentUserId).OrderBy(u => u.FullName)
            .Select(u => new SelectListItem(u.FullName + " (" + u.Email + ")", u.Id)).ToListAsync();
    }

    private async Task ValidateFormAsync(TitleFormViewModel model, Title? existing)
    {
        if (model.Banner is not null && ValidateBanner(model.Banner) is { } bannerError)
            ModelState.AddModelError(nameof(model.Banner), bannerError);

        if (model.Type == TitleType.Link)
        {
            if (string.IsNullOrWhiteSpace(model.Url))
            {
                ModelState.AddModelError(nameof(model.Url), "UrlRequired");
                return;
            }
            if (!Uri.TryCreate(model.Url, UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                ModelState.AddModelError(nameof(model.Url), "InvalidUrl");
                return;
            }
            if (existing is null || existing.Url != model.Url)
            {
                _linkCheck = await linkChecker.CheckAsync(model.Url, HttpContext.RequestAborted);
                if (!_linkCheck.IsValid)
                    ModelState.AddModelError(nameof(model.Url),
                        _linkCheck.Detail == "BlockedPrivateAddress" ? "BlockedPrivateAddress" : "InvalidUrl");
            }
        }
        else
        {
            var hasFile = model.File is not null;
            if (!hasFile && !model.HasExistingFile)
            {
                ModelState.AddModelError(nameof(model.File), "FileRequired");
                return;
            }
            if (hasFile)
            {
                await using var stream = model.File!.OpenReadStream();
                var result = fileValidator.Validate(model.File.FileName, model.File.Length, stream);
                if (!result.IsValid)
                {
                    ModelState.AddModelError(nameof(model.File), result.Error ?? "InvalidFile");
                }
                else if (result.Extension is ".mhtml" or ".mht")
                {
                    try
                    {
                        mhtmlConverter.ConvertToHtml(stream);
                    }
                    catch
                    {
                        ModelState.AddModelError(nameof(model.File), "ContentMismatch");
                    }
                }
            }
        }
    }

    private async Task ApplyFormAsync(Title title, TitleFormViewModel model)
    {
        if (model.Banner is not null)
        {
            await using var bannerStream = model.Banner.OpenReadStream();
            var newBanner = await fileStorage.SaveAsync(bannerStream,
                Path.GetExtension(model.Banner.FileName).ToLowerInvariant(), HttpContext.RequestAborted);
            if (title.BannerFileName is not null) fileStorage.Delete(title.BannerFileName);
            title.BannerFileName = newBanner;
        }
        else if (model.RemoveBanner && title.BannerFileName is not null)
        {
            fileStorage.Delete(title.BannerFileName);
            title.BannerFileName = null;
        }

        title.Name = model.Name.Trim();
        title.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
        title.CategoryId = model.CategoryId;
        title.Type = model.Type;
        title.Visibility = model.Visibility;

        title.Shares.Clear();
        if (model.Visibility == TitleVisibility.SelectedUsers)
            foreach (var userId in model.SelectedUserIds.Distinct())
                title.Shares.Add(new TitleShare { UserId = userId });

        if (model.Type == TitleType.Link)
        {
            if (_linkCheck is not null)
            {
                title.IframeBlocked = _linkCheck.IframeBlocked;
                title.IframeCheckDetail = _linkCheck.Detail;
            }
            title.Url = model.Url;
        }
        else
        {
            title.Url = null;
            title.IframeBlocked = false;
            title.IframeCheckDetail = null;
            if (model.File is not null)
            {
                await using var stream = model.File.OpenReadStream();
                var validation = fileValidator.Validate(model.File.FileName, model.File.Length, stream);

                Stream content = stream;
                var contentType = validation.ContentType!;
                var extension = validation.Extension!;
                var originalFileName = Path.GetFileName(model.File.FileName);
                var sizeBytes = model.File.Length;
                if (extension is ".mhtml" or ".mht")
                {
                    // Web archives can't render in browsers over HTTP: store them as
                    // self-contained HTML instead (resources inlined as data: URIs).
                    var html = mhtmlConverter.ConvertToHtml(stream);
                    content = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(html));
                    contentType = "text/html";
                    extension = ".html";
                    originalFileName = Path.ChangeExtension(originalFileName, ".html");
                    sizeBytes = content.Length;
                }
                await using var _ = ReferenceEquals(content, stream) ? null : content;

                var stored = await fileStorage.SaveAsync(content, extension, HttpContext.RequestAborted);

                // Keep older uploads as previous versions.
                foreach (var v in title.FileVersions) v.IsCurrent = false;
                title.FileVersions.Add(new FileVersion
                {
                    StoredFileName = stored,
                    OriginalFileName = originalFileName,
                    ContentType = contentType,
                    SizeBytes = sizeBytes,
                    VersionNumber = title.FileVersions.Count == 0 ? 1 : title.FileVersions.Max(v => v.VersionNumber) + 1,
                    IsCurrent = true,
                    UploadedById = userManager.GetUserId(User)!,
                    UploadedAt = DateTime.UtcNow
                });
            }
        }
    }
}
