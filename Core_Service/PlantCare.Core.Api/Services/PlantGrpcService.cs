using Grpc.Core;
using PlantCare.Core.Application.Interfaces;
using PlantCare.Grpc;

namespace PlantCare.Core.Api.Services;

public class PlantGrpcService : PlantService.PlantServiceBase
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<PlantGrpcService> _logger;

    public PlantGrpcService(IUnitOfWork unitOfWork, ILogger<PlantGrpcService> logger)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public override async Task<GetPlantResponse> GetPlant(GetPlantRequest request, ServerCallContext context)
    {
        try
        {
            var plant = await _unitOfWork.Plants.GetByIdWithDetailsAsync(request.PlantId);
            
            if (plant == null || plant.UserId != request.UserId)
            {
                return new GetPlantResponse
                {
                    Success = false,
                    Message = "Plant not found or access denied"
                };
            }

            return new GetPlantResponse
            {
                Success = true,
                Message = "Success",
                Data = new PlantData
                {
                    Id = plant.Id,
                    UserId = plant.UserId,
                    SpeciesId = plant.SpeciesId ?? 0,
                    SpeciesName = plant.Species?.SpeciesName ?? "",
                    PlantName = plant.PlantName,
                    Location = plant.Location ?? "",
                    AcquiredDate = plant.AcquiredDate?.ToString("O") ?? "",
                    CurrentHealthScore = plant.CurrentHealthScore ?? 0,
                    LastWateredAt = plant.LastWateredAt?.ToString("O") ?? "",
                    LastFertilizedAt = plant.LastFertilizedAt?.ToString("O") ?? "",
                    NextWateringAt = plant.NextWateringAt?.ToString("O") ?? "",
                    ImageUrl = plant.ImageUrl ?? "",
                    Notes = plant.Notes ?? ""
                }
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting plant {PlantId}", request.PlantId);
            return new GetPlantResponse
            {
                Success = false,
                Message = ex.Message
            };
        }
    }

    public override async Task<GetSymptomsResponse> GetSymptoms(GetSymptomsRequest request, ServerCallContext context)
    {
        try
        {
            var plant = await _unitOfWork.Plants.GetByIdAsync(request.PlantId);
            if (plant == null || plant.UserId != request.UserId)
            {
                return new GetSymptomsResponse
                {
                    Success = false,
                    Message = "Plant not found or access denied"
                };
            }

            var symptoms = await _unitOfWork.PlantSymptoms.GetByPlantIdAsync(request.PlantId);
            
            var response = new GetSymptomsResponse
            {
                Success = true,
                Message = "Success"
            };

            response.Data.AddRange(symptoms.Select(s => new SymptomData
            {
                Id = s.Id,
                PlantId = s.PlantId,
                SymptomId = (int)s.SymptomId,
                SymptomName = s.Symptom?.SymptomName ?? "",
                SeverityLevel = s.SeverityLevel?.ToString() ?? "",
                Notes = s.Notes ?? "",
                RecordedAt = s.RecordedAt.ToString("O")
            }));

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting symptoms for plant {PlantId}", request.PlantId);
            return new GetSymptomsResponse
            {
                Success = false,
                Message = ex.Message
            };
        }
    }
}
