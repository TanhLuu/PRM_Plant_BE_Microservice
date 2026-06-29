using PlantCare.Shared.Domain;
using PlantCare.Shared.Domain.Enums;

namespace PlantCare.Core.Domain.Entities;

public class ConsultationRequest : BaseEntity
{
    public long UserId { get; set; }
    public long? ExpertId { get; set; }
    public long PlantId { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? ExpertNotes { get; set; }
    public string? Recommendations { get; set; }
    public ConsultationStatus Status { get; set; } = ConsultationStatus.Pending;
    public SeverityLevel Severity { get; set; } = SeverityLevel.Mild;
    public DateTime? ResolvedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
