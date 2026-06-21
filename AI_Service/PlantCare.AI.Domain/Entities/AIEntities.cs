using PlantCare.Shared.Domain;

namespace PlantCare.AI.Domain.Entities;

public class AIAnalysis : BaseEntity
{
    public long PlantId { get; set; }
    public string? Insight { get; set; }
    public string? Recommendation { get; set; }
    public byte? HealthScore { get; set; }
    public string? AIModel { get; set; }
    public int? TokenUsed { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class ChatHistory : AuditableEntity
{
    public long UserId { get; set; }
    public string Role { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
}
