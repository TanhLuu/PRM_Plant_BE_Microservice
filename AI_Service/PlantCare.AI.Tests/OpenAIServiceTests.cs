using PlantCare.AI.Application.Services;
using FluentAssertions;
using Xunit;

namespace PlantCare.AI.Tests;

public class OpenAIServiceTests
{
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
    public void OllamaOptions_DefaultValues_AreCorrect()
    {
        var options = new OllamaOptions();

        options.temperature.Should().Be(0.3);
        options.top_p.Should().Be(0.8);
        options.num_predict.Should().Be(150);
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
}
