using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ReportsPortal.Core.Entities;
using ReportsPortal.Core.Interfaces;
using ReportsPortal.Web.Models;

namespace ReportsPortal.Web.Controllers;

public class AccountController(
    SignInManager<ApplicationUser> signInManager,
    UserManager<ApplicationUser> userManager,
    IAuditService audit) : Controller
{
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var user = await userManager.FindByEmailAsync(model.Email);

        if (user is null || !user.IsActive)
        {
            await audit.LogAsync(AuditActions.LoginFailed, user?.Id, model.Email, ipAddress: ip);
            ModelState.AddModelError(string.Empty, "LoginFailed");
            return View(model);
        }

        var result = await signInManager.PasswordSignInAsync(user, model.Password, model.RememberMe, lockoutOnFailure: true);
        if (result.Succeeded)
        {
            await audit.LogAsync(AuditActions.Login, user.Id, user.Email ?? model.Email, ipAddress: ip);
            return LocalRedirect(model.ReturnUrl is { Length: > 0 } && Url.IsLocalUrl(model.ReturnUrl) ? model.ReturnUrl : "/");
        }

        await audit.LogAsync(AuditActions.LoginFailed, user.Id, model.Email,
            details: result.IsLockedOut ? "LockedOut" : null, ipAddress: ip);
        ModelState.AddModelError(string.Empty, result.IsLockedOut ? "AccountLocked" : "LoginFailed");
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        var userId = userManager.GetUserId(User);
        var userName = User.Identity?.Name ?? "";
        await signInManager.SignOutAsync();
        await audit.LogAsync(AuditActions.Logout, userId, userName,
            ipAddress: HttpContext.Connection.RemoteIpAddress?.ToString());
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied() => View();

    [HttpPost]
    [AllowAnonymous]
    public IActionResult SetLanguage(string culture, string? returnUrl = null)
    {
        if (culture is "en" or "ar")
        {
            Response.Cookies.Append(
                CookieRequestCultureProvider.DefaultCookieName,
                CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture)),
                new CookieOptions
                {
                    Expires = DateTimeOffset.UtcNow.AddYears(1),
                    HttpOnly = true,
                    Secure = Request.IsHttps,
                    SameSite = SameSiteMode.Lax
                });
        }
        return LocalRedirect(returnUrl is { Length: > 0 } && Url.IsLocalUrl(returnUrl) ? returnUrl : "/");
    }
}
