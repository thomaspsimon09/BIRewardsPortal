using System.Security.Claims;
using BIRewardsPortal.Web.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BIRewardsPortal.Web.Areas.Admin.Controllers;

[Area("Admin")]
public class AccountController : Controller
{
    private readonly AppDbContext _db;
    private readonly PasswordHasher<Data.Entities.AdminUser> _hasher = new();

    public AccountController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string email, string password, string? returnUrl = null)
    {
        var admin = await _db.AdminUsers.FirstOrDefaultAsync(a => a.Email == email && a.Status == "Active");

        if (admin is null || _hasher.VerifyHashedPassword(admin, admin.PasswordHash, password)
                == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(string.Empty, "Incorrect email or password.");
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, admin.AdminUserId.ToString()),
            new(ClaimTypes.Name, admin.FullName),
            new(ClaimTypes.Email, admin.Email),
            new(ClaimTypes.Role, admin.Role)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction("Index", "Resellers");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    // ONE-TIME BOOTSTRAP ONLY. Creates the first SuperAdmin if, and only if,
    // AdminUsers is currently empty - it refuses to run a second time, so it's
    // safe to leave deployed, but delete this action once your first admin
    // exists if you want to be extra sure it's gone.
    //
    // Usage (once): browse to
    //   /Admin/Account/Setup?key=YOUR_SETUP_KEY&email=you@bi-bh.com&password=SomeStrongPassword123!
    // then set Admin:SetupKey to something long/random in user-secrets or an
    // environment variable before deploying - never leave it at a default value.
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Setup(string key, string email, string password,
        [FromServices] IConfiguration config)
    {
        var expectedKey = config["Admin:SetupKey"];
        if (string.IsNullOrEmpty(expectedKey) || key != expectedKey)
            return NotFound(); // deliberately vague - don't reveal this endpoint exists

        if (await _db.AdminUsers.AnyAsync())
            return Content("An admin user already exists. This bootstrap endpoint only runs once.");

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password) || password.Length < 12)
            return Content("Email is required and password must be at least 12 characters.");

        var admin = new Data.Entities.AdminUser
        {
            Email = email,
            FullName = "Initial admin",
            Role = "SuperAdmin",
            Status = "Active",
            CreatedDate = DateTime.UtcNow
        };
        admin.PasswordHash = _hasher.HashPassword(admin, password);

        _db.AdminUsers.Add(admin);
        await _db.SaveChangesAsync();

        return Content($"Admin account created for {email}. You can now log in at /Admin/Account/Login. " +
                        "Set Admin:SetupKey to a new random value (or remove this action) now that it's used.");
    }

    // RESET-PASSWORD BACKDOOR. Not one-time - it will run every time it's called,
    // for any existing admin email, as long as the caller knows the current
    // Admin:SetupKey. That's by design (you'll need it again), but it also means
    // this is the single most sensitive endpoint in the app: anyone who learns
    // the setup key can take over any admin account. Treat the setup key like a
    // password, rotate it after every use, and consider deleting this action
    // once a proper self-service change-password/forgot-password flow exists.
    //
    // Usage: browse to
    //   /Admin/Account/ResetPassword?key=YOUR_SETUP_KEY&email=you@bi-bh.com&newPassword=SomeStrongPassword123!
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> ResetPassword(string key, string email, string newPassword,
        [FromServices] IConfiguration config)
    {
        var expectedKey = config["Admin:SetupKey"];
        if (string.IsNullOrEmpty(expectedKey) || key != expectedKey)
            return NotFound(); // deliberately vague - don't reveal this endpoint exists

        var admin = await _db.AdminUsers.FirstOrDefaultAsync(a => a.Email == email);
        if (admin is null)
            return Content("No admin user found with that email.");

        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 12)
            return Content("Password must be at least 12 characters.");

        admin.PasswordHash = _hasher.HashPassword(admin, newPassword);
        await _db.SaveChangesAsync();

        return Content($"Password reset for {email}. You can now log in at /Admin/Account/Login. " +
                        "Rotate Admin:SetupKey to a new value now that it's been used.");
    }
}
