using System.Net;
using System.Text;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Http;

namespace PlantCare.Gateway.Infrastructure.Services;

public interface IGatewayService
{
    Task<GatewayResponse> ForwardRequestAsync(HttpContext context);
}

public class GatewayService : IGatewayService
{
    private readonly IHttpClientFactory _httpClientFactory;

    public GatewayService(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    public async Task<GatewayResponse> ForwardRequestAsync(HttpContext context)
    {
        var path = context.Request.Path.Value ?? "";
        var method = context.Request.Method;

        // Remove /api prefix for route matching
        var routePath = path.StartsWith("/api/") ? path.Substring(4) : path;
        
        Console.WriteLine($"[GATEWAY] {method} {path} -> route: {routePath}");

        var (serviceName, targetPath) = RouteToService(routePath);

        if (serviceName == null)
        {
            return new GatewayResponse
            {
                StatusCode = 404,
                Content = "{\"error\":\"No service found for path: " + path + "\"}",
                ContentType = "application/json"
            };
        }

        Console.WriteLine($"[GATEWAY] -> {serviceName} {targetPath}");

        try
        {
            var client = _httpClientFactory.CreateClient(serviceName);
            var targetUrl = $"http://localhost:{GetPort(serviceName)}{targetPath}{context.Request.QueryString}";

            var request = new HttpRequestMessage(new HttpMethod(method), targetUrl);

            if (context.Request.Headers.TryGetValue("Authorization", out var authHeader))
            {
                request.Headers.TryAddWithoutValidation("Authorization", authHeader.ToArray());

                // Extract user ID from JWT and forward as X-User-Id header
                var userId = ExtractUserIdFromToken(authHeader.ToString());
                if (userId.HasValue)
                {
                    request.Headers.TryAddWithoutValidation("X-User-Id", userId.Value.ToString());
                }
            }

            if (context.Request.Headers.TryGetValue("Content-Type", out var contentType))
            {
                request.Headers.TryAddWithoutValidation("Content-Type", contentType.ToArray());
            }

            if (method is "POST" or "PUT" or "PATCH")
            {
                context.Request.EnableBuffering();
                using var reader = new StreamReader(context.Request.Body, Encoding.UTF8, leaveOpen: true);
                var body = await reader.ReadToEndAsync();
                context.Request.Body.Position = 0;

                Console.WriteLine($"[GATEWAY] Request body length: {body.Length}, content: {body}");
                
                if (!string.IsNullOrEmpty(body))
                {
                    var contentTypeHeader = context.Request.Headers.ContentType.ToString();
                    request.Content = new StringContent(body, Encoding.UTF8, string.IsNullOrEmpty(contentTypeHeader) ? "application/json" : contentTypeHeader);
                }
            }

            var response = await client.SendAsync(request);
            var content = await response.Content.ReadAsStringAsync();
            var statusCode = (int)response.StatusCode;

            Console.WriteLine($"[GATEWAY] Response: {statusCode}");

            return new GatewayResponse
            {
                StatusCode = statusCode,
                Content = content,
                ContentType = response.Content.Headers.ContentType?.MediaType ?? "application/json",
                Headers = new Dictionary<string, string>
                {
                    { "Access-Control-Allow-Origin", "*" },
                    { "Access-Control-Allow-Methods", "GET, POST, PUT, DELETE, PATCH, OPTIONS" },
                    { "Access-Control-Allow-Headers", "*, Authorization, Content-Type, X-User-Id" },
                    { "Access-Control-Expose-Headers", "*, Authorization, X-User-Id" }
                }
            };
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[GATEWAY] Error: {ex.Message}");
            return new GatewayResponse
            {
                StatusCode = 502,
                Content = "{\"success\":false,\"message\":\"Service unavailable: " + ex.Message + "\"}",
                ContentType = "application/json"
            };
        }
    }

    private static (string? service, string path) RouteToService(string path)
    {
        var iamRoutes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "/auth/login", "/api/Auth/login" },
            { "/auth/register", "/api/Auth/register" },
            { "/auth/refresh", "/api/Auth/refresh" },
            { "/auth/logout", "/api/Auth/logout" },
            { "/users/me", "/api/Users/me" },
            { "/users/profile", "/api/Users/profile" },
            { "/users/change-password", "/api/Users/change-password" },
        };

        var aiRoutes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            // AI Assistant routes (ai-service)
            { "/ai-assistant/stats", "/api/ai-assistant/stats" },
            { "/ai-assistant/schedule", "/api/ai-assistant/schedule" },
            { "/ai-assistant/chat", "/api/ai-assistant/chat" },
            { "/ai-assistant/chat/clear", "/api/ai-assistant/chat/clear" },
            // AI Analysis routes (ai-service port 5006)
            { "/ai-analysis/plant/{id}/analyze", "/api/ai-analysis/plant/{id}/analyze" },
            { "/ai-analysis/plant/{id}/latest", "/api/ai-analysis/plant/{id}/latest" },
            { "/ai-analysis/plant/{id}/history", "/api/ai-analysis/plant/{id}/history" },
        };

        var coreRoutes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "/plants", "/api/Plants" },
            { "/plants/{id}", "/api/Plants/{id}" },
            { "/species", "/api/Species" },
            { "/species/{id}", "/api/Species/{id}" },
            { "/care/{plantId}/logs", "/api/Care/{plantId}/logs" },
            { "/care/{plantId}/log", "/api/Care/{plantId}/log" },
            { "/care/{plantId}/growth", "/api/Care/{plantId}/growth" },
            { "/care/{plantId}/symptoms", "/api/Care/{plantId}/symptoms" },
            { "/care/symptoms", "/api/Care/symptoms" },
            { "/symptoms", "/api/Symptoms" },
            { "/symptoms/{id}", "/api/Symptoms/{id}" },
            { "/consultations", "/api/Consultations" },
            { "/consultations/{id}", "/api/Consultations/{id}" },
            { "/consultations/{id}/rate", "/api/Consultations/{id}/rate" },
            { "/expert/requests", "/api/Expert/requests" },
            { "/expert/{id}/accept", "/api/Expert/{id}/accept" },
            { "/expert/{id}/complete", "/api/Expert/{id}/complete" },
            { "/experts", "/api/Experts" },
            { "/experts/{id}/profile", "/api/Experts/{id}/profile" },
            { "/experts/{id}/ratings", "/api/Experts/{id}/ratings" },
            { "/experts/profile", "/api/Experts/profile" },
            { "/chats/{consultationId}/messages", "/api/Chats/{consultationId}/messages" },
            { "/chats/{consultationId}/read", "/api/Chats/{consultationId}/read" },
            { "/notifications", "/api/Notifications" },
            { "/notifications/unread", "/api/Notifications/unread" },
            { "/notifications/unread/count", "/api/Notifications/unread/count" },
            { "/notifications/{id}/read", "/api/Notifications/{id}/read" },
            { "/notifications/read-all", "/api/Notifications/read-all" },
            { "/dashboard/user", "/api/Dashboard/user" },
            { "/admin/stats", "/api/Admin/stats" },
            { "/admin/consultations", "/api/Admin/consultations" },
            { "/admin/consultations/pending/count", "/api/Admin/consultations/pending/count" },
        };

        if (iamRoutes.TryGetValue(path, out var iamTarget)) return ("iam-service", iamTarget);
        if (aiRoutes.TryGetValue(path, out var aiTarget)) return ("ai-service", aiTarget);
        if (coreRoutes.TryGetValue(path, out var coreTarget)) return ("core-service", coreTarget);

        foreach (var route in iamRoutes) { if (MatchRoute(route.Key, route.Value, path, out var iamResult)) return ("iam-service", iamResult); }
        foreach (var route in coreRoutes) { if (MatchRoute(route.Key, route.Value, path, out var coreResult)) return ("core-service", coreResult); }
        foreach (var route in aiRoutes) { if (MatchRoute(route.Key, route.Value, path, out var aiResult)) return ("ai-service", aiResult); }

        return (null, path);
    }

    private static bool MatchRoute(string pattern, string targetPath, string path, out string resultPath)
    {
        resultPath = targetPath;
        var patternParts = pattern.Split('/');
        var pathParts = path.Split('/');

        if (patternParts.Length != pathParts.Length) return false;

        for (int i = 0; i < patternParts.Length; i++)
        {
            if (patternParts[i].StartsWith("{") && patternParts[i].EndsWith("}"))
            {
                resultPath = resultPath.Replace(patternParts[i], pathParts[i]);
                continue;
            }
            if (!string.Equals(patternParts[i], pathParts[i], StringComparison.OrdinalIgnoreCase)) return false;
        }
        return true;
    }

    private static int GetPort(string service) => service switch
    {
        "iam-service" => 5004,
        "ai-service" => 5006,
        "core-service" => 5005,
        _ => 5002
    };

    private static long? ExtractUserIdFromToken(string authHeader)
    {
        try
        {
            if (authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                var token = authHeader.Substring(7);
                var handler = new JwtSecurityTokenHandler();
                if (handler.ReadJwtToken(token) is JwtSecurityToken jwtToken)
                {
                    var subClaim = jwtToken.Claims.FirstOrDefault(c => 
                        c.Type == "sub" || 
                        c.Type == "NameIdentifier" ||
                        c.Type == System.Security.Claims.ClaimTypes.NameIdentifier);
                    if (subClaim != null && long.TryParse(subClaim.Value, out var userId))
                        return userId;
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[GATEWAY] Failed to extract user ID: {ex.Message}");
        }
        return null;
    }
}
