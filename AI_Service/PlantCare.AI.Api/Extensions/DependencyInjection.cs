using Grpc.Net.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PlantCare.AI.Application.Interfaces;
using PlantCare.AI.Application.Services;
using PlantCare.AI.Infrastructure;
using PlantCare.AI.Infrastructure.Data;
using PlantCare.AI.Infrastructure.GrpcClients;
using PlantCare.Grpc;
using PlantCare.Shared.Contracts.Protos.Core;
using System.Net;
using System.Net.Http;

namespace PlantCare.AI.Api.Extensions;

public static class DependencyInjection
{
    static DependencyInjection()
    {
        AppContext.SetSwitch("System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport", true);
    }
    public static IServiceCollection AddAIServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Database
        services.AddDbContext<AIDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));

        // Unit of Work
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // HttpClient for Ollama
        services.AddHttpClient<IOpenAIService, OpenAIService>();

        // Services
        services.AddScoped<IAIAnalysisService, AIAnalysisService>();
        services.AddHttpClient<IAIAssistantService, AIAssistantService>();

        // gRPC Clients for Core Service - use port 5007 (HTTP/2 only)
        // Note: Http2UnencryptedSupport is set in static constructor above
        var coreGrpcUrl = configuration["GrpcServices:Core"] ?? "http://localhost:5007";
        var channel = GrpcChannel.ForAddress(coreGrpcUrl);

        // ICoreGrpcClient - uses CoreGrpcService
        services.AddScoped<ICoreGrpcClient>(sp =>
            new CoreGrpcClientImpl(channel, sp.GetRequiredService<ILogger<CoreGrpcClientImpl>>()));

        // IPlantGrpcClient - uses PlantService  
        services.AddScoped<IPlantGrpcClient>(sp =>
            new PlantGrpcClientImpl(new PlantService.PlantServiceClient(channel), sp.GetRequiredService<ILogger<PlantGrpcClientImpl>>()));
        
        return services;
    }
}
