namespace SparepartApi.Models.Entities;

public class PartImage
{
    public long PartImageId { get; set; }
    public long PartId { get; set; }
    public Part Part { get; set; } = null!;
    public string ImageUrl { get; set; } = null!;
    public bool IsPrimary { get; set; }
    public long? UploadedByUserId { get; set; }
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
}
