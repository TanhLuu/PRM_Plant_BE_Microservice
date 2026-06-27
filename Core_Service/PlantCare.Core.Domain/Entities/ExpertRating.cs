using PlantCare.Shared.Domain;

namespace PlantCare.Core.Domain.Entities;

public class ExpertRating : BaseEntity
{
    public long ConsultationRequestId { get; set; }
    public long UserId { get; set; }
    public long ExpertId { get; set; }
    public int RatingScore { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
