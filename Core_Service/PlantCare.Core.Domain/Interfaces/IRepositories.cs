using PlantCare.Core.Domain.Entities;

namespace PlantCare.Core.Domain.Interfaces;

public interface IPlantRepository
{
    Task<Plant?> GetByIdAsync(long id);
    Task<Plant?> GetByIdWithDetailsAsync(long id);
    Task<IEnumerable<Plant>> GetByUserIdAsync(long userId);
    Task<IEnumerable<Plant>> GetAllAsync();
    Task<IEnumerable<Plant>> GetPlantsNeedingWaterAsync();
    Task<Plant> AddAsync(Plant plant);
    Task UpdateAsync(Plant plant);
    Task DeleteAsync(long id);
    Task<int> GetTotalCountAsync();
}

public interface IPlantSpeciesRepository
{
    Task<PlantSpecies?> GetByIdAsync(long id);
    Task<IEnumerable<PlantSpecies>> GetAllAsync();
    Task<bool> IsInUseAsync(long speciesId);
    Task<PlantSpecies> AddAsync(PlantSpecies species);
    Task UpdateAsync(PlantSpecies species);
    Task DeleteAsync(long id);
}

public interface ICareLogRepository
{
    Task<IEnumerable<CareLog>> GetByPlantIdAsync(long plantId);
    Task<CareLog> AddAsync(CareLog careLog);
}

public interface ISymptomRepository
{
    Task<IEnumerable<Symptom>> GetAllAsync();
    Task<Symptom?> GetByIdAsync(int id);
    Task<bool> IsInUseAsync(int symptomId);
    Task<Symptom> AddAsync(Symptom symptom);
    Task UpdateAsync(Symptom symptom);
    Task DeleteAsync(int id);
}

public interface IPlantSymptomRepository
{
    Task<IEnumerable<PlantSymptom>> GetByPlantIdAsync(long plantId);
    Task<PlantSymptom?> GetByIdAsync(long id);
    Task<PlantSymptom> AddAsync(PlantSymptom plantSymptom);
    Task UpdateAsync(PlantSymptom plantSymptom);
    Task DeleteAsync(long id);
}

public interface IConsultationRepository
{
    Task<ConsultationRequest?> GetByIdAsync(long id);
    Task<IEnumerable<ConsultationRequest>> GetByUserIdAsync(long userId);
    Task<IEnumerable<ConsultationRequest>> GetByExpertIdAsync(long expertId);
    Task<bool> IsAssignedToPlantAsync(long expertId, long plantId);
    Task<IEnumerable<ConsultationRequest>> GetAllAsync();
    Task<IEnumerable<ConsultationRequest>> GetPendingAsync();
    Task<ConsultationRequest> AddAsync(ConsultationRequest request);
    Task UpdateAsync(ConsultationRequest request);
    Task<int> GetPendingCountAsync();
}

public interface INotificationRepository
{
    Task<Notification?> GetByIdAsync(long id);
    Task<IEnumerable<Notification>> GetByUserIdAsync(long userId);
    Task<IEnumerable<Notification>> GetUnreadByUserIdAsync(long userId);
    Task<int> GetUnreadCountAsync(long userId);
    Task<Notification> AddAsync(Notification notification);
    /// <summary>Returns false when the user has no such notification.</summary>
    Task<bool> MarkAsReadAsync(long userId, long id);
    Task MarkAllAsReadAsync(long userId);
    Task DeleteAsync(long id);
    Task DeleteAllAsync(long userId);
}

public interface IExpertProfileRepository
{
    Task<ExpertProfile?> GetByUserIdAsync(long userId);
    Task<IEnumerable<ExpertProfile>> GetAllAsync();
    Task<ExpertProfile> AddAsync(ExpertProfile profile);
    Task UpdateAsync(ExpertProfile profile);
}

public interface IExpertRatingRepository
{
    Task<ExpertRating?> GetByConsultationRequestIdAsync(long consultationRequestId);
    Task<IEnumerable<ExpertRating>> GetByExpertIdAsync(long expertId);
    Task<IEnumerable<ExpertRating>> GetAllAsync();
    Task<ExpertRating> AddAsync(ExpertRating rating);
}

public interface IChatMessageRepository
{
    Task<IEnumerable<ChatMessage>> GetByConsultationIdAsync(long consultationId, int page, int pageSize);
    Task<ChatMessage> AddAsync(ChatMessage message);
    Task MarkAsReadAsync(long consultationId, long readerId);
}
