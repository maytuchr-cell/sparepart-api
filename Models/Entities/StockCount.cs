namespace SparepartApi.Models.Entities;

public class StockCount
{
    public long StockCountId { get; set; }
    public string CountType { get; set; } = null!; // Cycle|Annual
    public string Period { get; set; } = null!;
    public string Status { get; set; } = "Draft"; // Draft|InProgress|Completed
    public bool IsSystemFrozen { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<StockCountLine> Lines { get; set; } = new List<StockCountLine>();
}

public class StockCountLine
{
    public long StockCountLineId { get; set; }
    public long StockCountId { get; set; }
    public StockCount StockCount { get; set; } = null!;
    public long PartId { get; set; }
    public Part Part { get; set; } = null!;
    public long LocationId { get; set; }
    public Location Location { get; set; } = null!;
    public int SystemQty { get; set; }
    public int? PhysicalQty { get; set; }
    public int Variance { get; set; }
    public bool AdjustApproved { get; set; }
}
