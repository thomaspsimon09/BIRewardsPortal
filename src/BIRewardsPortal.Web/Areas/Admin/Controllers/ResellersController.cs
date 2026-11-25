using BIRewardsPortal.Web.Data;
using BIRewardsPortal.Web.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BIRewardsPortal.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize]
public class ResellersController : Controller
{
    private readonly AppDbContext _db;

    public ResellersController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? statusFilter = null)
    {
        var query = _db.Resellers.AsQueryable();
        if (!string.IsNullOrEmpty(statusFilter))
            query = query.Where(r => r.Status == statusFilter);

        var resellers = await query.OrderByDescending(r => r.CreatedDate).ToListAsync();
        ViewBag.StatusFilter = statusFilter;
        return View(resellers);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var reseller = await _db.Resellers.FindAsync(id);
        if (reseller is null) return NotFound();

        reseller.Status = "Approved";
        reseller.ApprovedBy = GetCurrentAdminId();
        reseller.ApprovedDate = DateTime.UtcNow;

        _db.AuditLog.Add(new AuditLogEntry
        {
            ActorType = "Admin",
            ActorId = GetCurrentAdminId(),
            Action = "ApproveReseller",
            EntityType = "Reseller",
            EntityId = reseller.ResellerId
        });

        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Suspend(int id)
    {
        var reseller = await _db.Resellers.FindAsync(id);
        if (reseller is null) return NotFound();

        reseller.Status = "Suspended";

        _db.AuditLog.Add(new AuditLogEntry
        {
            ActorType = "Admin",
            ActorId = GetCurrentAdminId(),
            Action = "SuspendReseller",
            EntityType = "Reseller",
            EntityId = reseller.ResellerId
        });

        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private int GetCurrentAdminId() =>
        int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);
}
