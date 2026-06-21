using System.Text.Json;
using Xunit;

namespace PlantCare.Gateway.Tests;

public class RouteMappingTests
{
    private readonly string _ocelotConfigPath;

    public RouteMappingTests()
    {
        _ocelotConfigPath = Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..",
            "PlantCare.Gateway.Api", "ocelot.json"
        );
    }

    [Theory]
    [InlineData("/api/auth/login", "host.docker.internal", 5004)]
    [InlineData("/api/auth/register", "host.docker.internal", 5004)]
    [InlineData("/api/auth/refresh", "host.docker.internal", 5004)]
    [InlineData("/api/Users/profile", "host.docker.internal", 5004)]
    [InlineData("/api/plants", "host.docker.internal", 5005)]
    [InlineData("/api/species", "host.docker.internal", 5005)]
    [InlineData("/api/consultations", "host.docker.internal", 5005)]
    public void Route_ShouldMapToCorrectService(string upstreamPath, string expectedHost, int expectedPort)
    {
        var json = File.ReadAllText(_ocelotConfigPath);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var routes = root.GetProperty("Routes");

        var matchingRoute = routes.EnumerateArray()
            .FirstOrDefault(r => 
            {
                var template = r.GetProperty("UpstreamPathTemplate").GetString() ?? "";
                if (template.Contains("{everything}"))
                {
                    var basePath = template.Replace("/{everything}", "");
                    return upstreamPath.StartsWith(basePath);
                }
                return template == upstreamPath;
            });

        Assert.True(matchingRoute.ValueKind != JsonValueKind.Undefined, 
            $"No route found for {upstreamPath}");

        var hostAndPorts = matchingRoute.GetProperty("DownstreamHostAndPorts");
        var host = hostAndPorts.EnumerateArray().First();

        Assert.Equal(expectedHost, host.GetProperty("Host").GetString());
        Assert.Equal(expectedPort, host.GetProperty("Port").GetInt32());
    }

    [Fact]
    public void Route_AuthRoutes_HaveHigherPriorityThanDefault()
    {
        var json = File.ReadAllText(_ocelotConfigPath);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var routes = root.GetProperty("Routes");

        var authRoutes = routes.EnumerateArray()
            .Where(r => r.GetProperty("UpstreamPathTemplate").GetString()!.Contains("/api/auth"));

        foreach (var route in authRoutes)
        {
            var priority = route.GetProperty("Priority").GetInt32();
            Assert.True(priority > 0, "Auth routes should have priority > 0");
        }
    }

    [Fact]
    public void Route_UsersRoutes_HaveHigherPriorityThanDefault()
    {
        var json = File.ReadAllText(_ocelotConfigPath);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var routes = root.GetProperty("Routes");

        var usersRoutes = routes.EnumerateArray()
            .Where(r => r.GetProperty("UpstreamPathTemplate").GetString()!.Contains("/api/Users"));

        foreach (var route in usersRoutes)
        {
            var priority = route.GetProperty("Priority").GetInt32();
            Assert.True(priority > 0, "Users routes should have priority > 0");
        }
    }

    [Fact]
    public void Route_DefaultRoute_HasLowestPriority()
    {
        var json = File.ReadAllText(_ocelotConfigPath);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var routes = root.GetProperty("Routes");

        var defaultRoute = routes.EnumerateArray()
            .FirstOrDefault(r => r.GetProperty("UpstreamPathTemplate").GetString() == "/api/{everything}");

        Assert.True(defaultRoute.ValueKind != JsonValueKind.Undefined);
        
        var priority = defaultRoute.GetProperty("Priority").GetInt32();
        Assert.Equal(0, priority);
    }

    [Fact]
    public void Route_AllRoutes_SupportRequiredHttpMethods()
    {
        var json = File.ReadAllText(_ocelotConfigPath);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var routes = root.GetProperty("Routes");

        foreach (var route in routes.EnumerateArray())
        {
            var methods = route.GetProperty("UpstreamHttpMethod");
            Assert.True(methods.GetArrayLength() > 0, "Each route must have at least one HTTP method");
        }
    }

    [Fact]
    public void Route_DownstreamPathTemplate_MatchesUpstream()
    {
        var json = File.ReadAllText(_ocelotConfigPath);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var routes = root.GetProperty("Routes");

        foreach (var route in routes.EnumerateArray())
        {
            var upstream = route.GetProperty("UpstreamPathTemplate").GetString();
            var downstream = route.GetProperty("DownstreamPathTemplate").GetString();
            
            Assert.Equal(upstream, downstream);
        }
    }
}
