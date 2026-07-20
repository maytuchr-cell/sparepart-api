namespace SparepartApi.Models.Entities;

// Single-row settings table — used to hold the Annual Stock Count "freeze" flag (FR-SC-02).
public class SystemSettings
{
    public long SystemSettingsId { get; set; }
    public bool IsFrozen { get; set; }
    public DateTime? FrozenAt { get; set; }
}
