using Microsoft.AspNetCore.Mvc;
using PlantCare.AI.Application.Interfaces;
using PlantCare.Shared.Common;
using System.Security.Claims;

namespace PlantCare.AI.Api.Controllers;

[ApiController]
[Route("api/ai-assistant")]
public class AIAssistantController : ControllerBase
{
    private readonly IAIAssistantService _aiAssistantService;

    public AIAssistantController(IAIAssistantService aiAssistantService)
    {
        _aiAssistantService = aiAssistantService;
    }

    [HttpPost("chat")]
    public async Task<ActionResult<ApiResponse<EnhancedChatResponse>>> Chat([FromBody] ChatRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
            return Unauthorized();

        try
        {
            var response = await _aiAssistantService.GetChatResponseAsync(userId.Value, request.Message);
            return Ok(ApiResponse<EnhancedChatResponse>.SuccessResult(new EnhancedChatResponse
            {
                Message = response,
                Timestamp = DateTime.UtcNow
            }));
        }
        catch (Exception ex)
        {
            return BadRequest(ApiResponse<EnhancedChatResponse>.ErrorResult(ex.Message));
        }
    }

    [HttpDelete("chat/clear")]
    public async Task<ActionResult<ApiResponse<bool>>> ClearChatHistory()
    {
        var userId = GetCurrentUserId();
        if (userId == null)
            return Unauthorized();

        try
        {
            await _aiAssistantService.ClearChatHistoryAsync(userId.Value);
            return Ok(ApiResponse<bool>.SuccessResult(true, "Chat history cleared successfully"));
        }
        catch (Exception ex)
        {
            return BadRequest(ApiResponse<bool>.ErrorResult(ex.Message));
        }
    }

    private long? GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
        return userIdClaim != null ? long.Parse(userIdClaim.Value) : null;
    }
}

public class ChatRequest
{
    public string Message { get; set; } = string.Empty;
}

public class EnhancedChatResponse
{
    public string Message { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
}
