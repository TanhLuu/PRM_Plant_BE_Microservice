using Xunit;
using Moq;
using FluentAssertions;
using Microsoft.AspNetCore.SignalR;
using PlantCare.Core.Api.Hubs;
using PlantCare.Core.Application.DTOs;
using System.Security.Claims;

namespace PlantCare.Core.Api.Tests.Hubs;

public class NotificationHubTests
{
    private readonly Mock<IHubCallerClients<INotificationHubClient>> _clientsMock;
    private readonly Mock<IGroupManager> _groupsMock;
    private readonly Mock<HubCallerContext> _contextMock;

    public NotificationHubTests()
    {
        _clientsMock = new Mock<IHubCallerClients<INotificationHubClient>>();
        _groupsMock = new Mock<IGroupManager>();
        _contextMock = new Mock<HubCallerContext>();
    }

    [Fact]
    public async Task OnConnectedAsync_AddsConnectionToUserGroup_WhenUserIdExists()
    {
        // Arrange
        var userId = "123";
        var connectionId = "connection-abc";

        _contextMock
            .Setup(c => c.User)
            .Returns(CreateClaimsPrincipal(userId));
        _contextMock
            .Setup(c => c.ConnectionId)
            .Returns(connectionId);

        var hub = new NotificationHub
        {
            Context = _contextMock.Object,
            Groups = _groupsMock.Object
        };

        // Act
        await hub.OnConnectedAsync();

        // Assert
        _groupsMock.Verify(
            g => g.AddToGroupAsync(connectionId, $"user_{userId}", default),
            Times.Once
        );
    }

    [Fact]
    public async Task OnConnectedAsync_DoesNotAddToGroup_WhenUserIdIsNull()
    {
        // Arrange
        _contextMock
            .Setup(c => c.User)
            .Returns(CreateClaimsPrincipal(null));

        var hub = new NotificationHub
        {
            Context = _contextMock.Object,
            Groups = _groupsMock.Object
        };

        // Act
        await hub.OnConnectedAsync();

        // Assert
        _groupsMock.Verify(
            g => g.AddToGroupAsync(It.IsAny<string>(), It.IsAny<string>(), default),
            Times.Never
        );
    }

    [Fact]
    public async Task OnConnectedAsync_DoesNotAddToGroup_WhenUserIdIsEmpty()
    {
        // Arrange
        _contextMock
            .Setup(c => c.User)
            .Returns(CreateClaimsPrincipal(""));

        var hub = new NotificationHub
        {
            Context = _contextMock.Object,
            Groups = _groupsMock.Object
        };

        // Act
        await hub.OnConnectedAsync();

        // Assert
        _groupsMock.Verify(
            g => g.AddToGroupAsync(It.IsAny<string>(), It.IsAny<string>(), default),
            Times.Never
        );
    }

    [Fact]
    public async Task OnDisconnectedAsync_RemovesConnectionFromUserGroup()
    {
        // Arrange
        var userId = "456";
        var connectionId = "connection-xyz";

        _contextMock
            .Setup(c => c.User)
            .Returns(CreateClaimsPrincipal(userId));
        _contextMock
            .Setup(c => c.ConnectionId)
            .Returns(connectionId);

        var hub = new NotificationHub
        {
            Context = _contextMock.Object,
            Groups = _groupsMock.Object
        };

        // Act
        await hub.OnDisconnectedAsync(null);

        // Assert
        _groupsMock.Verify(
            g => g.RemoveFromGroupAsync(connectionId, $"user_{userId}", default),
            Times.Once
        );
    }

    private static ClaimsPrincipal CreateClaimsPrincipal(string? userId)
    {
        var claims = new List<Claim>();
        if (!string.IsNullOrEmpty(userId))
        {
            claims.Add(new Claim(ClaimTypes.NameIdentifier, userId));
        }

        var identity = new ClaimsIdentity(claims, "TestAuth");
        return new ClaimsPrincipal(identity);
    }
}
