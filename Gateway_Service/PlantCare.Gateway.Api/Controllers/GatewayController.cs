using Microsoft.AspNetCore.Mvc;

namespace PlantCare.Gateway.Api.Controllers;

[ApiController]
[Route("api")]
public class GatewayController : ControllerBase
{
    private readonly ILogger<GatewayController> _logger;

    public GatewayController(ILogger<GatewayController> logger)
    {
        _logger = logger;
    }

    [HttpGet("health")]
    public IActionResult Health() => Ok(new { status = "healthy", timestamp = DateTime.UtcNow });

    [HttpGet("test")]
    public IActionResult Test() => Ok(new { message = "Gateway is working", path = Request.Path.Value });

    [HttpGet("routes")]
    public IActionResult Routes() => Ok(new
    {
        auth = new[] { "POST /api/auth/login", "POST /api/auth/register", "POST /api/auth/refresh", "POST /api/auth/logout" },
        users = new[] { "GET /api/users/me", "PUT /api/users/profile", "POST /api/users/change-password", "GET /api/users/all (Admin)" },
        plants = new[] { "GET/POST /api/plants", "GET/PUT/DELETE /api/plants/{id}" },
        species = new[] { "GET /api/species", "GET /api/species/{id}" },
        care = new[] { "GET/POST /api/care/{plantId}/log", "GET /api/care/{plantId}/logs", "GET/POST /api/care/{plantId}/growth", "GET /api/care/{plantId}/symptoms", "GET /api/care/symptoms (user view)" },
        symptoms = new[] { "GET /api/symptoms (admin)", "POST /api/symptoms (admin)", "PUT/DELETE /api/symptoms/{id} (admin)" },
        consultations = new[] { "GET/POST /api/consultations", "GET /api/consultations/{id}" },
        expert = new[] { "GET /api/expert/requests", "PUT /api/expert/{id}/accept", "PUT /api/expert/{id}/complete" },
        ai = new[] { "POST /api/ai-analysis/plant/{id}/analyze", "GET /api/ai-analysis/plant/{id}/latest", "GET /api/ai-analysis/plant/{id}/history", "GET /api/ai-assistant/stats", "GET /api/ai-assistant/schedule", "POST /api/ai-assistant/chat" },
        notifications = new[] { "GET /api/notifications", "GET /api/notifications/unread", "GET /api/notifications/unread/count", "PUT /api/notifications/{id}/read", "PUT /api/notifications/read-all" },
        dashboard = new[] { "GET /api/dashboard/user" },
        admin = new[] { "GET /api/admin/stats", "GET /api/admin/consultations", "GET /api/admin/consultations/pending/count" }
    });
}
