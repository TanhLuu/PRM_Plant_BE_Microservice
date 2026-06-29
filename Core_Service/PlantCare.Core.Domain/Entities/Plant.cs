using PlantCare.Shared.Domain;

namespace PlantCare.Core.Domain.Entities;

public class Plant : AuditableEntity
{
    public long UserId { get; set; }
    public long? SpeciesId { get; set; }
    public string PlantName { get; set; } = string.Empty;
    public string? Location { get; set; }
    public DateTime? AcquiredDate { get; set; }
    public byte? CurrentHealthScore { get; set; }
    public DateTime? LastWateredAt { get; set; }
    public DateTime? LastFertilizedAt { get; set; }
    public DateTime? NextWateringAt { get; set; }
    public string? ImageUrl { get; set; }
    public string? Notes { get; set; }
    public bool IsDeleted { get; set; } = false;
    public DateTime? DeletedAt { get; set; }
    
    public virtual PlantSpecies? Species { get; set; }
    public virtual ICollection<CareLog> CareLogs { get; set; } = new List<CareLog>();
    public virtual ICollection<PlantSymptom> PlantSymptoms { get; set; } = new List<PlantSymptom>();
}
