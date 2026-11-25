namespace BIRewardsPortal.Web.Data.Entities;

public class SoaLine
{
    public int LineId { get; set; }
    public int BatchId { get; set; }

    public string ResellerCodeRaw { get; set; } = string.Empty; // as it appears in the uploaded file
    public int? ResellerId { get; set; } // null until matched

    public string InvoiceNo { get; set; } = string.Empty;
    public DateOnly InvoiceDate { get; set; }

    public string? BrandCodeRaw { get; set; }
    public int? BrandId { get; set; }

    // Confidential: admin roles only. Never serialize this onto any reseller-facing
    // API response or view model.
    public decimal GPAmount { get; set; }

    public string MatchStatus { get; set; } = "Unmatched"; // Matched / Unmatched / Duplicate
    public int? DuplicateOfLineId { get; set; }
}
