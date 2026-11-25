using BIRewardsPortal.Web.Data;
using BIRewardsPortal.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BIRewardsPortal.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize]
public class SoaImportController : Controller
{
    private readonly AppDbContext _db;
    private readonly SoaImportService _importService;

    public SoaImportController(AppDbContext db, SoaImportService importService)
    {
        _db = db;
        _importService = importService;
    }

    public async Task<IActionResult> Index()
    {
        var batches = await _db.SoaBatches
            .OrderByDescending(b => b.UploadedDate)
            .ToListAsync();
        return View(batches);
    }

    [HttpGet]
    public IActionResult Upload() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(20_000_000)] // 20 MB - generous for a weekly invoice SOA file
    public async Task<IActionResult> Upload(IFormFile file, string periodLabel)
    {
        if (file is null || file.Length == 0)
        {
            ModelState.AddModelError(string.Empty, "Choose a file to upload.");
            return View();
        }

        if (!Path.GetExtension(file.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(string.Empty, "Only .xlsx files are accepted.");
            return View();
        }

        var adminId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);

        await using var stream = file.OpenReadStream();
        var result = await _importService.ImportAsync(stream, file.FileName, periodLabel, adminId);

        return RedirectToAction(nameof(Preview), new { batchId = result.BatchId });
    }

    public async Task<IActionResult> Preview(int batchId)
    {
        var batch = await _db.SoaBatches.FindAsync(batchId);
        if (batch is null) return NotFound();

        var lines = await _db.SoaLines
            .Where(l => l.BatchId == batchId)
            .OrderBy(l => l.MatchStatus) // Duplicate/Unmatched surface before Matched
            .ToListAsync();

        ViewBag.Batch = batch;
        return View(lines);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int batchId)
    {
        var adminId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);
        await _importService.ApproveBatchAsync(batchId, adminId);
        return RedirectToAction(nameof(Index));
    }
}
