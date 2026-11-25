namespace BIRewardsPortal.Web.Data.Entities;

public class Notification
{
    public int NotificationId { get; set; }
    public int ResellerId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string Category { get; set; } = "Operational"; // Campaign / Points / Approval / Operational
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public DateTime? ReadDate { get; set; }
}
