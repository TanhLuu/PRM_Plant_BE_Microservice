using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using PlantCare.Core.Application.Interfaces;
using PlantCare.Core.Infrastructure.Data;
using Testcontainers.PostgreSql;
using Xunit;

namespace PlantCare.Core.Api.Tests.Integration;

/// <summary>Runs the real API against a throwaway PostgreSQL container. Only the IAM service is faked.</summary>
public class CoreApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const long Owner = 101;
    public const long Stranger = 102;
    public const long Expert = 201;
    public const long OtherExpert = 202;

    private const string JwtKey = "integration-tests-only-0123456789abcdef";

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:16-alpine").Build();

    public Task InitializeAsync() => _postgres.StartAsync();

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", _postgres.GetConnectionString());
        builder.UseSetting("Jwt:Key", JwtKey);
        builder.ConfigureTestServices(services => services.AddScoped<IIAMGrpcClient, FakeIam>());
    }

    public HttpClient CreateClientFor(long userId, string? role = null)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", CreateToken(userId, role ?? FakeIam.RoleOf(userId)));
        return client;
    }

    public async Task<HubConnection> ConnectToChatAsync(long userId)
    {
        var connection = new HubConnectionBuilder()
            .WithUrl(new Uri(Server.BaseAddress, "/hubs/chat"), options =>
            {
                options.HttpMessageHandlerFactory = _ => Server.CreateHandler();
                options.Transports = Microsoft.AspNetCore.Http.Connections.HttpTransportType.LongPolling;
                options.AccessTokenProvider =
                    () => Task.FromResult<string?>(CreateToken(userId, FakeIam.RoleOf(userId)));
            })
            .Build();
        await connection.StartAsync();
        return connection;
    }

    public async Task<T> QueryAsync<T>(Func<CoreDbContext, Task<T>> query)
    {
        using var scope = Services.CreateScope();
        return await query(scope.ServiceProvider.GetRequiredService<CoreDbContext>());
    }

    private static string CreateToken(long userId, string role) =>
        new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(
            "PlantCareIAM", "PlantCareAPI",
            new[] { new Claim(ClaimTypes.NameIdentifier, userId.ToString()), new Claim(ClaimTypes.Role, role) },
            expires: DateTime.UtcNow.AddMinutes(5),
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(JwtKey)), SecurityAlgorithms.HmacSha256)));

    private class FakeIam : IIAMGrpcClient
    {
        public static string RoleOf(long userId) => userId is Expert or OtherExpert ? "Expert" : "User";

        public Task<UserDto?> GetUserByIdAsync(long userId) => Task.FromResult<UserDto?>(new UserDto
        {
            Id = userId,
            FullName = $"User {userId}",
            IsActive = true,
            Role = RoleOf(userId)
        });

        public Task<UserDto?> GetUserByEmailAsync(string email) => Task.FromResult<UserDto?>(null);

        public Task<UserCountsDto> GetUserCountsAsync() => Task.FromResult(new UserCountsDto());

        public Task<IEnumerable<UserDto>> GetUsersByRoleAsync(string role) =>
            Task.FromResult(Enumerable.Empty<UserDto>());
    }
}
