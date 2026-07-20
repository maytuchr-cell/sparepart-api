namespace SparepartApi.Models.Entities;

public class Part
{
    public long PartId { get; set; }
    public string PartNo { get; set; } = null!;
    public string PartName { get; set; } = null!;
    public string TrackingType { get; set; } = "BULK"; // SERIAL | BULK
    public bool IsConsumable { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Unit { get; set; }
    public int MinStock { get; set; }
    public int MaxStock { get; set; }
    public int ReorderPoint { get; set; }
    public bool IsUnrepairable { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<PartImage> PartImages { get; set; } = new List<PartImage>();
    public ICollection<CategoryPart> CategoryParts { get; set; } = new List<CategoryPart>();
}
