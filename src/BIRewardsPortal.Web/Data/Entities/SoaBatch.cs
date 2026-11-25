namespace BIRewardsPortal.Web.Data.Entities;

public class SoaBatch
{
    public int BatchId { get; set; }

    // Only the PATH is stored here - the actual .xlsx lives on the filesystem,
    // never as a DB blob. See appsettings "SoaUploadsPath".
    public string FileName { get; set; } = string.Empty;
    public string StoredFilePath { get; set; } = string.Empty;

    public string PeriodLabel { get; set; } = string.Empty; // e.g. "2026-W47" or a campaign name
    public int UploadedBy { get; set; }
    public DateTime UploadedDate { get; set; } = DateTime.UtcNow;
    public string Status { get; set; } = "PendingReview"; // PendingReview / Approved / Rejected
    public int? RowCount { get; set; }
    public decimal? TotalGPAmount { get; set; }
    public int? ReviewedBy { get; set; }
    public DateTime? ReviewedDate { get; set; }

    public List<SoaLine> Lines { get; set; } = new();
}
