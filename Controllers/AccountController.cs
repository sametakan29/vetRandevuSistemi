using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetRandevuSistemi.Mcp;
using VetRandevuSistemi.Models.Constants;
using VetRandevuSistemi.Models.Entities;
using VetRandevuSistemi.Models.ViewModels;

namespace VetRandevuSistemi.Controllers;

public class AccountController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager) : Controller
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
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await signInManager.PasswordSignInAsync(
            model.Email,
            model.Password,
            model.RememberMe,
            lockoutOnFailure: false);

        if (result.Succeeded)
        {
            if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                return Redirect(model.ReturnUrl);

            return RedirectToAction("Index", "Home");
        }

        if (result.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "Hesabınız pasif durumdadır veya kilitlenmiştir.");
            return View(model);
        }

        ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
        return View(model);
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        return View(new RegisterViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = new ApplicationUser
        {
            UserName = model.Email.Trim(),
            Email = model.Email.Trim(),
            FullName = model.FullName.Trim(),
            EmailConfirmed = true
        };

        var result = await userManager.CreateAsync(user, model.Password);
        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(user, RoleNames.Member);
            await signInManager.SignInAsync(user, isPersistent: false);
            return RedirectToAction("Index", "Home");
        }

        foreach (var error in result.Errors)
            ModelState.AddModelError(string.Empty, error.Description);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> McpAccess()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
            return Challenge();

        var token = await userManager.GetAuthenticationTokenAsync(
            user,
            McpApiKeyAuthenticationHandler.TokenLoginProvider,
            McpApiKeyAuthenticationHandler.TokenName);

        if (string.IsNullOrWhiteSpace(token))
        {
            token = McpApiKeyAuthenticationHandler.GenerateApiKey();
            var saveResult = await userManager.SetAuthenticationTokenAsync(
                user,
                McpApiKeyAuthenticationHandler.TokenLoginProvider,
                McpApiKeyAuthenticationHandler.TokenName,
                token);

            if (!saveResult.Succeeded)
            {
                TempData["ErrorMessage"] = "MCP erişim anahtarı oluşturulurken bir hata oluştu.";
                token = string.Empty;
            }
        }

        var endpointUrl = $"{Request.Scheme}://{Request.Host}/mcp";

        return View(new McpAccessViewModel
        {
            UserEmail = user.Email ?? user.UserName ?? string.Empty,
            FullName = user.FullName,
            ApiKey = token,
            EndpointUrl = endpointUrl
        });
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegenerateMcpToken()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
            return Challenge();

        var newToken = McpApiKeyAuthenticationHandler.GenerateApiKey();
        var result = await userManager.SetAuthenticationTokenAsync(
            user,
            McpApiKeyAuthenticationHandler.TokenLoginProvider,
            McpApiKeyAuthenticationHandler.TokenName,
            newToken);

        if (result.Succeeded)
            TempData["SuccessMessage"] = "Yeni MCP API anahtarınız oluşturuldu. Eski anahtar artık geçersizdir.";
        else
            TempData["ErrorMessage"] = "MCP API anahtarı yenilenemedi.";

        return RedirectToAction(nameof(McpAccess));
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied() => View();
}
