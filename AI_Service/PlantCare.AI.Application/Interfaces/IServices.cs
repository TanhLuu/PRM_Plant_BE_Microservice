using PlantCare.AI.Domain.Interfaces;

namespace PlantCare.AI.Application.Interfaces;

public interface IUnitOfWork : IDisposable
{
    IChatHistoryRepository ChatHistories { get; }
    Task<int> SaveChangesAsync();
}

public interface IAIAssistantService
{
    Task<string> GetChatResponseAsync(long userId, string userMessage);
    Task ClearChatHistoryAsync(long userId);
}
