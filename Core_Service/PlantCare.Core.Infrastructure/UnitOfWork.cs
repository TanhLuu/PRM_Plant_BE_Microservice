using Microsoft.EntityFrameworkCore;
using PlantCare.Core.Application.Interfaces;
using PlantCare.Core.Domain.Interfaces;
using PlantCare.Core.Infrastructure.Data;
using PlantCare.Core.Infrastructure.Repositories;

namespace PlantCare.Core.Infrastructure;

public class UnitOfWork : IUnitOfWork
{
    private readonly CoreDbContext _context;
    private IPlantRepository? _plants;
    private IPlantSpeciesRepository? _plantSpecies;
    private ICareLogRepository? _careLogs;
    private ISymptomRepository? _symptoms;
    private IPlantSymptomRepository? _plantSymptoms;
    private IConsultationRepository? _consultations;
    private INotificationRepository? _notifications;
    private IExpertProfileRepository? _expertProfiles;
    private IExpertRatingRepository? _expertRatings;
    private IChatMessageRepository? _chatMessages;

    public UnitOfWork(CoreDbContext context)
    {
        _context = context;
    }

    public IPlantRepository Plants => _plants ??= new PlantRepository(_context);
    public IPlantSpeciesRepository PlantSpecies => _plantSpecies ??= new PlantSpeciesRepository(_context);
    public ICareLogRepository CareLogs => _careLogs ??= new CareLogRepository(_context);
    public ISymptomRepository Symptoms => _symptoms ??= new SymptomRepository(_context);
    public IPlantSymptomRepository PlantSymptoms => _plantSymptoms ??= new PlantSymptomRepository(_context);
    public IConsultationRepository Consultations => _consultations ??= new ConsultationRepository(_context);
    public INotificationRepository Notifications => _notifications ??= new NotificationRepository(_context);
    public IExpertProfileRepository ExpertProfiles => _expertProfiles ??= new ExpertProfileRepository(_context);
    public IExpertRatingRepository ExpertRatings => _expertRatings ??= new ExpertRatingRepository(_context);
    public IChatMessageRepository ChatMessages => _chatMessages ??= new ChatMessageRepository(_context);

    public async Task<int> SaveChangesAsync() => await _context.SaveChangesAsync();
    public void Dispose() => _context.Dispose();
}
