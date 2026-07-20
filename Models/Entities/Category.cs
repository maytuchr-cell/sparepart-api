namespace SparepartApi.Models.Entities;

public class Category
{
    public long CategoryId { get; set; }
    public string CategoryName { get; set; } = null!;

    public ICollection<CategoryPart> CategoryParts { get; set; } = new List<CategoryPart>();
}
