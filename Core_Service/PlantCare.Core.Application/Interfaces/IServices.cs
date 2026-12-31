using PlantCare.Core.Application.DTOs;
using PlantCare.Core.Domain.Interfaces;

namespace PlantCare.Core.Application.Interfaces;

public interface IUnitOfWork : IDisposable
{
    IPlantRepository Plants { get; }
    IPlantSpeciesRepository PlantSpecies { get; }
    ICareLogRepository CareLogs { get; }
    ISymptomRepository Symptoms { get; }
    IPlantSymptomRepository PlantSymptoms { get; }
    IConsultationRepository Consultations { get; }
    INotificationRepository Notifications { get; }
    IExpertProfileRepository ExpertProfiles { get; }
    IExpertRatingRepository ExpertRatings { get; }
    IChatMessageRepository ChatMessages { get; }
    Task<int> SaveChangesAsync();
}

public interface IPlantService
{
    /// <summary>For other services, which check access themselves.</summary>
    Task<PlantDto?> GetByIdAsync(long id);
    Task<PlantDto> GetForUserAsync(long userId, long plantId);
    Task<IEnumerable<PlantDto>> GetByUserIdAsync(long userId);
    Task<IEnumerable<PlantDto>> GetAllAsync();
    Task<IEnumerable<PlantDto>> GetPlantsNeedingWaterAsync();
    Task<PlantDto> CreateAsync(long userId, CreatePlantRequest request);
    Task<PlantDto> UpdateAsync(long userId, long plantId, UpdatePlantRequest request);
    Task DeleteAsync(long userId, long plantId);
    Task<int> GetTotalPlantsAsync();
}

public interface IPlantSpeciesService
{
    Task<IEnumerable<PlantSpeciesDto>> GetAllAsync();
    Task<PlantSpeciesDto?> GetByIdAsync(long id);
    Task<PlantSpeciesDto> CreateAsync(CreatePlantSpeciesRequest request);
    Task<PlantSpeciesDto> UpdateAsync(long id, UpdatePlantSpeciesRequest request);
    Task DeleteAsync(long id);
}

public interface ICareService
{
    Task<IEnumerable<CareLogDto>> GetPlantCareLogsAsync(long userId, long plantId);
    Task<CareLogDto> LogCareActionAsync(long userId, long plantId, CreateCareLogRequest request);
    Task RecordSymptomAsync(long userId, long plantId, RecordSymptomRequest request);
    Task<PlantSymptomDto> UpdatePlantSymptomAsync(long userId, long plantId, long symptomRecordId, RecordSymptomRequest request);
    Task DeletePlantSymptomAsync(long userId, long plantId, long symptomRecordId);
    Task<IEnumerable<PlantSymptomDto>> GetPlantSymptomsAsync(long userId, long plantId);
    Task<IEnumerable<SymptomDto>> GetAllSymptomsAsync();
    Task<SymptomDto?> GetSymptomByIdAsync(int id);
    Task<SymptomDto> CreateSymptomAsync(CreateSymptomRequest request);
    Task<SymptomDto> UpdateSymptomAsync(int id, UpdateSymptomRequest request);
    Task DeleteSymptomAsync(int id);
}

public interface IConsultationService
{
    Task<ConsultationDto> CreateRequestAsync(long userId, CreateConsultationRequest request);
    Task<IEnumerable<ConsultationDto>> GetUserRequestsAsync(long userId);
    Task<ConsultationDto> GetForUserAsync(long userId, bool isAdmin, long id);
    Task<IEnumerable<ConsultationDto>> GetAllConsultationsAsync();
    Task<IEnumerable<ConsultationDto>> GetExpertRequestsAsync(long expertId);
    Task<ConsultationDto> AcceptRequestAsync(long expertId, long requestId);
    Task<ConsultationDto> CompleteRequestAsync(long expertId, long requestId, ExpertConsultationResponse response);
    Task<int> GetPendingCountAsync();
}

public interface INotificationService
{
    Task<IEnumerable<NotificationDto>> GetUserNotificationsAsync(long userId);
    Task<IEnumerable<NotificationDto>> GetUnreadNotificationsAsync(long userId);
    Task<int> GetUnreadCountAsync(long userId);
    Task<NotificationDto> CreateAsync(CreateNotificationRequest request);
    Task MarkAsReadAsync(long userId, long id);
    Task MarkAllAsReadAsync(long userId);
    Task DeleteAsync(long userId, long id);
    Task DeleteAllAsync(long userId);
}

public interface IDashboardService
{
    Task<DashboardStatsDto> GetUserDashboardAsync(long userId);
    Task<AdminDashboardDto> GetAdminDashboardAsync();
}

public interface IExpertService
{
    Task<ExpertProfileDto?> GetProfileByUserIdAsync(long userId);
    Task<ExpertProfileDto> UpdateProfileAsync(long userId, UpdateExpertProfileRequest request);
    Task<IEnumerable<ExpertProfileDto>> GetAllExpertProfilesAsync();
    Task<ExpertRatingDto> RateExpertAsync(long userId, long consultationId, RateExpertRequest request);
    Task<IEnumerable<ExpertRatingDto>> GetExpertRatingsAsync(long expertId);
    Task<IEnumerable<ExpertRatingDto>> GetAllRatingsAsync();
}

public interface IChatService
{
    Task<IEnumerable<ChatMessageDto>> GetChatHistoryAsync(long userId, long consultationId, int page, int pageSize);
    Task<ChatMessageDto> SaveMessageAsync(long senderId, long consultationId, SendMessageRequest request);
    Task EnsureParticipantAsync(long userId, long consultationId);
    Task MarkAsReadAsync(long consultationId, long readerId);
    Task<long> GetOrCreateConsultationForChatAsync(long userId, long expertId);
}
