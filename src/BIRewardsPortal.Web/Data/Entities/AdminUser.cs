namespace BIRewardsPortal.Web.Data.Entities;

public class AdminUser
{
    public int AdminUserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = "SuperAdmin"; // SuperAdmin / Finance / Marketing / Operations / Support
    public string Status { get; set; } = "Active";
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
}
