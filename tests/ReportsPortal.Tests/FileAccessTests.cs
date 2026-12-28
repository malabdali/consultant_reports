using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ReportsPortal.Core;
using ReportsPortal.Core.Entities;
using ReportsPortal.Core.Interfaces;
using ReportsPortal.Core.Options;
using ReportsPortal.Infrastructure.Data;
using ReportsPortal.Infrastructure.Services;
using ReportsPortal.Web.Authorization;
using ReportsPortal.Web.Controllers;
using Xunit;

namespace ReportsPortal.Tests;

/// <summary>
/// Verifies that serving and downloading an uploaded file always goes through
/// resource-based authorization: a private file cannot be fetched with its direct URL.
/// </summary>
public sealed class FileAccessTests : IAsyncLifetime
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "rp-access-" + Guid.NewGuid().ToString("N"));
    private ServiceProvider _services = null!;
    private int _titleId;

    public async Task InitializeAsync()
    {
        await _connection.OpenAsync();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<AppDbContext>(o => o.UseSqlite(_connection));
        services.AddAuthorization(options =>
        {
            options.AddPolicy(TitleOperations.PolicyPrefix + "View", p => p.AddRequirements(TitleOperations.View));
            options.AddPolicy(TitleOperations.PolicyPrefix + "Edit", p => p.AddRequirements(TitleOperations.Edit));
            options.AddPolicy(TitleOperations.PolicyPrefix + "Delete", p => p.AddRequirements(TitleOperations.Delete));
        });
        services.AddScoped<IAuthorizationHandler, TitleAuthorizationHandler>();
        services.AddIdentityCore<ApplicationUser>().AddEntityFrameworkStores<AppDbContext>();
        _services = services.BuildServiceProvider();

        var db = _services.GetRequiredService<AppDbContext>();
        await db.Database.EnsureCreatedAsync();

        db.Users.AddRange(
            new ApplicationUser { Id = "owner", UserName = "owner@x", FullName = "Owner" },
            new ApplicationUser { Id = "intruder", UserName = "intruder@x", FullName = "Intruder" });

        var storage = MakeStorage();
        using var content = new MemoryStream(Encoding.UTF8.GetBytes("%PDF-1.7 secret"));
        var stored = await storage.SaveAsync(content, ".pdf");

        var title = new Title
        {
            Name = "Secret report",
            Type = TitleType.File,
            Visibility = TitleVisibility.Private,
            OwnerId = "owner"
        };
        title.FileVersions.Add(new FileVersion
        {
            StoredFileName = stored,
            OriginalFileName = "secret.pdf",
            ContentType = "application/pdf",
            SizeBytes = 15,
            VersionNumber = 1,
            IsCurrent = true,
            UploadedById = "owner"
        });
        db.Titles.Add(title);
        await db.SaveChangesAsync();
        _titleId = title.Id;
    }

    public async Task DisposeAsync()
    {
        await _services.DisposeAsync();
        await _connection.DisposeAsync();
        if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true);
    }

    private LocalFileStorage MakeStorage() =>
        new(Microsoft.Extensions.Options.Options.Create(new UploadOptions { StoragePath = _dir }));

    private TitlesController MakeController(string userId)
    {
        var db = _services.GetRequiredService<AppDbContext>();
        var userManager = _services.GetRequiredService<UserManager<ApplicationUser>>();
        var controller = new TitlesController(
            db,
            userManager,
            _services.GetRequiredService<IAuthorizationService>(),
            MakeStorage(),
            new UploadFileValidator(Microsoft.Extensions.Options.Options.Create(new UploadOptions())),
            new FakeLinkChecker(),
            new MhtmlConverter(),
            new FakeAudit());
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                    [new Claim(ClaimTypes.NameIdentifier, userId)], "test"))
            }
        };
        return controller;
    }

    [Fact]
    public async Task Owner_can_fetch_private_file_content()
    {
        var result = await MakeController("owner").Content(_titleId);
        var file = Assert.IsType<FileStreamResult>(result);
        Assert.Equal("application/pdf", file.ContentType);
    }

    [Fact]
    public async Task Other_user_cannot_fetch_private_file_by_direct_url()
    {
        Assert.IsType<ForbidResult>(await MakeController("intruder").Content(_titleId));
        Assert.IsType<ForbidResult>(await MakeController("intruder").Download(_titleId));
    }

    [Fact]
    public async Task Other_user_cannot_fetch_old_versions_either()
    {
        var db = _services.GetRequiredService<AppDbContext>();
        var versionId = await db.FileVersions.Where(v => v.TitleId == _titleId).Select(v => v.Id).FirstAsync();
        Assert.IsType<ForbidResult>(await MakeController("intruder").Content(_titleId, versionId));
    }

    private sealed class FakeLinkChecker : ILinkChecker
    {
        public Task<LinkCheckResult> CheckAsync(string url, CancellationToken ct = default) =>
            Task.FromResult(new LinkCheckResult(true, false, null));
    }

    private sealed class FakeAudit : IAuditService
    {
        public Task LogAsync(string action, string? userId, string userName, string? entityType = null,
            string? entityId = null, string? details = null, string? ipAddress = null) => Task.CompletedTask;
    }
}
