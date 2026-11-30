namespace BIRewardsPortal.Web.Data.Entities;

public class Voucher
{
    public int VoucherId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Brand { get; set; }
    public string Category { get; set; } = "General";
    public decimal PointsCost { get; set; }
    public string? ImageUrl { get; set; }
    public int? StockQty { get; set; } // null = unlimited
    public bool IsActive { get; set; } = true;
    public int CreatedBy { get; set; }
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
}
