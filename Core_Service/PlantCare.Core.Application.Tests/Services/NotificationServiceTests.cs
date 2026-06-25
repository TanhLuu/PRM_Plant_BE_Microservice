using Xunit;
using Moq;
using FluentAssertions;
using PlantCare.Core.Application.DTOs;
using PlantCare.Core.Application.Interfaces;
using PlantCare.Core.Application.Services;
using PlantCare.Core.Domain.Entities;
using PlantCare.Core.Domain.Interfaces;
using PlantCare.Shared.Domain.Enums;

namespace PlantCare.Core.Application.Tests.Services;

public class NotificationServiceTests
{
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<INotificationBroadcaster> _broadcasterMock;
    private readonly Mock<INotificationRepository> _notificationRepoMock;
    private readonly NotificationService _sut;

    public NotificationServiceTests()
    {
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _broadcasterMock = new Mock<INotificationBroadcaster>();
        _notificationRepoMock = new Mock<INotificationRepository>();

        _unitOfWorkMock.Setup(u => u.Notifications).Returns(_notificationRepoMock.Object);

        _sut = new NotificationService(_unitOfWorkMock.Object, _broadcasterMock.Object);
    }

    #region GetUserNotificationsAsync Tests

    [Fact]
    public async Task GetUserNotificationsAsync_ReturnsNotifications_WhenUserHasNotifications()
    {
        // Arrange
        long userId = 1;
        var notifications = new List<Notification>
        {
            CreateTestNotification(1, userId, "Test Title 1", "Test Message 1"),
            CreateTestNotification(2, userId, "Test Title 2", "Test Message 2")
        };

        _notificationRepoMock
            .Setup(r => r.GetByUserIdAsync(userId))
            .ReturnsAsync(notifications);

        // Act
        var result = await _sut.GetUserNotificationsAsync(userId);

        // Assert
        var resultList = result.ToList();
        resultList.Should().HaveCount(2);
        resultList[0].Id.Should().Be(1);
        resultList[0].Title.Should().Be("Test Title 1");
        resultList[1].Id.Should().Be(2);
        resultList[1].Title.Should().Be("Test Title 2");
    }

    [Fact]
    public async Task GetUserNotificationsAsync_ReturnsEmpty_WhenUserHasNoNotifications()
    {
        // Arrange
        long userId = 999;
        _notificationRepoMock
            .Setup(r => r.GetByUserIdAsync(userId))
            .ReturnsAsync(new List<Notification>());

        // Act
        var result = await _sut.GetUserNotificationsAsync(userId);

        // Assert
        result.Should().BeEmpty();
    }

    #endregion

    #region GetUnreadNotificationsAsync Tests

    [Fact]
    public async Task GetUnreadNotificationsAsync_ReturnsOnlyUnreadNotifications()
    {
        // Arrange
        long userId = 1;
        var unreadNotifications = new List<Notification>
        {
            CreateTestNotification(1, userId, "Unread Title", "Unread Message", isRead: false)
        };

        _notificationRepoMock
            .Setup(r => r.GetUnreadByUserIdAsync(userId))
            .ReturnsAsync(unreadNotifications);

        // Act
        var result = await _sut.GetUnreadNotificationsAsync(userId);

        // Assert
        var resultList = result.ToList();
        resultList.Should().HaveCount(1);
        resultList[0].IsRead.Should().BeFalse();
    }

    #endregion

    #region GetUnreadCountAsync Tests

    [Fact]
    public async Task GetUnreadCountAsync_ReturnsCorrectCount()
    {
        // Arrange
        long userId = 1;
        int expectedCount = 5;

        _notificationRepoMock
            .Setup(r => r.GetUnreadCountAsync(userId))
            .ReturnsAsync(expectedCount);

        // Act
        var result = await _sut.GetUnreadCountAsync(userId);

        // Assert
        result.Should().Be(expectedCount);
    }

    #endregion

    #region CreateAsync Tests

    [Fact]
    public async Task CreateAsync_CreatesNotification_AndSavesToRepository()
    {
        // Arrange
        var request = new CreateNotificationRequest
        {
            UserId = 1,
            SenderId = 2,
            Title = "New Consultation",
            Message = "Your consultation has been accepted",
            NotificationType = NotificationType.ConsultationResponse,
            Link = "/consultations/1",
            RelatedEntityType = "Consultation",
            RelatedEntityId = 1
        };

        Notification? capturedNotification = null;
        _notificationRepoMock
            .Setup(r => r.AddAsync(It.IsAny<Notification>()))
            .Callback<Notification>(n => capturedNotification = n)
            .ReturnsAsync((Notification n) => n);

        // Act
        var result = await _sut.CreateAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.UserId.Should().Be(1);
        result.Title.Should().Be("New Consultation");

        _notificationRepoMock.Verify(r => r.AddAsync(It.IsAny<Notification>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_BroadcastsNotification_WhenCreated()
    {
        // Arrange
        var request = new CreateNotificationRequest
        {
            UserId = 1,
            Title = "Test Notification",
            Message = "Test Message"
        };

        _notificationRepoMock
            .Setup(r => r.AddAsync(It.IsAny<Notification>()))
            .ReturnsAsync((Notification n) => n);

        // Act
        await _sut.CreateAsync(request);

        // Assert
        _broadcasterMock.Verify(
            b => b.BroadcastNotificationAsync(It.IsAny<NotificationDto>(), 1),
            Times.Once
        );
    }

    [Fact]
    public async Task CreateAsync_SetsCorrectNotificationProperties()
    {
        // Arrange
        var request = new CreateNotificationRequest
        {
            UserId = 10,
            SenderId = 20,
            Title = "Expert Response",
            Message = "The expert has responded to your question",
            NotificationType = NotificationType.ConsultationResponse,
            Link = "/consultations/5",
            RelatedEntityType = "Consultation",
            RelatedEntityId = 5
        };

        Notification? capturedNotification = null;
        _notificationRepoMock
            .Setup(r => r.AddAsync(It.IsAny<Notification>()))
            .Callback<Notification>(n => capturedNotification = n)
            .ReturnsAsync((Notification n) => n);

        // Act
        await _sut.CreateAsync(request);

        // Assert
        capturedNotification.Should().NotBeNull();
        capturedNotification!.UserId.Should().Be(10);
        capturedNotification.SenderId.Should().Be(20);
        capturedNotification.Title.Should().Be("Expert Response");
        capturedNotification.Message.Should().Be("The expert has responded to your question");
        capturedNotification.NotificationType.Should().Be(NotificationType.ConsultationResponse);
        capturedNotification.Link.Should().Be("/consultations/5");
        capturedNotification.RelatedEntityType.Should().Be("Consultation");
        capturedNotification.RelatedEntityId.Should().Be(5);
        capturedNotification.IsRead.Should().BeFalse();
    }

    #endregion

    #region MarkAsReadAsync Tests

    [Fact]
    public async Task MarkAsReadAsync_CallsRepositoryMarkAsRead()
    {
        // Arrange
        long notificationId = 1;

        // Act
        await _sut.MarkAsReadAsync(notificationId);

        // Assert
        _notificationRepoMock.Verify(r => r.MarkAsReadAsync(notificationId), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(), Times.Once);
    }

    #endregion

    #region MarkAllAsReadAsync Tests

    [Fact]
    public async Task MarkAllAsReadAsync_CallsRepositoryMarkAllAsRead()
    {
        // Arrange
        long userId = 1;

        // Act
        await _sut.MarkAllAsReadAsync(userId);

        // Assert
        _notificationRepoMock.Verify(r => r.MarkAllAsReadAsync(userId), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(), Times.Once);
    }

    #endregion

    #region DeleteAsync Tests

    [Fact]
    public async Task DeleteAsync_ThrowsException_WhenNotificationNotFound()
    {
        // Arrange
        long userId = 1;
        long notificationId = 999;

        _notificationRepoMock
            .Setup(r => r.GetByIdAsync(notificationId))
            .ReturnsAsync((Notification?)null);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.DeleteAsync(userId, notificationId)
        );
    }

    [Fact]
    public async Task DeleteAsync_ThrowsUnauthorized_WhenUserIdMismatch()
    {
        // Arrange
        long userId = 1;
        long notificationId = 1;
        var notification = CreateTestNotification(1, userId: 2); // Different user

        _notificationRepoMock
            .Setup(r => r.GetByIdAsync(notificationId))
            .ReturnsAsync(notification);

        // Act & Assert
        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _sut.DeleteAsync(userId, notificationId)
        );
    }

    [Fact]
    public async Task DeleteAsync_DeletesNotification_WhenUserOwnsIt()
    {
        // Arrange
        long userId = 1;
        long notificationId = 1;
        var notification = CreateTestNotification(1, userId);

        _notificationRepoMock
            .Setup(r => r.GetByIdAsync(notificationId))
            .ReturnsAsync(notification);

        // Act
        await _sut.DeleteAsync(userId, notificationId);

        // Assert
        _notificationRepoMock.Verify(r => r.DeleteAsync(notificationId), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(), Times.Once);
    }

    #endregion

    #region DeleteAllAsync Tests

    [Fact]
    public async Task DeleteAllAsync_CallsRepositoryDeleteAll()
    {
        // Arrange
        long userId = 1;

        // Act
        await _sut.DeleteAllAsync(userId);

        // Assert
        _notificationRepoMock.Verify(r => r.DeleteAllAsync(userId), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(), Times.Once);
    }

    #endregion

    #region Helper Methods

    private static Notification CreateTestNotification(
        long id,
        long userId,
        string title = "Test Title",
        string message = "Test Message",
        bool isRead = false)
    {
        return new Notification
        {
            Id = id,
            UserId = userId,
            SenderId = 2,
            Title = title,
            Message = message,
            NotificationType = NotificationType.System,
            Link = "/test",
            IsRead = isRead,
            CreatedAt = DateTime.UtcNow
        };
    }

    #endregion
}
