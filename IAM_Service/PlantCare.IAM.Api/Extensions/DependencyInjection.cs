using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Identity;
using PlantCare.IAM.Application.Interfaces;
using PlantCare.IAM.Application.Services;
using PlantCare.IAM.Domain.Entities;
using PlantCare.IAM.Infrastructure;
using PlantCare.IAM.Infrastructure.Data;

namespace PlantCare.IAM.Api.Extensions;

public static class DependencyInjection
{
    public static IServiceCollection AddIAMServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Database
        services.AddDbContext<IAMDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));

        // Unit of Work
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // Password Hasher
        services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

        // Services
        services.AddSingleton<IEmailService, EmailService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();

        return services;
    }
}
