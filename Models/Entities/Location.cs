namespace SparepartApi.Models.Entities;

// LocationType: MAIN_WAREHOUSE | WAREHOUSE | TECHNICIAN_STOCK | REPAIR_CENTER | BRANCH | IN_TRANSIT | SCRAP
public class Location
{
    public long LocationId { get; set; }
    public string LocationName { get; set; } = null!;
    public string LocationType { get; set; } = null!;
    public long? TechnicianId { get; set; }
    public Technician? Technician { get; set; }
}
