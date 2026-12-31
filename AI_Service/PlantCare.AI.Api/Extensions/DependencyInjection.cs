using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PlantCare.AI.Application.Interfaces;
using PlantCare.AI.Application.Services;
using PlantCare.AI.Infrastructure;
using PlantCare.AI.Infrastructure.Data;

namespace PlantCare.AI.Api.Extensions;

public static class DependencyInjection
{
    public static IServiceCollection AddAIServices(this IServiceCollection services, Microsoft.Extensions.Configuration.IConfiguration configuration)
    {
        // Database
        services.AddDbContext<AIDbContext>(options =>
            options.UseNpgsql(
                configuration.GetConnectionString("DefaultConnection"),
                npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", AIDbContext.Schema)));

        // Unit of Work
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // HttpClient for Ollama
        services.AddHttpClient<IAIAssistantService, AIAssistantService>();
        
        return services;
    }
}
