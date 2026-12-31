using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using PlantCare.Shared.Web;
using Microsoft.AspNetCore.Mvc;
using PlantCare.AI.Application.Interfaces;
using PlantCare.Shared.Common;
using System.Security.Claims;

namespace PlantCare.AI.Api.Controllers;

[ApiController]
[Route("api/ai-assistant")]
[Authorize]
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
        var response = await _aiAssistantService.GetChatResponseAsync(User.GetUserId(), request.Message);

        return Ok(ApiResponse<EnhancedChatResponse>.SuccessResult(new EnhancedChatResponse
        {
            Message = response,
            Timestamp = DateTime.UtcNow
        }));
    }

    [HttpDelete("chat/clear")]
    public async Task<ActionResult<ApiResponse<bool>>> ClearChatHistory()
    {
        await _aiAssistantService.ClearChatHistoryAsync(User.GetUserId());
        return Ok(ApiResponse<bool>.SuccessResult(true, "Chat history cleared successfully"));
    }
}

public class ChatRequest
{
    [Required]
    [StringLength(2000)]
    public string Message { get; set; } = string.Empty;
}

public class EnhancedChatResponse
{
    public string Message { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
}
