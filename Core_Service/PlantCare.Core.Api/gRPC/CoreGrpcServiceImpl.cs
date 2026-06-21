using Grpc.Core;
using PlantCare.Core.Application.Interfaces;
using PlantCare.Shared.Contracts.Protos.Core;

namespace PlantCare.Core.Api.gRPC;

public class CoreGrpcServiceImpl : CoreGrpcService.CoreGrpcServiceBase
{
    private readonly IPlantService _plantService;
    private readonly ILogger<CoreGrpcServiceImpl> _logger;

    public CoreGrpcServiceImpl(IPlantService plantService, ILogger<CoreGrpcServiceImpl> logger)
    {
        _plantService = plantService;
        _logger = logger;
    }

    public override async Task<PlantResponse> GetPlantById(GetPlantByIdRequest request, ServerCallContext context)
    {
        var plant = await _plantService.GetByIdAsync(request.PlantId);
        if (plant == null)
        {
            _logger.LogWarning("Plant not found: {PlantId}", request.PlantId);
            return new PlantResponse();
        }

        return new PlantResponse
        {
            Id = plant.Id,
            UserId = plant.UserId,
            SpeciesId = plant.SpeciesId ?? 0,
            SpeciesName = plant.SpeciesName ?? "",
            PlantName = plant.PlantName,
            Location = plant.Location ?? "",
            AcquiredDateTicks = plant.AcquiredDate?.Ticks ?? 0,
            CurrentHealthScore = plant.CurrentHealthScore ?? 0,
            LastWateredAtTicks = plant.LastWateredAt?.Ticks ?? 0,
            LastFertilizedAtTicks = plant.LastFertilizedAt?.Ticks ?? 0,
            NextWateringAtTicks = plant.NextWateringAt?.Ticks ?? 0,
            ImageUrl = plant.ImageUrl ?? "",
            Notes = plant.Notes ?? ""
        };
    }

    public override async Task<PlantsListResponse> GetPlantsByUserId(GetPlantsByUserIdRequest request, ServerCallContext context)
    {
        var plants = await _plantService.GetByUserIdAsync(request.UserId);

        var response = new PlantsListResponse();
        foreach (var plant in plants)
        {
            response.Plants.Add(new PlantResponse
            {
                Id = plant.Id,
                UserId = plant.UserId,
                SpeciesId = plant.SpeciesId ?? 0,
                SpeciesName = plant.SpeciesName ?? "",
                PlantName = plant.PlantName,
                Location = plant.Location ?? "",
                AcquiredDateTicks = plant.AcquiredDate?.Ticks ?? 0,
                CurrentHealthScore = plant.CurrentHealthScore ?? 0,
                LastWateredAtTicks = plant.LastWateredAt?.Ticks ?? 0,
                LastFertilizedAtTicks = plant.LastFertilizedAt?.Ticks ?? 0,
                NextWateringAtTicks = plant.NextWateringAt?.Ticks ?? 0,
                ImageUrl = plant.ImageUrl ?? "",
                Notes = plant.Notes ?? ""
            });
        }

        return response;
    }

    public override async Task<PlantCountResponse> GetPlantCount(GetPlantCountRequest request, ServerCallContext context)
    {
        var allPlants = await _plantService.GetAllAsync();
        var plantsList = allPlants.ToList();

        return new PlantCountResponse
        {
            TotalPlants = plantsList.Count,
            HealthyPlants = plantsList.Count(p => (p.CurrentHealthScore ?? 0) >= 70),
            PlantsNeedingWater = plantsList.Count(p => p.NextWateringAt.HasValue && p.NextWateringAt <= DateTime.UtcNow)
        };
    }

    public override async Task<PlantNameResponse> GetPlantName(GetPlantNameRequest request, ServerCallContext context)
    {
        var plant = await _plantService.GetByIdAsync(request.PlantId);
        
        return new PlantNameResponse
        {
            PlantId = plant?.Id ?? 0,
            PlantName = plant?.PlantName ?? "Unknown"
        };
    }
}
