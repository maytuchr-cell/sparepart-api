namespace SparepartApi.Models.Entities;

// Quantity per Part x Location. Used only when Part.TrackingType = BULK.
// GoodQty/DefectiveQty split preserved on top of dbFinal3's base design to satisfy FR-GR-03 (Stock Condition Segregation),
// which the source dbFinal3.xlsx schema omitted — flagged to the design team separately.
public class PartStockBalance
{
    public long PartStockBalanceId { get; set; }
    public long PartId { get; set; }
    public Part Part { get; set; } = null!;
    public long LocationId { get; set; }
    public Location Location { get; set; } = null!;
    public int GoodQty { get; set; }
    public int DefectiveQty { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
