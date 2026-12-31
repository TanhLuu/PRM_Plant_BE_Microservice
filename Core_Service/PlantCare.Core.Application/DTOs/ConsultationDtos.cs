using System.ComponentModel.DataAnnotations;
using PlantCare.Shared.Domain.Enums;

namespace PlantCare.Core.Application.DTOs;

public class ConsultationDto
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public long? ExpertId { get; set; }
    public string? ExpertName { get; set; }
    public long PlantId { get; set; }
    public string PlantName { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? ExpertNotes { get; set; }
    public string? Recommendations { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public DateTime? ResolvedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public int? RatingScore { get; set; }
    public string? RatingComment { get; set; }
}

public class CreateConsultationRequest
{
    [Required]
    public long PlantId { get; set; }
    [Required]
    [StringLength(200)]
    public string Subject { get; set; } = string.Empty;
    [Required]
    [StringLength(2000)]
    public string Description { get; set; } = string.Empty;
    public SeverityLevel Severity { get; set; } = SeverityLevel.Mild;
    public long? ExpertId { get; set; }
}

public class ExpertConsultationResponse
{
    public string? ExpertNotes { get; set; }
    public string? Recommendations { get; set; }
    public string Status { get; set; } = string.Empty;
}
