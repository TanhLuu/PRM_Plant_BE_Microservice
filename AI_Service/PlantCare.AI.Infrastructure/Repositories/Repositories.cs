using Microsoft.EntityFrameworkCore;
using PlantCare.AI.Domain.Entities;
using PlantCare.AI.Domain.Interfaces;
using PlantCare.AI.Infrastructure.Data;

namespace PlantCare.AI.Infrastructure.Repositories;

public class AIAnalysisRepository : IAIAnalysisRepository
{
    private readonly AIDbContext _context;
    private readonly DbSet<AIAnalysis> _dbSet;

    public AIAnalysisRepository(AIDbContext context)
    {
        _context = context;
        _dbSet = context.Set<AIAnalysis>();
    }

    public async Task<AIAnalysis?> GetByIdAsync(long id)
    {
        return await _dbSet.FirstOrDefaultAsync(a => a.Id == id);
    }

    public async Task<IEnumerable<AIAnalysis>> GetByPlantIdAsync(long plantId)
    {
        return await _dbSet.Where(a => a.PlantId == plantId)
                           .OrderByDescending(a => a.CreatedAt)
                           .ToListAsync();
    }

    public async Task<AIAnalysis?> GetLatestByPlantIdAsync(long plantId)
    {
        return await _dbSet.Where(a => a.PlantId == plantId)
                           .OrderByDescending(a => a.CreatedAt)
                           .FirstOrDefaultAsync();
    }

    public async Task<AIAnalysis> AddAsync(AIAnalysis analysis)
    {
        await _dbSet.AddAsync(analysis);
        return analysis;
    }

    public async Task<int> GetTotalTokenUsedAsync()
    {
        return await _dbSet.SumAsync(a => a.TokenUsed ?? 0);
    }
}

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
                           .OrderByDescending(c => c.CreatedAt)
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
