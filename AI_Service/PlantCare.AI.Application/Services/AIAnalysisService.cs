using PlantCare.AI.Application.DTOs;
using PlantCare.AI.Application.Interfaces;
using PlantCare.AI.Domain.Entities;
using PlantCare.AI.Domain.Interfaces;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace PlantCare.AI.Application.Services;

public class AIAnalysisService : IAIAnalysisService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IOpenAIService _openAIService;
    private readonly ILogger<AIAnalysisService> _logger;

    public AIAnalysisService(
        IUnitOfWork unitOfWork, 
        IOpenAIService openAIService,
        ILogger<AIAnalysisService> logger)
    {
        _unitOfWork = unitOfWork;
        _openAIService = openAIService;
        _logger = logger;
    }

    public async Task<AIAnalysisDto> AnalyzePlantAsync(long plantId, string plantData)
    {
        try
        {
            var request = JsonSerializer.Deserialize<AnalyzePlantRequest>(plantData, 
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            
            if (request == null)
            {
                throw new InvalidOperationException("Invalid plant data");
            }

            var analysisResult = await _openAIService.AnalyzePlantAsync(request);

            var aiAnalysis = new AIAnalysis
            {
                PlantId = plantId,
                Insight = analysisResult.Insight,
                Recommendation = analysisResult.Recommendation,
                HealthScore = analysisResult.HealthScore,
                AIModel = analysisResult.AIModel,
                TokenUsed = analysisResult.TokenUsed,
                CreatedAt = DateTime.UtcNow
            };

            var created = await _unitOfWork.AIAnalyses.AddAsync(aiAnalysis);
            await _unitOfWork.SaveChangesAsync();

            return new AIAnalysisDto
            {
                Id = created.Id,
                PlantId = created.PlantId,
                Insight = created.Insight,
                Recommendation = created.Recommendation,
                HealthScore = created.HealthScore,
                AIModel = created.AIModel,
                TokenUsed = created.TokenUsed,
                CreatedAt = created.CreatedAt
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing plant {PlantId}", plantId);
            throw;
        }
    }

    public async Task<AIAnalysisDto?> GetLatestAnalysisAsync(long plantId)
    {
        var analysis = await _unitOfWork.AIAnalyses.GetLatestByPlantIdAsync(plantId);
        if (analysis == null) return null;

        return new AIAnalysisDto
        {
            Id = analysis.Id,
            PlantId = analysis.PlantId,
            Insight = analysis.Insight,
            Recommendation = analysis.Recommendation,
            HealthScore = analysis.HealthScore,
            AIModel = analysis.AIModel,
            TokenUsed = analysis.TokenUsed,
            CreatedAt = analysis.CreatedAt
        };
    }

    public async Task<IEnumerable<AIAnalysisDto>> GetAnalysisHistoryAsync(long plantId)
    {
        var analyses = await _unitOfWork.AIAnalyses.GetByPlantIdAsync(plantId);
        return analyses.Select(a => new AIAnalysisDto
        {
            Id = a.Id,
            PlantId = a.PlantId,
            Insight = a.Insight,
            Recommendation = a.Recommendation,
            HealthScore = a.HealthScore,
            AIModel = a.AIModel,
            TokenUsed = a.TokenUsed,
            CreatedAt = a.CreatedAt
        });
    }
}
