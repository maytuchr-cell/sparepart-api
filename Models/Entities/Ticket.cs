namespace SparepartApi.Models.Entities;

public class Ticket
{
    public long TicketId { get; set; }
    public long RequestedByTechnicianId { get; set; }
    public Technician RequestedByTechnician { get; set; } = null!;
    public string TechName { get; set; } = null!;
    public string? TechEmail { get; set; }
    public string? MachineModel { get; set; } // AtmModel.ModelCode
    public string? MainCause { get; set; }
    public long? RequestedPartId { get; set; }
    public Part? RequestedPart { get; set; }
    public long? ApprovedPartId { get; set; }
    public Part? ApprovedPart { get; set; }
    public string Status { get; set; } = "Pending"; // Pending|Approved|Rejected|Received
    public decimal? LogisticsCost { get; set; }
    public bool IsDOA { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ApprovedAt { get; set; }
}
