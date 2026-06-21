using PlantCare.AI.Application.DTOs;
using PlantCare.AI.Application.Interfaces;
using PlantCare.AI.Application.Services;
using PlantCare.AI.Domain.Entities;
using PlantCare.AI.Domain.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using FluentAssertions;
using Xunit;

namespace PlantCare.AI.Tests;

public class AIAssistantServiceTests
{
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<ILogger<AIAssistantService>> _loggerMock;
    private readonly Mock<IConfiguration> _configMock;

    public AIAssistantServiceTests()
    {
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _loggerMock = new Mock<ILogger<AIAssistantService>>();
        _configMock = new Mock<IConfiguration>();

        _configMock.Setup(c => c["AI:Ollama:Url"]).Returns("http://localhost:11434");
        _configMock.Setup(c => c["AI:Chatbot:Model"]).Returns("ai/llama3.2:latest");
    }

    [Fact]
    public void OllamaOptions_DefaultValues_AreCorrect()
    {
        var options = new OllamaOptions();

        options.temperature.Should().Be(0.3);
        options.top_p.Should().Be(0.8);
        options.num_predict.Should().Be(150);
    }

    [Fact]
    public void OllamaChatRequest_DefaultValues_AreCorrect()
    {
        var request = new OllamaChatRequest();

        request.model.Should().BeEmpty();
        request.messages.Should().BeEmpty();
        request.stream.Should().BeFalse();
        request.options.Should().BeNull();
    }

    [Fact]
    public void OllamaMessageRequest_DefaultValues_AreCorrect()
    {
        var message = new OllamaMessageRequest();

        message.role.Should().Be("user");
        message.content.Should().BeEmpty();
    }

    [Fact]
    public void OllamaChatResponse_DefaultValues_AreCorrect()
    {
        var response = new OllamaChatResponse();

        response.model.Should().BeEmpty();
        response.message.Should().BeNull();
        response.done.Should().BeFalse();
    }

    [Fact]
    public void AIStatsResponse_DefaultValues_AreCorrect()
    {
        var response = new AIStatsResponse();

        response.TotalPlants.Should().Be(0);
        response.TotalCareActions.Should().Be(0);
        response.Last30DaysActions.Should().Be(0);
        response.Score.Should().Be(0);
        response.Suggestions.Should().NotBeNull();
    }

    [Fact]
    public void CareScheduleResponse_DefaultValues_AreCorrect()
    {
        var response = new CareScheduleResponse();

        response.UserId.Should().Be(0);
        response.ScheduleJson.Should().BeNull();
    }

    [Fact]
    public async Task ClearChatHistoryAsync_CallsRepository()
    {
        var chatHistoryRepoMock = new Mock<IChatHistoryRepository>();
        _unitOfWorkMock.Setup(x => x.ChatHistories).Returns(chatHistoryRepoMock.Object);

        var httpClient = new HttpClient();
        var service = new AIAssistantService(httpClient, _unitOfWorkMock.Object, _loggerMock.Object, _configMock.Object);

        await service.ClearChatHistoryAsync(1);

        chatHistoryRepoMock.Verify(x => x.ClearByUserIdAsync(1), Times.Once);
    }
}
