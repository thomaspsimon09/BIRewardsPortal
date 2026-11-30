using System.Security.Claims;
using BIRewardsPortal.Web.Data;
using BIRewardsPortal.Web.Data.Entities;
using BIRewardsPortal.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BIRewardsPortal.Web.Controllers;

[AllowAnonymous]
public class AccountController : Controller
{
    private readonly AppDbContext _db;
    private readonly OtpService _otp;
    private readonly PasswordResetService _passwordReset;
    private readonly IPasswordHasher<Reseller> _hasher;
    private readonly IConfiguration _config;

    public AccountController(AppDbContext db, OtpService otp, PasswordResetService passwordReset,
        IPasswordHasher<Reseller> hasher, IConfiguration config)
    {
        _db = db;
        _otp = otp;
        _passwordReset = passwordReset;
        _hasher = hasher;
        _config = config;
    }

    [HttpGet]
    public IActionResult Register() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(string companyName, string email, string phoneNumber,
        string password, string confirmPassword)
    {
        companyName = (companyName ?? string.Empty).Trim();
        email = (email ?? string.Empty).Trim().ToLowerInvariant();
        phoneNumber = (phoneNumber ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(companyName))
            ModelState.AddModelError(nameof(companyName), "Company name is required.");
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
            ModelState.AddModelError(nameof(email), "A valid email is required.");
        if (string.IsNullOrWhiteSpace(phoneNumber))
            ModelState.AddModelError(nameof(phoneNumber), "A mobile number is required.");
        if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
            ModelState.AddModelError(nameof(password), "Password must be at least 8 characters.");
        if (password != confirmPassword)
            ModelState.AddModelError(nameof(confirmPassword), "Passwords do not match.");

        if (ModelState.IsValid && await _db.Resellers.AnyAsync(r => r.Email == email))
            ModelState.AddModelError(nameof(email), "An account with this email already exists.");

        if (!ModelState.IsValid) return View();

        var reseller = new Reseller
        {
            CompanyName = companyName,
            Email = email,
            PhoneNumber = phoneNumber,
            PhoneVerified = false,
            EmailVerified = false,
            Status = "Pending",
            CreatedDate = DateTime.UtcNow
        };
        reseller.PasswordHash = _hasher.HashPassword(reseller, password);

        try
        {
            _db.Resellers.Add(reseller);
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(nameof(email), "An account with this email already exists.");
            return View();
        }

        // TESTING BYPASSES - see Otp:SkipForTesting / Otp:SkipEmailForTesting in appsettings.json.
        // Startup logs a warning whenever either is on. Both must be false before any real
        // reseller registers.
        var smsSkip = _config.GetValue<bool>("Otp:SkipForTesting");
        var emailSkip = _config.GetValue<bool>("Otp:SkipEmailForTesting");

        if (smsSkip) reseller.PhoneVerified = true;
        if (emailSkip) reseller.EmailVerified = true;
        if (smsSkip || emailSkip) await _db.SaveChangesAsync();

        return await StartNextVerificationStepAsync(reseller);
    }

    // Phone is verified before email (matches the original single-step flow's ordering).
    // Once both are verified (or bypassed), registration is submitted for admin approval.
    private async Task<IActionResult> StartNextVerificationStepAsync(Reseller reseller)
    {
        if (!reseller.PhoneVerified)
        {
            var (sent, error) = await _otp.SendSmsAsync(reseller.ResellerId, reseller.PhoneNumber);
            if (!sent) TempData["OtpError"] = error;
            return RedirectToAction(nameof(VerifyOtp), new { resellerId = reseller.ResellerId, channel = "sms" });
        }

        if (!reseller.EmailVerified)
        {
            var (sent, error) = await _otp.SendEmailAsync(reseller.ResellerId, reseller.Email);
            if (!sent) TempData["OtpError"] = error;
            return RedirectToAction(nameof(VerifyOtp), new { resellerId = reseller.ResellerId, channel = "email" });
        }

        return View("RegisterSubmitted");
    }

    [HttpGet]
    public async Task<IActionResult> VerifyOtp(int resellerId, string channel)
    {
        var reseller = await _db.Resellers.FindAsync(resellerId);
        if (reseller is null) return RedirectToAction(nameof(Login));

        var isPhone = IsPhoneChannel(channel);
        var alreadyVerified = isPhone ? reseller.PhoneVerified : reseller.EmailVerified;
        if (alreadyVerified) return await StartNextVerificationStepAsync(reseller);

        ViewBag.ResellerId = resellerId;
        ViewBag.Channel = isPhone ? "sms" : "email";
        ViewBag.Destination = isPhone ? MaskPhone(reseller.PhoneNumber) : MaskEmail(reseller.Email);
        ViewBag.OtpError = TempData["OtpError"];
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VerifyOtp(int resellerId, string channel, string code)
    {
        var reseller = await _db.Resellers.FindAsync(resellerId);
        if (reseller is null) return RedirectToAction(nameof(Register));

        var isPhone = IsPhoneChannel(channel);
        var channelEnum = isPhone ? OtpChannel.Sms : OtpChannel.Email;
        var result = await _otp.VerifyAsync(resellerId, channelEnum, code ?? string.Empty);

        if (result == OtpCheckResult.Approved)
        {
            if (isPhone) reseller.PhoneVerified = true; else reseller.EmailVerified = true;
            await _db.SaveChangesAsync();
            return await StartNextVerificationStepAsync(reseller);
        }

        ViewBag.OtpError = result switch
        {
            OtpCheckResult.IncorrectCode => "That code is incorrect. Please try again.",
            OtpCheckResult.Expired => "That code has expired. Request a new one below.",
            OtpCheckResult.TooManyAttempts => "Too many incorrect attempts. Request a new code below.",
            OtpCheckResult.NotFound => "No active code found. Request a new one below.",
            _ => "Something went wrong. Request a new code below."
        };
        ViewBag.ResellerId = resellerId;
        ViewBag.Channel = isPhone ? "sms" : "email";
        ViewBag.Destination = isPhone ? MaskPhone(reseller.PhoneNumber) : MaskEmail(reseller.Email);
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResendOtp(int resellerId, string channel)
    {
        var reseller = await _db.Resellers.FindAsync(resellerId);
        if (reseller is null) return RedirectToAction(nameof(Register));

        var isPhone = IsPhoneChannel(channel);
        var (sent, error) = isPhone
            ? await _otp.SendSmsAsync(resellerId, reseller.PhoneNumber)
            : await _otp.SendEmailAsync(resellerId, reseller.Email);

        TempData["OtpError"] = sent ? "A new code has been sent." : error;
        return RedirectToAction(nameof(VerifyOtp), new { resellerId, channel = isPhone ? "sms" : "email" });
    }

    [HttpGet]
    public IActionResult Login() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string email, string password)
    {
        email = (email ?? string.Empty).Trim().ToLowerInvariant();
        var reseller = await _db.Resellers.FirstOrDefaultAsync(r => r.Email == email);

        const string dummyHash = "AQAAAAIAAYagAAAAEDUMMYZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZA==";
        var hashToCheck = reseller?.PasswordHash ?? dummyHash;
        var verifyResult = _hasher.VerifyHashedPassword(reseller ?? new Reseller(), hashToCheck, password ?? string.Empty);

        if (reseller is null || verifyResult == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(string.Empty, "Invalid username or password.");
            return View();
        }

        if (reseller.Status == "Suspended")
        {
            ModelState.AddModelError(string.Empty, "Please contact iPoint support as your account has been temporarily suspended.");
            return View();
        }

        if (reseller.Status != "Approved")
        {
            ModelState.AddModelError(string.Empty, "Your request has not been approved yet. Please contact iPoint support.");
            return View();
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, reseller.ResellerId.ToString()),
            new(ClaimTypes.Email, reseller.Email),
            new(ClaimTypes.Name, reseller.CompanyName),
            new(ClaimTypes.Role, "Reseller")
        };
        var identity = new ClaimsIdentity(claims, "Reseller");
        await HttpContext.SignInAsync("Reseller", new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = true });

        return RedirectToAction("Index", "Home", new { area = "" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync("Reseller");
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult ForgotPassword() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(string email)
    {
        email = (email ?? string.Empty).Trim().ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
        {
            ModelState.AddModelError(nameof(email), "A valid email is required.");
            return View();
        }

        var reseller = await _db.Resellers.FirstOrDefaultAsync(r => r.Email == email);

        // Deliberately identical response whether or not the account exists - same
        // enumeration-safety reasoning as Login's timing-safe check. The response must
        // not reveal which email addresses are registered.
        if (reseller is not null)
        {
            await _passwordReset.RequestResetAsync(reseller.ResellerId, reseller.Email);
        }

        ViewBag.Email = email;
        return View("ForgotPasswordSubmitted");
    }

    [HttpGet]
    public IActionResult ResetPassword(string email)
    {
        ViewBag.Email = email;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(string email, string code, string newPassword, string confirmPassword)
    {
        email = (email ?? string.Empty).Trim().ToLowerInvariant();
        ViewBag.Email = email;

        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 8)
            ModelState.AddModelError(nameof(newPassword), "Password must be at least 8 characters.");
        if (newPassword != confirmPassword)
            ModelState.AddModelError(nameof(confirmPassword), "Passwords do not match.");

        var reseller = await _db.Resellers.FirstOrDefaultAsync(r => r.Email == email);

        // Generic "invalid code" whether the account doesn't exist or the code is wrong/
        // expired - never reveal which case it was.
        if (reseller is null)
        {
            ModelState.AddModelError(string.Empty, "That code is invalid or has expired.");
            return View();
        }

        if (!ModelState.IsValid) return View();

        var result = await _passwordReset.VerifyAsync(reseller.ResellerId, code ?? string.Empty);
        if (result != PasswordResetCheckResult.Approved)
        {
            ModelState.AddModelError(string.Empty, result switch
            {
                PasswordResetCheckResult.Expired => "That code has expired. Request a new one.",
                PasswordResetCheckResult.TooManyAttempts => "Too many incorrect attempts. Request a new code.",
                _ => "That code is invalid or has expired."
            });
            return View();
        }

        reseller.PasswordHash = _hasher.HashPassword(reseller, newPassword);
        await _db.SaveChangesAsync();
        await _passwordReset.MarkUsedAsync(reseller.ResellerId);

        TempData["Message"] = "Your password has been reset. Please log in.";
        return RedirectToAction(nameof(Login));
    }

    private static bool IsPhoneChannel(string? channel) =>
        string.Equals(channel, "sms", StringComparison.OrdinalIgnoreCase);

    private static string MaskEmail(string email)
    {
        var at = email.IndexOf('@');
        if (at <= 2) return email;
        var prefixLen = Math.Min(2, at - 1);
        var maskLen = Math.Max(at - prefixLen - 1, 1);
        return email[..prefixLen] + new string('*', maskLen) + email[(at - 1)..];
    }

    private static string MaskPhone(string phone)
    {
        if (phone.Length <= 4) return phone;
        return new string('*', phone.Length - 4) + phone[^4..];
    }
}