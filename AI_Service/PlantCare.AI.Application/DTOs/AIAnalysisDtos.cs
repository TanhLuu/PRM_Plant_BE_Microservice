namespace PlantCare.AI.Application.DTOs;

public class AIAnalysisDto
{
    public long Id { get; set; }
    public long PlantId { get; set; }
    public string? Insight { get; set; }
    public string? Recommendation { get; set; }
    public byte? HealthScore { get; set; }
    public string? AIModel { get; set; }
    public int? TokenUsed { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AIAnalysisResult
{
    public string Insight { get; set; } = string.Empty;
    public string Recommendation { get; set; } = string.Empty;
    public byte HealthScore { get; set; }
    public string? AIModel { get; set; }
    public int TokenUsed { get; set; }
}

public class AnalyzePlantRequest
{
    public string PlantName { get; set; } = string.Empty;
    public string? SpeciesName { get; set; }
    public string? Location { get; set; }
    public DateTime? AcquiredDate { get; set; }
    public string? Notes { get; set; }
    public int? CurrentHealthScore { get; set; }
    public DateTime? LastWateredAt { get; set; }
    public DateTime? LastFertilizedAt { get; set; }
    public DateTime? NextWateringAt { get; set; }
    public List<string> Symptoms { get; set; } = new();
    public List<SymptomInfo> SymptomDetails { get; set; } = new();
}

public class SymptomInfo
{
    public string SymptomName { get; set; } = string.Empty;
    public string SeverityLevel { get; set; } = "Unknown";
    public DateTime RecordedAt { get; set; }
}
