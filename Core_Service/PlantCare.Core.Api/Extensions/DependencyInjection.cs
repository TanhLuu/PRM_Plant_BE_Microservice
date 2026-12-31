using Grpc.Net.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PlantCare.Core.Application.Interfaces;
using PlantCare.Core.Application.Services;
using PlantCare.Core.Api.Services;
using PlantCare.Core.Infrastructure;
using PlantCare.Core.Infrastructure.Data;
using PlantCare.Shared.Contracts.Protos.IAM;

namespace PlantCare.Core.Api.Extensions;

public static class DependencyInjection
{
    public static IServiceCollection AddCoreServices(
        this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddDbContext<CoreDbContext>(options =>
            options.UseNpgsql(
                configuration.GetConnectionString("DefaultConnection"),
                npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", CoreDbContext.Schema)));

        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddScoped<IPlantService, PlantService>();
        services.AddScoped<IPlantSpeciesService, PlantSpeciesService>();
        services.AddScoped<ICareService, CareService>();
        services.AddScoped<IConsultationService, ConsultationService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IExpertService, ExpertService>();
        services.AddScoped<IChatService, ChatService>();

        services.AddSignalR(options =>
        {
            options.EnableDetailedErrors = environment.IsDevelopment();
            options.MaximumReceiveMessageSize = 1024 * 1024 * 10; // The mobile app sends images inside messages.
        })
        .AddJsonProtocol(options =>
        {
            options.PayloadSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
        });

        // SignalR Broadcasters
        services.AddScoped<INotificationBroadcaster, NotificationBroadcaster>();

        // gRPC Client for IAM Service
        services.AddGrpcClient<IAMGrpcService.IAMGrpcServiceClient>(options =>
        {
            options.Address = new Uri(configuration["GrpcServices:IAM"] ?? "http://localhost:50011");
        });

        services.AddScoped<IIAMGrpcClient, IAMGrpcClient>();

        return services;
    }
}
