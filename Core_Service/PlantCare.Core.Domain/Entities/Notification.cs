using PlantCare.Shared.Domain;
using PlantCare.Shared.Domain.Enums;

namespace PlantCare.Core.Domain.Entities;

public class Notification : BaseEntity
{
    public long UserId { get; set; }
    public long? SenderId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public NotificationType? NotificationType { get; set; }
    public string? Link { get; set; }
    public string? RelatedEntityType { get; set; }
    public long? RelatedEntityId { get; set; }
    public bool IsRead { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReadAt { get; set; }
}
