using PlantCare.Shared.Domain;

namespace PlantCare.AI.Domain.Entities;

public class ChatHistory : AuditableEntity
{
    public long UserId { get; set; }
    public string Role { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
}
