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

    // GET: shows the pending reseller's self-reported details alongside a dropdown
    // of known NAV customers, so an admin can bind the account to the correct real
    // NAV code before approving it. Replaces the old one-click Approve button -
    // approving without this step would leave NavCustomerCode unset/wrong, which
    // breaks SOA matching for every future invoice this reseller generates.
    [HttpGet]
    public async Task<IActionResult> ApproveForm(int id)
    {
        var reseller = await _db.Resellers.FindAsync(id);
        if (reseller is null) return NotFound();

        if (reseller.Status != "Pending")
            return RedirectToAction(nameof(Index));

        ViewBag.NavCustomers = await _db.NavCustomers
            .OrderBy(n => n.NavCustomerName)
            .ToListAsync();

        return View("Approve", reseller);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id, int navCustomerId)
    {
        var reseller = await _db.Resellers.FindAsync(id);
        if (reseller is null) return NotFound();

        var navCustomer = await _db.NavCustomers.FindAsync(navCustomerId);
        if (navCustomer is null)
        {
            ModelState.AddModelError(string.Empty, "Please select a valid NAV customer before approving.");
            ViewBag.NavCustomers = await _db.NavCustomers.OrderBy(n => n.NavCustomerName).ToListAsync();
            return View("Approve", reseller);
        }

        // The admin's selection is authoritative - it overwrites whatever the
        // reseller typed as their company name at registration with the real
        // NAV name, and binds the account to the real NAV code. This is the one
        // point in the whole system where that binding gets created, so get it
        // right here rather than relying on self-reported data anywhere else.
        reseller.NavCustomerCode = navCustomer.NavCustomerCode;
        reseller.CompanyName = navCustomer.NavCustomerName;
        reseller.Status = "Approved";
        reseller.ApprovedBy = GetCurrentAdminId();
        reseller.ApprovedDate = DateTime.UtcNow;

        _db.AuditLog.Add(new AuditLogEntry
        {
            ActorType = "Admin",
            ActorId = GetCurrentAdminId(),
            Action = "ApproveReseller",
            EntityType = "Reseller",
            EntityId = reseller.ResellerId,
            Details = $"Bound to NAV code {navCustomer.NavCustomerCode} ({navCustomer.NavCustomerName})."
        });

        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    // GET: lets an admin re-bind an already-Approved reseller's NavCustomerCode/
    // CompanyName when the original Approve binding was wrong (wrong NAV customer
    // picked, or the NavCustomers reference row itself was wrong at the time).
    // Approve() above is the only place a NEW binding gets created; this is purely
    // for correcting an existing one. Restricted to Approved resellers - Pending
    // goes through ApproveForm/Approve, and a Suspended reseller should be
    // Reactivated (not re-bound) before anyone touches its NAV code.
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var reseller = await _db.Resellers.FindAsync(id);
        if (reseller is null) return NotFound();

        if (reseller.Status != "Approved")
            return RedirectToAction(nameof(Index));

        ViewBag.NavCustomers = await _db.NavCustomers
            .OrderBy(n => n.NavCustomerName)
            .ToListAsync();

        return View(reseller);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, int navCustomerId)
    {
        var reseller = await _db.Resellers.FindAsync(id);
        if (reseller is null) return NotFound();

        if (reseller.Status != "Approved")
            return RedirectToAction(nameof(Index));

        var navCustomer = await _db.NavCustomers.FindAsync(navCustomerId);
        if (navCustomer is null)
        {
            ModelState.AddModelError(string.Empty, "Please select a valid NAV customer.");
            ViewBag.NavCustomers = await _db.NavCustomers.OrderBy(n => n.NavCustomerName).ToListAsync();
            return View(reseller);
        }

        var oldNavCode = reseller.NavCustomerCode;
        var oldCompanyName = reseller.CompanyName;

        reseller.NavCustomerCode = navCustomer.NavCustomerCode;
        reseller.CompanyName = navCustomer.NavCustomerName;

        _db.AuditLog.Add(new AuditLogEntry
        {
            ActorType = "Admin",
            ActorId = GetCurrentAdminId(),
            Action = "EditResellerNavBinding",
            EntityType = "Reseller",
            EntityId = reseller.ResellerId,
            Details = $"Re-bound from {oldNavCode} ({oldCompanyName}) to {navCustomer.NavCustomerCode} ({navCustomer.NavCustomerName})."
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

    // Only moves a Suspended reseller back to Approved - this is a reinstatement,
    // not a re-approval, so it deliberately does NOT touch NavCustomerCode/CompanyName
    // (those stay exactly as they were bound at the original Approve). Calling this
    // on a Pending or already-Approved row is a no-op redirect rather than an error,
    // mirroring ApproveForm's existing guard pattern.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reactivate(int id)
    {
        var reseller = await _db.Resellers.FindAsync(id);
        if (reseller is null) return NotFound();

        if (reseller.Status != "Suspended")
            return RedirectToAction(nameof(Index));

        reseller.Status = "Approved";

        _db.AuditLog.Add(new AuditLogEntry
        {
            ActorType = "Admin",
            ActorId = GetCurrentAdminId(),
            Action = "ReactivateReseller",
            EntityType = "Reseller",
            EntityId = reseller.ResellerId
        });

        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private int GetCurrentAdminId() =>
        int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);
}
