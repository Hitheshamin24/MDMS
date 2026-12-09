using MDMS.Web.Localization;
using MDMS.Web.Models.Auth;
using MDMS.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace MDMS.Web.Controllers;

public class AuthController : Controller
{
    private readonly IMdmsApiClient _apiClient;
    private readonly IStringLocalizer<SharedResource> _localizer;

    public AuthController(IMdmsApiClient apiClient, IStringLocalizer<SharedResource> localizer)
    {
        _apiClient = apiClient;
        _localizer = localizer;
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _apiClient.LoginAsync(model.Email.Trim(), model.Password);
        if (!result.Succeeded || result.LoginResponse is null || string.IsNullOrWhiteSpace(result.RefreshToken))
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? _localizer["Invalid email or password."]);
            return View(model);
        }

        await MdmsApiClient.SignInSessionAsync(HttpContext, result.LoginResponse, result.RefreshToken);

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return LocalRedirect(model.ReturnUrl);

        return RedirectToAction("Index", "Home");
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _apiClient.LogoutAsync();
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult RequestPasswordSetup()
    {
        return View(new RequestPasswordSetupViewModel());
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestPasswordSetup(RequestPasswordSetupViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        await _apiClient.PostAsync<object>("api/auth/request-password-setup", new { Email = model.Email.Trim() });

        ViewBag.StatusMessage =
            _localizer["If an active account without a password matches that email, a password setup link has been sent."].Value;
        return View(new RequestPasswordSetupViewModel());
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult SetPassword(string? email = null, string? token = null)
    {
        return View(new SetPasswordViewModel
        {
            Email = email ?? string.Empty,
            Token = token ?? string.Empty
        });
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetPassword(SetPasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _apiClient.PostAsync<object>(
            "api/auth/set-password",
            new
            {
                Email = model.Email.Trim(),
                model.Token,
                model.NewPassword
            });

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? _localizer["Password setup failed."]);
            return View(model);
        }

        TempData["SuccessMessage"] = _localizer["Password set successfully. You can now sign in."].Value;
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult ForgotPassword()
    {
        return View(new ForgotPasswordViewModel());
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        await _apiClient.PostAsync<object>("api/auth/forgot-password", new { Email = model.Email.Trim() });

        ViewBag.StatusMessage =
            _localizer["If an active account matches that email, password reset instructions have been sent."].Value;
        return View(new ForgotPasswordViewModel());
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult ResetPassword(string? email = null, string? token = null)
    {
        return View(new ResetPasswordViewModel
        {
            Email = email ?? string.Empty,
            Token = token ?? string.Empty
        });
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _apiClient.PostAsync<object>(
            "api/auth/reset-password",
            new
            {
                Email = model.Email.Trim(),
                model.Token,
                model.NewPassword
            });

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? _localizer["Password reset failed."]);
            return View(model);
        }

        TempData["SuccessMessage"] = _localizer["Password reset successfully. Please sign in with your new password."].Value;
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }
}
