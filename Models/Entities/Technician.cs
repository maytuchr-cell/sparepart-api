namespace SparepartApi.Models.Entities;

// Real-world technician profile. Not a Web login account (that's User) — logs in via a separate Mobile app.
public class Technician
{
    public long TechnicianId { get; set; }
    public long? UserId { get; set; }
    public User? User { get; set; }
    public string TechnicianName { get; set; } = null!;
}
