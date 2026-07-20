namespace SparepartApi.Models.Entities;

public class Vendor
{
    public long VendorId { get; set; }
    public string VendorName { get; set; } = null!;
    public string? ContactInfo { get; set; }
}
