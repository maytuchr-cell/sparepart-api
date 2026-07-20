namespace SparepartApi.Models.Entities;

public class CategoryPart
{
    public long CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public long PartId { get; set; }
    public Part Part { get; set; } = null!;
}
