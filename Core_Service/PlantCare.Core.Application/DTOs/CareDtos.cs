using System.ComponentModel.DataAnnotations;
using PlantCare.Shared.Domain.Enums;

namespace PlantCare.Core.Application.DTOs;

public class CareLogDto
{
    public long Id { get; set; }
    public long PlantId { get; set; }
    public string ActionType { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public DateTime ActionDate { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateCareLogRequest
{
    [Required]
    public CareActionType ActionType { get; set; }
    public string? Notes { get; set; }
    public DateTime? ActionDate { get; set; }
}

public class RecordSymptomRequest
{
    [Required]
    public int SymptomId { get; set; }
    public SeverityLevel? SeverityLevel { get; set; }
    public string? Notes { get; set; }
}

public class PlantSymptomDto
{
    public long Id { get; set; }
    public long PlantId { get; set; }
    public int SymptomId { get; set; }
    public string SymptomName { get; set; } = string.Empty;
    public string? SeverityLevel { get; set; }
    public string? Notes { get; set; }
    public DateTime RecordedAt { get; set; }
}

public class SymptomDto
{
    public int Id { get; set; }
    public string SymptomName { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class CreateSymptomRequest
{
    [Required]
    [StringLength(100)]
    public string SymptomName { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }
}

public class UpdateSymptomRequest
{
    [StringLength(100)]
    public string? SymptomName { get; set; }

    [StringLength(500)]
    public string? Description { get; set; }
}
