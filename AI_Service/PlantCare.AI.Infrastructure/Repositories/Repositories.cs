using Microsoft.EntityFrameworkCore;
using PlantCare.AI.Domain.Entities;
using PlantCare.AI.Domain.Interfaces;
using PlantCare.AI.Infrastructure.Data;

namespace PlantCare.AI.Infrastructure.Repositories;

public class ChatHistoryRepository : IChatHistoryRepository
{
    private readonly AIDbContext _context;
    private readonly DbSet<ChatHistory> _dbSet;

    public ChatHistoryRepository(AIDbContext context)
    {
        _context = context;
        _dbSet = context.Set<ChatHistory>();
    }

    public async Task<List<ChatHistory>> GetByUserIdAsync(long userId, int limit = 10)
    {
        return await _dbSet.Where(c => c.UserId == userId)
                           .OrderByDescending(c => c.CreatedAt).ThenByDescending(c => c.Id)
                           .Take(limit)
                           .ToListAsync();
    }

    public async Task<ChatHistory> AddAsync(ChatHistory chatHistory)
    {
        await _dbSet.AddAsync(chatHistory);
        return chatHistory;
    }

    public async Task ClearByUserIdAsync(long userId)
    {
        var chats = await _dbSet.Where(c => c.UserId == userId).ToListAsync();
        _dbSet.RemoveRange(chats);
        await _context.SaveChangesAsync();
    }
}
