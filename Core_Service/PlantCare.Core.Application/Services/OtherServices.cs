using Microsoft.Extensions.Logging;
using PlantCare.Shared.Common;
using System.Linq;
using PlantCare.Core.Application.DTOs;
using PlantCare.Core.Application.Interfaces;
using PlantCare.Core.Domain.Entities;
using PlantCare.Shared.Domain.Enums;

namespace PlantCare.Core.Application.Services;

public class ConsultationService : IConsultationService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationService _notificationService;
    private readonly IIAMGrpcClient _iamGrpcClient;
    private readonly ILogger<ConsultationService> _logger;

    public ConsultationService(
        IUnitOfWork unitOfWork,
        INotificationService notificationService,
        IIAMGrpcClient iamGrpcClient,
        ILogger<ConsultationService> logger)
    {
        _logger = logger;
        _unitOfWork = unitOfWork;
        _notificationService = notificationService;
        _iamGrpcClient = iamGrpcClient;
    }

    public async Task<ConsultationDto> CreateRequestAsync(long userId, CreateConsultationRequest request)
    {
        // 1. Kiểm tra cây trồng hợp lệ và thuộc sở hữu của người dùng
        var plant = await _unitOfWork.Plants.GetByIdAsync(request.PlantId);
        if (plant == null || plant.IsDeleted || plant.UserId != userId)
        {
            throw new InvalidOperationException("Cây trồng không tồn tại hoặc không thuộc quyền sở hữu của bạn.");
        }

        // 2. Kiểm tra chuyên gia tư vấn hợp lệ nếu được chọn
        if (request.ExpertId.HasValue)
        {
            var expert = await _iamGrpcClient.GetUserByIdAsync(request.ExpertId.Value);
            if (expert == null || expert.Role != "Expert")
            {
                throw new InvalidOperationException("Chuyên gia tư vấn không tồn tại hoặc không hợp lệ.");
            }
        }

        var consultation = new ConsultationRequest
        {
            UserId = userId,
            ExpertId = request.ExpertId,
            PlantId = request.PlantId,
            Subject = request.Subject,
            Description = request.Description,
            Severity = request.Severity,
            Status = ConsultationStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        var created = await _unitOfWork.Consultations.AddAsync(consultation);
        await _unitOfWork.SaveChangesAsync();

        return await MapToDtoAsync(created);
    }

    public async Task<IEnumerable<ConsultationDto>> GetUserRequestsAsync(long userId)
    {
        var consultations = await _unitOfWork.Consultations.GetByUserIdAsync(userId);
        var dtos = new List<ConsultationDto>();
        foreach (var c in consultations)
        {
            dtos.Add(await MapToDtoAsync(c));
        }
        return dtos;
    }

    public async Task<ConsultationDto> GetForUserAsync(long userId, bool isAdmin, long id)
    {
        var consultation = await _unitOfWork.Consultations.GetByIdAsync(id);
        if (consultation == null ||
            (!isAdmin && consultation.UserId != userId && consultation.ExpertId != userId))
            throw new NotFoundException("Consultation not found");

        return await MapToDtoAsync(consultation);
    }

    public async Task<IEnumerable<ConsultationDto>> GetAllConsultationsAsync()
    {
        var consultations = await _unitOfWork.Consultations.GetAllAsync();
        var dtos = new List<ConsultationDto>();
        foreach (var c in consultations)
        {
            dtos.Add(await MapToDtoAsync(c));
        }
        return dtos;
    }

    public async Task<IEnumerable<ConsultationDto>> GetExpertRequestsAsync(long expertId)
    {
        // Expert chỉ thấy đơn được gán cho mình
        var allConsultations = await _unitOfWork.Consultations.GetAllAsync();
        var filtered = allConsultations.Where(c => c.ExpertId == expertId);
        
        var dtos = new List<ConsultationDto>();
        foreach (var c in filtered)
        {
            dtos.Add(await MapToDtoAsync(c));
        }
        return dtos;
    }

    public async Task<ConsultationDto> AcceptRequestAsync(long expertId, long requestId)
    {
        var consultation = await _unitOfWork.Consultations.GetByIdAsync(requestId);
        if (consultation == null)
            throw new InvalidOperationException("Consultation request not found");

        // A request addressed to one expert cannot be taken by another.
        if (consultation.ExpertId.HasValue && consultation.ExpertId != expertId)
            throw new UnauthorizedAccessException("You are not assigned to this consultation");
        if (consultation.Status != ConsultationStatus.Pending)
            throw new InvalidOperationException("Request is not pending");

        consultation.ExpertId = expertId;
        consultation.Status = ConsultationStatus.Accepted;
        await _unitOfWork.Consultations.UpdateAsync(consultation);
        await _unitOfWork.SaveChangesAsync();

        // Notification is non-critical — do not propagate notification failures
        try
        {
            await _notificationService.CreateAsync(new CreateNotificationRequest
            {
                UserId = consultation.UserId,
                SenderId = expertId,
                Title = "Yêu cầu tư vấn đã được chấp nhận",
                Message = "Chuyên gia đã chấp nhận yêu cầu tư vấn của bạn. Bạn có thể bắt đầu trò chuyện.",
                NotificationType = NotificationType.ExpertAdvice,
                Link = $"/consultations/{consultation.Id}",
                RelatedEntityType = "Consultation",
                RelatedEntityId = consultation.Id
            });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not notify about accepted consultation {ConsultationId}", requestId);
        }

        return await MapToDtoAsync(consultation);
    }

    public async Task<ConsultationDto> CompleteRequestAsync(long expertId, long requestId, ExpertConsultationResponse response)
    {
        var consultation = await _unitOfWork.Consultations.GetByIdAsync(requestId);
        if (consultation == null)
            throw new InvalidOperationException("Consultation request not found");

        if (consultation.ExpertId != expertId)
            throw new UnauthorizedAccessException("You are not assigned to this consultation");
        if (consultation.Status is ConsultationStatus.Completed or ConsultationStatus.Rejected)
            throw new InvalidOperationException("This consultation is already closed");

        if (!Enum.TryParse<ConsultationStatus>(response.Status, true, out var parsedStatus))
            throw new InvalidOperationException("Trạng thái không hợp lệ.");

        // Chuyên gia chỉ được phép Hoàn thành hoặc Từ chối
        if (parsedStatus != ConsultationStatus.Completed && parsedStatus != ConsultationStatus.Rejected)
            throw new InvalidOperationException("Chuyên gia chỉ được phép đặt trạng thái Completed hoặc Rejected.");

        // Kiểm tra xem đã nhắn tin trao đổi chưa
        var messages = await _unitOfWork.ChatMessages.GetByConsultationIdAsync(requestId, 1, 1);
        bool hasMessages = messages != null && messages.Any();

        if (parsedStatus == ConsultationStatus.Completed && !hasMessages)
            throw new InvalidOperationException("Không thể hoàn thành yêu cầu tư vấn khi chưa có tin nhắn trao đổi.");

        if (parsedStatus == ConsultationStatus.Rejected && hasMessages)
            throw new InvalidOperationException("Không thể từ chối yêu cầu tư vấn sau khi đã nhắn tin.");

        consultation.ExpertNotes = response.ExpertNotes;
        consultation.Recommendations = response.Recommendations;
        consultation.Status = parsedStatus;

        // Set resolved timestamp for both Completed and Rejected
        if (parsedStatus == ConsultationStatus.Completed || parsedStatus == ConsultationStatus.Rejected)
            consultation.ResolvedAt = DateTime.UtcNow;

        await _unitOfWork.Consultations.UpdateAsync(consultation);
        await _unitOfWork.SaveChangesAsync();

        // Notification is non-critical — do not let a notification failure
        // roll back the consultation status change.
        try
        {
            var title = parsedStatus == ConsultationStatus.Completed
                ? "Tư vấn đã hoàn thành"
                : "Yêu cầu tư vấn đã bị từ chối";
            var message = parsedStatus == ConsultationStatus.Completed
                ? "Chuyên gia đã hoàn thành tư vấn cho bạn. Xem chi tiết để biết thêm."
                : "Rất tiếc, chuyên gia đã từ chối yêu cầu tư vấn của bạn.";

            await _notificationService.CreateAsync(new CreateNotificationRequest
            {
                UserId = consultation.UserId,
                SenderId = expertId,
                Title = title,
                Message = message,
                NotificationType = NotificationType.ConsultationResponse,
                Link = $"/consultations/{consultation.Id}",
                RelatedEntityType = "Consultation",
                RelatedEntityId = consultation.Id
            });
        }
        catch (Exception ex)
        {
            // Log but do not propagate — consultation is already saved
            _logger.LogWarning(ex, "Could not notify about closed consultation {ConsultationId}", requestId);
        }

        return await MapToDtoAsync(consultation);
    }

    public async Task<int> GetPendingCountAsync()
    {
        return await _unitOfWork.Consultations.GetPendingCountAsync();
    }

    private async Task<ConsultationDto> MapToDtoAsync(ConsultationRequest request)
    {
        var dto = new ConsultationDto
        {
            Id = request.Id,
            UserId = request.UserId,
            UserName = "Người dùng",
            ExpertId = request.ExpertId,
            ExpertName = null,
            PlantId = request.PlantId,
            PlantName = "Cây cảnh",
            Subject = request.Subject,
            Description = request.Description,
            ExpertNotes = request.ExpertNotes,
            Recommendations = request.Recommendations,
            Status = request.Status.ToString(),
            Severity = request.Severity.ToString(),
            ResolvedAt = request.ResolvedAt,
            CreatedAt = request.CreatedAt
        };

        var plant = await _unitOfWork.Plants.GetByIdAsync(request.PlantId);
        if (plant != null)
        {
            dto.PlantName = plant.PlantName;
        }

        var user = await _iamGrpcClient.GetUserByIdAsync(request.UserId);
        if (user != null)
        {
            dto.UserName = user.FullName;
        }

        if (request.ExpertId.HasValue)
        {
            var expert = await _iamGrpcClient.GetUserByIdAsync(request.ExpertId.Value);
            dto.ExpertName = expert?.FullName;
        }

        var rating = await _unitOfWork.ExpertRatings.GetByConsultationRequestIdAsync(request.Id);
        if (rating != null)
        {
            dto.RatingScore = rating.RatingScore;
            dto.RatingComment = rating.Comment;
        }

        return dto;
    }
}

public class NotificationService : INotificationService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationBroadcaster _broadcaster;

    public NotificationService(IUnitOfWork unitOfWork, INotificationBroadcaster broadcaster)
    {
        _unitOfWork = unitOfWork;
        _broadcaster = broadcaster;
    }

    public async Task<IEnumerable<NotificationDto>> GetUserNotificationsAsync(long userId)
    {
        var notifications = await _unitOfWork.Notifications.GetByUserIdAsync(userId);
        return notifications.Select(MapToDto);
    }

    public async Task<IEnumerable<NotificationDto>> GetUnreadNotificationsAsync(long userId)
    {
        var notifications = await _unitOfWork.Notifications.GetUnreadByUserIdAsync(userId);
        return notifications.Select(MapToDto);
    }

    public async Task<int> GetUnreadCountAsync(long userId)
    {
        return await _unitOfWork.Notifications.GetUnreadCountAsync(userId);
    }

    public async Task<NotificationDto> CreateAsync(CreateNotificationRequest request)
    {
        var notification = new Notification
        {
            UserId = request.UserId,
            SenderId = request.SenderId,
            Title = request.Title,
            Message = request.Message,
            NotificationType = request.NotificationType,
            Link = request.Link,
            RelatedEntityType = request.RelatedEntityType,
            RelatedEntityId = request.RelatedEntityId,
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        };

        var created = await _unitOfWork.Notifications.AddAsync(notification);
        await _unitOfWork.SaveChangesAsync();

        var dto = MapToDto(created);

        // Push real-time notification to the user
        await _broadcaster.BroadcastNotificationAsync(dto, request.UserId);

        return dto;
    }

    public async Task MarkAsReadAsync(long userId, long id)
    {
        if (!await _unitOfWork.Notifications.MarkAsReadAsync(userId, id))
            throw new NotFoundException("Notification not found");
    }

    public async Task MarkAllAsReadAsync(long userId)
    {
        await _unitOfWork.Notifications.MarkAllAsReadAsync(userId);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task DeleteAsync(long userId, long id)
    {
        var notif = await _unitOfWork.Notifications.GetByIdAsync(id);
        if (notif == null)
            throw new InvalidOperationException("Notification not found");

        if (notif.UserId != userId)
            throw new UnauthorizedAccessException("You are not allowed to delete this notification");

        await _unitOfWork.Notifications.DeleteAsync(id);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task DeleteAllAsync(long userId)
    {
        await _unitOfWork.Notifications.DeleteAllAsync(userId);
        await _unitOfWork.SaveChangesAsync();
    }

    private static NotificationDto MapToDto(Notification notification)
    {
        return new NotificationDto
        {
            Id = notification.Id,
            UserId = notification.UserId,
            SenderId = notification.SenderId,
            Title = notification.Title,
            Message = notification.Message,
            NotificationType = notification.NotificationType?.ToString(),
            Link = notification.Link,
            IsRead = notification.IsRead,
            CreatedAt = notification.CreatedAt,
            ReadAt = notification.ReadAt,
            RelatedEntityType = notification.RelatedEntityType,
            RelatedEntityId = notification.RelatedEntityId
        };
    }
}

public class DashboardService : IDashboardService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IIAMGrpcClient _iamGrpcClient;

    public DashboardService(IUnitOfWork unitOfWork, IIAMGrpcClient iamGrpcClient)
    {
        _unitOfWork = unitOfWork;
        _iamGrpcClient = iamGrpcClient;
    }

    public async Task<DashboardStatsDto> GetUserDashboardAsync(long userId)
    {
        var plants = (await _unitOfWork.Plants.GetByUserIdAsync(userId)).ToList();
        var consultations = (await _unitOfWork.Consultations.GetByUserIdAsync(userId)).ToList();

        var totalCareActions = 0;
        foreach (var plant in plants)
        {
            var logs = await _unitOfWork.CareLogs.GetByPlantIdAsync(plant.Id);
            totalCareActions += logs.Count();
        }

        return new DashboardStatsDto
        {
            TotalPlants = plants.Count,
            PlantsNeedingWater = plants.Count(p => p.NextWateringAt.HasValue && p.NextWateringAt <= DateTime.UtcNow),
            TotalConsultations = consultations.Count,
            PendingConsultations = consultations.Count(c => c.Status == ConsultationStatus.Pending),
            CompletedConsultations = consultations.Count(c => c.Status == ConsultationStatus.Completed),
            TotalCareActions = totalCareActions,
            GeneratedAt = DateTime.UtcNow
        };
    }

    public async Task<AdminDashboardDto> GetAdminDashboardAsync()
    {
        var plants = (await _unitOfWork.Plants.GetAllAsync()).ToList();
        var consultations = (await _unitOfWork.Consultations.GetAllAsync()).ToList();

        // Fetch user counts from IAM Service via gRPC
        var userCounts = await _iamGrpcClient.GetUserCountsAsync();

        return new AdminDashboardDto
        {
            TotalUsers = userCounts.TotalUsers,
            TotalExperts = userCounts.ExpertsCount,
            TotalPlants = plants.Count,
            TotalConsultations = consultations.Count,
            PendingConsultations = consultations.Count(c => c.Status == ConsultationStatus.Pending),
            CompletedConsultations = consultations.Count(c => c.Status == ConsultationStatus.Completed),
            GeneratedAt = DateTime.UtcNow
        };
    }
}
