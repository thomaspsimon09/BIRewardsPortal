namespace BIRewardsPortal.Web.Data.Entities;

// Registration-time verification codes -- phone (Sms) or email -- never used for routine login
public class RegistrationOtp
{
    public int OtpId { get; set; }
    public int ResellerId { get; set; }

    // "Sms" or "Email" - see OtpChannel enum in OtpService.cs
    public string Channel { get; set; } = "Sms";

    // Populated when Channel == "Sms"
    public string PhoneNumber { get; set; } = string.Empty;

    // Populated when Channel == "Email"
    public string? EmailAddress { get; set; }

    public string CodeHash { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public int Attempts { get; set; }
    public bool Verified { get; set; }
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
}
