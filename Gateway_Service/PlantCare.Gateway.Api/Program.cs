using System.Security.Cryptography.X509Certificates;
using Ocelot.DependencyInjection;
using Ocelot.Middleware;

var builder = WebApplication.CreateBuilder(args);

// Load Ocelot configuration - use local config for development
var configFile = builder.Environment.IsDevelopment() ? "ocelot.local.json" : "ocelot.json";
builder.Configuration.AddJsonFile(configFile, optional: false, reloadOnChange: true);

// Http Client với SSL bypass
builder.Services.AddHttpClient("iam-service", client =>
{
    client.BaseAddress = new Uri("http://localhost:5004");
    client.DefaultRequestHeaders.Add("Accept", "application/json");
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
{
    ServerCertificateCustomValidationCallback = (_, _, _, _) => true
});

builder.Services.AddHttpClient("ai-service", client =>
{
    client.BaseAddress = new Uri("http://localhost:5006");
    client.DefaultRequestHeaders.Add("Accept", "application/json");
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
{
    ServerCertificateCustomValidationCallback = (_, _, _, _) => true
});

builder.Services.AddHttpClient("core-service", client =>
{
    client.BaseAddress = new Uri("http://localhost:5005");
    client.DefaultRequestHeaders.Add("Accept", "application/json");
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
{
    ServerCertificateCustomValidationCallback = (_, _, _, _) => true
});

// Ocelot
builder.Services.AddOcelot();

// Services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c => c.SwaggerDoc("v1", new() { Title = "PlantCare Gateway", Version = "v1" }));

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy => policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowAll");

app.Use(async (context, next) =>
{
    var path = context.Request.Path.Value;
    if (path != null && (path.Contains("/hubs/chat", StringComparison.OrdinalIgnoreCase) || 
                         path.Contains("/hubs/notification", StringComparison.OrdinalIgnoreCase)))
    {
        if (context.Request.Headers.TryGetValue("Authorization", out var authHeader))
        {
            var token = authHeader.ToString().Replace("Bearer ", "", StringComparison.OrdinalIgnoreCase).Trim();
            if (!string.IsNullOrEmpty(token))
            {
                var queryString = context.Request.QueryString.Value ?? "";
                if (!queryString.Contains("access_token=", StringComparison.OrdinalIgnoreCase))
                {
                    var prefix = string.IsNullOrEmpty(queryString) ? "?" : queryString + "&";
                    context.Request.QueryString = new QueryString($"{prefix}access_token={Uri.EscapeDataString(token)}");
                }
            }
        }
    }
    await next();
});

app.UseWebSockets();
app.UseOcelot().Wait();
app.MapControllers();

Console.WriteLine("Gateway running on http://localhost:52020");
app.Run();
