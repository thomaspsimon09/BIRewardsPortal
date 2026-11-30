namespace BIRewardsPortal.Web.Data.Entities;

public class Reseller
{
    public int ResellerId { get; set; }
    public string NavCustomerCode { get; set; } = string.Empty; // NAV Customer Code - matching key used against the SOA Excel
    public string CompanyName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PasswordHash { get; set; } // set only after OTP-verified registration completes
    public string PhoneNumber { get; set; } = string.Empty;
    public bool PhoneVerified { get; set; }
    public bool EmailVerified { get; set; }
    public string Status { get; set; } = "Pending"; // Pending / Approved / Suspended / Rejected
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public int? ApprovedBy { get; set; }
    public DateTime? ApprovedDate { get; set; }
}
