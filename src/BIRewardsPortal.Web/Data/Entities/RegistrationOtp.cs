namespace BIRewardsPortal.Web.Data.Entities;

// One-time registration OTP only -- never used for routine login
public class RegistrationOtp
{
    public int OtpId { get; set; }
    public int ResellerId { get; set; }
    public string PhoneNumber { get; set; } = string.Empty;
    public string CodeHash { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public int Attempts { get; set; }
    public bool Verified { get; set; }
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
}
