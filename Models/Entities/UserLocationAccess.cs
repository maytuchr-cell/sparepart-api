namespace SparepartApi.Models.Entities;

public class UserLocationAccess
{
    public long UserId { get; set; }
    public User User { get; set; } = null!;
    public long LocationId { get; set; }
    public Location Location { get; set; } = null!;
    public bool IsActive { get; set; } = true;
}
