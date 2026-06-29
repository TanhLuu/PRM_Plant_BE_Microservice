using PlantCare.Shared.Domain;

namespace PlantCare.Core.Domain.Entities;

public class ChatMessage : BaseEntity
{
    public long ConsultationRequestId { get; set; }
    public long SenderId { get; set; }
    public string? Content { get; set; }
    public string? AttachmentUrl { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsRead { get; set; } = false;
}
