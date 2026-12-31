using PlantCare.Shared.Domain.Enums;

namespace PlantCare.Core.Application.DTOs;

public class NotificationDto
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public long? SenderId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? NotificationType { get; set; }
    public string? Link { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ReadAt { get; set; }
    public string? RelatedEntityType { get; set; }
    public long? RelatedEntityId { get; set; }
}

public class CreateNotificationRequest
{
    public long UserId { get; set; }
    public long? SenderId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public NotificationType? NotificationType { get; set; }
    public string? Link { get; set; }
    public string? RelatedEntityType { get; set; }
    public long? RelatedEntityId { get; set; }
}
