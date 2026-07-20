namespace SparepartApi.Models.Entities;

public class StockTransfer
{
    public long StockTransferId { get; set; }
    public long PartId { get; set; }
    public Part Part { get; set; } = null!;
    public int Quantity { get; set; }
    public long FromLocationId { get; set; }
    public Location FromLocation { get; set; } = null!;
    public long ToLocationId { get; set; }
    public Location ToLocation { get; set; } = null!;
    public string Status { get; set; } = "Pending"; // Pending|Approved|InTransit|Received
    public string RequestedBy { get; set; } = null!;
    public string? ApprovedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ConfirmedAt { get; set; }
    public DateTime? ReceivedAt { get; set; }
}
