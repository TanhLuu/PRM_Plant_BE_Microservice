using PlantCare.Core.Application.DTOs;
using PlantCare.Core.Application.Interfaces;
using PlantCare.Core.Domain.Entities;
using PlantCare.Shared.Domain.Enums;

namespace PlantCare.Core.Application.Services;

public class ChatService : IChatService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IIAMGrpcClient _iamGrpcClient;
    private readonly INotificationService _notificationService;

    public ChatService(IUnitOfWork unitOfWork, IIAMGrpcClient iamGrpcClient, INotificationService notificationService)
    {
        _unitOfWork = unitOfWork;
        _iamGrpcClient = iamGrpcClient;
        _notificationService = notificationService;
    }

    public async Task<IEnumerable<ChatMessageDto>> GetChatHistoryAsync(long userId, long consultationId, int page, int pageSize)
    {
        // Validate that the user is a participant in this consultation
        var consultation = await _unitOfWork.Consultations.GetByIdAsync(consultationId);
        if (consultation == null)
            throw new InvalidOperationException("Consultation not found.");

        if (consultation.UserId != userId && consultation.ExpertId != userId)
            throw new UnauthorizedAccessException("You are not a participant in this consultation.");

        var messages = await _unitOfWork.ChatMessages.GetByConsultationIdAsync(consultationId, page, pageSize);
        var result = new List<ChatMessageDto>();

        foreach (var msg in messages)
        {
            var sender = await _iamGrpcClient.GetUserByIdAsync(msg.SenderId);
            result.Add(MapToDto(msg, sender?.FullName, sender?.AvatarUrl));
        }

        return result;
    }

    public async Task<ChatMessageDto> SaveMessageAsync(long senderId, long consultationId, SendMessageRequest request)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request), "SendMessageRequest cannot be null.");

        if (string.IsNullOrWhiteSpace(request.Content) && string.IsNullOrWhiteSpace(request.AttachmentUrl))
            throw new ArgumentException("Message must contain text or an attachment.");

        var consultation = await _unitOfWork.Consultations.GetByIdAsync(consultationId);
        if (consultation == null)
            throw new InvalidOperationException("Consultation not found.");

        if (consultation.UserId != senderId && consultation.ExpertId != senderId)
            throw new UnauthorizedAccessException("You are not a participant in this consultation.");

        var message = new ChatMessage
        {
            ConsultationRequestId = consultationId,
            SenderId = senderId,
            Content = request.Content,
            AttachmentUrl = request.AttachmentUrl,
            CreatedAt = DateTime.UtcNow,
            IsRead = false
        };

        await _unitOfWork.ChatMessages.AddAsync(message);
        await _unitOfWork.SaveChangesAsync();

        // Gửi notification cho người nhận (fire-and-forget, không block SendMessage)
        long? receiverId = consultation.UserId == senderId
            ? consultation.ExpertId
            : consultation.UserId;

        if (receiverId.HasValue)
        {
            try
            {
                var preview = string.IsNullOrWhiteSpace(message.Content)
                    ? "[Tệp đính kèm]"
                    : (message.Content!.Length > 50
                        ? message.Content.Substring(0, 50) + "..."
                        : message.Content);

                await _notificationService.CreateAsync(new CreateNotificationRequest
                {
                    UserId = receiverId.Value,
                    SenderId = senderId,
                    Title = "Tin nhắn mới",
                    Message = preview,
                    NotificationType = NotificationType.System,
                    Link = $"/consultations/{consultationId}/chat",
                    RelatedEntityType = "Chat",
                    RelatedEntityId = consultationId
                });
            }
            catch (Exception ex)
            {
                // Không để lỗi notification phá vỡ việc gửi tin nhắn
                Console.WriteLine($"[ChatService] Warning: Failed to create notification for message: {ex.Message}");
            }
        }

        // Lấy thông tin sender để trả về DTO (có thể null nếu gRPC lỗi)
        string? senderName = null;
        string? senderAvatarUrl = null;
        try
        {
            var sender = await _iamGrpcClient.GetUserByIdAsync(senderId);
            senderName = sender?.FullName;
            senderAvatarUrl = sender?.AvatarUrl;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ChatService] Warning: Failed to get sender info via gRPC: {ex.Message}");
        }

        return MapToDto(message, senderName, senderAvatarUrl);
    }

    public async Task MarkAsReadAsync(long consultationId, long readerId)
    {
        await _unitOfWork.ChatMessages.MarkAsReadAsync(consultationId, readerId);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task<long> GetOrCreateConsultationForChatAsync(long userId, long expertId)
    {
        var userConsultations = await _unitOfWork.Consultations.GetByUserIdAsync(userId);
        var existing = userConsultations.FirstOrDefault(c => c.ExpertId == expertId && 
            (c.Status == ConsultationStatus.Accepted || c.Status == ConsultationStatus.Completed));

        if (existing != null)
        {
            return existing.Id;
        }

        var plants = await _unitOfWork.Plants.GetByUserIdAsync(userId);
        var plant = plants.FirstOrDefault();
        if (plant == null)
        {
            plant = new Plant
            {
                UserId = userId,
                PlantName = "Cây cảnh của tôi",
                SpeciesId = 1,
                CreatedAt = DateTime.UtcNow,
                IsDeleted = false
            };
            await _unitOfWork.Plants.AddAsync(plant);
            await _unitOfWork.SaveChangesAsync();
        }

        var consultation = new ConsultationRequest
        {
            UserId = userId,
            ExpertId = expertId,
            PlantId = plant.Id,
            Subject = "Tư vấn nhanh",
            Description = "Bắt đầu cuộc trò chuyện trực tiếp từ danh sách chuyên gia.",
            Status = ConsultationStatus.Accepted,
            CreatedAt = DateTime.UtcNow
        };

        await _unitOfWork.Consultations.AddAsync(consultation);
        await _unitOfWork.SaveChangesAsync();

        return consultation.Id;
    }

    private static ChatMessageDto MapToDto(ChatMessage msg, string? senderName, string? senderAvatarUrl) => new()
    {
        Id = msg.Id,
        ConsultationRequestId = msg.ConsultationRequestId,
        SenderId = msg.SenderId,
        SenderName = senderName,
        SenderAvatarUrl = senderAvatarUrl,
        Content = msg.Content,
        AttachmentUrl = msg.AttachmentUrl,
        CreatedAt = msg.CreatedAt,
        IsRead = msg.IsRead
    };
}
