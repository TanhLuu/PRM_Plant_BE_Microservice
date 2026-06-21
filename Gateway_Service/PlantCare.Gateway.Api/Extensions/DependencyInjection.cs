using Microsoft.Extensions.DependencyInjection;

namespace PlantCare.Gateway.Api.Extensions;

public static class DependencyInjection
{
    public static IServiceCollection AddGatewayServices(this IServiceCollection services)
    {
        // Gateway service registration
        return services;
    }
}
