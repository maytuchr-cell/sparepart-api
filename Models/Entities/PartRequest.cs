namespace SparepartApi.Models.Entities;

public class PartRequest
{
    public long PartRequestId { get; set; }
    public long PartId { get; set; }
    public Part Part { get; set; } = null!;
    public int Quantity { get; set; }
    public long RequestedByTechnicianId { get; set; }
    public Technician RequestedByTechnician { get; set; } = null!;
    public string Status { get; set; } = "Pending"; // Pending|Approved|Rejected
    public string? Reason { get; set; }
    public string? RejectReason { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
