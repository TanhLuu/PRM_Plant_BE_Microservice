using PlantCare.AI.Domain.Entities;

namespace PlantCare.AI.Domain.Interfaces;

public interface IChatHistoryRepository
{
    Task<List<ChatHistory>> GetByUserIdAsync(long userId, int limit = 10);
    Task<ChatHistory> AddAsync(ChatHistory chatHistory);
    Task ClearByUserIdAsync(long userId);
}
