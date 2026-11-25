namespace BIRewardsPortal.Web.Data.Entities;

// Versioned so changing the rate never retroactively alters already-posted points
public class GPConversionRule
{
    public int RuleId { get; set; }
    public decimal PointsPerBHD { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public bool IsActive { get; set; } = true;
    public int CreatedBy { get; set; }
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
}
