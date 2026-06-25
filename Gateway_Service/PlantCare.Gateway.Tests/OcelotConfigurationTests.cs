using System.Text.Json;
using Xunit;

namespace PlantCare.Gateway.Tests;

public class OcelotConfigurationTests
{
    private readonly string _ocelotConfigPath;

    public OcelotConfigurationTests()
    {
        _ocelotConfigPath = Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..", 
            "PlantCare.Gateway.Api", "ocelot.json"
        );
    }

    [Fact]
    public void OcelotConfig_Exists()
    {
        Assert.True(File.Exists(_ocelotConfigPath), $"Ocelot config not found at: {_ocelotConfigPath}");
    }

    [Fact]
    public void OcelotConfig_ValidJson()
    {
        var json = File.ReadAllText(_ocelotConfigPath);
        var exception = Record.Exception(() => JsonDocument.Parse(json));
        Assert.Null(exception);
    }

    [Fact]
    public void OcelotConfig_HasGlobalConfiguration()
    {
        var json = File.ReadAllText(_ocelotConfigPath);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        
        Assert.True(root.TryGetProperty("GlobalConfiguration", out var globalConfig));
        Assert.True(globalConfig.TryGetProperty("BaseUrl", out var baseUrl));
        Assert.False(string.IsNullOrEmpty(baseUrl.GetString()));
    }

    [Fact]
    public void OcelotConfig_HasRoutes()
    {
        var json = File.ReadAllText(_ocelotConfigPath);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        
        Assert.True(root.TryGetProperty("Routes", out var routes));
        Assert.True(routes.GetArrayLength() > 0);
    }

    [Fact]
    public void OcelotConfig_HasAuthRoute()
    {
        var json = File.ReadAllText(_ocelotConfigPath);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        
        var routes = root.GetProperty("Routes");
        var authRoute = routes.EnumerateArray()
            .FirstOrDefault(r => r.GetProperty("UpstreamPathTemplate").GetString()!.Contains("/api/auth"));
        
        Assert.True(authRoute.ValueKind != JsonValueKind.Undefined);
        Assert.Equal("/api/auth/{everything}", authRoute.GetProperty("UpstreamPathTemplate").GetString());
    }

    [Fact]
    public void OcelotConfig_AuthRoute_PointsToIAMService()
    {
        var json = File.ReadAllText(_ocelotConfigPath);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        
        var routes = root.GetProperty("Routes");
        var authRoute = routes.EnumerateArray()
            .FirstOrDefault(r => r.GetProperty("UpstreamPathTemplate").GetString()!.Contains("/api/auth"));
        
        var hostAndPorts = authRoute.GetProperty("DownstreamHostAndPorts");
        var host = hostAndPorts.EnumerateArray().First();
        
        Assert.Equal("host.docker.internal", host.GetProperty("Host").GetString());
        Assert.Equal(5004, host.GetProperty("Port").GetInt32());
    }

    [Fact]
    public void OcelotConfig_UsersRoute_PointsToIAMService()
    {
        var json = File.ReadAllText(_ocelotConfigPath);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        
        var routes = root.GetProperty("Routes");
        var usersRoute = routes.EnumerateArray()
            .FirstOrDefault(r => r.GetProperty("UpstreamPathTemplate").GetString()!.Contains("/api/Users"));
        
        var hostAndPorts = usersRoute.GetProperty("DownstreamHostAndPorts");
        var host = hostAndPorts.EnumerateArray().First();
        
        Assert.Equal("host.docker.internal", host.GetProperty("Host").GetString());
        Assert.Equal(5004, host.GetProperty("Port").GetInt32());
    }

    [Fact]
    public void OcelotConfig_AdminRoute_PointsToCoreService()
    {
        var json = File.ReadAllText(_ocelotConfigPath);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        
        var routes = root.GetProperty("Routes");
        var adminRoute = routes.EnumerateArray()
            .FirstOrDefault(r => r.GetProperty("UpstreamPathTemplate").GetString()!.Contains("/api/admin"));
        
        var hostAndPorts = adminRoute.GetProperty("DownstreamHostAndPorts");
        var host = hostAndPorts.EnumerateArray().First();
        
        Assert.Equal("host.docker.internal", host.GetProperty("Host").GetString());
        Assert.Equal(5005, host.GetProperty("Port").GetInt32());
    }

    [Fact]
    public void OcelotConfig_DefaultRoute_PointsToCoreService()
    {
        var json = File.ReadAllText(_ocelotConfigPath);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        
        var routes = root.GetProperty("Routes");
        var defaultRoute = routes.EnumerateArray()
            .FirstOrDefault(r => r.GetProperty("UpstreamPathTemplate").GetString() == "/api/{everything}");
        
        var hostAndPorts = defaultRoute.GetProperty("DownstreamHostAndPorts");
        var host = hostAndPorts.EnumerateArray().First();
        
        Assert.Equal("host.docker.internal", host.GetProperty("Host").GetString());
        Assert.Equal(5005, host.GetProperty("Port").GetInt32());
    }

    [Fact]
    public void OcelotConfig_Routes_HaveCorrectHttpMethods()
    {
        var json = File.ReadAllText(_ocelotConfigPath);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        
        var routes = root.GetProperty("Routes");
        foreach (var route in routes.EnumerateArray())
        {
            Assert.True(route.TryGetProperty("UpstreamHttpMethod", out var methods));
            Assert.True(methods.GetArrayLength() > 0);
        }
    }

    [Fact]
    public void OcelotConfig_Routes_UseHttpScheme()
    {
        var json = File.ReadAllText(_ocelotConfigPath);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        
        var routes = root.GetProperty("Routes");
        foreach (var route in routes.EnumerateArray())
        {
            var downstreamPath = route.GetProperty("DownstreamPathTemplate").GetString();
            var scheme = route.GetProperty("DownstreamScheme").GetString();
            
            // SignalR hubs use WebSocket (ws://) for actual connections, HTTP for negotiate
            if (downstreamPath != null && (downstreamPath == "/hubs/chat" || downstreamPath == "/hubs/notification"))
            {
                Assert.Equal("ws", scheme);
            }
            else
            {
                Assert.Equal("http", scheme);
            }
        }
    }
}
