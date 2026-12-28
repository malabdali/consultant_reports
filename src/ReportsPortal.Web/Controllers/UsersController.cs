using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ReportsPortal.Core;
using ReportsPortal.Core.Entities;
using ReportsPortal.Core.Interfaces;
using ReportsPortal.Web.Models;

namespace ReportsPortal.Web.Controllers;

[Authorize(Roles = Roles.Admin)]
public class UsersController(
    UserManager<ApplicationUser> userManager,
    IAuditService audit) : Controller
{
    private string? Ip => HttpContext.Connection.RemoteIpAddress?.ToString();
    private string ActorName => User.Identity?.Name ?? "";
    private string? ActorId => userManager.GetUserId(User);

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var admins = await userManager.GetUsersInRoleAsync(Roles.Admin);
        var adminIds = admins.Select(a => a.Id).ToHashSet();
        var users = await userManager.Users.AsNoTracking().OrderBy(u => u.FullName).ToListAsync();
        return View(users.Select(u => new UserListItem
        {
            Id = u.Id,
            FullName = u.FullName,
            Email = u.Email ?? "",
            IsActive = u.IsActive,
            IsAdmin = adminIds.Contains(u.Id),
            CreatedAt = u.CreatedAt
        }).ToList());
    }

    [HttpGet]
    public IActionResult Create() => View("Form", new UserFormViewModel());

    [HttpPost]
    public async Task<IActionResult> Create(UserFormViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Password))
            ModelState.AddModelError(nameof(model.Password), "FieldRequired");
        if (!ModelState.IsValid) return View("Form", model);

        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            EmailConfirmed = true,
            FullName = model.FullName.Trim(),
            IsActive = true
        };
        var result = await userManager.CreateAsync(user, model.Password!);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error.Description);
            return View("Form", model);
        }
        await userManager.AddToRoleAsync(user, model.IsAdmin ? Roles.Admin : Roles.User);

        await audit.LogAsync(AuditActions.UserCreated, ActorId, ActorName, nameof(ApplicationUser), user.Id, user.Email, Ip);
        TempData["Success"] = "UserCreated";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string id)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null) return NotFound();
        return View("Form", new UserFormViewModel
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? "",
            IsAdmin = await userManager.IsInRoleAsync(user, Roles.Admin)
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(string id, UserFormViewModel model)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null) return NotFound();
        model.Id = id;
        ModelState.Remove(nameof(model.Password));
        if (!ModelState.IsValid) return View("Form", model);

        user.FullName = model.FullName.Trim();
        user.Email = model.Email;
        user.UserName = model.Email;
        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error.Description);
            return View("Form", model);
        }

        var isAdmin = await userManager.IsInRoleAsync(user, Roles.Admin);
        if (model.IsAdmin && !isAdmin)
        {
            await userManager.RemoveFromRoleAsync(user, Roles.User);
            await userManager.AddToRoleAsync(user, Roles.Admin);
        }
        else if (!model.IsAdmin && isAdmin)
        {
            if (user.Id == ActorId)
            {
                ModelState.AddModelError(string.Empty, "CannotDemoteSelf");
                return View("Form", model);
            }
            await userManager.RemoveFromRoleAsync(user, Roles.Admin);
            await userManager.AddToRoleAsync(user, Roles.User);
            await userManager.UpdateSecurityStampAsync(user);
        }

        await audit.LogAsync(AuditActions.UserUpdated, ActorId, ActorName, nameof(ApplicationUser), user.Id, user.Email, Ip);
        TempData["Success"] = "UserUpdated";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> SetActive(string id, bool active)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null) return NotFound();
        if (user.Id == ActorId)
        {
            TempData["Error"] = "CannotDeactivateSelf";
            return RedirectToAction(nameof(Index));
        }

        user.IsActive = active;
        await userManager.UpdateAsync(user);
        if (!active)
        {
            // Invalidate the security stamp so every active session ends at the next validation.
            await userManager.UpdateSecurityStampAsync(user);
        }

        await audit.LogAsync(active ? AuditActions.UserActivated : AuditActions.UserDeactivated,
            ActorId, ActorName, nameof(ApplicationUser), user.Id, user.Email, Ip);
        TempData["Success"] = active ? "UserActivated" : "UserDeactivated";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> ResetPassword(string id)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null) return NotFound();
        return View(new ResetPasswordViewModel { Id = user.Id, Email = user.Email ?? "" });
    }

    [HttpPost]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
    {
        var user = await userManager.FindByIdAsync(model.Id);
        if (user is null) return NotFound();
        if (!ModelState.IsValid)
        {
            model.Email = user.Email ?? "";
            return View(model);
        }

        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        var result = await userManager.ResetPasswordAsync(user, token, model.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error.Description);
            model.Email = user.Email ?? "";
            return View(model);
        }
        await userManager.UpdateSecurityStampAsync(user);

        await audit.LogAsync(AuditActions.PasswordReset, ActorId, ActorName, nameof(ApplicationUser), user.Id, user.Email, Ip);
        TempData["Success"] = "PasswordResetDone";
        return RedirectToAction(nameof(Index));
    }
}
