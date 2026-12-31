using PlantCare.Shared.Domain;
using PlantCare.Shared.Domain.Enums;

namespace PlantCare.Core.Domain.Entities;

public class CareLog : BaseEntity
{
    public long PlantId { get; set; }
    public CareActionType ActionType { get; set; }
    public string? Notes { get; set; }
    public DateTime ActionDate { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public virtual Plant? Plant { get; set; }
}
