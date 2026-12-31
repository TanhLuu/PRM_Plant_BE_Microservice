using Microsoft.EntityFrameworkCore;
using PlantCare.IAM.Application.Interfaces;
using PlantCare.IAM.Application.Services;
using PlantCare.IAM.Infrastructure;
using PlantCare.IAM.Infrastructure.Data;

namespace PlantCare.IAM.Api.Extensions;

public static class DependencyInjection
{
    public static IServiceCollection AddIAMServices(
        this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddDbContext<IAMDbContext>(options => options.UseNpgsql(
            configuration.GetConnectionString("DefaultConnection"),
            npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", IAMDbContext.Schema)));

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();

        // Without an SMTP server, development prints emails to the console. Elsewhere sending fails loudly.
        if (environment.IsDevelopment() && string.IsNullOrEmpty(configuration["Email:SmtpHost"]))
            services.AddSingleton<IEmailService, ConsoleEmailService>();
        else
            services.AddSingleton<IEmailService, EmailService>();

        return services;
    }
}
