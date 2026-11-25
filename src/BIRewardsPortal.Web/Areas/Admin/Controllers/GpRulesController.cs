using BIRewardsPortal.Web.Data;
using BIRewardsPortal.Web.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BIRewardsPortal.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize]
public class GpRulesController : Controller
{
    private readonly AppDbContext _db;

    public GpRulesController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var rules = await _db.GPConversionRules
            .OrderByDescending(r => r.EffectiveFrom)
            .ToListAsync();
        return View(rules);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(decimal pointsPerBHD, DateOnly effectiveFrom)
    {
        if (pointsPerBHD <= 0)
        {
            ModelState.AddModelError(string.Empty, "Points per BHD must be greater than zero.");
            return RedirectToAction(nameof(Index));
        }

        // Close out whatever rule is currently open-ended, so there is never more
        // than one rule active for a given date.
        var currentlyActive = await _db.GPConversionRules
            .Where(r => r.IsActive && r.EffectiveTo == null)
            .ToListAsync();
        foreach (var r in currentlyActive)
            r.EffectiveTo = effectiveFrom.AddDays(-1);

        var adminId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);

        _db.GPConversionRules.Add(new GPConversionRule
        {
            PointsPerBHD = pointsPerBHD,
            EffectiveFrom = effectiveFrom,
            IsActive = true,
            CreatedBy = adminId,
            CreatedDate = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
