using PlantCare.AI.Domain.Entities;

namespace PlantCare.AI.Domain.Interfaces;

public interface IAIAnalysisRepository
{
    Task<AIAnalysis?> GetByIdAsync(long id);
    Task<IEnumerable<AIAnalysis>> GetByPlantIdAsync(long plantId);
    Task<AIAnalysis?> GetLatestByPlantIdAsync(long plantId);
    Task<AIAnalysis> AddAsync(AIAnalysis analysis);
    Task<int> GetTotalTokenUsedAsync();
}

public interface IChatHistoryRepository
{
    Task<List<ChatHistory>> GetByUserIdAsync(long userId, int limit = 10);
    Task<ChatHistory> AddAsync(ChatHistory chatHistory);
    Task ClearByUserIdAsync(long userId);
}
