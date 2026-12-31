using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PlantCare.IAM.Application.Services;
using PlantCare.IAM.Domain.Entities;
using PlantCare.IAM.Infrastructure.Data;
using Testcontainers.PostgreSql;
using Xunit;

namespace PlantCare.IAM.Tests.Integration;

/// <summary>Runs the real API against a throwaway PostgreSQL container. Only email is faked.</summary>
public class IamApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminEmail = "root@test.local";
    public const string Password = "Test-password-123!";

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:16-alpine").Build();

    public FakeEmailService Emails { get; } = new();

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
        builder.UseSetting("Jwt:Key", "integration-tests-only-0123456789abcdef");
        builder.UseSetting("SeedAdmin:Email", AdminEmail);
        builder.UseSetting("SeedAdmin:Password", Password);
        builder.UseSetting("DemoData:Password", Password);
        builder.ConfigureTestServices(services => services.AddSingleton<IEmailService>(Emails));
    }
}

public class FakeEmailService : IEmailService
{
    public Dictionary<string, string> CodeByEmail { get; } = new();

    public Task SendExpertCredentialsAsync(string email, string fullName, string password) => Task.CompletedTask;

    public Task SendVerificationCodeAsync(string email, string fullName, string code, VerificationCodeType type)
    {
        CodeByEmail[email] = code;
        return Task.CompletedTask;
    }
}

public class AuthFlowTests : IClassFixture<IamApiFactory>
{
    private const string Password = IamApiFactory.Password;
    private readonly IamApiFactory _api;
    private readonly HttpClient _client;

    public AuthFlowTests(IamApiFactory api)
    {
        _api = api;
        _client = api.CreateClient();
    }

    [Theory]
    [InlineData("admin@plantcare.com", "Admin123!")]
    [InlineData("expert@plantcare.com", "Expert123!")]
    [InlineData("user@plantcare.com", "User123!")]
    public async Task PasswordsFromEarlierVersions_DoNotWork(string email, string password)
    {
        (await LoginAsync(email, password)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task SeededAccounts_CanSignIn_AndDoNotBlockRegistration()
    {
        (await LoginAsync(IamApiFactory.AdminEmail, Password)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await LoginAsync("user@plantcare.com", Password)).StatusCode.Should().Be(HttpStatusCode.OK);

        await RegisterAsync();
    }

    [Fact]
    public async Task RefreshToken_WorksOnce_AndIsNotStored()
    {
        var email = await RegisterAsync();
        var token = await GetRefreshTokenAsync(await LoginAsync(email, Password));

        using (var scope = _api.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<IAMDbContext>();
            (await db.RefreshTokens.AnyAsync(t => t.Token == token)).Should().BeFalse();
        }

        var responses = await Task.WhenAll(Enumerable.Range(0, 5)
            .Select(_ => _client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = token })));

        responses.Count(r => r.StatusCode == HttpStatusCode.OK).Should().Be(1);
    }

    [Fact]
    public async Task ResetPassword_GivesTheSameAnswer_ForUnknownAndKnownEmails()
    {
        var known = await RegisterAsync();
        await _client.PostAsJsonAsync("/api/auth/forgot-password", new { email = known });

        var answers = new List<string>();
        foreach (var email in new[] { known, "nobody@test.local" })
        {
            var response = await ResetAsync(email, "000000", "Another-password-1!");
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            answers.Add(await response.Content.ReadAsStringAsync());
        }

        answers[0].Should().Be(answers[1]);
    }

    [Fact]
    public async Task ResetPassword_ChangesThePassword_AndEndsOtherSessions()
    {
        const string newPassword = "Another-password-1!";
        var email = await RegisterAsync();
        var oldToken = await GetRefreshTokenAsync(await LoginAsync(email, Password));
        await _client.PostAsJsonAsync("/api/auth/forgot-password", new { email });

        (await ResetAsync(email, _api.Emails.CodeByEmail[email], newPassword)).StatusCode.Should().Be(HttpStatusCode.OK);

        (await LoginAsync(email, Password)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await LoginAsync(email, newPassword)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await _client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = oldToken }))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ResetCode_StopsWorking_AfterFiveWrongGuesses()
    {
        var email = await RegisterAsync();
        await _client.PostAsJsonAsync("/api/auth/forgot-password", new { email });
        var code = _api.Emails.CodeByEmail[email];

        await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => ResetAsync(email, "000000", "Another-password-1!")));

        (await ResetAsync(email, code, "Another-password-1!")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UserList_IsForAdminsOnly()
    {
        (await GetUsersAsync(await RegisterAsync())).Should().Be(HttpStatusCode.Forbidden);
        (await GetUsersAsync(IamApiFactory.AdminEmail)).Should().Be(HttpStatusCode.OK);
        (await _client.GetAsync("/api/users/all")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private async Task<string> RegisterAsync()
    {
        var email = $"{Guid.NewGuid():N}@test.local";
        var response = await _client.PostAsJsonAsync("/api/auth/register",
            new { fullName = "Test User", email, password = Password });
        response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        return email;
    }

    private Task<HttpResponseMessage> LoginAsync(string email, string password) =>
        _client.PostAsJsonAsync("/api/auth/login", new { email, password });

    private Task<HttpResponseMessage> ResetAsync(string email, string code, string newPassword) =>
        _client.PostAsJsonAsync("/api/auth/reset-password", new { email, code, newPassword });

    private static async Task<string> GetRefreshTokenAsync(HttpResponseMessage login) =>
        (await ReadDataAsync(login)).GetProperty("refreshToken").GetString()!;

    private async Task<HttpStatusCode> GetUsersAsync(string email)
    {
        var token = (await ReadDataAsync(await LoginAsync(email, Password))).GetProperty("accessToken").GetString();
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/users/all");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return (await _client.SendAsync(request)).StatusCode;
    }

    private static async Task<JsonElement> ReadDataAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
}
