using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.EntityFrameworkCore;
using PlantCare.Core.Domain.Entities;
using PlantCare.Shared.Domain.Enums;
using Xunit;
using static PlantCare.Core.Api.Tests.Integration.CoreApiFactory;

namespace PlantCare.Core.Api.Tests.Integration;

public class AccessControlTests : IClassFixture<CoreApiFactory>
{
    private readonly CoreApiFactory _api;

    public AccessControlTests(CoreApiFactory api)
    {
        _api = api;
    }

    [Fact]
    public async Task Strangers_CannotReadOrChange_APlant()
    {
        var plantId = await CreatePlantAsync();
        var symptomId = await _api.QueryAsync(async db =>
        {
            var record = new PlantSymptom { PlantId = plantId, SymptomId = 1 };
            db.Add(record);
            await db.SaveChangesAsync();
            return record.Id;
        });
        var stranger = _api.CreateClientFor(Stranger);

        var responses = new[]
        {
            await stranger.GetAsync($"/api/plants/{plantId}"),
            await stranger.PutAsJsonAsync($"/api/plants/{plantId}", new { plantName = "Mine now" }),
            await stranger.DeleteAsync($"/api/plants/{plantId}"),
            await stranger.GetAsync($"/api/care/{plantId}/logs"),
            await stranger.PostAsJsonAsync($"/api/care/{plantId}/log", new { actionType = "Watering" }),
            await stranger.GetAsync($"/api/care/{plantId}/symptoms"),
            await stranger.PostAsJsonAsync($"/api/care/{plantId}/symptoms", new { symptomId = 1 }),
            await stranger.PutAsJsonAsync($"/api/care/{plantId}/symptoms/{symptomId}", new { symptomId = 2 }),
            await stranger.DeleteAsync($"/api/care/{plantId}/symptoms/{symptomId}")
        };

        responses.Should().OnlyContain(r => r.StatusCode == HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Owner_CanUseTheirPlant_UntilTheyDeleteIt()
    {
        var plantId = await CreatePlantAsync();
        var owner = _api.CreateClientFor(Owner);

        (await owner.PostAsJsonAsync($"/api/care/{plantId}/log",
            new { actionType = "Watering", actionDate = "2026-07-01T08:00:00" })).StatusCode.Should().Be(HttpStatusCode.OK);
        var plant = await ReadDataAsync(await owner.PutAsJsonAsync(
            $"/api/plants/{plantId}", new { plantName = "Renamed", speciesId = 2 }));
        plant.GetProperty("plantName").GetString().Should().Be("Renamed");
        plant.GetProperty("speciesId").GetInt64().Should().Be(2);
        plant.GetProperty("nextWateringAt").GetDateTime().Should().Be(new DateTime(2026, 7, 8, 8, 0, 0, DateTimeKind.Utc));

        (await owner.DeleteAsync($"/api/plants/{plantId}")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await owner.GetAsync($"/api/plants/{plantId}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task AssignedExpert_CanReadThePlant_ButNotChangeIt()
    {
        var plantId = await CreatePlantAsync();
        await RequestConsultationAsync(plantId, Expert);
        var expert = _api.CreateClientFor(Expert);

        (await expert.GetAsync($"/api/care/{plantId}/logs")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await expert.PostAsJsonAsync($"/api/care/{plantId}/log", new { actionType = "Watering" }))
            .StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await _api.CreateClientFor(OtherExpert).GetAsync($"/api/care/{plantId}/logs"))
            .StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Consultation_IsVisibleOnlyToItsParticipantsAndAdmins()
    {
        var id = await RequestConsultationAsync(await CreatePlantAsync(), Expert);

        (await GetConsultationAsync(_api.CreateClientFor(Owner), id)).Should().Be(HttpStatusCode.OK);
        (await GetConsultationAsync(_api.CreateClientFor(Expert), id)).Should().Be(HttpStatusCode.OK);
        (await GetConsultationAsync(_api.CreateClientFor(1, "Admin"), id)).Should().Be(HttpStatusCode.OK);
        (await GetConsultationAsync(_api.CreateClientFor(Stranger), id)).Should().Be(HttpStatusCode.NotFound);
        (await GetConsultationAsync(_api.CreateClientFor(OtherExpert), id)).Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task OnlyTheChosenExpert_CanAccept_AndOnlyOnce()
    {
        var id = await RequestConsultationAsync(await CreatePlantAsync(), Expert);

        (await _api.CreateClientFor(OtherExpert).PutAsync($"/api/expert/{id}/accept", null))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await _api.CreateClientFor(Owner).PutAsync($"/api/expert/{id}/accept", null))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await _api.CreateClientFor(Expert).PutAsync($"/api/expert/{id}/accept", null))
            .StatusCode.Should().Be(HttpStatusCode.OK);
        (await _api.CreateClientFor(Expert).PutAsync($"/api/expert/{id}/accept", null))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task DirectChat_CanOnlyBeOpenedWithAnExpert()
    {
        var owner = _api.CreateClientFor(Owner);

        (await owner.GetAsync($"/api/consultations/active-or-create/{Stranger}"))
            .StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await owner.GetAsync($"/api/consultations/active-or-create/{Expert}"))
            .StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ChatMessages_ReachOnlyParticipants()
    {
        var id = await RequestConsultationAsync(await CreatePlantAsync(), Expert);
        await using var owner = await _api.ConnectToChatAsync(Owner);
        await using var expert = await _api.ConnectToChatAsync(Expert);
        await using var stranger = await _api.ConnectToChatAsync(Stranger);
        var received = new TaskCompletionSource<JsonElement>();
        expert.On<JsonElement>("ReceiveMessage", message => received.TrySetResult(message));

        await expert.InvokeAsync("JoinConsultation", id);
        await FluentActions.Awaiting(() => stranger.InvokeAsync("JoinConsultation", id))
            .Should().ThrowAsync<HubException>().WithMessage("*not a participant*");
        await FluentActions.Awaiting(() => stranger.InvokeAsync("SendMessage", id, new { content = "hi" }))
            .Should().ThrowAsync<HubException>().WithMessage("*not a participant*");
        await owner.InvokeAsync("SendMessage", id, new { content = "Hello" });

        var message = await received.Task.WaitAsync(TimeSpan.FromSeconds(10));
        message.GetProperty("content").GetString().Should().Be("Hello");

        var strangerApi = _api.CreateClientFor(Stranger);
        (await strangerApi.GetAsync($"/api/chats/{id}/messages")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await strangerApi.PutAsync($"/api/chats/{id}/read", null)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Notifications_CanOnlyBeReadByTheirOwner()
    {
        var id = await _api.QueryAsync(async db =>
        {
            var notification = new Notification { UserId = Owner, Title = "Title", Message = "Text" };
            db.Add(notification);
            await db.SaveChangesAsync();
            return notification.Id;
        });

        (await _api.CreateClientFor(Stranger).PutAsync($"/api/notifications/{id}/read", null))
            .StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await IsReadAsync()).Should().BeFalse();
        (await _api.CreateClientFor(Owner).PutAsync($"/api/notifications/{id}/read", null))
            .StatusCode.Should().Be(HttpStatusCode.OK);
        (await IsReadAsync()).Should().BeTrue();

        Task<bool> IsReadAsync() =>
            _api.QueryAsync(db => db.Notifications.Where(n => n.Id == id).Select(n => n.IsRead).SingleAsync());
    }

    [Fact]
    public async Task AnonymousRequests_AreRejected()
    {
        (await _api.CreateClient().GetAsync("/api/plants")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private async Task<long> CreatePlantAsync()
    {
        var response = await _api.CreateClientFor(Owner)
            .PostAsJsonAsync("/api/plants", new { plantName = "Monstera", speciesId = 1 });
        return (await ReadDataAsync(response)).GetProperty("id").GetInt64();
    }

    private async Task<long> RequestConsultationAsync(long plantId, long expertId)
    {
        var response = await _api.CreateClientFor(Owner).PostAsJsonAsync("/api/consultations",
            new { plantId, expertId, subject = "Yellow leaves", description = "What should I do?" });
        return (await ReadDataAsync(response)).GetProperty("id").GetInt64();
    }

    private static async Task<HttpStatusCode> GetConsultationAsync(HttpClient client, long id) =>
        (await client.GetAsync($"/api/consultations/{id}")).StatusCode;

    private static async Task<JsonElement> ReadDataAsync(HttpResponseMessage response)
    {
        response.IsSuccessStatusCode.Should().BeTrue(await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
    }
}
