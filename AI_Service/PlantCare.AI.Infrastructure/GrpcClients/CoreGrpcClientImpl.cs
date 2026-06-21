using Grpc.Net.Client;
using Microsoft.Extensions.Logging;
using PlantCare.AI.Application.Interfaces;
using PlantCare.Grpc;
using PlantCare.Shared.Contracts.Protos.Core;

namespace PlantCare.AI.Infrastructure.GrpcClients;

public class CoreGrpcClientImpl : ICoreGrpcClient
{
    private readonly CoreGrpcService.CoreGrpcServiceClient _coreClient;
    private readonly PlantService.PlantServiceClient _plantClient;
    private readonly ILogger<CoreGrpcClientImpl> _logger;

    public CoreGrpcClientImpl(GrpcChannel channel, ILogger<CoreGrpcClientImpl> logger)
    {
        _coreClient = new CoreGrpcService.CoreGrpcServiceClient(channel);
        _plantClient = new PlantService.PlantServiceClient(channel);
        _logger = logger;
    }

    public async Task<PlantDataDto?> GetPlantByIdAsync(long plantId)
    {
        try
        {
            var response = await _coreClient.GetPlantByIdAsync(new GetPlantByIdRequest { PlantId = plantId });
            
            if (response.Id == 0) return null;

            return new PlantDataDto
            {
                Id = response.Id,
                UserId = response.UserId,
                SpeciesId = response.SpeciesId == 0 ? null : response.SpeciesId,
                SpeciesName = string.IsNullOrEmpty(response.SpeciesName) ? null : response.SpeciesName,
                PlantName = response.PlantName,
                Location = string.IsNullOrEmpty(response.Location) ? null : response.Location,
                AcquiredDate = response.AcquiredDateTicks == 0 ? null : new DateTime(response.AcquiredDateTicks, DateTimeKind.Utc),
                CurrentHealthScore = response.CurrentHealthScore == 0 ? null : response.CurrentHealthScore,
                LastWateredAt = response.LastWateredAtTicks == 0 ? null : new DateTime(response.LastWateredAtTicks, DateTimeKind.Utc),
                LastFertilizedAt = response.LastFertilizedAtTicks == 0 ? null : new DateTime(response.LastFertilizedAtTicks, DateTimeKind.Utc),
                NextWateringAt = response.NextWateringAtTicks == 0 ? null : new DateTime(response.NextWateringAtTicks, DateTimeKind.Utc),
                ImageUrl = string.IsNullOrEmpty(response.ImageUrl) ? null : response.ImageUrl,
                Notes = string.IsNullOrEmpty(response.Notes) ? null : response.Notes
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling GetPlantById for plant {PlantId}", plantId);
            return null;
        }
    }

    public async Task<IEnumerable<PlantDataDto>> GetPlantsByUserIdAsync(long userId)
    {
        try
        {
            var response = await _coreClient.GetPlantsByUserIdAsync(new GetPlantsByUserIdRequest { UserId = userId });
            
            return response.Plants.Select(p => new PlantDataDto
            {
                Id = p.Id,
                UserId = p.UserId,
                SpeciesId = p.SpeciesId == 0 ? null : p.SpeciesId,
                SpeciesName = string.IsNullOrEmpty(p.SpeciesName) ? null : p.SpeciesName,
                PlantName = p.PlantName,
                Location = string.IsNullOrEmpty(p.Location) ? null : p.Location,
                AcquiredDate = p.AcquiredDateTicks == 0 ? null : new DateTime(p.AcquiredDateTicks, DateTimeKind.Utc),
                CurrentHealthScore = p.CurrentHealthScore == 0 ? null : p.CurrentHealthScore,
                LastWateredAt = p.LastWateredAtTicks == 0 ? null : new DateTime(p.LastWateredAtTicks, DateTimeKind.Utc),
                LastFertilizedAt = p.LastFertilizedAtTicks == 0 ? null : new DateTime(p.LastFertilizedAtTicks, DateTimeKind.Utc),
                NextWateringAt = p.NextWateringAtTicks == 0 ? null : new DateTime(p.NextWateringAtTicks, DateTimeKind.Utc),
                ImageUrl = string.IsNullOrEmpty(p.ImageUrl) ? null : p.ImageUrl,
                Notes = string.IsNullOrEmpty(p.Notes) ? null : p.Notes
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling GetPlantsByUserId for user {UserId}", userId);
            return Enumerable.Empty<PlantDataDto>();
        }
    }

    public async Task<PlantCountsDataDto> GetPlantCountsAsync()
    {
        try
        {
            var response = await _coreClient.GetPlantCountAsync(new GetPlantCountRequest());
            
            return new PlantCountsDataDto
            {
                TotalPlants = response.TotalPlants,
                HealthyPlants = response.HealthyPlants,
                PlantsNeedingWater = response.PlantsNeedingWater
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling GetPlantCount");
            return new PlantCountsDataDto { TotalPlants = 0, HealthyPlants = 0, PlantsNeedingWater = 0 };
        }
    }

    public async Task<string?> GetPlantNameAsync(long plantId)
    {
        try
        {
            var response = await _coreClient.GetPlantNameAsync(new GetPlantNameRequest { PlantId = plantId });
            return string.IsNullOrEmpty(response.PlantName) ? null : response.PlantName;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling GetPlantName for plant {PlantId}", plantId);
            return null;
        }
    }
}
