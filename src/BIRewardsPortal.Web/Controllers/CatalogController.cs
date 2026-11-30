using System.Security.Claims;
using BIRewardsPortal.Web.Data;
using BIRewardsPortal.Web.Data.Entities;
using BIRewardsPortal.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BIRewardsPortal.Web.Controllers;

[Authorize(AuthenticationSchemes = "Reseller")]
public class CatalogController : Controller
{
    private readonly AppDbContext _db;
    private readonly PointsBalanceService _balanceService;

    public CatalogController(AppDbContext db, PointsBalanceService balanceService)
    {
        _db = db;
        _balanceService = balanceService;
    }

    public async Task<IActionResult> Index()
    {
        var resellerId = GetCurrentResellerId();
        var balance = await _balanceService.GetAvailableBalanceAsync(resellerId);

        var vouchers = await _db.Vouchers
            .Where(v => v.IsActive && (v.StockQty == null || v.StockQty > 0))
            .OrderBy(v => v.Category)
            .ThenBy(v => v.Name)
            .ToListAsync();

        return View(new CatalogViewModel { PointsBalance = balance, Vouchers = vouchers });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Redeem(int voucherId)
    {
        var resellerId = GetCurrentResellerId();
        var voucher = await _db.Vouchers.FindAsync(voucherId);
        if (voucher is null || !voucher.IsActive)
        {
            TempData["Error"] = "This voucher is no longer available.";
            return RedirectToAction(nameof(Index));
        }

        if (voucher.StockQty is not null && voucher.StockQty <= 0)
        {
            TempData["Error"] = "This voucher is out of stock.";
            return RedirectToAction(nameof(Index));
        }

        var balance = await _balanceService.GetAvailableBalanceAsync(resellerId);
        if (balance < voucher.PointsCost)
        {
            TempData["Error"] = "You don't have enough points for this voucher.";
            return RedirectToAction(nameof(Index));
        }

        // Reserve stock immediately - mirrors the points reservation logic in
        // PointsBalanceService: without this, two pending requests could both
        // get approved against the same single remaining unit. This is a plain
        // check-then-decrement, not protected against a genuine simultaneous
        // double-submit (no rowversion/concurrency token on Voucher) - acceptable
        // at this app's volume, but a known gap if that changes.
        if (voucher.StockQty is not null)
            voucher.StockQty -= 1;

        _db.PointsLedger.Add(new PointsLedgerEntry
        {
            ResellerId = resellerId,
            SourceType = "Redemption",
            VoucherId = voucher.VoucherId,
            PointsAmount = -voucher.PointsCost,
            Status = "Pending",
            Notes = $"Redemption request for {voucher.Name}",
            // CreatedBy normally holds the AdminUserId who posted a ledger row elsewhere
            // in this table (SOA approval, manual adjustment). A redemption is reseller
            // self-service, so there is no admin actor at request time - CreatedBy is set
            // to the requesting ResellerId instead. Do not join this column to AdminUsers
            // for SourceType == "Redemption" rows.
            CreatedBy = resellerId,
            CreatedDate = DateTime.UtcNow
        });

        _db.AuditLog.Add(new AuditLogEntry
        {
            ActorType = "Reseller",
            ActorId = resellerId,
            Action = "RequestRedemption",
            EntityType = "Voucher",
            EntityId = voucher.VoucherId,
            Details = $"Requested {voucher.Name} for {voucher.PointsCost} pts."
        });

        await _db.SaveChangesAsync();
        TempData["Success"] = $"Your redemption request for {voucher.Name} has been submitted and is awaiting approval.";
        return RedirectToAction(nameof(Index));
    }

    private int GetCurrentResellerId() =>
        int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
}

public class CatalogViewModel
{
    public decimal PointsBalance { get; set; }
    public List<Voucher> Vouchers { get; set; } = new();
}
