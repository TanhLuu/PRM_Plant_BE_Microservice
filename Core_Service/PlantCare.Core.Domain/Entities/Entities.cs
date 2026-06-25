using PlantCare.Shared.Domain;
using PlantCare.Shared.Domain.Enums;

namespace PlantCare.Core.Domain.Entities;

public class Plant : AuditableEntity
{
    public long UserId { get; set; }
    public long? SpeciesId { get; set; }
    public string PlantName { get; set; } = string.Empty;
    public string? Location { get; set; }
    public DateTime? AcquiredDate { get; set; }
    public byte? CurrentHealthScore { get; set; }
    public DateTime? LastWateredAt { get; set; }
    public DateTime? LastFertilizedAt { get; set; }
    public DateTime? NextWateringAt { get; set; }
    public string? ImageUrl { get; set; }
    public string? Notes { get; set; }
    public bool IsDeleted { get; set; } = false;
    public DateTime? DeletedAt { get; set; }
    
    public virtual PlantSpecies? Species { get; set; }
    public virtual ICollection<CareLog> CareLogs { get; set; } = new List<CareLog>();
    public virtual ICollection<PlantSymptom> PlantSymptoms { get; set; } = new List<PlantSymptom>();
}

public class PlantSpecies : AuditableEntity
{
    public string SpeciesName { get; set; } = string.Empty;
    public string? ScientificName { get; set; }
    public int? RecommendedWaterIntervalDays { get; set; }
    public LightLevel? RecommendedLightLevel { get; set; }
    public string? Description { get; set; }
    public string? CareInstructions { get; set; }
    
    public virtual ICollection<Plant> Plants { get; set; } = new List<Plant>();
}

public class Symptom
{
    public int Id { get; set; }
    public string SymptomName { get; set; } = string.Empty;
    public string? Description { get; set; }
    
    public virtual ICollection<PlantSymptom> PlantSymptoms { get; set; } = new List<PlantSymptom>();
}

public class PlantSymptom : BaseEntity
{
    public long PlantId { get; set; }
    public int SymptomId { get; set; }
    public SeverityLevel? SeverityLevel { get; set; }
    public string? Notes { get; set; }
    public DateTime RecordedAt { get; set; } = DateTime.UtcNow;
    
    public virtual Plant? Plant { get; set; }
    public virtual Symptom? Symptom { get; set; }
}

public class CareLog : BaseEntity
{
    public long PlantId { get; set; }
    public CareActionType ActionType { get; set; }
    public string? Notes { get; set; }
    public DateTime ActionDate { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public virtual Plant? Plant { get; set; }
}

public class ConsultationRequest : BaseEntity
{
    public long UserId { get; set; }
    public long? ExpertId { get; set; }
    public long PlantId { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? ExpertNotes { get; set; }
    public string? Recommendations { get; set; }
    public ConsultationStatus Status { get; set; } = ConsultationStatus.Pending;
    public SeverityLevel Severity { get; set; } = SeverityLevel.Mild;
    public DateTime? ResolvedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Notification : BaseEntity
{
    public long UserId { get; set; }
    public long? SenderId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public NotificationType? NotificationType { get; set; }
    public string? Link { get; set; }
    public string? RelatedEntityType { get; set; }
    public long? RelatedEntityId { get; set; }
    public bool IsRead { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReadAt { get; set; }
}

public class UserNotificationSetting : BaseEntity
{
    public long UserId { get; set; }
    public NotificationType NotificationType { get; set; }
    public bool IsEnabled { get; set; } = true;
}

public class ExpertProfile : AuditableEntity
{
    public long UserId { get; set; }
    public string? Description { get; set; }
    public string? Specialization { get; set; }
    public double AverageRating { get; set; } = 0.0;
    public int RatingCount { get; set; } = 0;
}

public class ExpertRating : BaseEntity
{
    public long ConsultationRequestId { get; set; }
    public long UserId { get; set; }
    public long ExpertId { get; set; }
    public int RatingScore { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class ChatMessage : BaseEntity
{
    public long ConsultationRequestId { get; set; }
    public long SenderId { get; set; }
    public string? Content { get; set; }
    public string? AttachmentUrl { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsRead { get; set; } = false;
}
