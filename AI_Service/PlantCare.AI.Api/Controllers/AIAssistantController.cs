using Microsoft.AspNetCore.Mvc;
using PlantCare.AI.Application.DTOs;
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

    [HttpGet("stats")]
    public async Task<ActionResult<ApiResponse<AIStatsResponse>>> GetAIStats(
        [FromQuery] int totalPlants, 
        [FromQuery] int totalCareActions,
        [FromQuery] int last30DaysActions)
    {
        try
        {
            var stats = await _aiAssistantService.GetAIStatsAsync(totalPlants, totalCareActions, last30DaysActions);
            return Ok(ApiResponse<AIStatsResponse>.SuccessResult(stats, "AI stats generated successfully"));
        }
        catch (Exception ex)
        {
            return BadRequest(ApiResponse<AIStatsResponse>.ErrorResult(ex.Message));
        }
    }

    [HttpGet("schedule")]
    public async Task<ActionResult<ApiResponse<CareScheduleResponse>>> GetPersonalizedSchedule()
    {
        var userId = GetCurrentUserId();
        if (userId == null)
            return Unauthorized();

        try
        {
            var schedule = await _aiAssistantService.GetPersonalizedScheduleAsync(userId.Value);
            return Ok(ApiResponse<CareScheduleResponse>.SuccessResult(schedule, "Schedule generated successfully"));
        }
        catch (Exception ex)
        {
            return BadRequest(ApiResponse<CareScheduleResponse>.ErrorResult(ex.Message));
        }
    }

    [HttpPost("chat")]
    public async Task<ActionResult<ApiResponse<EnhancedChatResponse>>> EnhancedChat([FromBody] EnhancedChatRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
            return Unauthorized();

        try
        {
            var response = await _aiAssistantService.GetEnhancedChatResponseAsync(userId.Value, request.Message);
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

public class EnhancedChatRequest
{
    public string Message { get; set; } = string.Empty;
}
