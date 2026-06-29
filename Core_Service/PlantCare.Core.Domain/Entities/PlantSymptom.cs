using PlantCare.Shared.Domain;
using PlantCare.Shared.Domain.Enums;

namespace PlantCare.Core.Domain.Entities;

public class PlantSymptom : BaseEntity
{
    public long PlantId { get; set; }
    public int SymptomId { get; set; }
    public SeverityLevel? SeverityLevel { get; set; }
    public string? Notes { get; set; }
    public DateTime RecordedAt { get; set; } = DateTime.UtcNow;
    
    public virtual Plant? Plant { get; set; }
    public virtual Symptom? Symptom { get; set; }
}
