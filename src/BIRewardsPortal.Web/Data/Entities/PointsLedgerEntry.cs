namespace BIRewardsPortal.Web.Data.Entities;

public class PointsLedgerEntry
{
    public int LedgerId { get; set; }
    public int ResellerId { get; set; }

    public string SourceType { get; set; } = "BaseGP"; // BaseGP / CampaignBonus / Adjustment / Reversal
    public int? SourceLineId { get; set; }
    public int? SourceCampaignId { get; set; }

    // Admin-visible only; null for pure adjustments that don't derive from a GP figure.
    public decimal? GPAmount { get; set; }

    public decimal PointsAmount { get; set; } // can be negative for reversal/adjustment
    public string Status { get; set; } = "Approved"; // Pending / Approved / Reversed
    public string? Notes { get; set; }
    public int CreatedBy { get; set; }
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
}
