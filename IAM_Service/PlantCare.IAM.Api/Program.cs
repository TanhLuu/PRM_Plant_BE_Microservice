using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.EntityFrameworkCore;
using PlantCare.IAM.Api.Extensions;
using PlantCare.IAM.Api.gRPC;
using PlantCare.IAM.Infrastructure.Data;
using PlantCare.Shared.Web;

DotEnv.Load();

var builder = WebApplication.CreateBuilder(args);

// REST and gRPC use separate ports: without TLS a port cannot negotiate between HTTP/1.1 and HTTP/2.
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenAnyIP(5004, listen => listen.Protocols = HttpProtocols.Http1);
    options.ListenAnyIP(50011, listen => listen.Protocols = HttpProtocols.Http2);
});

builder.Services.AddControllers();
builder.Services.AddGrpc();
builder.Services.AddPlantCareSwagger("PlantCare IAM API");
builder.Services.AddPlantCareJwt(builder.Configuration);
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();
builder.Services.AddIAMServices(builder.Configuration, builder.Environment);

var app = builder.Build();

app.UseExceptionHandler();
app.UsePlantCareSwagger();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");
app.MapGrpcService<IAMGrpcServiceImpl>();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<IAMDbContext>();
    await db.Database.MigrateAsync();
    await IAMDataSeeder.SeedAsync(db, app.Configuration);
}

app.Run();

public partial class Program;
