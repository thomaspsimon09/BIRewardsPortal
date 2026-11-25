namespace BIRewardsPortal.Web.Data.Entities;

public class Brand
{
    public int BrandId { get; set; }
    public string BrandName { get; set; } = string.Empty; // Epson / Dell / Lenovo / Xerox / Microsoft ...
    public string BrandCode { get; set; } = string.Empty;
    public string Status { get; set; } = "Active";
}
