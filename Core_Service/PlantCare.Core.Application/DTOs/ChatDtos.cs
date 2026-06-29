namespace PlantCare.Core.Application.DTOs;

public class ChatMessageDto
{
    public long Id { get; set; }
    public long ConsultationRequestId { get; set; }
    public long SenderId { get; set; }
    public string? SenderName { get; set; }
    public string? SenderAvatarUrl { get; set; }
    public string? Content { get; set; }
    public string? AttachmentUrl { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsRead { get; set; }
}

public class SendMessageRequest
{
    public string? Content { get; set; }
    public string? AttachmentUrl { get; set; }
}
