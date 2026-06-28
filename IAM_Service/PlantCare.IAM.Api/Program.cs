using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using PlantCare.IAM.Api.Extensions;
using PlantCare.IAM.Api.gRPC;
using PlantCare.Shared.Contracts.Protos.IAM;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Configure Kestrel for both HTTP/1.1 (REST) and HTTP/2 (gRPC)
builder.WebHost.ConfigureKestrel(options =>
{
    // HTTP/1.1 only for REST endpoints
    options.ListenAnyIP(5004, listenOptions =>
    {
        listenOptions.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http1;
    });

    // HTTP/2 only for gRPC services
    options.ListenAnyIP(50011, listenOptions =>
    {
        listenOptions.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http2;
    });
});

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "PlantCare IAM API", Version = "v1" });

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
});

// IAM Services
builder.Services.AddIAMServices(builder.Configuration);

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "PlantCare IAM API V1");
        c.RoutePrefix = string.Empty;
    });
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// gRPC endpoint
app.MapGrpcService<IAMGrpcServiceImpl>();

// Database setup: create database, schema, and tables
using (var scope = app.Services.CreateScope())
{
    await using (var db = scope.ServiceProvider.GetRequiredService<PlantCare.IAM.Infrastructure.Data.IAMDbContext>())
    {
        // Create database if not exists (connect to postgres db first)
        var connString = db.Database.GetConnectionString()!;
        var connBuilder = new Npgsql.NpgsqlConnectionStringBuilder(connString);
        var dbName = connBuilder.Database;
        connBuilder.Database = "postgres";

        await using var masterConn = new Npgsql.NpgsqlConnection(connBuilder.ConnectionString);
        await masterConn.OpenAsync();
        await using var cmd = masterConn.CreateCommand();
        cmd.CommandText = $@"SELECT 1 FROM pg_database WHERE datname = '{dbName}'";
        var exists = await cmd.ExecuteScalarAsync();
        if (exists == null)
        {
            try
            {
                await using var createCmd = masterConn.CreateCommand();
                createCmd.CommandText = $@"CREATE DATABASE ""{dbName}""";
                await createCmd.ExecuteNonQueryAsync();
            }
            catch (Npgsql.PostgresException ex) when (ex.SqlState == "42P04") { }
        }
        await masterConn.CloseAsync();

        try { await db.Database.ExecuteSqlRawAsync(@"CREATE SCHEMA IF NOT EXISTS iam;"); } catch { }
        try { await db.Database.MigrateAsync(); }
        catch (Exception ex) { Console.WriteLine($"[DB MIGRATION ERROR] {ex.Message}"); }
    }
}

app.Run();
