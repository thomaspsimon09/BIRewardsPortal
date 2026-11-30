using System.Security.Claims;
using BIRewardsPortal.Web.Data;
using BIRewardsPortal.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BIRewardsPortal.Web.Controllers;

// Root placeholder for anonymous visitors. A logged-in reseller (Reseller
// cookie scheme) sees the Dashboard view instead - see Index() below.
public class HomeController : Controller
{
    private readonly AppDbContext _db;
    private readonly PointsBalanceService _balanceService;

    public HomeController(AppDbContext db, PointsBalanceService balanceService)
    {
        _db = db;
        _balanceService = balanceService;
    }

    public async Task<IActionResult> Index()
    {
        var authResult = await HttpContext.AuthenticateAsync("Reseller");
        if (!authResult.Succeeded || authResult.Principal is null)
            return View(); // existing anonymous landing page, unchanged

        var resellerId = int.Parse(authResult.Principal.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var reseller = await _db.Resellers.FindAsync(resellerId);
        if (reseller is null)
        {
            // Cookie refers to a reseller that no longer exists - treat as logged out.
            await HttpContext.SignOutAsync("Reseller");
            return View();
        }

        // Available balance = Approved rows + still-Pending Redemption rows (reserved).
        // See PointsBalanceService for why Pending BaseGP/CampaignBonus rows do NOT
        // count here - only approved earnings are spendable.
        var pointsBalance = await _balanceService.GetAvailableBalanceAsync(resellerId);

        var recentEntries = await _db.PointsLedger
            .Where(l => l.ResellerId == resellerId)
            .OrderByDescending(l => l.CreatedDate)
            .Take(10)
            .Select(l => new LedgerEntryRow
            {
                CreatedDate = l.CreatedDate,
                SourceType = l.SourceType,
                PointsAmount = l.PointsAmount,
                Status = l.Status,
                Notes = l.Notes
            })
            .ToListAsync();

        var model = new ResellerDashboardViewModel
        {
            CompanyName = reseller.CompanyName,
            NavCustomerCode = reseller.NavCustomerCode,
            PointsBalance = pointsBalance,
            RecentEntries = recentEntries
        };

        return View("Dashboard", model);
    }

    public IActionResult Error() => Content("Something went wrong. Please contact support.");
}

public class ResellerDashboardViewModel
{
    public string CompanyName { get; set; } = string.Empty;
    public string NavCustomerCode { get; set; } = string.Empty;
    public decimal PointsBalance { get; set; }
    public List<LedgerEntryRow> RecentEntries { get; set; } = new();
}

public class LedgerEntryRow
{
    public DateTime CreatedDate { get; set; }
    public string SourceType { get; set; } = string.Empty;
    public decimal PointsAmount { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Notes { get; set; }
}