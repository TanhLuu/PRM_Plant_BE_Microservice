using Microsoft.AspNetCore.Mvc;
using PlantCare.AI.Application.Interfaces;
using PlantCare.AI.Application.DTOs;
using PlantCare.Shared.Common;

namespace PlantCare.AI.Api.Controllers;

[ApiController]
[Route("api/ai-analysis")]
public class AIAnalysisController : ControllerBase
{
    private readonly IAIAnalysisService _aiAnalysisService;
    private readonly IPlantGrpcClient _plantGrpcClient;
    private readonly ILogger<AIAnalysisController> _logger;

    public AIAnalysisController(
        IAIAnalysisService aiAnalysisService,
        IPlantGrpcClient plantGrpcClient,
        ILogger<AIAnalysisController> logger)
    {
        _aiAnalysisService = aiAnalysisService;
        _plantGrpcClient = plantGrpcClient;
        _logger = logger;
    }

    private static DateTime? TryParseDateTime(string? dateString)
    {
        if (string.IsNullOrEmpty(dateString)) return null;
        if (DateTime.TryParse(dateString, out var result)) return result;
        return null;
    }

    [HttpPost("plant/{plantId}/analyze")]
    public async Task<ActionResult<ApiResponse<AIAnalysisDto>>> AnalyzePlant(long plantId)
    {
        try
        {
            // Get user ID from X-User-Id header (set by gateway)
            var userId = GetUserIdFromHeaders();
            if (userId == null)
                return Unauthorized(ApiResponse<AIAnalysisDto>.ErrorResult("User not authenticated"));

            // Fetch plant data via gRPC
            var plantData = await _plantGrpcClient.GetPlantAsync(plantId, userId.Value);
            if (plantData == null)
                return NotFound(ApiResponse<AIAnalysisDto>.ErrorResult("Plant not found or access denied"));

            // Fetch symptoms via gRPC
            var symptomsGrpc = await _plantGrpcClient.GetSymptomsAsync(plantId, userId.Value);

            // Build AnalyzePlantRequest with safe date parsing
            var request = new AnalyzePlantRequest
            {
                PlantName = plantData.PlantName,
                SpeciesName = string.IsNullOrEmpty(plantData.SpeciesName) ? null : plantData.SpeciesName,
                Location = string.IsNullOrEmpty(plantData.Location) ? null : plantData.Location,
                AcquiredDate = TryParseDateTime(plantData.AcquiredDate),
                Notes = string.IsNullOrEmpty(plantData.Notes) ? null : plantData.Notes,
                CurrentHealthScore = plantData.CurrentHealthScore,
                LastWateredAt = TryParseDateTime(plantData.LastWateredAt),
                LastFertilizedAt = TryParseDateTime(plantData.LastFertilizedAt),
                NextWateringAt = TryParseDateTime(plantData.NextWateringAt),
                Symptoms = symptomsGrpc.Select(s => s.SymptomName).ToList(),
                SymptomDetails = symptomsGrpc.Select(s => new SymptomInfo
                {
                    SymptomName = s.SymptomName ?? "Unknown",
                    SeverityLevel = s.SeverityLevel ?? "Unknown",
                    RecordedAt = TryParseDateTime(s.RecordedAt) ?? DateTime.UtcNow
                }).ToList()
            };

            // Serialize and send to AI analysis service
            var plantDataJson = System.Text.Json.JsonSerializer.Serialize(request);
            var analysis = await _aiAnalysisService.AnalyzePlantAsync(plantId, plantDataJson);

            return Ok(ApiResponse<AIAnalysisDto>.SuccessResult(analysis, "Analysis completed successfully"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing plant {PlantId}", plantId);
            return BadRequest(ApiResponse<AIAnalysisDto>.ErrorResult(ex.Message));
        }
    }

    [HttpGet("plant/{plantId}/latest")]
    public async Task<ActionResult<ApiResponse<AIAnalysisDto>>> GetLatestAnalysis(long plantId)
    {
        var analysis = await _aiAnalysisService.GetLatestAnalysisAsync(plantId);
        if (analysis == null)
            return NotFound(ApiResponse<AIAnalysisDto>.ErrorResult("No analysis found"));

        return Ok(ApiResponse<AIAnalysisDto>.SuccessResult(analysis));
    }

    [HttpGet("plant/{plantId}/history")]
    public async Task<ActionResult<ApiResponse<IEnumerable<AIAnalysisDto>>>> GetAnalysisHistory(long plantId)
    {
        var history = await _aiAnalysisService.GetAnalysisHistoryAsync(plantId);
        return Ok(ApiResponse<IEnumerable<AIAnalysisDto>>.SuccessResult(history));
    }

    private long? GetUserIdFromHeaders()
    {
        // Try X-User-Id header first (set by gateway)
        if (Request.Headers.TryGetValue("X-User-Id", out var userIdHeader))
        {
            if (long.TryParse(userIdHeader.FirstOrDefault(), out var userId))
                return userId;
        }
        return null;
    }
}
