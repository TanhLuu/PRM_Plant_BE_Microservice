using PlantCare.Core.Application.Interfaces;
using PlantCare.Core.Domain.Entities;
using PlantCare.Shared.Common;

namespace PlantCare.Core.Application.Services;

/// <summary>
/// Who may use a plant. A plant the caller may not see is reported as not found, so ids cannot be probed.
/// </summary>
public static class PlantAccess
{
    /// <summary>The owner may read and change a plant.</summary>
    public static async Task<Plant> GetOwnedPlantAsync(this IUnitOfWork unitOfWork, long userId, long plantId)
    {
        var plant = await unitOfWork.Plants.GetByIdAsync(plantId);
        return plant is { IsDeleted: false } && plant.UserId == userId ? plant : throw NotFound();
    }

    /// <summary>An expert may also read a plant they were asked about.</summary>
    public static async Task<Plant> GetReadablePlantAsync(this IUnitOfWork unitOfWork, long userId, long plantId)
    {
        var plant = await unitOfWork.Plants.GetByIdAsync(plantId);
        if (plant is not { IsDeleted: false })
            throw NotFound();

        return plant.UserId == userId || await unitOfWork.Consultations.IsAssignedToPlantAsync(userId, plantId)
            ? plant
            : throw NotFound();
    }

    private static NotFoundException NotFound() => new("Plant not found");
}
