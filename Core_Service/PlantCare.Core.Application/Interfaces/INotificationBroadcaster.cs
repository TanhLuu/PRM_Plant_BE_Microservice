using PlantCare.Core.Application.DTOs;

namespace PlantCare.Core.Application.Interfaces;

public interface INotificationBroadcaster
{
    Task BroadcastNotificationAsync(NotificationDto notification, long userId);
}
