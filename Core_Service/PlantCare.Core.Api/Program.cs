using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using PlantCare.Core.Api.Extensions;
using PlantCare.Core.Api.gRPC;
using PlantCare.Core.Api.Hubs;
using PlantCare.Core.Api.Services;
using PlantCare.Shared.Contracts.Protos.Core;
using System.Text;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

// JSON Options - use camelCase for API responses
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
        options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "PlantCare Core API", Version = "v1" });

    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Enter 'Bearer' [space] and then your token.",
        Name = "Authorization",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// gRPC Services
builder.Services.AddGrpc();

    // Configure Kestrel for both HTTP/1.1 (REST) and HTTP/2 (gRPC)
    // Use separate endpoints to avoid protocol negotiation issues
    builder.WebHost.ConfigureKestrel(options =>
    {
        // HTTP/1.1 only for REST endpoints (Swagger, etc.)
        options.ListenAnyIP(5005, listenOptions =>
        {
            listenOptions.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http1;
        });

        // HTTP/2 only for gRPC services
        options.ListenAnyIP(5007, listenOptions =>
        {
            listenOptions.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http2;
        });
    });

// JWT Authentication
var jwtKey = builder.Configuration["Jwt:Key"] ?? throw new InvalidOperationException("JWT Key not configured");
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "PlantCareIAM";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "PlantCareAPI";

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtIssuer,
        ValidAudience = jwtAudience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
    };

    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"];
            var path = context.HttpContext.Request.Path;
            if (!string.IsNullOrEmpty(accessToken) &&
                (path.StartsWithSegments("/hubs/chat") ||
                 path.StartsWithSegments("/hubs/notification")))
            {
                context.Token = accessToken;
            }
            return Task.CompletedTask;
        }
    };
});

// Core Services
builder.Services.AddCoreServices(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "PlantCare Core API V1");
        c.RoutePrefix = string.Empty;
    });
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// gRPC endpoint
app.MapGrpcService<CoreGrpcServiceImpl>();
app.MapGrpcService<PlantGrpcService>();

// SignalR Hub endpoints
app.MapHub<ChatHub>("/hubs/chat");
app.MapHub<NotificationHub>("/hubs/notification");

using (var scope = app.Services.CreateScope())
{
    await using (var db = scope.ServiceProvider.GetRequiredService<PlantCare.Core.Infrastructure.Data.CoreDbContext>())
    {
        var connString = db.Database.GetConnectionString()!;
        var connBuilder = new Npgsql.NpgsqlConnectionStringBuilder(connString);
        var dbName = connBuilder.Database;
        connBuilder.Database = "postgres";

        await using var masterConn = new Npgsql.NpgsqlConnection(connBuilder.ConnectionString);
        await masterConn.OpenAsync();
        await using var checkCmd = masterConn.CreateCommand();
        checkCmd.CommandText = $@"SELECT 1 FROM pg_database WHERE datname = '{dbName}'";
        var exists = await checkCmd.ExecuteScalarAsync();
        if (exists == null)
        {
            await using var createCmd = masterConn.CreateCommand();
            createCmd.CommandText = $@"CREATE DATABASE ""{dbName}""";
            try { await createCmd.ExecuteNonQueryAsync(); }
            catch (Npgsql.PostgresException ex) when (ex.SqlState == "42P04" || ex.SqlState == "23505") { }
        }
        await masterConn.CloseAsync();

        try { await db.Database.ExecuteSqlRawAsync(@"CREATE SCHEMA IF NOT EXISTS core;"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync(db.Database.GenerateCreateScript()); } catch { }
        try { await db.Database.ExecuteSqlRawAsync(@"ALTER TABLE core.""Notifications"" ADD COLUMN IF NOT EXISTS ""Link"" text;"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync(@"ALTER TABLE core.""Notifications"" ADD COLUMN IF NOT EXISTS ""RelatedEntityType"" text;"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync(@"ALTER TABLE core.""Notifications"" ADD COLUMN IF NOT EXISTS ""RelatedEntityId"" bigint;"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync(@"ALTER TABLE core.""Notifications"" ADD COLUMN IF NOT EXISTS ""NotificationType"" integer;"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync(@"ALTER TABLE core.""Notifications"" ADD COLUMN IF NOT EXISTS ""ReadAt"" timestamp with time zone;"); } catch { }
    }
}

app.Run();
// CI/CD Trigger
