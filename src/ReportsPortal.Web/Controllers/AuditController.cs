using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ReportsPortal.Core;
using ReportsPortal.Core.Entities;
using ReportsPortal.Infrastructure.Data;

namespace ReportsPortal.Web.Controllers;

[Authorize(Roles = Roles.Admin)]
public class AuditController(AppDbContext db) : Controller
{
    private const int PageSize = 50;

    [HttpGet]
    public async Task<IActionResult> Index(string? action, string? user, int page = 1)
    {
        var query = db.AuditLogs.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(action)) query = query.Where(a => a.Action == action);
        if (!string.IsNullOrWhiteSpace(user)) query = query.Where(a => a.UserName.Contains(user));

        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        ViewBag.FilterAction = action;
        ViewBag.FilterUser = user;
        ViewBag.Page = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.Actions = await db.AuditLogs.Select(a => a.Action).Distinct().OrderBy(a => a).ToListAsync();

        return View(await query.OrderByDescending(a => a.CreatedAt)
            .Skip((page - 1) * PageSize).Take(PageSize).ToListAsync());
    }
}
