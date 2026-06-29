using PlantCare.AI.Application.Interfaces;
using PlantCare.AI.Domain.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Text;
using System.Text.Json;

namespace PlantCare.AI.Application.Services;

public class OllamaChatRequest
{
    public string model { get; set; } = "";
    public List<OllamaMessageRequest> messages { get; set; } = new();
    public bool stream { get; set; } = false;
    public OllamaOptions? options { get; set; }
}

public class OllamaMessageRequest
{
    public string role { get; set; } = "user";
    public string content { get; set; } = "";
}

public class OllamaOptions
{
    public double temperature { get; set; } = 0.3;
    public double top_p { get; set; } = 0.8;
    public int num_predict { get; set; } = 150;
}

public class OllamaChatResponse
{
    public string model { get; set; } = "";
    public OllamaMessageResponse? message { get; set; }
    public bool done { get; set; }
}

public class OllamaMessageResponse
{
    public string role { get; set; } = "";
    public string content { get; set; } = "";
}

public class AIAssistantService : IAIAssistantService
{
    private readonly HttpClient _httpClient;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<AIAssistantService> _logger;
    private readonly string _ollamaUrl;
    private readonly string _model;

    public AIAssistantService(
        HttpClient httpClient,
        IUnitOfWork unitOfWork,
        ILogger<AIAssistantService> logger,
        IConfiguration configuration)
    {
        _httpClient = httpClient;
        _httpClient.Timeout = TimeSpan.FromSeconds(60);
        _unitOfWork = unitOfWork;
        _logger = logger;
        _ollamaUrl = configuration["AI:Ollama:Url"] ?? "http://localhost:11434";
        _model = configuration["AI:Chatbot:Model"] ?? "llama3.2:latest";
    }

    public async Task<string> GetChatResponseAsync(long userId, string userMessage)
    {
        try
        {
            var chatHistory = await _unitOfWork.ChatHistories.GetByUserIdAsync(userId, 10);
            var historyText = "";
            if (chatHistory.Any())
            {
                historyText = "\n=== LICH SU TRO CHUYEN GAN NHAT ===\n";
                foreach (var chat in chatHistory)
                {
                    var role = chat.Role == "user" ? "Nguoi dung" : "Giao su PlantCare";
                    historyText += $"{role}: {chat.Content}\n";
                }
            }
            
            var prompt = $@"{BuildSystemPrompt()}
{historyText}
Nguoi dung: {userMessage}

Yeu cau:
- Tra loi nhu mot giao su dang tu van cho sinh vien
- Su dung emoji phu hop 🌿🌱🍀
- Tra loi ngan gon, suc tich (duoi 150 tu)";

            var response = await CallOllamaAsync(prompt);
            
            await _unitOfWork.ChatHistories.AddAsync(new Domain.Entities.ChatHistory
            {
                UserId = userId,
                Role = "user",
                Content = userMessage,
                CreatedAt = DateTime.UtcNow
            });
            await _unitOfWork.ChatHistories.AddAsync(new Domain.Entities.ChatHistory
            {
                UserId = userId,
                Role = "assistant",
                Content = response,
                CreatedAt = DateTime.UtcNow
            });
            await _unitOfWork.SaveChangesAsync();
            
            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting chat response");
            return "Xin loi, toi khong the tra loi luc nay. Vui long thu lai sau.";
        }
    }

    public async Task ClearChatHistoryAsync(long userId)
    {
        await _unitOfWork.ChatHistories.ClearByUserIdAsync(userId);
    }

    private async Task<string> CallOllamaAsync(string prompt)
    {
        var request = new OllamaChatRequest
        {
            model = _model,
            messages = new List<OllamaMessageRequest>
            {
                new OllamaMessageRequest { role = "user", content = prompt }
            },
            stream = false,
            options = new OllamaOptions { temperature = 0.3, top_p = 0.8, num_predict = 150 }
        };

        var jsonContent = JsonSerializer.Serialize(request);
        var httpContent = new StringContent(jsonContent, Encoding.UTF8, "application/json");

        _logger.LogDebug("Sending request to Ollama: {Url}", $"{_ollamaUrl}/api/chat");

        var response = await _httpClient.PostAsync($"{_ollamaUrl}/api/chat", httpContent);

        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            _logger.LogWarning("Ollama returned {StatusCode}: {Error}", response.StatusCode, errorContent);
            throw new Exception($"Ollama error: {response.StatusCode}");
        }

        var content = await response.Content.ReadAsStringAsync();
        _logger.LogDebug("Ollama response: {Response}", content);

        var result = JsonSerializer.Deserialize<OllamaChatResponse>(content);
        
        if (result == null || result.message == null || string.IsNullOrEmpty(result.message.content))
        {
            _logger.LogWarning("Empty or invalid Ollama response: {Content}", content);
            throw new Exception("Empty response from Ollama");
        }
        
        return result.message.content;
    }

    private static string BuildSystemPrompt()
    {
        var prompt = "Ban la 'Giao su PlantCare' - chuyen gia dau nghanh ve thuc vat hoc va cham soc cay canh.\n";
        prompt += "- Tu tin, uyen bac nhu mot giao su dai hoc\n";
        prompt += "- Tra loi NGAN GON, suc tich nhung day du kien thuc\n";
        prompt += "- Su dung emoji phu hop 🌿🌱🍀\n";
        prompt += "- Moi loi khuyen deu co can cu khoa hoc\n";
        prompt += "- Khong tra loi qua dai (duoi 150 tu)";
        return prompt;
    }
}
