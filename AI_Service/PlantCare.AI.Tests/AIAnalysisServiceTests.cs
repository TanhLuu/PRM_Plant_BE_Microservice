using PlantCare.AI.Application.DTOs;
using PlantCare.AI.Application.Interfaces;
using PlantCare.AI.Application.Services;
using PlantCare.AI.Domain.Entities;
using PlantCare.AI.Domain.Interfaces;
using Microsoft.Extensions.Logging;
using Moq;
using FluentAssertions;
using Xunit;

namespace PlantCare.AI.Tests;

public class AIAnalysisServiceTests
{
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<IOpenAIService> _openAIServiceMock;
    private readonly Mock<ILogger<AIAnalysisService>> _loggerMock;
    private readonly AIAnalysisService _service;

    public AIAnalysisServiceTests()
    {
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _openAIServiceMock = new Mock<IOpenAIService>();
        _loggerMock = new Mock<ILogger<AIAnalysisService>>();
        _service = new AIAnalysisService(_unitOfWorkMock.Object, _openAIServiceMock.Object, _loggerMock.Object);
    }

    [Fact]
    public async Task AnalyzePlantAsync_WithValidData_ReturnsAnalysisDto()
    {
        var plantData = """
        {
            "plantName": "Monstera",
            "speciesName": "Monstera Deliciosa",
            "location": "Living Room",
            "currentHealthScore": 7
        }
        """;

        var expectedResult = new AIAnalysisResult
        {
            Insight = "Plant is healthy",
            Recommendation = "Continue current care routine",
            HealthScore = 85,
            AIModel = "ai/llama3.2:latest",
            TokenUsed = 150
        };

        _openAIServiceMock.Setup(x => x.AnalyzePlantAsync(It.IsAny<AnalyzePlantRequest>()))
            .ReturnsAsync(expectedResult);

        var repoMock = new Mock<IAIAnalysisRepository>();
        repoMock.Setup(x => x.AddAsync(It.IsAny<AIAnalysis>()))
            .ReturnsAsync((AIAnalysis a) =>
            {
                a.Id = 1;
                return a;
            });

        _unitOfWorkMock.Setup(x => x.AIAnalyses).Returns(repoMock.Object);
        _unitOfWorkMock.Setup(x => x.SaveChangesAsync()).ReturnsAsync(1);

        var result = await _service.AnalyzePlantAsync(1, plantData);

        result.Should().NotBeNull();
        result.PlantId.Should().Be(1);
        result.Insight.Should().Be("Plant is healthy");
        result.HealthScore.Should().Be(85);
        result.AIModel.Should().Be("ai/llama3.2:latest");
    }

    [Fact]
    public async Task AnalyzePlantAsync_WithInvalidData_ThrowsException()
    {
        var plantData = "invalid json";

        await Assert.ThrowsAnyAsync<Exception>(() =>
            _service.AnalyzePlantAsync(1, plantData));
    }

    [Fact]
    public async Task GetLatestAnalysisAsync_WhenExists_ReturnsDto()
    {
        var analysis = new AIAnalysis
        {
            Id = 1,
            PlantId = 1,
            Insight = "Test insight",
            Recommendation = "Test recommendation",
            HealthScore = 80,
            AIModel = "ai/llama3.2:latest",
            TokenUsed = 100,
            CreatedAt = DateTime.UtcNow
        };

        var repoMock = new Mock<IAIAnalysisRepository>();
        repoMock.Setup(x => x.GetLatestByPlantIdAsync(1))
            .ReturnsAsync(analysis);

        _unitOfWorkMock.Setup(x => x.AIAnalyses).Returns(repoMock.Object);

        var result = await _service.GetLatestAnalysisAsync(1);

        result.Should().NotBeNull();
        result!.Id.Should().Be(1);
        result.Insight.Should().Be("Test insight");
    }

    [Fact]
    public async Task GetLatestAnalysisAsync_WhenNotExists_ReturnsNull()
    {
        var repoMock = new Mock<IAIAnalysisRepository>();
        repoMock.Setup(x => x.GetLatestByPlantIdAsync(1))
            .ReturnsAsync((AIAnalysis?)null);

        _unitOfWorkMock.Setup(x => x.AIAnalyses).Returns(repoMock.Object);

        var result = await _service.GetLatestAnalysisAsync(1);

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetAnalysisHistoryAsync_ReturnsAllAnalyses()
    {
        var analyses = new List<AIAnalysis>
        {
            new() { Id = 1, PlantId = 1, Insight = "Insight 1", HealthScore = 80 },
            new() { Id = 2, PlantId = 1, Insight = "Insight 2", HealthScore = 85 }
        };

        var repoMock = new Mock<IAIAnalysisRepository>();
        repoMock.Setup(x => x.GetByPlantIdAsync(1))
            .ReturnsAsync(analyses);

        _unitOfWorkMock.Setup(x => x.AIAnalyses).Returns(repoMock.Object);

        var result = await _service.GetAnalysisHistoryAsync(1);

        result.Should().HaveCount(2);
    }
}
