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

    #region OllamaOptions Tests

    [Fact]
    public void OllamaOptions_DefaultValues_AreCorrect()
    {
        var options = new OllamaOptions();

        options.temperature.Should().Be(0.3);
        options.top_p.Should().Be(0.8);
        options.num_predict.Should().Be(150);
    }

    [Fact]
    public void OllamaOptions_CanSetCustomValues()
    {
        var options = new OllamaOptions
        {
            temperature = 0.7,
            top_p = 0.9,
            num_predict = 200
        };

        options.temperature.Should().Be(0.7);
        options.top_p.Should().Be(0.9);
        options.num_predict.Should().Be(200);
    }

    #endregion

    #region OllamaChatRequest Tests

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
    public void OllamaChatRequest_CanSetCustomValues()
    {
        var messages = new List<OllamaMessageRequest>
        {
            new OllamaMessageRequest { role = "user", content = "Hello" }
        };

        var options = new OllamaOptions { temperature = 0.5 };

        var request = new OllamaChatRequest
        {
            model = "llama3.2",
            messages = messages,
            stream = true,
            options = options
        };

        request.model.Should().Be("llama3.2");
        request.messages.Should().HaveCount(1);
        request.stream.Should().BeTrue();
        request.options.Should().NotBeNull();
    }

    #endregion

    #region OllamaMessageRequest Tests

    [Fact]
    public void OllamaMessageRequest_DefaultValues_AreCorrect()
    {
        var message = new OllamaMessageRequest();

        message.role.Should().Be("user");
        message.content.Should().BeEmpty();
    }

    [Fact]
    public void OllamaMessageRequest_CanSetCustomValues()
    {
        var message = new OllamaMessageRequest
        {
            role = "assistant",
            content = "Hello, how can I help you?"
        };

        message.role.Should().Be("assistant");
        message.content.Should().Be("Hello, how can I help you?");
    }

    #endregion

    #region OllamaChatResponse Tests

    [Fact]
    public void OllamaChatResponse_DefaultValues_AreCorrect()
    {
        var response = new OllamaChatResponse();

        response.model.Should().BeEmpty();
        response.message.Should().BeNull();
        response.done.Should().BeFalse();
    }

    [Fact]
    public void OllamaChatResponse_CanSetCustomValues()
    {
        var message = new OllamaMessageResponse
        {
            role = "assistant",
            content = "I'm here to help!"
        };

        var response = new OllamaChatResponse
        {
            model = "llama3.2:latest",
            message = message,
            done = true
        };

        response.model.Should().Be("llama3.2:latest");
        response.message.Should().NotBeNull();
        response.message!.content.Should().Be("I'm here to help!");
        response.done.Should().BeTrue();
    }

    #endregion

    #region AIStatsResponse Tests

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
    public void AIStatsResponse_CanSetCustomValues()
    {
        var suggestions = new List<string> { "Water your plants", "Check soil moisture" };

        var response = new AIStatsResponse
        {
            TotalPlants = 10,
            TotalCareActions = 50,
            Last30DaysActions = 15,
            Score = 85,
            Suggestions = suggestions
        };

        response.TotalPlants.Should().Be(10);
        response.TotalCareActions.Should().Be(50);
        response.Last30DaysActions.Should().Be(15);
        response.Score.Should().Be(85);
        response.Suggestions.Should().HaveCount(2);
    }

    #endregion

    #region CareScheduleResponse Tests

    [Fact]
    public void CareScheduleResponse_DefaultValues_AreCorrect()
    {
        var response = new CareScheduleResponse();

        response.UserId.Should().Be(0);
        response.ScheduleJson.Should().BeNull();
    }

    [Fact]
    public void CareScheduleResponse_CanSetCustomValues()
    {
        var scheduleJson = "{\"watering\": \"daily\"}";

        var response = new CareScheduleResponse
        {
            UserId = 1,
            ScheduleJson = scheduleJson
        };

        response.UserId.Should().Be(1);
        response.ScheduleJson.Should().Be(scheduleJson);
    }

    #endregion

    #region ClearChatHistoryAsync Tests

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

    [Fact]
    public async Task ClearChatHistoryAsync_DoesNotThrow_WhenRepositoryClears()
    {
        var chatHistoryRepoMock = new Mock<IChatHistoryRepository>();
        _unitOfWorkMock.Setup(x => x.ChatHistories).Returns(chatHistoryRepoMock.Object);
        chatHistoryRepoMock.Setup(x => x.ClearByUserIdAsync(It.IsAny<long>())).Returns(Task.CompletedTask);

        var httpClient = new HttpClient();
        var service = new AIAssistantService(httpClient, _unitOfWorkMock.Object, _loggerMock.Object, _configMock.Object);

        var act = async () => await service.ClearChatHistoryAsync(999);

        await act.Should().NotThrowAsync();
    }

    #endregion
}
