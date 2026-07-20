namespace SparepartApi.Models.Entities;

public class AtmModelPart
{
    public long AtmModelId { get; set; }
    public AtmModel AtmModel { get; set; } = null!;
    public long PartId { get; set; }
    public Part Part { get; set; } = null!;
}
