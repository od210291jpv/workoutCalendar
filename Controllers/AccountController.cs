using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using WorkoutCalendar.DTOs.Auth;
using WorkoutCalendar.Models;

namespace WorkoutCalendar.Controllers;

/// <summary>
/// Authentication endpoints (Register / Login / Logout / AccessDenied).
/// </summary>
public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ILogger<AccountController> _logger;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ILogger<AccountController> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _logger = logger;
    }

    // ------------------------------------------------------------------
    //  REGISTER
    // ------------------------------------------------------------------

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Register(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View(new RegisterDto());
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterDto model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Enforce password strength explicitly (min 8, upper, lower, digit).
        if (!IsPasswordStrong(model.Password))
        {
            ModelState.AddModelError(nameof(model.Password),
                "Password must be at least 8 characters and contain an uppercase letter, a lowercase letter and a digit.");
            return View(model);
        }

        var user = new ApplicationUser
        {
            UserName = model.Username,
            Email = model.Email,
            FullName = model.Username,
            EmailConfirmed = true,
            CreatedAt = DateTime.UtcNow
        };

        var createResult = await _userManager.CreateAsync(user, model.Password);
        if (!createResult.Succeeded)
        {
            foreach (var error in createResult.Errors)
            {
                if (error.Code == "DuplicateUserName")
                    ModelState.AddModelError(nameof(model.Username), "That username is already taken.");
                else if (error.Code == "DuplicateEmail")
                    ModelState.AddModelError(nameof(model.Email), "An account with that email already exists.");
                else
                    ModelState.AddModelError(string.Empty, error.Description);
            }
            return View(model);
        }

        // Auto-login after successful registration.
        await _signInManager.SignInAsync(user, isPersistent: false);
        _logger.LogInformation("New user registered: {Username}", user.UserName);
        TempData["SuccessMessage"] = $"Welcome, {user.UserName}! Your account has been created.";

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction("Index", "Workout");
    }

    // ------------------------------------------------------------------
    //  LOGIN
    // ------------------------------------------------------------------

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        // If already signed in, go straight to the app.
        if (_signInManager.IsSignedIn(User))
        {
            return RedirectToAction("Index", "Workout");
        }

        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginDto { RememberMe = true });
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginDto model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await _userManager.FindByEmailAsync(model.Email)
                  ?? await _userManager.FindByNameAsync(model.Email);

        if (user == null)
        {
            // Do not reveal whether the account exists.
            ModelState.AddModelError(string.Empty, "Invalid login attempt.");
            return View(model);
        }

        var signInResult = await _signInManager.PasswordSignInAsync(
            user, model.Password, model.RememberMe, lockoutOnFailure: true);

        if (signInResult.Succeeded)
        {
            _logger.LogInformation("User signed in: {Username}", user.UserName);
            TempData["SuccessMessage"] = $"Welcome back, {user.UserName}!";

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Index", "Workout");
        }

        if (signInResult.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "This account has been locked out due to too many failed login attempts. Try again later.");
            return View(model);
        }

        ModelState.AddModelError(string.Empty, "Invalid login attempt.");
        return View(model);
    }

    // ------------------------------------------------------------------
    //  LOGOUT
    // ------------------------------------------------------------------

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        _logger.LogInformation("User signed out.");
        return RedirectToAction("Login", "Account");
    }

    // ------------------------------------------------------------------
    //  PROFILE
    // ------------------------------------------------------------------

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return NotFound();

        var model = new ProfileDto
        {
            FullName = user.FullName ?? user.UserName!,
            Goal = user.Goal,
            TargetWeightKg = user.TargetWeightKg,
            AiHostIp = user.AiHostIp,
            AiModel = user.AiModel
        };

        return View(model);
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(ProfileDto model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await _userManager.GetUserAsync(User);
        if (user == null) return NotFound();

        user.FullName = model.FullName;
        user.Goal = model.Goal;
        user.TargetWeightKg = model.TargetWeightKg;
        user.AiHostIp = model.AiHostIp;
        user.AiModel = model.AiModel;

        var result = await _userManager.UpdateAsync(user);
        if (result.Succeeded)
        {
            TempData["SuccessMessage"] = "Profile updated successfully.";
            return RedirectToAction(nameof(Profile));
        }

        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }

        return View(model);
    }

    // ------------------------------------------------------------------
    //  ACCESS DENIED
    // ------------------------------------------------------------------

    [AllowAnonymous]
    [HttpGet]
    public IActionResult AccessDenied() => View();

    // ------------------------------------------------------------------
    //  HELPERS
    // ------------------------------------------------------------------

    private static bool IsPasswordStrong(string password)
    {
        if (string.IsNullOrEmpty(password) || password.Length < 8)
        {
            return false;
        }

        return password.Any(char.IsUpper)
            && password.Any(char.IsLower)
            && password.Any(char.IsDigit);
    }
}
