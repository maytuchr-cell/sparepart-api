namespace SparepartApi.Models.Entities;

public class AuditLog
{
    public long AuditLogId { get; set; }
    public string EntityType { get; set; } = null!; // Part|Ticket|...
    public string EntityId { get; set; } = null!;
    public string Action { get; set; } = null!; // Create|Update|Delete
    public string? Changes { get; set; } // JSON diff summary
    public long? UserId { get; set; }
    public string PerformedBy { get; set; } = null!;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
