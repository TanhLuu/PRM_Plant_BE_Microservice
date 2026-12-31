using PlantCare.Core.Application.DTOs;
using PlantCare.Core.Application.Interfaces;
using PlantCare.Core.Domain.Entities;
using PlantCare.Shared.Domain.Enums;

namespace PlantCare.Core.Application.Services;

public class PlantSpeciesService : IPlantSpeciesService
{
    private readonly IUnitOfWork _unitOfWork;

    public PlantSpeciesService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<PlantSpeciesDto>> GetAllAsync()
    {
        var species = await _unitOfWork.PlantSpecies.GetAllAsync();
        return species.Select(MapToDto);
    }

    public async Task<PlantSpeciesDto?> GetByIdAsync(long id)
    {
        var species = await _unitOfWork.PlantSpecies.GetByIdAsync(id);
        return species != null ? MapToDto(species) : null;
    }

    public async Task<PlantSpeciesDto> CreateAsync(CreatePlantSpeciesRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.SpeciesName))
            throw new InvalidOperationException("SpeciesName is required");

        var species = new PlantSpecies
        {
            SpeciesName = request.SpeciesName.Trim(),
            ScientificName = request.ScientificName?.Trim(),
            RecommendedWaterIntervalDays = request.RecommendedWaterIntervalDays,
            RecommendedLightLevel = ParseLightLevel(request.RecommendedLightLevel),
            Description = request.Description?.Trim(),
            CareInstructions = request.CareInstructions?.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        var created = await _unitOfWork.PlantSpecies.AddAsync(species);
        await _unitOfWork.SaveChangesAsync();
        return MapToDto(created);
    }

    public async Task<PlantSpeciesDto> UpdateAsync(long id, UpdatePlantSpeciesRequest request)
    {
        var species = await _unitOfWork.PlantSpecies.GetByIdAsync(id);
        if (species == null)
            throw new InvalidOperationException("Plant species not found");

        if (!string.IsNullOrWhiteSpace(request.SpeciesName))
            species.SpeciesName = request.SpeciesName.Trim();
        if (request.ScientificName != null)
            species.ScientificName = request.ScientificName.Trim();
        if (request.RecommendedWaterIntervalDays.HasValue)
            species.RecommendedWaterIntervalDays = request.RecommendedWaterIntervalDays;
        if (request.RecommendedLightLevel != null)
            species.RecommendedLightLevel = ParseLightLevel(request.RecommendedLightLevel);
        if (request.Description != null)
            species.Description = request.Description.Trim();
        if (request.CareInstructions != null)
            species.CareInstructions = request.CareInstructions.Trim();

        species.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.PlantSpecies.UpdateAsync(species);
        await _unitOfWork.SaveChangesAsync();
        return MapToDto(species);
    }

    public async Task DeleteAsync(long id)
    {
        var species = await _unitOfWork.PlantSpecies.GetByIdAsync(id);
        if (species == null)
            throw new InvalidOperationException("Plant species not found");

        if (await _unitOfWork.PlantSpecies.IsInUseAsync(id))
            throw new InvalidOperationException("Cannot delete species that is currently used by one or more plants");

        await _unitOfWork.PlantSpecies.DeleteAsync(id);
        await _unitOfWork.SaveChangesAsync();
    }

    private static LightLevel? ParseLightLevel(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        return value.Trim().ToLowerInvariant() switch
        {
            "low" => LightLevel.Low,
            "medium" => LightLevel.Medium,
            "high" => LightLevel.High,
            _ => null
        };
    }

    private static PlantSpeciesDto MapToDto(PlantSpecies species)
    {
        return new PlantSpeciesDto
        {
            Id = species.Id,
            SpeciesName = species.SpeciesName,
            ScientificName = species.ScientificName,
            RecommendedWaterIntervalDays = species.RecommendedWaterIntervalDays,
            LightLevel = species.RecommendedLightLevel?.ToString(),
            Description = species.Description,
            CareInstructions = species.CareInstructions
        };
    }
}

public class CareService : ICareService
{
    private readonly IUnitOfWork _unitOfWork;

    public CareService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<CareLogDto>> GetPlantCareLogsAsync(long userId, long plantId)
    {
        await _unitOfWork.GetReadablePlantAsync(userId, plantId);

        var logs = await _unitOfWork.CareLogs.GetByPlantIdAsync(plantId);
        return logs.Select(MapCareLogToDto);
    }

    public async Task<CareLogDto> LogCareActionAsync(long userId, long plantId, CreateCareLogRequest request)
    {
        var plant = await _unitOfWork.GetOwnedPlantAsync(userId, plantId);

        var careLog = new CareLog
        {
            PlantId = plantId,
            ActionType = request.ActionType,
            Notes = request.Notes,
            ActionDate = ToUtc(request.ActionDate) ?? DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };

        var created = await _unitOfWork.CareLogs.AddAsync(careLog);

        // Update plant's last care timestamp
        if (request.ActionType == CareActionType.Watering)
        {
            plant.LastWateredAt = careLog.ActionDate;
            var species = plant.SpeciesId is { } speciesId
                ? await _unitOfWork.PlantSpecies.GetByIdAsync(speciesId)
                : null;
            if (species?.RecommendedWaterIntervalDays is { } days)
                plant.NextWateringAt = careLog.ActionDate.AddDays(days);
        }
        else if (request.ActionType == CareActionType.Fertilizing)
            plant.LastFertilizedAt = careLog.ActionDate;

        plant.UpdatedAt = DateTime.UtcNow;
        await _unitOfWork.Plants.UpdateAsync(plant);
        await _unitOfWork.SaveChangesAsync();

        return MapCareLogToDto(created);
    }

    public async Task RecordSymptomAsync(long userId, long plantId, RecordSymptomRequest request)
    {
        await _unitOfWork.GetOwnedPlantAsync(userId, plantId);
        if (await _unitOfWork.Symptoms.GetByIdAsync(request.SymptomId) == null)
            throw new InvalidOperationException("Symptom not found");

        var plantSymptom = new PlantSymptom
        {
            PlantId = plantId,
            SymptomId = request.SymptomId,
            SeverityLevel = request.SeverityLevel,
            Notes = request.Notes,
            RecordedAt = DateTime.UtcNow
        };

        await _unitOfWork.PlantSymptoms.AddAsync(plantSymptom);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task<PlantSymptomDto> UpdatePlantSymptomAsync(long userId, long plantId, long symptomRecordId, RecordSymptomRequest request)
    {
        await _unitOfWork.GetOwnedPlantAsync(userId, plantId);

        var plantSymptom = await _unitOfWork.PlantSymptoms.GetByIdAsync(symptomRecordId);
        if (plantSymptom == null)
            throw new InvalidOperationException("Plant symptom record not found");
        if (plantSymptom.PlantId != plantId)
            throw new InvalidOperationException("Plant symptom does not belong to this plant");

        var symptom = await _unitOfWork.Symptoms.GetByIdAsync(request.SymptomId);
        if (symptom == null)
            throw new InvalidOperationException("Symptom not found");

        plantSymptom.SymptomId = request.SymptomId;
        plantSymptom.SeverityLevel = request.SeverityLevel;
        plantSymptom.Notes = request.Notes;

        await _unitOfWork.PlantSymptoms.UpdateAsync(plantSymptom);
        await _unitOfWork.SaveChangesAsync();

        return new PlantSymptomDto
        {
            Id = plantSymptom.Id,
            PlantId = plantSymptom.PlantId,
            SymptomId = plantSymptom.SymptomId,
            SymptomName = symptom.SymptomName,
            SeverityLevel = plantSymptom.SeverityLevel?.ToString(),
            Notes = plantSymptom.Notes,
            RecordedAt = plantSymptom.RecordedAt
        };
    }

    public async Task DeletePlantSymptomAsync(long userId, long plantId, long symptomRecordId)
    {
        await _unitOfWork.GetOwnedPlantAsync(userId, plantId);

        var plantSymptom = await _unitOfWork.PlantSymptoms.GetByIdAsync(symptomRecordId);
        if (plantSymptom == null)
            throw new InvalidOperationException("Plant symptom record not found");
        if (plantSymptom.PlantId != plantId)
            throw new InvalidOperationException("Plant symptom does not belong to this plant");

        await _unitOfWork.PlantSymptoms.DeleteAsync(symptomRecordId);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task<IEnumerable<PlantSymptomDto>> GetPlantSymptomsAsync(long userId, long plantId)
    {
        await _unitOfWork.GetReadablePlantAsync(userId, plantId);

        var symptoms = await _unitOfWork.PlantSymptoms.GetByPlantIdAsync(plantId);
        return symptoms.Select(s => new PlantSymptomDto
        {
            Id = s.Id,
            PlantId = s.PlantId,
            SymptomId = s.SymptomId,
            SymptomName = s.Symptom?.SymptomName ?? "",
            SeverityLevel = s.SeverityLevel?.ToString(),
            Notes = s.Notes,
            RecordedAt = s.RecordedAt
        });
    }

    public async Task<IEnumerable<SymptomDto>> GetAllSymptomsAsync()
    {
        var symptoms = await _unitOfWork.Symptoms.GetAllAsync();
        return symptoms.Select(s => new SymptomDto
        {
            Id = s.Id,
            SymptomName = s.SymptomName,
            Description = s.Description
        });
    }

    public async Task<SymptomDto?> GetSymptomByIdAsync(int id)
    {
        var symptom = await _unitOfWork.Symptoms.GetByIdAsync(id);
        return symptom == null ? null : new SymptomDto
        {
            Id = symptom.Id,
            SymptomName = symptom.SymptomName,
            Description = symptom.Description
        };
    }

    public async Task<SymptomDto> CreateSymptomAsync(CreateSymptomRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.SymptomName))
            throw new InvalidOperationException("SymptomName is required");

        var symptom = new Symptom
        {
            SymptomName = request.SymptomName.Trim(),
            Description = request.Description?.Trim()
        };

        var created = await _unitOfWork.Symptoms.AddAsync(symptom);
        await _unitOfWork.SaveChangesAsync();
        return new SymptomDto
        {
            Id = created.Id,
            SymptomName = created.SymptomName,
            Description = created.Description
        };
    }

    public async Task<SymptomDto> UpdateSymptomAsync(int id, UpdateSymptomRequest request)
    {
        var symptom = await _unitOfWork.Symptoms.GetByIdAsync(id);
        if (symptom == null)
            throw new InvalidOperationException("Symptom not found");

        if (!string.IsNullOrWhiteSpace(request.SymptomName))
            symptom.SymptomName = request.SymptomName.Trim();
        if (request.Description != null)
            symptom.Description = request.Description.Trim();

        await _unitOfWork.Symptoms.UpdateAsync(symptom);
        await _unitOfWork.SaveChangesAsync();
        return new SymptomDto
        {
            Id = symptom.Id,
            SymptomName = symptom.SymptomName,
            Description = symptom.Description
        };
    }

    public async Task DeleteSymptomAsync(int id)
    {
        var symptom = await _unitOfWork.Symptoms.GetByIdAsync(id);
        if (symptom == null)
            throw new InvalidOperationException("Symptom not found");

        if (await _unitOfWork.Symptoms.IsInUseAsync(id))
            throw new InvalidOperationException("Cannot delete symptom that is currently used by one or more plant records");

        await _unitOfWork.Symptoms.DeleteAsync(id);
        await _unitOfWork.SaveChangesAsync();
    }

    private static DateTime? ToUtc(DateTime? value) => value switch
    {
        null => null,
        { Kind: DateTimeKind.Unspecified } => DateTime.SpecifyKind(value.Value, DateTimeKind.Utc),
        _ => value.Value.ToUniversalTime()
    };

    private static CareLogDto MapCareLogToDto(CareLog log)
    {
        return new CareLogDto
        {
            Id = log.Id,
            PlantId = log.PlantId,
            ActionType = log.ActionType.ToString(),
            Notes = log.Notes,
            ActionDate = log.ActionDate,
            CreatedAt = log.CreatedAt
        };
    }
}
