using Microsoft.EntityFrameworkCore;
using PlantCare.AI.Application.Interfaces;
using PlantCare.AI.Domain.Interfaces;
using PlantCare.AI.Infrastructure.Data;
using PlantCare.AI.Infrastructure.Repositories;

namespace PlantCare.AI.Infrastructure;

public class UnitOfWork : IUnitOfWork
{
    private readonly AIDbContext _context;
    private IAIAnalysisRepository? _aiAnalyses;
    private IChatHistoryRepository? _chatHistories;

    public UnitOfWork(AIDbContext context)
    {
        _context = context;
    }

    public IAIAnalysisRepository AIAnalyses => _aiAnalyses ??= new AIAnalysisRepository(_context);
    public IChatHistoryRepository ChatHistories => _chatHistories ??= new ChatHistoryRepository(_context);

    public async Task<int> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync();
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}
