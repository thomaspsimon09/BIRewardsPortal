namespace BIRewardsPortal.Web.Data.Entities;

public class AuditLogEntry
{
    public long AuditId { get; set; }
    public string ActorType { get; set; } = "Admin"; // Admin / Reseller / System
    public int ActorId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public int? EntityId { get; set; }
    public string? Details { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
