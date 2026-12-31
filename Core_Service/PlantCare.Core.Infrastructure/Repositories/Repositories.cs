using Microsoft.EntityFrameworkCore;
using PlantCare.Core.Domain.Entities;
using PlantCare.Core.Domain.Interfaces;
using PlantCare.Core.Infrastructure.Data;
using PlantCare.Shared.Domain.Enums;

namespace PlantCare.Core.Infrastructure.Repositories;

public class PlantRepository : IPlantRepository
{
    private readonly CoreDbContext _context;
    private readonly DbSet<Plant> _dbSet;

    public PlantRepository(CoreDbContext context)
    {
        _context = context;
        _dbSet = context.Set<Plant>();
    }

    public async Task<Plant?> GetByIdAsync(long id) => await _dbSet.FirstOrDefaultAsync(p => p.Id == id);
    public async Task<Plant?> GetByIdWithDetailsAsync(long id) => await _dbSet.Include(p => p.Species).FirstOrDefaultAsync(p => p.Id == id);

    public async Task<IEnumerable<Plant>> GetByUserIdAsync(long userId) =>
        await _dbSet.Include(p => p.Species).Where(p => p.UserId == userId && !p.IsDeleted).ToListAsync();

    public async Task<IEnumerable<Plant>> GetAllAsync() =>
        await _dbSet.Include(p => p.Species).Where(p => !p.IsDeleted).ToListAsync();

    public async Task<IEnumerable<Plant>> GetPlantsNeedingWaterAsync() =>
        await _dbSet.Where(p => !p.IsDeleted && p.NextWateringAt <= DateTime.UtcNow).ToListAsync();

    public async Task<Plant> AddAsync(Plant plant) { await _dbSet.AddAsync(plant); return plant; }
    public Task UpdateAsync(Plant plant) { _dbSet.Update(plant); return Task.CompletedTask; }
    public async Task DeleteAsync(long id)
    {
        var plant = await _dbSet.FindAsync(id);
        if (plant != null) { plant.IsDeleted = true; plant.DeletedAt = DateTime.UtcNow; }
    }
    public async Task<int> GetTotalCountAsync() => await _dbSet.CountAsync(p => !p.IsDeleted);
}

public class PlantSpeciesRepository : IPlantSpeciesRepository
{
    private readonly CoreDbContext _context;
    private readonly DbSet<PlantSpecies> _dbSet;

    public PlantSpeciesRepository(CoreDbContext context)
    {
        _context = context;
        _dbSet = context.Set<PlantSpecies>();
    }

    public async Task<PlantSpecies?> GetByIdAsync(long id) => await _dbSet.FindAsync(id);
    public async Task<IEnumerable<PlantSpecies>> GetAllAsync() => await _dbSet.ToListAsync();

    public async Task<bool> IsInUseAsync(long speciesId) =>
        await _context.Set<Plant>().AnyAsync(p => p.SpeciesId == speciesId && !p.IsDeleted);

    public async Task<PlantSpecies> AddAsync(PlantSpecies species)
    {
        await _dbSet.AddAsync(species);
        return species;
    }

    public Task UpdateAsync(PlantSpecies species)
    {
        _dbSet.Update(species);
        return Task.CompletedTask;
    }

    public async Task DeleteAsync(long id)
    {
        var species = await _dbSet.FindAsync(id);
        if (species != null)
        {
            _dbSet.Remove(species);
        }
    }
}

public class CareLogRepository : ICareLogRepository
{
    private readonly CoreDbContext _context;
    private readonly DbSet<CareLog> _dbSet;

    public CareLogRepository(CoreDbContext context)
    {
        _context = context;
        _dbSet = context.Set<CareLog>();
    }

    public async Task<IEnumerable<CareLog>> GetByPlantIdAsync(long plantId) =>
        await _dbSet.Where(c => c.PlantId == plantId).OrderByDescending(c => c.ActionDate).ToListAsync();

    public async Task<CareLog> AddAsync(CareLog careLog) { await _dbSet.AddAsync(careLog); return careLog; }
}

public class SymptomRepository : ISymptomRepository
{
    private readonly CoreDbContext _context;
    private readonly DbSet<Symptom> _dbSet;

    public SymptomRepository(CoreDbContext context)
    {
        _context = context;
        _dbSet = context.Set<Symptom>();
    }

    public async Task<IEnumerable<Symptom>> GetAllAsync() => await _dbSet.ToListAsync();
    public async Task<Symptom?> GetByIdAsync(int id) => await _dbSet.FindAsync(id);

    public async Task<bool> IsInUseAsync(int symptomId) =>
        await _context.Set<PlantSymptom>().AnyAsync(ps => ps.SymptomId == symptomId);

    public async Task<Symptom> AddAsync(Symptom symptom)
    {
        await _dbSet.AddAsync(symptom);
        return symptom;
    }

    public Task UpdateAsync(Symptom symptom)
    {
        _dbSet.Update(symptom);
        return Task.CompletedTask;
    }

    public async Task DeleteAsync(int id)
    {
        var symptom = await _dbSet.FindAsync(id);
        if (symptom != null)
        {
            _dbSet.Remove(symptom);
        }
    }
}

public class PlantSymptomRepository : IPlantSymptomRepository
{
    private readonly CoreDbContext _context;
    private readonly DbSet<PlantSymptom> _dbSet;

    public PlantSymptomRepository(CoreDbContext context)
    {
        _context = context;
        _dbSet = context.Set<PlantSymptom>();
    }

    public async Task<IEnumerable<PlantSymptom>> GetByPlantIdAsync(long plantId) =>
        await _dbSet.Include(ps => ps.Symptom).Where(ps => ps.PlantId == plantId).OrderByDescending(ps => ps.RecordedAt).ToListAsync();

    public async Task<PlantSymptom?> GetByIdAsync(long id) => await _dbSet.FindAsync(id);

    public async Task<PlantSymptom> AddAsync(PlantSymptom ps) { await _dbSet.AddAsync(ps); return ps; }

    public Task UpdateAsync(PlantSymptom ps) { _dbSet.Update(ps); return Task.CompletedTask; }

    public async Task DeleteAsync(long id)
    {
        var ps = await _dbSet.FindAsync(id);
        if (ps != null)
        {
            _dbSet.Remove(ps);
        }
    }
}

public class ConsultationRepository : IConsultationRepository
{
    private readonly CoreDbContext _context;
    private readonly DbSet<ConsultationRequest> _dbSet;

    public ConsultationRepository(CoreDbContext context)
    {
        _context = context;
        _dbSet = context.Set<ConsultationRequest>();
    }

    public async Task<ConsultationRequest?> GetByIdAsync(long id) => await _dbSet.FindAsync(id);
    public async Task<IEnumerable<ConsultationRequest>> GetByUserIdAsync(long userId) => await _dbSet.Where(c => c.UserId == userId).ToListAsync();
    public async Task<IEnumerable<ConsultationRequest>> GetByExpertIdAsync(long expertId) => await _dbSet.Where(c => c.ExpertId == expertId).ToListAsync();
    public Task<bool> IsAssignedToPlantAsync(long expertId, long plantId) => _dbSet.AnyAsync(c => c.ExpertId == expertId && c.PlantId == plantId);
    public async Task<IEnumerable<ConsultationRequest>> GetAllAsync() => await _dbSet.ToListAsync();
    public async Task<IEnumerable<ConsultationRequest>> GetPendingAsync() => await _dbSet.Where(c => c.Status == ConsultationStatus.Pending).ToListAsync();
    public async Task<ConsultationRequest> AddAsync(ConsultationRequest request) { await _dbSet.AddAsync(request); return request; }
    public Task UpdateAsync(ConsultationRequest request) { _dbSet.Update(request); return Task.CompletedTask; }
    public async Task<int> GetPendingCountAsync() => await _dbSet.CountAsync(c => c.Status == ConsultationStatus.Pending);
}

public class NotificationRepository : INotificationRepository
{
    private readonly CoreDbContext _context;
    private readonly DbSet<Notification> _dbSet;

    public NotificationRepository(CoreDbContext context)
    {
        _context = context;
        _dbSet = context.Set<Notification>();
    }

    public async Task<Notification?> GetByIdAsync(long id) => await _dbSet.FindAsync(id);

    public async Task<IEnumerable<Notification>> GetByUserIdAsync(long userId) =>
        await _dbSet.Where(n => n.UserId == userId).OrderByDescending(n => n.CreatedAt).ToListAsync();

    public async Task<IEnumerable<Notification>> GetUnreadByUserIdAsync(long userId) =>
        await _dbSet.Where(n => n.UserId == userId && !n.IsRead).OrderByDescending(n => n.CreatedAt).ToListAsync();

    public async Task<int> GetUnreadCountAsync(long userId) =>
        await _dbSet.CountAsync(n => n.UserId == userId && !n.IsRead);

    public async Task<Notification> AddAsync(Notification notification) { await _dbSet.AddAsync(notification); return notification; }
    public async Task<bool> MarkAsReadAsync(long userId, long id) =>
        await _dbSet
            .Where(n => n.Id == id && n.UserId == userId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(n => n.IsRead, true)
                .SetProperty(n => n.ReadAt, n => n.ReadAt ?? DateTime.UtcNow)) > 0;
    public async Task MarkAllAsReadAsync(long userId)
    {
        var notifs = await _dbSet.Where(n => n.UserId == userId && !n.IsRead).ToListAsync();
        var now = DateTime.UtcNow;
        notifs.ForEach(n => { n.IsRead = true; n.ReadAt = now; });
    }

    public async Task DeleteAsync(long id)
    {
        var notif = await _dbSet.FindAsync(id);
        if (notif != null) _dbSet.Remove(notif);
    }

    public async Task DeleteAllAsync(long userId)
    {
        var notifs = await _dbSet.Where(n => n.UserId == userId).ToListAsync();
        _dbSet.RemoveRange(notifs);
    }
}

public class ExpertProfileRepository : IExpertProfileRepository
{
    private readonly CoreDbContext _context;
    private readonly DbSet<ExpertProfile> _dbSet;

    public ExpertProfileRepository(CoreDbContext context)
    {
        _context = context;
        _dbSet = context.Set<ExpertProfile>();
    }

    public async Task<ExpertProfile?> GetByUserIdAsync(long userId) => 
        await _dbSet.FirstOrDefaultAsync(p => p.UserId == userId);

    public async Task<IEnumerable<ExpertProfile>> GetAllAsync() => 
        await _dbSet.ToListAsync();

    public async Task<ExpertProfile> AddAsync(ExpertProfile profile)
    {
        await _dbSet.AddAsync(profile);
        return profile;
    }

    public Task UpdateAsync(ExpertProfile profile)
    {
        _dbSet.Update(profile);
        return Task.CompletedTask;
    }
}

public class ExpertRatingRepository : IExpertRatingRepository
{
    private readonly CoreDbContext _context;
    private readonly DbSet<ExpertRating> _dbSet;

    public ExpertRatingRepository(CoreDbContext context)
    {
        _context = context;
        _dbSet = context.Set<ExpertRating>();
    }

    public async Task<ExpertRating?> GetByConsultationRequestIdAsync(long consultationRequestId) => 
        await _dbSet.FirstOrDefaultAsync(r => r.ConsultationRequestId == consultationRequestId);

    public async Task<IEnumerable<ExpertRating>> GetByExpertIdAsync(long expertId) => 
        await _dbSet.Where(r => r.ExpertId == expertId).OrderByDescending(r => r.CreatedAt).ToListAsync();

    public async Task<IEnumerable<ExpertRating>> GetAllAsync() => 
        await _dbSet.OrderByDescending(r => r.CreatedAt).ToListAsync();

    public async Task<ExpertRating> AddAsync(ExpertRating rating)
    {
        await _dbSet.AddAsync(rating);
        return rating;
    }
}

public class ChatMessageRepository : IChatMessageRepository
{
    private readonly CoreDbContext _context;
    private readonly DbSet<ChatMessage> _dbSet;

    public ChatMessageRepository(CoreDbContext context)
    {
        _context = context;
        _dbSet = context.Set<ChatMessage>();
    }

    public async Task<IEnumerable<ChatMessage>> GetByConsultationIdAsync(long consultationId, int page, int pageSize) =>
        await _dbSet
            .Where(m => m.ConsultationRequestId == consultationId)
            .OrderBy(m => m.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

    public async Task<ChatMessage> AddAsync(ChatMessage message)
    {
        await _dbSet.AddAsync(message);
        return message;
    }

    public async Task MarkAsReadAsync(long consultationId, long readerId)
    {
        var unreadMessages = await _dbSet
            .Where(m => m.ConsultationRequestId == consultationId
                     && m.SenderId != readerId
                     && !m.IsRead)
            .ToListAsync();
        unreadMessages.ForEach(m => m.IsRead = true);
    }
}
