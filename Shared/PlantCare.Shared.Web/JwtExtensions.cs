using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace PlantCare.Shared.Web;

public static class JwtExtensions
{
    private const int MinimumKeyBytes = 32;

    /// <summary>
    /// Validates the access tokens issued by the IAM service. Requests under <paramref name="hubPath"/> may
    /// carry the token in the query string, because browsers cannot set headers on a WebSocket.
    /// </summary>
    public static IServiceCollection AddPlantCareJwt(
        this IServiceCollection services, IConfiguration configuration, string? hubPath = null)
    {
        var key = Encoding.UTF8.GetBytes(configuration["Jwt:Key"] ?? string.Empty);
        if (key.Length < MinimumKeyBytes)
            throw new InvalidOperationException($"Jwt:Key must be configured with at least {MinimumKeyBytes} bytes.");

        services.AddAuthorization();
        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = configuration["Jwt:Issuer"] ?? "PlantCareIAM",
                    ValidAudience = configuration["Jwt:Audience"] ?? "PlantCareAPI",
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ClockSkew = TimeSpan.FromSeconds(30)
                };
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var token = context.Request.Query["access_token"];
                        if (hubPath is not null && !string.IsNullOrEmpty(token) &&
                            context.HttpContext.Request.Path.StartsWithSegments(hubPath))
                            context.Token = token;

                        return Task.CompletedTask;
                    }
                };
            });

        return services;
    }
}
