using Microsoft.AspNetCore.Mvc;

namespace PlantCare.Gateway.Api.Controllers;

[ApiController]
[Route("api")]
public class GatewayController : ControllerBase
{
    [HttpGet("health")]
    public IActionResult Health() => Ok(new { status = "healthy", timestamp = DateTime.UtcNow });
}
