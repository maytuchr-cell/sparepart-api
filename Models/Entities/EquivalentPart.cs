namespace SparepartApi.Models.Entities;

// Bidirectional substitution pair. One row per pair — never store both directions.
// Resolves the earlier EquivalentGroup vs EquivalentPart conflict in favor of dbFinal3 (source of truth for DB).
// Exposed to clients under the existing /api/equivalent-groups route naming for API continuity.
public class EquivalentPart
{
    public long EquivalentPartRowId { get; set; }
    public long PartId { get; set; }
    public Part Part { get; set; } = null!;
    public long EquivalentPartId { get; set; }
    public Part EquivalentPartRef { get; set; } = null!;
}
