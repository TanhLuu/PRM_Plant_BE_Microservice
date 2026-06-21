using Microsoft.Extensions.Logging;
using PlantCare.AI.Application.Interfaces;
using PlantCare.Grpc;

namespace PlantCare.AI.Infrastructure.GrpcClients;

public class PlantGrpcClientImpl : IPlantGrpcClient
{
    private readonly PlantService.PlantServiceClient _client;
    private readonly ILogger<PlantGrpcClientImpl> _logger;

    public PlantGrpcClientImpl(PlantService.PlantServiceClient client, ILogger<PlantGrpcClientImpl> logger)
    {
        _client = client;
        _logger = logger;
    }

    public async Task<PlantData?> GetPlantAsync(long plantId, long userId)
    {
        try
        {
            var response = await _client.GetPlantAsync(new GetPlantRequest
            {
                PlantId = plantId,
                UserId = userId
            });

            if (!response.Success || response.Data == null)
            {
                _logger.LogWarning("Plant {PlantId} not found or access denied", plantId);
                return null;
            }

            return response.Data;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting plant {PlantId} via gRPC", plantId);
            return null;
        }
    }

    public async Task<List<SymptomData>> GetSymptomsAsync(long plantId, long userId)
    {
        try
        {
            var response = await _client.GetSymptomsAsync(new GetSymptomsRequest
            {
                PlantId = plantId,
                UserId = userId
            });

            return response.Success ? response.Data.ToList() : new List<SymptomData>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting symptoms for plant {PlantId} via gRPC", plantId);
            return new List<SymptomData>();
        }
    }
}
