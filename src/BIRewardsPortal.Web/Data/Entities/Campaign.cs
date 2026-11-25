namespace BIRewardsPortal.Web.Data.Entities;

public class Campaign
{
    public int CampaignId { get; set; }
    public int BrandId { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public string EligibilityText { get; set; } = string.Empty; // reseller-facing, no GP thresholds
    public string BonusType { get; set; } = "Multiplier"; // Multiplier / FlatBonus
    public decimal BonusValue { get; set; }
    public int? PointsCap { get; set; }
    public string Status { get; set; } = "Draft"; // Draft / Active / Ended / Cancelled
    public int CreatedBy { get; set; }
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
}
