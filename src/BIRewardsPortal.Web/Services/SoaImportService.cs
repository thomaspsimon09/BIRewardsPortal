using BIRewardsPortal.Web.Data;
using BIRewardsPortal.Web.Data.Entities;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;

namespace BIRewardsPortal.Web.Services;

// NOTE: the expected column layout below (ResellerCode / InvoiceNo / InvoiceDate /
// BrandCode / GPAmount, one header row, data from row 2) is a PLACEHOLDER.
// This must be confirmed against the real Statement of Accounts template before
// go-live - see the open item about getting a sample file from finance.
public class SoaImportResult
{
    public int BatchId { get; set; }
    public int TotalRows { get; set; }
    public int MatchedRows { get; set; }
    public int UnmatchedRows { get; set; }
    public int DuplicateRows { get; set; }
    public decimal TotalGPAmount { get; set; }
    public List<string> Errors { get; set; } = new();
}

public class SoaImportService
{
    private readonly AppDbContext _db;
    private readonly string _uploadsRootPath;

    public SoaImportService(AppDbContext db, IConfiguration config)
    {
        _db = db;
        _uploadsRootPath = config["SoaUploadsPath"]
            ?? throw new InvalidOperationException("SoaUploadsPath is not configured in appsettings.json.");
    }

    public async Task<SoaImportResult> ImportAsync(Stream excelFileStream, string originalFileName,
        string periodLabel, int uploadedByAdminId, CancellationToken ct = default)
    {
        Directory.CreateDirectory(_uploadsRootPath);
        var storedFileName = $"{DateTime.UtcNow:yyyyMMdd-HHmmss}_{Path.GetFileName(originalFileName)}";
        var storedFilePath = Path.Combine(_uploadsRootPath, storedFileName);

        // Persist the original file to disk FIRST and keep only the path in the DB -
        // never store the workbook bytes as a DB blob (see SQL Server Express sizing note).
        await using (var fileOut = File.Create(storedFilePath))
        {
            await excelFileStream.CopyToAsync(fileOut, ct);
        }

        var batch = new SoaBatch
        {
            FileName = originalFileName,
            StoredFilePath = storedFilePath,
            PeriodLabel = periodLabel,
            UploadedBy = uploadedByAdminId,
            UploadedDate = DateTime.UtcNow,
            Status = "PendingReview"
        };
        _db.SoaBatches.Add(batch);
        await _db.SaveChangesAsync(ct);

        var result = new SoaImportResult { BatchId = batch.BatchId };

        var resellersByCode = await _db.Resellers
            .ToDictionaryAsync(r => r.NavCustomerCode.Trim().ToUpperInvariant(), r => r, ct);
        var brandsByCode = await _db.Brands
            .ToDictionaryAsync(b => b.BrandCode.Trim().ToUpperInvariant(), b => b, ct);

        // Seed with invoice numbers from any PREVIOUSLY APPROVED batch, not just this
        // file - otherwise re-uploading a file whose invoices already posted to the
        // points ledger would silently double-pay those invoices (the in-file check
        // alone only catches duplicates within the single workbook being imported).
        // Deliberately scoped to Approved batches only: a batch that was uploaded but
        // never approved (e.g. uploaded in error, or superseded by a corrected file)
        // should not block re-uploading the same invoice numbers afterward.
        var alreadyPostedInvoiceNumbers = await (
            from l in _db.SoaLines
            join b in _db.SoaBatches on l.BatchId equals b.BatchId
            where b.Status == "Approved"
            select l.InvoiceNo
        ).ToListAsync(ct);

        var seenInvoiceNumbers = new HashSet<string>(alreadyPostedInvoiceNumbers, StringComparer.OrdinalIgnoreCase);

        using var workbook = new XLWorkbook(storedFilePath);
        var sheet = workbook.Worksheet(1);
        var lastRow = sheet.LastRowUsed()?.RowNumber() ?? 1;

        for (int row = 2; row <= lastRow; row++) // row 1 = header
        {
            var resellerCodeRaw = sheet.Cell(row, 1).GetString().Trim();
            var invoiceNo = sheet.Cell(row, 2).GetString().Trim();
            var invoiceDateCell = sheet.Cell(row, 3);
            var brandCodeRaw = sheet.Cell(row, 4).GetString().Trim();
            var gpCell = sheet.Cell(row, 5);

            if (string.IsNullOrWhiteSpace(resellerCodeRaw) && string.IsNullOrWhiteSpace(invoiceNo))
                continue; // skip blank trailing rows

            if (string.IsNullOrWhiteSpace(invoiceNo))
            {
                result.Errors.Add($"Row {row}: missing invoice number - skipped.");
                continue;
            }

            if (!gpCell.TryGetValue(out decimal gpAmount))
            {
                result.Errors.Add($"Row {row}: GP amount is not a valid number - skipped.");
                continue;
            }

            DateOnly invoiceDate;
            if (invoiceDateCell.DataType == XLDataType.DateTime)
                invoiceDate = DateOnly.FromDateTime(invoiceDateCell.GetDateTime());
            else if (DateOnly.TryParse(invoiceDateCell.GetString(), out var parsed))
                invoiceDate = parsed;
            else
            {
                result.Errors.Add($"Row {row}: invoice date could not be read - skipped.");
                continue;
            }

            var line = new SoaLine
            {
                BatchId = batch.BatchId,
                ResellerCodeRaw = resellerCodeRaw,
                InvoiceNo = invoiceNo,
                InvoiceDate = invoiceDate,
                BrandCodeRaw = string.IsNullOrWhiteSpace(brandCodeRaw) ? null : brandCodeRaw,
                GPAmount = gpAmount
            };

            if (resellersByCode.TryGetValue(resellerCodeRaw.ToUpperInvariant(), out var reseller))
                line.ResellerId = reseller.ResellerId;

            if (!string.IsNullOrWhiteSpace(brandCodeRaw) &&
                brandsByCode.TryGetValue(brandCodeRaw.ToUpperInvariant(), out var brand))
                line.BrandId = brand.BrandId;

            if (!seenInvoiceNumbers.Add(invoiceNo))
            {
                line.MatchStatus = "Duplicate";
                result.DuplicateRows++;
            }
            else if (line.ResellerId is null)
            {
                line.MatchStatus = "Unmatched";
                result.UnmatchedRows++;
            }
            else
            {
                line.MatchStatus = "Matched";
                result.MatchedRows++;
                result.TotalGPAmount += gpAmount;
            }

            _db.SoaLines.Add(line);
            result.TotalRows++;
        }

        batch.RowCount = result.TotalRows;
        batch.TotalGPAmount = result.TotalGPAmount;
        await _db.SaveChangesAsync(ct);

        return result;
    }

    // Approving a batch posts one PointsLedger entry per Matched line, using the
    // currently active GPConversionRule. Unmatched/Duplicate rows are left out of
    // the ledger and stay visible on the batch's exception report.
    public async Task ApproveBatchAsync(int batchId, int approvedByAdminId, CancellationToken ct = default)
    {
        var batch = await _db.SoaBatches.FindAsync(new object?[] { batchId }, ct)
            ?? throw new InvalidOperationException($"SOA batch {batchId} not found.");

        if (batch.Status != "PendingReview")
            throw new InvalidOperationException($"Batch {batchId} is not pending review (status: {batch.Status}).");

        var activeRule = await _db.GPConversionRules
            .Where(r => r.IsActive && r.EffectiveFrom <= DateOnly.FromDateTime(DateTime.UtcNow))
            .OrderByDescending(r => r.EffectiveFrom)
            .FirstOrDefaultAsync(ct)
            ?? throw new InvalidOperationException("No active GP conversion rule is configured.");

        var matchedLines = await _db.SoaLines
            .Where(l => l.BatchId == batchId && l.MatchStatus == "Matched")
            .ToListAsync(ct);

        foreach (var line in matchedLines)
        {
            _db.PointsLedger.Add(new PointsLedgerEntry
            {
                ResellerId = line.ResellerId!.Value,
                SourceType = "BaseGP",
                SourceLineId = line.LineId,
                GPAmount = line.GPAmount,
                PointsAmount = Math.Round(line.GPAmount * activeRule.PointsPerBHD, 2),
                Status = "Approved",
                CreatedBy = approvedByAdminId,
                CreatedDate = DateTime.UtcNow
            });
        }

        batch.Status = "Approved";
        batch.ReviewedBy = approvedByAdminId;
        batch.ReviewedDate = DateTime.UtcNow;

        _db.AuditLog.Add(new AuditLogEntry
        {
            ActorType = "Admin",
            ActorId = approvedByAdminId,
            Action = "ApproveSoaBatch",
            EntityType = "SoaBatch",
            EntityId = batchId,
            Details = $"{matchedLines.Count} lines posted at {activeRule.PointsPerBHD} points/BHD."
        });

        await _db.SaveChangesAsync(ct);
    }
}
