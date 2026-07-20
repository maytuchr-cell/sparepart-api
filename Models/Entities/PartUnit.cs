namespace SparepartApi.Models.Entities;

// One row per physical serial-tracked unit. Used only when Part.TrackingType = SERIAL.
public class PartUnit
{
    public long PartUnitId { get; set; }
    public long PartId { get; set; }
    public Part Part { get; set; } = null!;
    public string SerialNo { get; set; } = null!;
    public string Status { get; set; } = "InStock"; // InStock|Issued|Installed|Returned|Repairing|Disposed|Expired
    public long? CurrentLocationId { get; set; }
    public Location? CurrentLocation { get; set; }
    public long? CurrentDeviceInfoId { get; set; }
    public long? VendorId { get; set; }
    public Vendor? Vendor { get; set; }
    public string? LotNo { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
