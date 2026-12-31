using System.Threading.RateLimiting;
using Ocelot.DependencyInjection;
using Ocelot.Middleware;

var builder = WebApplication.CreateBuilder(args);

// ocelot.json uses the Docker service names, ocelot.local.json uses localhost.
var ocelotFile = builder.Environment.IsDevelopment() ? "ocelot.local.json" : "ocelot.json";
builder.Configuration.AddJsonFile(ocelotFile, optional: false, reloadOnChange: true);
builder.Configuration.AddEnvironmentVariables();

builder.Services.AddOcelot();
builder.Services.AddControllers();

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod().AllowCredentials()));

// The gateway is the only public entry point, so it is where the client's address is known.
var authPerMinute = builder.Configuration.GetValue("RateLimiting:AuthPerMinute", 10);
var aiPerMinute = builder.Configuration.GetValue("RateLimiting:AiPerMinute", 20);
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
    {
        var path = context.Request.Path;
        var address = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        // Refreshing and logging out need a valid refresh token and happen in normal use.
        if (HttpMethods.IsPost(context.Request.Method) && path.StartsWithSegments("/api/auth", out var action) &&
            !action.StartsWithSegments("/refresh") && !action.StartsWithSegments("/logout"))
            return PerMinute($"auth:{address}", authPerMinute);

        if (HttpMethods.IsPost(context.Request.Method) && path.StartsWithSegments("/api/ai-assistant"))
            return PerMinute($"ai:{address}", aiPerMinute);

        return RateLimitPartition.GetNoLimiter(string.Empty);
    });
});

var app = builder.Build();

app.UseCors();
app.UseRateLimiter();
app.UseRouting();
app.UseWebSockets();

app.MapControllers();

// Everything the gateway does not answer itself is forwarded to a service.
app.MapWhen(
    context => context.GetEndpoint() is null,
    forwarded => forwarded.UseOcelot().GetAwaiter().GetResult());

app.Run();

static RateLimitPartition<string> PerMinute(string key, int permits) =>
    RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
    {
        PermitLimit = permits,
        Window = TimeSpan.FromMinutes(1)
    });

public partial class Program;
