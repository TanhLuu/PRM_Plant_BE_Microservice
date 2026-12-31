using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using PlantCare.AI.Api.Extensions;
using PlantCare.AI.Infrastructure.Data;
using PlantCare.Shared.Web;

DotEnv.Load();

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
});
builder.Services.AddPlantCareSwagger("PlantCare AI API");
builder.Services.AddPlantCareJwt(builder.Configuration);
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();
builder.Services.AddAIServices(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler();
app.UsePlantCareSwagger();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<AIDbContext>().Database.MigrateAsync();
}

app.Run();

public partial class Program;
