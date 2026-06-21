using PlantCare.AI.Application.DTOs;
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

    public async Task<AIStatsResponse> GetAIStatsAsync(int totalPlants, int totalCareActions, int last30DaysActions)
    {
        try
        {
            var prompt = $@"Bạn là chuyên gia phân tích chăm sóc cây cảnh. Dựa vào dữ liệu sau:
- Tổng số cây: {totalPlants}
- Tổng số lần chăm sóc: {totalCareActions}
- Số lần chăm sóc trong 30 ngày: {last30DaysActions}

Hãy phân tích và đưa ra JSON:
{{
  ""analysis"": ""nhận xét của bạn"",
  ""score"": số từ 1-10,
  ""suggestions"": [""gợi ý 1"", ""gợi ý 2""]
}}";

            var response = await CallOllamaAsync(prompt);
            return ParseStatsResponse(response, totalPlants, totalCareActions, last30DaysActions);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating AI stats");
            return GenerateFallbackStats(totalPlants);
        }
    }

    public async Task<CareScheduleResponse> GetPersonalizedScheduleAsync(long userId)
    {
        try
        {
            var prompt = @"Bạn là chuyên gia lập lịch chăm sóc cây. Tạo lịch chăm sóc tuần này (7 ngày) với format JSON:
{
  ""schedule"": [
    { ""day"": ""Thứ 2"", ""tasks"": [{ ""plant"": ""tên cây"", ""action"": ""Tưới nước"", ""priority"": ""high/medium/low"", ""reason"": ""lý do"" }] }
  ],
  ""summary"": ""tóm tắt""
}";
            var schedule = await CallOllamaAsync(prompt);
            
            return new CareScheduleResponse
            {
                UserId = userId,
                ScheduleJson = schedule,
                GeneratedAt = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating care schedule");
            return GenerateFallbackSchedule(userId);
        }
    }

    public async Task<string> GetEnhancedChatResponseAsync(long userId, string userMessage)
    {
        try
        {
            var context = await BuildUserContextAsync(userId);
            
            var chatHistory = await _unitOfWork.ChatHistories.GetByUserIdAsync(userId, 6);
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
            
            var prompt = $@"{BuildEnhancedSystemPrompt()}
{context}
{historyText}
Câu hỏi của người dùng: {userMessage}
Yêu cầu:
- Trả lời như một giáo sư đang tư vấn cho sinh viên
- Luôn dẫn chứng kiến thức thực vật học khi phù hợp
- Sử dụng emoji phù hợp
- Đưa ra số liệu cụ thể (ngày, %, độ)";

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
            _logger.LogError(ex, "Error getting enhanced chat response");
            return "Xin lỗi, tôi không thể trả lời lúc này. Vui lòng thử lại sau.";
        }
    }

    public async Task ClearChatHistoryAsync(long userId)
    {
        await _unitOfWork.ChatHistories.ClearByUserIdAsync(userId);
    }

    private async Task<string> BuildUserContextAsync(long userId)
    {
        return $"=== THÔNG TIN NGƯỜI DÙNG ===\nUserId: {userId}\n(Lưu ý: Để có thông tin cây chi tiết, service này cần gọi Core Service)";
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

        _logger.LogDebug("Sending request to Ollama: {Url} with body: {Body}", $"{_ollamaUrl}/api/chat", jsonContent);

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

    private static string BuildEnhancedSystemPrompt()
    {
        var prompt = "Ban la 'Giao su PlantCare' - chuyen gia dau nghanh ve thuc vat hoc va cham soc cay canh.\n";
        prompt += "PHONG CACH:\n- Tu tin, uyen bac nhu mot giao su dai hoc\n";
        prompt += "- Tra loi NGAN GON (3-5 cau), suc tich nhung day du kien thuc\n";
        prompt += "- Su dung emoji phu hop\n";
        prompt += "- Moi loi khuyen deu co can cu khoa hoc\n";
        prompt += "KHONG LAM:\n- Tra loi qua dai (tren 200 tu)\n";
        prompt += "- Dua ra thong tin sai ve cay trong";
        return prompt;
    }

    private AIStatsResponse ParseStatsResponse(string response, int totalPlants, int totalCareActions, int last30Days)
    {
        try
        {
            var jsonStart = response.IndexOf('{');
            var jsonEnd = response.LastIndexOf('}');
            if (jsonStart >= 0 && jsonEnd > jsonStart)
            {
                var json = response.Substring(jsonStart, jsonEnd - jsonStart + 1);
                var result = JsonSerializer.Deserialize<StatsJson>(json);
                return new AIStatsResponse
                {
                    TotalPlants = totalPlants,
                    TotalCareActions = totalCareActions,
                    Last30DaysActions = last30Days,
                    Analysis = result?.Analysis ?? "Phân tích thành công",
                    Score = result?.Score ?? 5,
                    Suggestions = result?.Suggestions ?? new List<string>(),
                    GeneratedAt = DateTime.UtcNow
                };
            }
        }
        catch { }
        
        return GenerateFallbackStats(totalPlants);
    }

    private AIStatsResponse GenerateFallbackStats(int totalPlants)
    {
        return new AIStatsResponse
        {
            TotalPlants = totalPlants,
            TotalCareActions = 0,
            Last30DaysActions = 0,
            Analysis = "Hiện tại chưa có đủ dữ liệu để phân tích.",
            Score = 5,
            Suggestions = new List<string> { "Thêm ít nhất 1 cây để bắt đầu theo dõi" },
            GeneratedAt = DateTime.UtcNow
        };
    }

    private CareScheduleResponse GenerateFallbackSchedule(long userId)
    {
        return new CareScheduleResponse
        {
            UserId = userId,
            ScheduleJson = @"{""schedule"":[{""day"":""Thứ 2"",""tasks"":[{""plant"":""Tất cả cây"",""action"":""Kiểm tra độ ẩm đất"",""priority"":""medium"",""reason"":""Kiểm tra tổng quát""}]}],""summary"":""Tuần đầu tiên""}",
            GeneratedAt = DateTime.UtcNow
        };
    }

    private class StatsJson
    {
        public string? Analysis { get; set; }
        public int Score { get; set; }
        public List<string>? Suggestions { get; set; }
    }
}
