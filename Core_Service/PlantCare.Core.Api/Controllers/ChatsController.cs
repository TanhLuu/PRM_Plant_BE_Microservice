using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlantCare.Core.Application.DTOs;
using PlantCare.Core.Application.Interfaces;
using PlantCare.Shared.Common;
using System.Security.Claims;

namespace PlantCare.Core.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ChatsController : ControllerBase
{
    private readonly IChatService _chatService;

    public ChatsController(IChatService chatService)
    {
        _chatService = chatService;
    }

    /// <summary>
    /// Get paginated chat history for a consultation.
    /// Both the user and the expert of the consultation are authorized to call this.
    /// GET /api/chats/{consultationId}/messages?page=1&pageSize=20
    /// </summary>
    [HttpGet("{consultationId}/messages")]
    public async Task<ActionResult<ApiResponse<IEnumerable<ChatMessageDto>>>> GetMessages(
        long consultationId,
        [FromQuery] long? expertUserId = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var userId = GetCurrentUserId();
        if (userId == null) return Unauthorized();

        try
        {
            if (consultationId == 0 && expertUserId.HasValue)
            {
                consultationId = await _chatService.GetOrCreateConsultationForChatAsync(userId.Value, expertUserId.Value);
            }

            var messages = await _chatService.GetChatHistoryAsync(userId.Value, consultationId, page, pageSize);
            return Ok(ApiResponse<IEnumerable<ChatMessageDto>>.SuccessResult(messages));
        }
        catch (UnauthorizedAccessException ex)
        {
            return Forbid(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(ApiResponse<IEnumerable<ChatMessageDto>>.ErrorResult(ex.Message));
        }
    }

    /// <summary>
    /// Mark all messages in a consultation as read for the calling user.
    /// PUT /api/chats/{consultationId}/read
    /// </summary>
    [HttpPut("{consultationId}/read")]
    public async Task<ActionResult<ApiResponse<object>>> MarkAsRead(long consultationId)
    {
        var userId = GetCurrentUserId();
        if (userId == null) return Unauthorized();

        await _chatService.MarkAsReadAsync(consultationId, userId.Value);
        return Ok(ApiResponse<object>.SuccessResult(null, "Messages marked as read."));
    }

    private long? GetCurrentUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier);
        return claim != null ? long.Parse(claim.Value) : null;
    }
}
