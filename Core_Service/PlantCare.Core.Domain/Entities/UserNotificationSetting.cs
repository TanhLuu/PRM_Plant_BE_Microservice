using PlantCare.Shared.Domain;
using PlantCare.Shared.Domain.Enums;

namespace PlantCare.Core.Domain.Entities;

public class UserNotificationSetting : BaseEntity
{
    public long UserId { get; set; }
    public NotificationType NotificationType { get; set; }
    public bool IsEnabled { get; set; } = true;
}
