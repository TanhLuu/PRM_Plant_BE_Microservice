using Microsoft.EntityFrameworkCore;
using PlantCare.Core.Domain.Entities;
using PlantCare.Shared.Domain.Enums;

namespace PlantCare.Core.Infrastructure.Data;

public class CoreDbContext : DbContext
{
    public CoreDbContext(DbContextOptions<CoreDbContext> options) : base(options)
    {
    }

    public DbSet<Plant> Plants => Set<Plant>();
    public DbSet<PlantSpecies> PlantSpecies => Set<PlantSpecies>();
    public DbSet<Symptom> Symptoms => Set<Symptom>();
    public DbSet<PlantSymptom> PlantSymptoms => Set<PlantSymptom>();
    public DbSet<CareLog> CareLogs => Set<CareLog>();
    public DbSet<ConsultationRequest> ConsultationRequests => Set<ConsultationRequest>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<UserNotificationSetting> UserNotificationSettings => Set<UserNotificationSetting>();
    public DbSet<ExpertProfile> ExpertProfiles => Set<ExpertProfile>();
    public DbSet<ExpertRating> ExpertRatings => Set<ExpertRating>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        // Use core schema
        modelBuilder.HasDefaultSchema("core");

        modelBuilder.Entity<ExpertProfile>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.UserId).IsUnique();
        });

        modelBuilder.Entity<ExpertRating>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.ConsultationRequestId).IsUnique();
        });

        modelBuilder.Entity<ChatMessage>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.ConsultationRequestId);
            entity.HasIndex(e => new { e.ConsultationRequestId, e.CreatedAt });
        });

        // PlantSpecies seed
        modelBuilder.Entity<PlantSpecies>().HasData(
            new PlantSpecies { Id = 1, SpeciesName = "Monstera Deliciosa", ScientificName = "Monstera deliciosa", RecommendedWaterIntervalDays = 7, RecommendedLightLevel = LightLevel.Medium, Description = "Popular tropical plant", CareInstructions = "Water when top inch is dry", CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc) },
            new PlantSpecies { Id = 2, SpeciesName = "Snake Plant", ScientificName = "Sansevieria trifasciata", RecommendedWaterIntervalDays = 14, RecommendedLightLevel = LightLevel.Low, Description = "Hardy plant", CareInstructions = "Water every 2-3 weeks", CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc) },
            new PlantSpecies { Id = 3, SpeciesName = "Pothos", ScientificName = "Epipremnum aureum", RecommendedWaterIntervalDays = 7, RecommendedLightLevel = LightLevel.Low, Description = "Easy-care vine", CareInstructions = "Water when soil feels dry", CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc) }
        );

        // Symptom seed
        modelBuilder.Entity<Symptom>().HasData(
            new Symptom { Id = 1, SymptomName = "Yellow Leaves", Description = "Leaves turning yellow" },
            new Symptom { Id = 2, SymptomName = "Brown Spots", Description = "Brown spots on leaves" },
            new Symptom { Id = 3, SymptomName = "Wilted", Description = "Plant appears wilted" },
            new Symptom { Id = 4, SymptomName = "Dry Soil", Description = "Soil is dry" },
            new Symptom { Id = 5, SymptomName = "Root Rot", Description = "Roots appear brown/black" },
            new Symptom { Id = 6, SymptomName = "Pest Infestation", Description = "Signs of pests" }
        );

        // ExpertProfile seed
        modelBuilder.Entity<ExpertProfile>().HasData(
            new ExpertProfile
            {
                Id = 1,
                UserId = 2,
                Description = "Chuyên gia chăm sóc cây cảnh nhiệt đới với hơn 5 năm kinh nghiệm. Chuyên trị các loại bệnh cây trồng nhà kính.",
                Specialization = "Cây cảnh nhiệt đới & Monstera",
                AverageRating = 4.8,
                RatingCount = 1,
                CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                IsDeleted = false
            }
        );
    }
}
