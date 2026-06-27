using PlantCare.Shared.Domain;

namespace PlantCare.Core.Domain.Entities;

public class ExpertProfile : AuditableEntity
{
    public long UserId { get; set; }
    public string? Description { get; set; }
    public string? Specialization { get; set; }
    public double AverageRating { get; set; } = 0.0;
    public int RatingCount { get; set; } = 0;
}
