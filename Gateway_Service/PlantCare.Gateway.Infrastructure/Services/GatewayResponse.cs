namespace PlantCare.Gateway.Infrastructure.Services;

public class GatewayResponse
{
    public int StatusCode { get; set; }
    public string Content { get; set; } = string.Empty;
    public string ContentType { get; set; } = "application/json";
    public Dictionary<string, string>? Headers { get; set; }
}
