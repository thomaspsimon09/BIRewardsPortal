using BIRewardsPortal.Web.Data;
using BIRewardsPortal.Web.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BIRewardsPortal.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize]
public class VouchersController : Controller
{
    private readonly AppDbContext _db;

    public VouchersController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var vouchers = await _db.Vouchers
            .OrderBy(v => v.Category)
            .ThenBy(v => v.Name)
            .ToListAsync();
        return View(vouchers);
    }

    [HttpGet]
    public IActionResult Create() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string name, string? brand, string category,
        decimal pointsCost, string? imageUrl, int? stockQty)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            ModelState.AddModelError(string.Empty, "Name is required.");
            return View();
        }

        if (pointsCost <= 0)
        {
            ModelState.AddModelError(string.Empty, "Points cost must be greater than zero.");
            return View();
        }

        var adminId = GetCurrentAdminId();

        var voucher = new Voucher
        {
            Name = name.Trim(),
            Brand = string.IsNullOrWhiteSpace(brand) ? null : brand.Trim(),
            Category = string.IsNullOrWhiteSpace(category) ? "General" : category.Trim(),
            PointsCost = pointsCost,
            ImageUrl = string.IsNullOrWhiteSpace(imageUrl) ? null : imageUrl.Trim(),
            StockQty = stockQty,
            IsActive = true,
            CreatedBy = adminId,
            CreatedDate = DateTime.UtcNow
        };
        _db.Vouchers.Add(voucher);

        _db.AuditLog.Add(new AuditLogEntry
        {
            ActorType = "Admin",
            ActorId = adminId,
            Action = "CreateVoucher",
            EntityType = "Voucher",
            Details = $"{voucher.Name} - {voucher.PointsCost} pts."
        });

        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var voucher = await _db.Vouchers.FindAsync(id);
        if (voucher is null) return NotFound();
        return View(voucher);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, string name, string? brand, string category,
        decimal pointsCost, string? imageUrl, int? stockQty)
    {
        var voucher = await _db.Vouchers.FindAsync(id);
        if (voucher is null) return NotFound();

        if (string.IsNullOrWhiteSpace(name))
        {
            ModelState.AddModelError(string.Empty, "Name is required.");
            return View(voucher);
        }

        if (pointsCost <= 0)
        {
            ModelState.AddModelError(string.Empty, "Points cost must be greater than zero.");
            return View(voucher);
        }

        var adminId = GetCurrentAdminId();
        var oldDetails = $"{voucher.Name} - {voucher.PointsCost} pts.";

        voucher.Name = name.Trim();
        voucher.Brand = string.IsNullOrWhiteSpace(brand) ? null : brand.Trim();
        voucher.Category = string.IsNullOrWhiteSpace(category) ? "General" : category.Trim();
        voucher.PointsCost = pointsCost;
        voucher.ImageUrl = string.IsNullOrWhiteSpace(imageUrl) ? null : imageUrl.Trim();
        voucher.StockQty = stockQty;

        _db.AuditLog.Add(new AuditLogEntry
        {
            ActorType = "Admin",
            ActorId = adminId,
            Action = "EditVoucher",
            EntityType = "Voucher",
            EntityId = voucher.VoucherId,
            Details = $"From [{oldDetails}] to [{voucher.Name} - {voucher.PointsCost} pts.]"
        });

        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    // Soft delete, matching the Reseller Suspend/Reactivate pattern - vouchers are
    // never hard-deleted because past PointsLedger rows reference VoucherId, and
    // deleting the row would orphan redemption history.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var voucher = await _db.Vouchers.FindAsync(id);
        if (voucher is null) return NotFound();

        voucher.IsActive = !voucher.IsActive;

        _db.AuditLog.Add(new AuditLogEntry
        {
            ActorType = "Admin",
            ActorId = GetCurrentAdminId(),
            Action = voucher.IsActive ? "ActivateVoucher" : "DeactivateVoucher",
            EntityType = "Voucher",
            EntityId = voucher.VoucherId
        });

        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private int GetCurrentAdminId() =>
        int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);
}
