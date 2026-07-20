namespace SparepartApi.Models.Entities;

// Append-only ledger of every stock movement (BULK and SERIAL). Written only via StockService.
public class PartMovement
{
    public long PartMovementId { get; set; }
    public long PartId { get; set; }
    public Part Part { get; set; } = null!;
    public long? PartUnitId { get; set; }
    public PartUnit? PartUnit { get; set; }
    public string MovementType { get; set; } = null!; // RECEIVE|ISSUE|TRANSFER|RETURN|DISPOSE|ADJUST
    public int Quantity { get; set; }
    public string Condition { get; set; } = "Good"; // Good|Defective
    public long? FromLocationId { get; set; }
    public Location? FromLocation { get; set; }
    public long? ToLocationId { get; set; }
    public Location? ToLocation { get; set; }
    public string? LotNo { get; set; }
    public string? Remark { get; set; }
    public string? RefType { get; set; } // GoodsReceipt|Ticket|ReturnRequest|StockTransfer|StockCount|DisposalRequest|PartRequest
    public string? RefId { get; set; }
    public decimal? Cost { get; set; }
    public long CreatedByUserId { get; set; }
    public User? CreatedByUser { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
