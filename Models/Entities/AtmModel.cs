namespace SparepartApi.Models.Entities;

public class AtmModel
{
    public long AtmModelId { get; set; }
    public string ModelCode { get; set; } = null!;
    public string ModelName { get; set; } = null!;
    public bool IsActive { get; set; } = true;

    public ICollection<AtmModelPart> AtmModelParts { get; set; } = new List<AtmModelPart>();
}
