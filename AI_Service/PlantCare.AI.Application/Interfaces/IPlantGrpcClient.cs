using PlantCare.Grpc;

namespace PlantCare.AI.Application.Interfaces;

public interface IPlantGrpcClient
{
    Task<PlantData?> GetPlantAsync(long plantId, long userId);
    Task<List<SymptomData>> GetSymptomsAsync(long plantId, long userId);
}
