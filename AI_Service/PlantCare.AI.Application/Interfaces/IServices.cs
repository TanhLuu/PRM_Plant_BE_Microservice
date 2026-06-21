using PlantCare.AI.Application.DTOs;
using PlantCare.AI.Domain.Interfaces;

namespace PlantCare.AI.Application.Interfaces;

public interface IUnitOfWork : IDisposable
{
    IAIAnalysisRepository AIAnalyses { get; }
    IChatHistoryRepository ChatHistories { get; }
    Task<int> SaveChangesAsync();
}

public interface IOpenAIService
{
    Task<AIAnalysisResult> AnalyzePlantAsync(AnalyzePlantRequest request);
}

public interface IAIAnalysisService
{
    Task<AIAnalysisDto> AnalyzePlantAsync(long plantId, string plantData);
    Task<AIAnalysisDto?> GetLatestAnalysisAsync(long plantId);
    Task<IEnumerable<AIAnalysisDto>> GetAnalysisHistoryAsync(long plantId);
}

public interface IAIAssistantService
{
    Task<AIStatsResponse> GetAIStatsAsync(int totalPlants, int totalCareActions, int last30DaysActions);
    Task<CareScheduleResponse> GetPersonalizedScheduleAsync(long userId);
    Task<string> GetEnhancedChatResponseAsync(long userId, string userMessage);
    Task ClearChatHistoryAsync(long userId);
}
