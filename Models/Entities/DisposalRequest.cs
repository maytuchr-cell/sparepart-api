namespace SparepartApi.Models.Entities;

public class DisposalRequest
{
    public long DisposalRequestId { get; set; }
    public long PartId { get; set; }
    public Part Part { get; set; } = null!;
    public long? PartUnitId { get; set; }
    public PartUnit? PartUnit { get; set; }
    public int Quantity { get; set; } = 1;
    public long LocationId { get; set; }
    public Location Location { get; set; } = null!;
    public string ReasonCode { get; set; } = null!; // Expired|Unrepairable|Damaged
    public string Status { get; set; } = "Pending"; // Pending|Approved|Disposed
    public string RequestedBy { get; set; } = null!;
    public string? ApprovedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DisposedAt { get; set; }
}
