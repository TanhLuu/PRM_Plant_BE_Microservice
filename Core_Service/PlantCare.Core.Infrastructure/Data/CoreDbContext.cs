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

        // Plant seed (UserId matches iam.User.Id: 1 = Admin, 3 = Regular User)
        modelBuilder.Entity<Plant>().HasData(
            new Plant
            {
                Id = 1,
                UserId = 3,
                SpeciesId = 1,
                PlantName = "Monstera của mẹ",
                Location = "Phòng khách",
                AcquiredDate = new DateTime(2024, 3, 15, 0, 0, 0, DateTimeKind.Utc),
                CurrentHealthScore = 85,
                LastWateredAt = new DateTime(2026, 6, 22, 9, 0, 0, DateTimeKind.Utc),
                LastFertilizedAt = new DateTime(2026, 5, 10, 9, 0, 0, DateTimeKind.Utc),
                NextWateringAt = new DateTime(2026, 6, 29, 9, 0, 0, DateTimeKind.Utc),
                ImageUrl = "https://example.com/plants/monstera1.jpg",
                Notes = "Cây trồng đầu tiên, tưới nước đều đặn mỗi tuần.",
                IsDeleted = false,
                CreatedAt = new DateTime(2024, 3, 15, 0, 0, 0, DateTimeKind.Utc)
            },
            new Plant
            {
                Id = 2,
                UserId = 3,
                SpeciesId = 2,
                PlantName = "Snake Plant bàn làm việc",
                Location = "Phòng làm việc",
                AcquiredDate = new DateTime(2024, 5, 1, 0, 0, 0, DateTimeKind.Utc),
                CurrentHealthScore = 92,
                LastWateredAt = new DateTime(2026, 6, 15, 8, 0, 0, DateTimeKind.Utc),
                NextWateringAt = new DateTime(2026, 6, 29, 8, 0, 0, DateTimeKind.Utc),
                Notes = "Rất dễ chăm, ít cần tưới.",
                IsDeleted = false,
                CreatedAt = new DateTime(2024, 5, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Plant
            {
                Id = 3,
                UserId = 3,
                SpeciesId = 3,
                PlantName = "Pothos ban công",
                Location = "Ban công",
                AcquiredDate = new DateTime(2024, 6, 10, 0, 0, 0, DateTimeKind.Utc),
                CurrentHealthScore = 78,
                LastWateredAt = new DateTime(2026, 6, 24, 7, 30, 0, DateTimeKind.Utc),
                LastFertilizedAt = new DateTime(2026, 4, 20, 7, 30, 0, DateTimeKind.Utc),
                NextWateringAt = new DateTime(2026, 7, 1, 7, 30, 0, DateTimeKind.Utc),
                ImageUrl = "https://example.com/plants/pothos1.jpg",
                Notes = "Lá hơi vàng gần đây, cần theo dõi.",
                IsDeleted = false,
                CreatedAt = new DateTime(2024, 6, 10, 0, 0, 0, DateTimeKind.Utc)
            },
            new Plant
            {
                Id = 4,
                UserId = 1,
                SpeciesId = 1,
                PlantName = "Monstera văn phòng",
                Location = "Văn phòng admin",
                AcquiredDate = new DateTime(2024, 2, 1, 0, 0, 0, DateTimeKind.Utc),
                CurrentHealthScore = 95,
                LastWateredAt = new DateTime(2026, 6, 25, 10, 0, 0, DateTimeKind.Utc),
                LastFertilizedAt = new DateTime(2026, 5, 20, 10, 0, 0, DateTimeKind.Utc),
                NextWateringAt = new DateTime(2026, 7, 2, 10, 0, 0, DateTimeKind.Utc),
                Notes = "Cây trang trí văn phòng.",
                IsDeleted = false,
                CreatedAt = new DateTime(2024, 2, 1, 0, 0, 0, DateTimeKind.Utc)
            }
        );

        // CareLog seed (PlantId must match Plant seed above)
        modelBuilder.Entity<CareLog>().HasData(
            new CareLog
            {
                Id = 1,
                PlantId = 1,
                ActionType = CareActionType.Watering,
                Notes = "Tưới 200ml nước, đất đã khô.",
                ActionDate = new DateTime(2026, 6, 22, 9, 0, 0, DateTimeKind.Utc),
                CreatedAt = new DateTime(2026, 6, 22, 9, 0, 0, DateTimeKind.Utc)
            },
            new CareLog
            {
                Id = 2,
                PlantId = 1,
                ActionType = CareActionType.Fertilizing,
                Notes = "Bón phân NPK 20-20-15.",
                ActionDate = new DateTime(2026, 5, 10, 9, 0, 0, DateTimeKind.Utc),
                CreatedAt = new DateTime(2026, 5, 10, 9, 0, 0, DateTimeKind.Utc)
            },
            new CareLog
            {
                Id = 3,
                PlantId = 2,
                ActionType = CareActionType.Watering,
                Notes = "Tưới nhẹ, đất vẫn còn ẩm.",
                ActionDate = new DateTime(2026, 6, 15, 8, 0, 0, DateTimeKind.Utc),
                CreatedAt = new DateTime(2026, 6, 15, 8, 0, 0, DateTimeKind.Utc)
            },
            new CareLog
            {
                Id = 4,
                PlantId = 3,
                ActionType = CareActionType.Watering,
                Notes = "Tưới 150ml nước.",
                ActionDate = new DateTime(2026, 6, 24, 7, 30, 0, DateTimeKind.Utc),
                CreatedAt = new DateTime(2026, 6, 24, 7, 30, 0, DateTimeKind.Utc)
            },
            new CareLog
            {
                Id = 5,
                PlantId = 3,
                ActionType = CareActionType.PestControl,
                Notes = "Phun thuốc trừ rệp, lá có dấu hiệu bị côn trùng.",
                ActionDate = new DateTime(2026, 6, 18, 7, 30, 0, DateTimeKind.Utc),
                CreatedAt = new DateTime(2026, 6, 18, 7, 30, 0, DateTimeKind.Utc)
            },
            new CareLog
            {
                Id = 6,
                PlantId = 4,
                ActionType = CareActionType.Pruning,
                Notes = "Cắt tỉa lá vàng, dây leo đã dài.",
                ActionDate = new DateTime(2026, 6, 10, 10, 0, 0, DateTimeKind.Utc),
                CreatedAt = new DateTime(2026, 6, 10, 10, 0, 0, DateTimeKind.Utc)
            }
        );

        // PlantSymptom seed (PlantId + SymptomId must match seeded values)
        modelBuilder.Entity<PlantSymptom>().HasData(
            new PlantSymptom
            {
                Id = 1,
                PlantId = 1,
                SymptomId = 1,
                SeverityLevel = SeverityLevel.Mild,
                Notes = "Một vài lá phía dưới chuyển vàng.",
                RecordedAt = new DateTime(2026, 6, 20, 9, 0, 0, DateTimeKind.Utc)
            },
            new PlantSymptom
            {
                Id = 2,
                PlantId = 3,
                SymptomId = 1,
                SeverityLevel = SeverityLevel.Moderate,
                Notes = "Nhiều lá vàng, kiểm tra độ ẩm đất.",
                RecordedAt = new DateTime(2026, 6, 23, 7, 30, 0, DateTimeKind.Utc)
            },
            new PlantSymptom
            {
                Id = 3,
                PlantId = 3,
                SymptomId = 6,
                SeverityLevel = SeverityLevel.Severe,
                Notes = "Phát hiện rệp ở mặt dưới lá.",
                RecordedAt = new DateTime(2026, 6, 18, 7, 30, 0, DateTimeKind.Utc)
            }
        );

        // UserNotificationSetting seed (UserId matches iam.User.Id)
        modelBuilder.Entity<UserNotificationSetting>().HasData(
            new UserNotificationSetting { Id = 1, UserId = 3, NotificationType = NotificationType.WateringReminder, IsEnabled = true },
            new UserNotificationSetting { Id = 2, UserId = 3, NotificationType = NotificationType.FertilizingReminder, IsEnabled = true },
            new UserNotificationSetting { Id = 3, UserId = 3, NotificationType = NotificationType.ConsultationResponse, IsEnabled = true },
            new UserNotificationSetting { Id = 4, UserId = 3, NotificationType = NotificationType.AIAnalysisComplete, IsEnabled = false },
            new UserNotificationSetting { Id = 5, UserId = 3, NotificationType = NotificationType.ExpertAdvice, IsEnabled = true },
            new UserNotificationSetting { Id = 6, UserId = 1, NotificationType = NotificationType.System, IsEnabled = true }
        );
    }
}
