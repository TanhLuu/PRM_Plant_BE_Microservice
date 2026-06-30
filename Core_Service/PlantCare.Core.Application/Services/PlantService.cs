using PlantCare.Core.Application.DTOs;
using PlantCare.Core.Application.Interfaces;
using PlantCare.Core.Domain.Entities;
using PlantCare.Shared.Domain.Enums;

namespace PlantCare.Core.Application.Services;

public class PlantService : IPlantService
{
    private readonly IUnitOfWork _unitOfWork;

    public PlantService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<PlantDto?> GetByIdAsync(long id)
    {
        var plant = await _unitOfWork.Plants.GetByIdWithDetailsAsync(id);
        return plant != null ? MapToDto(plant) : null;
    }

    public async Task<IEnumerable<PlantDto>> GetByUserIdAsync(long userId)
    {
        var plants = await _unitOfWork.Plants.GetByUserIdAsync(userId);
        return plants.Select(MapToDto);
    }

    public async Task<IEnumerable<PlantDto>> GetAllAsync()
    {
        var plants = await _unitOfWork.Plants.GetAllAsync();
        return plants.Select(MapToDto);
    }

    public async Task<IEnumerable<PlantDto>> GetPlantsNeedingWaterAsync()
    {
        var plants = await _unitOfWork.Plants.GetPlantsNeedingWaterAsync();
        return plants.Select(MapToDto);
    }

    public async Task<PlantDto> CreateAsync(long userId, CreatePlantRequest request)
    {
        var plant = new Plant
        {
            UserId = userId,
            SpeciesId = request.SpeciesId,
            PlantName = request.PlantName,
            Location = request.Location,
            AcquiredDate = EnsureUtc(request.AcquiredDate),
            ImageUrl = string.IsNullOrEmpty(request.ImageUrl) ? null : request.ImageUrl,
            Notes = request.Notes,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow
        };

        if (request.SpeciesId.HasValue)
        {
            var species = await _unitOfWork.PlantSpecies.GetByIdAsync(request.SpeciesId.Value);
            if (species?.RecommendedWaterIntervalDays.HasValue == true)
            {
                plant.NextWateringAt = DateTime.UtcNow.AddDays(species.RecommendedWaterIntervalDays.Value);
            }
        }

        var createdPlant = await _unitOfWork.Plants.AddAsync(plant);
        await _unitOfWork.SaveChangesAsync();

        return MapToDto(createdPlant);
    }

    public async Task<PlantDto> UpdateAsync(long userId, long plantId, UpdatePlantRequest request)
    {
        var plant = await _unitOfWork.Plants.GetByIdAsync(plantId);
        if (plant == null)
            throw new InvalidOperationException("Plant not found");

        if (plant.UserId != userId)
            throw new UnauthorizedAccessException("You don't have permission to update this plant");

        if (!string.IsNullOrEmpty(request.PlantName)) plant.PlantName = request.PlantName;
        if (request.SpeciesId.HasValue) plant.SpeciesId = request.SpeciesId;
        if (request.Location != null) plant.Location = request.Location;
        if (request.AcquiredDate.HasValue) plant.AcquiredDate = EnsureUtc(request.AcquiredDate);
        // null = khong thay doi, "" = xoa URL (FE gui "" khi user de trong o nhap)
        if (request.ImageUrl != null)
        {
            plant.ImageUrl = string.IsNullOrEmpty(request.ImageUrl) ? null : request.ImageUrl;
        }
        if (request.Notes != null) plant.Notes = request.Notes;
        plant.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.Plants.UpdateAsync(plant);
        await _unitOfWork.SaveChangesAsync();

        var updatedPlant = await _unitOfWork.Plants.GetByIdWithDetailsAsync(plantId);
        return MapToDto(updatedPlant!);
    }

    public async Task DeleteAsync(long userId, long plantId)
    {
        var plant = await _unitOfWork.Plants.GetByIdAsync(plantId);
        if (plant == null)
            throw new InvalidOperationException("Plant not found");

        if (plant.UserId != userId)
            throw new UnauthorizedAccessException("You don't have permission to delete this plant");

        await _unitOfWork.Plants.DeleteAsync(plantId);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task<int> GetTotalPlantsAsync()
    {
        return await _unitOfWork.Plants.GetTotalCountAsync();
    }

    private static PlantDto MapToDto(Plant plant)
    {
        return new PlantDto
        {
            Id = plant.Id,
            UserId = plant.UserId,
            SpeciesId = plant.SpeciesId,
            SpeciesName = plant.Species?.SpeciesName,
            PlantName = plant.PlantName,
            Location = plant.Location,
            AcquiredDate = plant.AcquiredDate,
            LastWateredAt = plant.LastWateredAt,
            LastFertilizedAt = plant.LastFertilizedAt,
            NextWateringAt = plant.NextWateringAt,
            ImageUrl = plant.ImageUrl,
            Notes = plant.Notes,
            CreatedAt = plant.CreatedAt,
            UpdatedAt = plant.UpdatedAt
        };
    }

    private static DateTime? EnsureUtc(DateTime? value)
    {
        if (!value.HasValue) return null;
        return value.Value.Kind == DateTimeKind.Utc ? value.Value : DateTime.SpecifyKind(value.Value, DateTimeKind.Utc);
    }
}
