namespace SparepartApi.Models.Entities;

public class GoodsReceipt
{
    public long GoodsReceiptId { get; set; }
    public string Source { get; set; } = null!; // GRG | LocalVendor
    public string? RefDocument { get; set; } // Forecast/PO reference
    public long? VendorId { get; set; }
    public Vendor? Vendor { get; set; }
    public long TargetLocationId { get; set; }
    public Location TargetLocation { get; set; } = null!;
    public string ReceivedBy { get; set; } = null!;
    public decimal? HandlingCost { get; set; }
    public string Status { get; set; } = "Draft"; // Draft|Confirmed
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<GoodsReceiptLine> Lines { get; set; } = new List<GoodsReceiptLine>();
}

public class GoodsReceiptLine
{
    public long GoodsReceiptLineId { get; set; }
    public long GoodsReceiptId { get; set; }
    public GoodsReceipt GoodsReceipt { get; set; } = null!;
    public long PartId { get; set; }
    public Part Part { get; set; } = null!;
    public int Quantity { get; set; }
    public string Condition { get; set; } = "Good"; // Good|Defective
    public string? SerialNo { get; set; }
    public bool IsManualAdjust { get; set; }
    public string? Remarks { get; set; }
}
