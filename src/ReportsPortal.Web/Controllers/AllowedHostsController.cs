using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ReportsPortal.Core;
using ReportsPortal.Core.Entities;
using ReportsPortal.Infrastructure.Data;

namespace ReportsPortal.Web.Controllers;

[Authorize(Roles = Roles.Admin)]
public class AllowedHostsController(AppDbContext db, UserManager<ApplicationUser> userManager) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index() =>
        View(await db.AllowedHosts.AsNoTracking().OrderBy(h => h.Host).ToListAsync());

    [HttpPost]
    public async Task<IActionResult> Create(string host)
    {
        host = (host ?? "").Trim().ToLowerInvariant();
        if (host.Length == 0 || Uri.CheckHostName(host) == UriHostNameType.Unknown)
        {
            TempData["Error"] = "InvalidHost";
            return RedirectToAction(nameof(Index));
        }
        if (!await db.AllowedHosts.AnyAsync(h => h.Host == host))
        {
            db.AllowedHosts.Add(new AllowedHost { Host = host, AddedById = userManager.GetUserId(User)! });
            await db.SaveChangesAsync();
        }
        TempData["Success"] = "HostAdded";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var host = await db.AllowedHosts.FindAsync(id);
        if (host is not null)
        {
            db.AllowedHosts.Remove(host);
            await db.SaveChangesAsync();
        }
        TempData["Success"] = "HostRemoved";
        return RedirectToAction(nameof(Index));
    }
}
