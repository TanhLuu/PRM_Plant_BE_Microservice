using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.EntityFrameworkCore;
using PlantCare.Core.Api.Extensions;
using PlantCare.Core.Api.gRPC;
using PlantCare.Core.Api.Hubs;
using PlantCare.Core.Api.Services;
using PlantCare.Core.Infrastructure.Data;
using PlantCare.Shared.Web;

DotEnv.Load();

var builder = WebApplication.CreateBuilder(args);

// REST and gRPC use separate ports: without TLS a port cannot negotiate between HTTP/1.1 and HTTP/2.
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenAnyIP(5005, listen => listen.Protocols = HttpProtocols.Http1);
    options.ListenAnyIP(5007, listen => listen.Protocols = HttpProtocols.Http2);
});

builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
});
builder.Services.AddGrpc();
builder.Services.AddPlantCareSwagger("PlantCare Core API");
builder.Services.AddPlantCareJwt(builder.Configuration, hubPath: "/hubs");
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();
builder.Services.AddCoreServices(builder.Configuration, builder.Environment);

var app = builder.Build();

app.UseExceptionHandler();
app.UsePlantCareSwagger();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");
app.MapGrpcService<CoreGrpcServiceImpl>();
app.MapGrpcService<PlantGrpcService>();
app.MapHub<ChatHub>("/hubs/chat");
app.MapHub<NotificationHub>("/hubs/notification");

await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<CoreDbContext>().Database.MigrateAsync();
}

app.Run();

public partial class Program;
