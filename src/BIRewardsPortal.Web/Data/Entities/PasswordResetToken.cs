namespace BIRewardsPortal.Web.Data.Entities;

// Reseller self-service password reset codes - deliberately a separate table from
// RegistrationOtp, which is registration-only (its own comment says it's never used
// for login/reset flows).
public class PasswordResetToken
{
    public int ResetId { get; set; }
    public int ResellerId { get; set; }
    public string CodeHash { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public int Attempts { get; set; }
    public bool Used { get; set; }
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
}
