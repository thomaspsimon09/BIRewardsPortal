using BIRewardsPortal.Web.Data;
using BIRewardsPortal.Web.Data.Entities;
using BIRewardsPortal.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BIRewardsPortal.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize]
public class RedemptionsController : Controller
{
    private readonly AppDbContext _db;
    private readonly IEmailSender _emailSender;

    public RedemptionsController(AppDbContext db, IEmailSender emailSender)
    {
        _db = db;
        _emailSender = emailSender;
    }

    public async Task<IActionResult> Index(string? statusFilter = "Pending")
    {
        var query = _db.PointsLedger.Where(l => l.SourceType == "Redemption").AsQueryable();
        if (!string.IsNullOrEmpty(statusFilter))
            query = query.Where(l => l.Status == statusFilter);

        var entries = await query.OrderByDescending(l => l.CreatedDate).ToListAsync();

        var resellerIds = entries.Select(e => e.ResellerId).Distinct().ToList();
        var voucherIds = entries.Where(e => e.VoucherId.HasValue).Select(e => e.VoucherId!.Value).Distinct().ToList();

        var resellers = await _db.Resellers.Where(r => resellerIds.Contains(r.ResellerId)).ToDictionaryAsync(r => r.ResellerId);
        var vouchers = await _db.Vouchers.Where(v => voucherIds.Contains(v.VoucherId)).ToDictionaryAsync(v => v.VoucherId);

        var rows = entries.Select(e => new RedemptionRow
        {
            LedgerId = e.LedgerId,
            ResellerCompanyName = resellers.TryGetValue(e.ResellerId, out var r) ? r.CompanyName : "(unknown)",
            VoucherName = e.VoucherId.HasValue && vouchers.TryGetValue(e.VoucherId.Value, out var v) ? v.Name : "(voucher deleted)",
            PointsAmount = e.PointsAmount,
            Status = e.Status,
            CreatedDate = e.CreatedDate,
            Notes = e.Notes
        }).ToList();

        ViewBag.StatusFilter = statusFilter;
        return View(rows);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var entry = await _db.PointsLedger.FindAsync(id);
        if (entry is null || entry.SourceType != "Redemption" || entry.Status != "Pending")
            return RedirectToAction(nameof(Index));

        entry.Status = "Approved";

        var voucher = entry.VoucherId.HasValue ? await _db.Vouchers.FindAsync(entry.VoucherId.Value) : null;
        var reseller = await _db.Resellers.FindAsync(entry.ResellerId);

        _db.AuditLog.Add(new AuditLogEntry
        {
            ActorType = "Admin",
            ActorId = GetCurrentAdminId(),
            Action = "ApproveRedemption",
            EntityType = "PointsLedgerEntry",
            EntityId = entry.LedgerId,
            Details = $"Approved redemption of {voucher?.Name ?? "voucher"} for {-entry.PointsAmount} pts."
        });

        await _db.SaveChangesAsync();

        if (reseller is not null)
        {
            _db.Notifications.Add(new Notification
            {
                ResellerId = reseller.ResellerId,
                Title = "Redemption approved",
                Body = $"Your redemption request for {voucher?.Name ?? "a voucher"} has been approved.",
                Category = "Approval"
            });
            await _db.SaveChangesAsync();

            try
            {
                await _emailSender.SendAsync(reseller.Email, "Your iPoint Rewards redemption was approved",
                    $"<p>Hi {reseller.CompanyName},</p><p>Your redemption request for <strong>{voucher?.Name ?? "a voucher"}</strong> ({-entry.PointsAmount:N0} points) has been approved.</p><p>Thank you for being a valued iPoint Rewards partner.</p>");
            }
            catch
            {
                // Email failure should not block the approval itself - the in-app
                // Notification row above still records it. SmtpEmailSender logs the error.
            }
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id)
    {
        var entry = await _db.PointsLedger.FindAsync(id);
        if (entry is null || entry.SourceType != "Redemption" || entry.Status != "Pending")
            return RedirectToAction(nameof(Index));

        entry.Status = "Rejected";

        var voucher = entry.VoucherId.HasValue ? await _db.Vouchers.FindAsync(entry.VoucherId.Value) : null;

        // Release the stock reserved at request time, since the redemption never happened.
        if (voucher is not null && voucher.StockQty is not null)
            voucher.StockQty += 1;

        var reseller = await _db.Resellers.FindAsync(entry.ResellerId);

        _db.AuditLog.Add(new AuditLogEntry
        {
            ActorType = "Admin",
            ActorId = GetCurrentAdminId(),
            Action = "RejectRedemption",
            EntityType = "PointsLedgerEntry",
            EntityId = entry.LedgerId,
            Details = $"Rejected redemption of {voucher?.Name ?? "voucher"} for {-entry.PointsAmount} pts."
        });

        await _db.SaveChangesAsync();

        if (reseller is not null)
        {
            _db.Notifications.Add(new Notification
            {
                ResellerId = reseller.ResellerId,
                Title = "Redemption rejected",
                Body = $"Your redemption request for {voucher?.Name ?? "a voucher"} was not approved. Your points have been returned to your available balance.",
                Category = "Approval"
            });
            await _db.SaveChangesAsync();

            try
            {
                await _emailSender.SendAsync(reseller.Email, "Your iPoint Rewards redemption request",
                    $"<p>Hi {reseller.CompanyName},</p><p>Your redemption request for <strong>{voucher?.Name ?? "a voucher"}</strong> ({-entry.PointsAmount:N0} points) could not be approved. Your points remain available in your balance.</p><p>Contact iPoint support if you have questions.</p>");
            }
            catch
            {
                // See note in Approve().
            }
        }

        return RedirectToAction(nameof(Index));
    }

    private int GetCurrentAdminId() =>
        int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);
}

public class RedemptionRow
{
    public int LedgerId { get; set; }
    public string ResellerCompanyName { get; set; } = string.Empty;
    public string VoucherName { get; set; } = string.Empty;
    public decimal PointsAmount { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedDate { get; set; }
    public string? Notes { get; set; }
}
