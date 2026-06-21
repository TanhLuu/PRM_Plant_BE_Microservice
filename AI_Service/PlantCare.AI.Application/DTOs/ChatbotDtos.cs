namespace PlantCare.AI.Application.DTOs;

public class AIStatsResponse
{
    public int TotalPlants { get; set; }
    public int TotalCareActions { get; set; }
    public int Last30DaysActions { get; set; }
    public string Analysis { get; set; } = string.Empty;
    public int Score { get; set; }
    public List<string> Suggestions { get; set; } = new();
    public DateTime GeneratedAt { get; set; }
}

public class CareScheduleResponse
{
    public long UserId { get; set; }
    public string? ScheduleJson { get; set; }
    public DateTime GeneratedAt { get; set; }
}

public class EnhancedChatResponse
{
    public string Message { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
}
