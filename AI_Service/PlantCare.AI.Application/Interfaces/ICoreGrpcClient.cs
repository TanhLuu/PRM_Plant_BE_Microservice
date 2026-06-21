namespace PlantCare.AI.Application.Interfaces;

public interface ICoreGrpcClient
{
    Task<PlantDataDto?> GetPlantByIdAsync(long plantId);
    Task<IEnumerable<PlantDataDto>> GetPlantsByUserIdAsync(long userId);
    Task<PlantCountsDataDto> GetPlantCountsAsync();
    Task<string?> GetPlantNameAsync(long plantId);
}

public class PlantDataDto
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public long? SpeciesId { get; set; }
    public string? SpeciesName { get; set; }
    public string PlantName { get; set; } = string.Empty;
    public string? Location { get; set; }
    public DateTime? AcquiredDate { get; set; }
    public int? CurrentHealthScore { get; set; }
    public DateTime? LastWateredAt { get; set; }
    public DateTime? LastFertilizedAt { get; set; }
    public DateTime? NextWateringAt { get; set; }
    public string? ImageUrl { get; set; }
    public string? Notes { get; set; }
}

public class PlantCountsDataDto
{
    public int TotalPlants { get; set; }
    public int HealthyPlants { get; set; }
    public int PlantsNeedingWater { get; set; }
}
