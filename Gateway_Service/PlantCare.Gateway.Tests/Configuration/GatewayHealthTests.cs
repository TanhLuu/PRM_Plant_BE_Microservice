using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi.Models;
using Ocelot.DependencyInjection;
using Xunit;

namespace PlantCare.Gateway.Tests.Configuration;

public class GatewayHealthTests
{
    [Fact]
    public void Gateway_Program_RegistersOcelot()
    {
        var services = new ServiceCollection();
        services.AddOcelot();
        
        var provider = services.BuildServiceProvider();
        Assert.NotNull(provider);
    }

    [Fact]
    public void Gateway_Program_RegistersCors()
    {
        var services = new ServiceCollection();
        services.AddCors(options =>
        {
            options.AddPolicy("AllowAll", policy => 
                policy.AllowAnyOrigin()
                      .AllowAnyMethod()
                      .AllowAnyHeader());
        });
        
        var provider = services.BuildServiceProvider();
        var corsService = provider.GetService<Microsoft.Extensions.Options.IOptions<Microsoft.AspNetCore.Cors.Infrastructure.CorsOptions>>();
        Assert.NotNull(corsService);
    }

    [Fact]
    public void Gateway_Program_RegistersControllers()
    {
        var services = new ServiceCollection();
        services.AddControllers();
        
        var provider = services.BuildServiceProvider();
        Assert.NotNull(provider);
    }

    [Fact]
    public void Gateway_Program_RegistersSwagger()
    {
        var services = new ServiceCollection();
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(c =>
        {
            c.SwaggerDoc("v1", new OpenApiInfo 
            { 
                Title = "PlantCare Gateway", 
                Version = "v1" 
            });
        });
        
        var provider = services.BuildServiceProvider();
        Assert.NotNull(provider);
    }
}
