using BIRewardsPortal.Web.Data;
using BIRewardsPortal.Web.Data.Entities;
using BIRewardsPortal.Web.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Default")
        ?? throw new InvalidOperationException("ConnectionStrings:Default is not configured.")));

builder.Services.Configure<TwilioOptions>(builder.Configuration.GetSection("Twilio"));
builder.Services.AddScoped<ISmsProvider, TwilioSmsProvider>();

builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection("Smtp"));
builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();

builder.Services.AddScoped<OtpService>();
builder.Services.AddScoped<PasswordResetService>();
builder.Services.AddScoped<SoaImportService>();

builder.Services.AddScoped<IPasswordHasher<Reseller>, PasswordHasher<Reseller>>();

const string AdminScheme = CookieAuthenticationDefaults.AuthenticationScheme; // "Cookies"
const string ResellerScheme = "Reseller";

builder.Services.AddAuthentication(AdminScheme)
    .AddCookie(AdminScheme, options =>
    {
        options.LoginPath = "/Admin/Account/Login";
        options.AccessDeniedPath = "/Admin/Account/Login";
        options.Cookie.Name = "BIRewards.Admin";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    })
    .AddCookie(ResellerScheme, options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/Login";
        options.Cookie.Name = "BIRewards.Reseller";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.ExpireTimeSpan = TimeSpan.FromDays(30);
        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization();
builder.Services.AddControllersWithViews();

var app = builder.Build();

if (app.Configuration.GetValue<bool>("Otp:SkipForTesting"))
{
    app.Logger.LogWarning(
        "Otp:SkipForTesting is TRUE - phone/SMS OTP verification is being bypassed for ALL reseller " +
        "registrations. This must be set back to false before any real reseller registers.");
}

if (app.Configuration.GetValue<bool>("Otp:SkipEmailForTesting"))
{
    app.Logger.LogWarning(
        "Otp:SkipEmailForTesting is TRUE - email OTP verification is being bypassed for ALL reseller " +
        "registrations. This must be set back to false before any real reseller registers.");
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
