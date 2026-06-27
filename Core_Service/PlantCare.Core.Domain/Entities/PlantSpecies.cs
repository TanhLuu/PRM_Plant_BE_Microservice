using PlantCare.Shared.Domain;
using PlantCare.Shared.Domain.Enums;

namespace PlantCare.Core.Domain.Entities;

public class PlantSpecies : AuditableEntity
{
    public string SpeciesName { get; set; } = string.Empty;
    public string? ScientificName { get; set; }
    public int? RecommendedWaterIntervalDays { get; set; }
    public LightLevel? RecommendedLightLevel { get; set; }
    public string? Description { get; set; }
    public string? CareInstructions { get; set; }
    
    public virtual ICollection<Plant> Plants { get; set; } = new List<Plant>();
}
