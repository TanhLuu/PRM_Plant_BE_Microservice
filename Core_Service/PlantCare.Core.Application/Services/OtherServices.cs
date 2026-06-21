using PlantCare.Core.Application.DTOs;
using PlantCare.Core.Application.Interfaces;
using PlantCare.Core.Domain.Entities;
using PlantCare.Shared.Domain.Enums;

namespace PlantCare.Core.Application.Services;

public class ConsultationService : IConsultationService
{
    private readonly IUnitOfWork _unitOfWork;

    public ConsultationService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<ConsultationDto> CreateRequestAsync(long userId, CreateConsultationRequest request)
    {
        var consultation = new ConsultationRequest
        {
            UserId = userId,
            PlantId = request.PlantId,
            Subject = request.Subject,
            Description = request.Description,
            Severity = request.Severity,
            Status = ConsultationStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        var created = await _unitOfWork.Consultations.AddAsync(consultation);
        await _unitOfWork.SaveChangesAsync();

        return MapToDto(created);
    }

    public async Task<IEnumerable<ConsultationDto>> GetUserRequestsAsync(long userId)
    {
        var consultations = await _unitOfWork.Consultations.GetByUserIdAsync(userId);
        return consultations.Select(MapToDto);
    }

    public async Task<ConsultationDto?> GetByIdAsync(long id)
    {
        var consultation = await _unitOfWork.Consultations.GetByIdAsync(id);
        return consultation != null ? MapToDto(consultation) : null;
    }

    public async Task<IEnumerable<ConsultationDto>> GetAllConsultationsAsync()
    {
        var consultations = await _unitOfWork.Consultations.GetAllAsync();
        return consultations.Select(MapToDto);
    }

    public async Task<ConsultationDto> AcceptRequestAsync(long expertId, long requestId)
    {
        var consultation = await _unitOfWork.Consultations.GetByIdAsync(requestId);
        if (consultation == null)
            throw new InvalidOperationException("Consultation request not found");

        if (consultation.Status != ConsultationStatus.Pending)
            throw new InvalidOperationException("Request is not pending");

        consultation.ExpertId = expertId;
        consultation.Status = ConsultationStatus.Accepted;
        await _unitOfWork.Consultations.UpdateAsync(consultation);
        await _unitOfWork.SaveChangesAsync();

        return MapToDto(consultation);
    }

    public async Task<ConsultationDto> CompleteRequestAsync(long expertId, long requestId, ExpertConsultationResponse response)
    {
        var consultation = await _unitOfWork.Consultations.GetByIdAsync(requestId);
        if (consultation == null)
            throw new InvalidOperationException("Consultation request not found");

        if (consultation.ExpertId != expertId)
            throw new UnauthorizedAccessException("You are not assigned to this consultation");

        consultation.ExpertNotes = response.ExpertNotes;
        consultation.Recommendations = response.Recommendations;
        consultation.Status = response.Status;
        if (response.Status == ConsultationStatus.Completed)
            consultation.ResolvedAt = DateTime.UtcNow;

        await _unitOfWork.Consultations.UpdateAsync(consultation);
        await _unitOfWork.SaveChangesAsync();

        return MapToDto(consultation);
    }

    public async Task<int> GetPendingCountAsync()
    {
        return await _unitOfWork.Consultations.GetPendingCountAsync();
    }

    private static ConsultationDto MapToDto(ConsultationRequest request)
    {
        return new ConsultationDto
        {
            Id = request.Id,
            UserId = request.UserId,
            UserName = null, // Will be fetched from IAM service
            ExpertId = request.ExpertId,
            ExpertName = null, // Will be fetched from IAM service
            PlantId = request.PlantId,
            PlantName = null, // Will be fetched from plant data
            Subject = request.Subject,
            Description = request.Description,
            ExpertNotes = request.ExpertNotes,
            Recommendations = request.Recommendations,
            Status = request.Status.ToString(),
            Severity = request.Severity.ToString(),
            ResolvedAt = request.ResolvedAt,
            CreatedAt = request.CreatedAt
        };
    }
}

public class NotificationService : INotificationService
{
    private readonly IUnitOfWork _unitOfWork;

    public NotificationService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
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

    public async Task MarkAsReadAsync(long id)
    {
        await _unitOfWork.Notifications.MarkAsReadAsync(id);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task MarkAllAsReadAsync(long userId)
    {
        await _unitOfWork.Notifications.MarkAllAsReadAsync(userId);
        await _unitOfWork.SaveChangesAsync();
    }

    private static NotificationDto MapToDto(Notification notification)
    {
        return new NotificationDto
        {
            Id = notification.Id,
            UserId = notification.UserId,
            Title = notification.Title,
            Message = notification.Message,
            NotificationType = notification.NotificationType?.ToString(),
            IsRead = notification.IsRead,
            CreatedAt = notification.CreatedAt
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
            HealthyPlants = plants.Count(p => p.CurrentHealthScore >= 70),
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
