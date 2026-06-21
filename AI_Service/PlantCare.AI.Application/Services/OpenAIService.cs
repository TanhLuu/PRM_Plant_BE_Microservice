using PlantCare.AI.Application.DTOs;
using PlantCare.AI.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net.Http.Json;
using System.Text.Json;

namespace PlantCare.AI.Application.Services;

public class OpenAIService : IOpenAIService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<OpenAIService> _logger;
    private readonly string _model;
    private readonly string _ollamaUrl;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public OpenAIService(HttpClient httpClient, IConfiguration configuration, ILogger<OpenAIService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _model = configuration["AI:Ollama:Model"] ?? "ai/llama3.2:latest";
        _ollamaUrl = configuration["AI:Ollama:Url"] ?? "http://localhost:11434";
    }

    public async Task<AIAnalysisResult> AnalyzePlantAsync(AnalyzePlantRequest request)
    {
        try
        {
            return await AnalyzeWithOllamaAsync(request);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling AI service");
            return GenerateFallbackAnalysis(request);
        }
    }

    private async Task<AIAnalysisResult> AnalyzeWithOllamaAsync(AnalyzePlantRequest request)
    {
        try
        {
            var prompt = BuildAnalysisPrompt(request);
            var requestBody = new
            {
                model = _model,
                messages = new[]
                {
                    new { role = "system", content = "Bạn là chuyên gia chăm sóc cây cảnh. Phân tích và đưa ra khuyến nghị bằng tiếng Việt. Trả lời CHỈ JSON format." },
                    new { role = "user", content = prompt }
                },
                stream = false,
                options = new { temperature = 0.7, num_predict = 500 }
            };

            var response = await _httpClient.PostAsJsonAsync($"{_ollamaUrl}/api/chat", requestBody);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Ollama API returned status code {StatusCode}", response.StatusCode);
                return GenerateFallbackAnalysis(request);
            }

            var responseContent = await response.Content.ReadAsStringAsync();
            _logger.LogDebug("Ollama raw response: {Response}", responseContent);

            var result = JsonSerializer.Deserialize<OllamaChatResponse>(responseContent, JsonOptions);

            if (result?.Message != null)
            {
                var content = result.Message.Content ?? result.Message.ToString();
                if (!string.IsNullOrEmpty(content))
                {
                    return ParseAnalysisResult(content, request.PlantName, _model);
                }
            }

            _logger.LogWarning("Ollama response has no message content");
            return GenerateFallbackAnalysis(request);
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Failed to parse Ollama response. Using fallback analysis.");
            return GenerateFallbackAnalysis(request);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "Ollama not available at {Url}. Using fallback analysis.", _ollamaUrl);
            return GenerateFallbackAnalysis(request);
        }
    }

    private static string BuildAnalysisPrompt(AnalyzePlantRequest request)
    {
        var prompt = $"PHÂN TÍCH NHANH CÂY: {request.PlantName}\n\n";

        if (!string.IsNullOrEmpty(request.SpeciesName))
            prompt += $"Loài: {request.SpeciesName}\n";

        if (request.AcquiredDate.HasValue)
        {
            var ageInDays = (DateTime.UtcNow - request.AcquiredDate.Value).Days;
            prompt += $"Tuổi: {ageInDays} ngày\n";
        }

        prompt += $"\nTình trạng hiện tại: {request.CurrentHealthScore ?? 70}%\n";

        if (request.LastWateredAt.HasValue)
        {
            var daysSinceWater = (DateTime.UtcNow - request.LastWateredAt.Value).Days;
            prompt += $"Tưới nước: {daysSinceWater} ngày trước\n";
        }

        if (request.LastFertilizedAt.HasValue)
        {
            var daysSinceFert = (DateTime.UtcNow - request.LastFertilizedAt.Value).Days;
            prompt += $"Bón phân: {daysSinceFert} ngày trước\n";
        }

        if (request.SymptomDetails.Any())
        {
            prompt += "\nVẤN ĐỀ:\n";
            foreach (var s in request.SymptomDetails)
            {
                prompt += $"- {s.SymptomName} ({s.SeverityLevel}) - {s.RecordedAt:dd/MM}\n";
            }
        }

        prompt += "\n\nCHỉ trả lời JSON (tiếng Việt, ngắn gọn): {\"insight\":\"...\",\"recommendation\":\"...\",\"healthScore\":0-100}";
        return prompt;
    }

    private static AIAnalysisResult ParseAnalysisResult(string content, string plantName, string model)
    {
        try
        {
            var jsonStart = content.IndexOf('{');
            var jsonEnd = content.LastIndexOf('}');
            if (jsonStart >= 0 && jsonEnd > jsonStart)
            {
                var json = content.Substring(jsonStart, jsonEnd - jsonStart + 1);
                var result = JsonSerializer.Deserialize<AnalysisJson>(json, JsonOptions);
                return new AIAnalysisResult
                {
                    Insight = result?.Insight ?? $"Phân tích {plantName}: trung bình.",
                    Recommendation = result?.Recommendation ?? "Chăm sóc đều đặn.",
                    HealthScore = (byte)Math.Clamp(result?.HealthScore ?? 75, 0, 100),
                    AIModel = $"ollama/{model}",
                    TokenUsed = 0
                };
            }
        }
        catch (Exception)
        {
            // Fall through to default result
        }

        return new AIAnalysisResult
        {
            Insight = $"Phân tích {plantName}: trung bình.",
            Recommendation = "Chăm sóc đều đặn, đảm bảo đủ nước và ánh sáng.",
            HealthScore = 75,
            AIModel = $"ollama/{model}",
            TokenUsed = 0
        };
    }

    private AIAnalysisResult GenerateFallbackAnalysis(AnalyzePlantRequest request)
    {
        var insights = new List<string>();
        var recommendations = new List<string>();
        int scoreDeductions = 0;

        bool hasCareData = request.LastWateredAt.HasValue || request.LastFertilizedAt.HasValue;
        bool hasSymptoms = request.Symptoms.Any();

        if (!hasCareData && !hasSymptoms)
        {
            return new AIAnalysisResult
            {
                Insight = $"Cây {request.PlantName}: CHƯA CÓ DỮ LIỆU THEO DÕI.",
                Recommendation = "1. Cập nhật lịch tưới nước | 2. Ghi nhận triệu chứng",
                HealthScore = 50,
                AIModel = "rule-based-no-data",
                TokenUsed = 0
            };
        }

        if (request.LastWateredAt.HasValue)
        {
            var daysSince = (DateTime.UtcNow - request.LastWateredAt.Value).Days;
            if (daysSince > 14)
            {
                insights.Add($"thiếu nước nghiêm trọng ({daysSince} ngày)");
                recommendations.Add("TƯỚI NƯỚC NGAY");
                scoreDeductions += 30;
            }
            else if (daysSince > 7)
            {
                insights.Add($"cần được tưới ({daysSince} ngày)");
                scoreDeductions += 10;
            }
        }

        if (request.Symptoms.Any())
        {
            var symptoms = string.Join(", ", request.Symptoms);
            if (symptoms.Contains("vàng", StringComparison.OrdinalIgnoreCase))
            {
                insights.Add("LÁ VÀNG");
                recommendations.Add("Kiểm tra độ ẩm đất");
                scoreDeductions += 20;
            }
            else if (symptoms.Contains("nâu", StringComparison.OrdinalIgnoreCase))
            {
                insights.Add("ĐỐM NÂU trên lá");
                recommendations.Add("Cắt bỏ lá bệnh");
                scoreDeductions += 25;
            }
        }

        byte baseScore = request.CurrentHealthScore.HasValue ? (byte)request.CurrentHealthScore.Value : (byte)70;
        byte finalScore = (byte)Math.Clamp(baseScore - scoreDeductions, 0, 100);

        return new AIAnalysisResult
        {
            Insight = $"{request.PlantName}: {(insights.Any() ? string.Join(" | ", insights) : "ổn định")}.",
            Recommendation = recommendations.Any() ? string.Join(" | ", recommendations) : "Tiếp tục theo dõi.",
            HealthScore = finalScore,
            AIModel = "rule-based-dynamic",
            TokenUsed = 0
        };
    }

    private class OllamaChatResponse
    {
        public string? Model { get; set; }
        public string? CreatedAt { get; set; }
        public OllamaMessage? Message { get; set; }
        public bool Done { get; set; }
    }

    private class OllamaMessage
    {
        public string? Role { get; set; }
        public string? Content { get; set; }

        public override string ToString() => Content ?? string.Empty;
    }

    private class AnalysisJson
    {
        public string? Insight { get; set; }
        public string? Recommendation { get; set; }
        public int HealthScore { get; set; }
    }
}
