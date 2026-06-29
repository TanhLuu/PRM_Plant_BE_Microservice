using Microsoft.EntityFrameworkCore;
using PlantCare.AI.Application.Interfaces;
using PlantCare.AI.Domain.Entities;
using PlantCare.AI.Domain.Interfaces;
using PlantCare.AI.Infrastructure.Data;
using PlantCare.AI.Infrastructure.Repositories;

namespace PlantCare.AI.Infrastructure;

public class UnitOfWork : IUnitOfWork
{
    private readonly AIDbContext _context;
    private IChatHistoryRepository? _chatHistories;

    public UnitOfWork(AIDbContext context)
    {
        _context = context;
    }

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
