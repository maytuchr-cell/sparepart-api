namespace SparepartApi.Models.Entities;

public class ReturnRequest
{
    public long ReturnRequestId { get; set; }
    public long TicketId { get; set; } // required — enforces FR-RT-02 rule #1
    public Ticket Ticket { get; set; } = null!;
    public long PartId { get; set; }
    public Part Part { get; set; } = null!;
    public string Condition { get; set; } = "Good"; // Good|Defective
    public string SourceType { get; set; } = null!; // Technician|GRG|LocalVendor
    public long FromLocationId { get; set; }
    public Location FromLocation { get; set; } = null!;
    public long ToLocationId { get; set; }
    public Location ToLocation { get; set; } = null!;
    public decimal? ReturnLogisticsCost { get; set; }
    public string ReturnedBy { get; set; } = null!;
    public string Status { get; set; } = "Pending"; // Pending|Confirmed
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
