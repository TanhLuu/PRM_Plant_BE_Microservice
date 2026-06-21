using System.ComponentModel.DataAnnotations;

namespace PlantCare.Core.Application.DTOs;

public class PlantDto
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public long? SpeciesId { get; set; }
    public string? SpeciesName { get; set; }
    public string PlantName { get; set; } = string.Empty;
    public string? Location { get; set; }
    public DateTime? AcquiredDate { get; set; }
    public byte? CurrentHealthScore { get; set; }
    public DateTime? LastWateredAt { get; set; }
    public DateTime? LastFertilizedAt { get; set; }
    public DateTime? NextWateringAt { get; set; }
    public string? ImageUrl { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class CreatePlantRequest
{
    [Required]
    [StringLength(100)]
    public string PlantName { get; set; } = string.Empty;
    public long? SpeciesId { get; set; }
    [StringLength(100)]
    public string? Location { get; set; }
    public DateTime? AcquiredDate { get; set; }
    public string? ImageUrl { get; set; }
    [StringLength(500)]
    public string? Notes { get; set; }
}

public class UpdatePlantRequest
{
    [StringLength(100)]
    public string? PlantName { get; set; }
    public long? SpeciesId { get; set; }
    [StringLength(100)]
    public string? Location { get; set; }
    public DateTime? AcquiredDate { get; set; }
    public string? ImageUrl { get; set; }
    [StringLength(500)]
    public string? Notes { get; set; }
}

public class PlantSpeciesDto
{
    public long Id { get; set; }
    public string SpeciesName { get; set; } = string.Empty;
    public string? ScientificName { get; set; }
    public int? RecommendedWaterIntervalDays { get; set; }
    public string? LightLevel { get; set; }
    public string? Description { get; set; }
    public string? CareInstructions { get; set; }
}

public class CreatePlantSpeciesRequest
{
    [Required]
    [StringLength(100)]
    public string SpeciesName { get; set; } = string.Empty;

    [StringLength(150)]
    public string? ScientificName { get; set; }

    [Range(1, 365)]
    public int? RecommendedWaterIntervalDays { get; set; }

    public string? RecommendedLightLevel { get; set; }

    [StringLength(1000)]
    public string? Description { get; set; }

    [StringLength(2000)]
    public string? CareInstructions { get; set; }
}

public class UpdatePlantSpeciesRequest
{
    [StringLength(100)]
    public string? SpeciesName { get; set; }

    [StringLength(150)]
    public string? ScientificName { get; set; }

    [Range(1, 365)]
    public int? RecommendedWaterIntervalDays { get; set; }

    public string? RecommendedLightLevel { get; set; }

    [StringLength(1000)]
    public string? Description { get; set; }

    [StringLength(2000)]
    public string? CareInstructions { get; set; }
}
