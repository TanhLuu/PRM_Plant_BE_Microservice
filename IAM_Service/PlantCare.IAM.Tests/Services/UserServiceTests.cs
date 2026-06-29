using Xunit;
using Moq;
using FluentAssertions;
using PlantCare.IAM.Application.DTOs.User;
using PlantCare.IAM.Application.Interfaces;
using PlantCare.IAM.Application.Services;
using PlantCare.IAM.Domain.Entities;
using PlantCare.IAM.Domain.Interfaces;
using PlantCare.Shared.Domain.Enums;

namespace PlantCare.IAM.Tests.Services;

public class UserServiceTests
{
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<IUserRepository> _userRepoMock;
    private readonly UserService _sut;

    public UserServiceTests()
    {
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _userRepoMock = new Mock<IUserRepository>();
        _unitOfWorkMock.Setup(u => u.Users).Returns(_userRepoMock.Object);
        _sut = new UserService(_unitOfWorkMock.Object);
    }

    #region GetByIdAsync Tests

    [Fact]
    public async Task GetByIdAsync_ReturnsUserDto_WhenUserExists()
    {
        var user = CreateTestUser(1, "test@example.com", UserRole.User);
        _userRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(user);

        var result = await _sut.GetByIdAsync(1);

        result.Should().NotBeNull();
        result!.Id.Should().Be(1);
        result.Email.Should().Be("test@example.com");
        result.Role.Should().Be("User");
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNull_WhenUserNotFound()
    {
        _userRepoMock.Setup(r => r.GetByIdAsync(999)).ReturnsAsync((User?)null);

        var result = await _sut.GetByIdAsync(999);

        result.Should().BeNull();
    }

    #endregion

    #region GetByEmailAsync Tests

    [Fact]
    public async Task GetByEmailAsync_ReturnsUserDto_WhenUserExists()
    {
        var user = CreateTestUser(1, "test@example.com", UserRole.User);
        _userRepoMock.Setup(r => r.GetByEmailAsync("test@example.com")).ReturnsAsync(user);

        var result = await _sut.GetByEmailAsync("test@example.com");

        result.Should().NotBeNull();
        result!.Email.Should().Be("test@example.com");
    }

    [Fact]
    public async Task GetByEmailAsync_ReturnsNull_WhenUserNotFound()
    {
        _userRepoMock.Setup(r => r.GetByEmailAsync("nonexistent@example.com")).ReturnsAsync((User?)null);

        var result = await _sut.GetByEmailAsync("nonexistent@example.com");

        result.Should().BeNull();
    }

    #endregion

    #region GetAllAsync Tests

    [Fact]
    public async Task GetAllAsync_ReturnsAllUsers()
    {
        var users = new List<User>
        {
            CreateTestUser(1, "user1@example.com", UserRole.User),
            CreateTestUser(2, "user2@example.com", UserRole.Expert),
            CreateTestUser(3, "user3@example.com", UserRole.Admin)
        };
        _userRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(users);

        var result = await _sut.GetAllAsync();

        var resultList = result.ToList();
        resultList.Should().HaveCount(3);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsEmpty_WhenNoUsers()
    {
        _userRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<User>());

        var result = await _sut.GetAllAsync();

        result.Should().BeEmpty();
    }

    #endregion

    #region GetByRoleAsync Tests

    [Fact]
    public async Task GetByRoleAsync_ReturnsUsersWithSpecificRole()
    {
        var users = new List<User>
        {
            CreateTestUser(1, "user1@example.com", UserRole.User),
            CreateTestUser(2, "expert1@example.com", UserRole.Expert),
            CreateTestUser(3, "user2@example.com", UserRole.User)
        };
        _userRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(users);

        var result = await _sut.GetByRoleAsync(UserRole.User);

        var resultList = result.ToList();
        resultList.Should().HaveCount(2);
        resultList.Should().OnlyContain(u => u.Role == "User");
    }

    [Fact]
    public async Task GetByRoleAsync_ReturnsEmpty_WhenNoUsersWithRole()
    {
        var users = new List<User>
        {
            CreateTestUser(1, "user1@example.com", UserRole.User)
        };
        _userRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(users);

        var result = await _sut.GetByRoleAsync(UserRole.Expert);

        result.Should().BeEmpty();
    }

    #endregion

    #region UpdateProfileAsync Tests

    [Fact]
    public async Task UpdateProfileAsync_UpdatesUser_WhenUserExists()
    {
        var user = CreateTestUser(1, "test@example.com", UserRole.User);
        _userRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(user);

        var result = await _sut.UpdateProfileAsync(1, new UpdateProfileRequest
        {
            FullName = "Updated Name",
            AvatarUrl = "https://example.com/avatar.jpg"
        });

        result.Should().NotBeNull();
        result.FullName.Should().Be("Updated Name");
        result.AvatarUrl.Should().Be("https://example.com/avatar.jpg");
        _userRepoMock.Verify(r => r.UpdateAsync(user), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task UpdateProfileAsync_ThrowsException_WhenUserNotFound()
    {
        _userRepoMock.Setup(r => r.GetByIdAsync(999)).ReturnsAsync((User?)null);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.UpdateProfileAsync(999, new UpdateProfileRequest { FullName = "Test" }));
        ex.Message.Should().Be("User not found");
    }

    #endregion

    #region DeleteUserAsync Tests

    [Fact]
    public async Task DeleteUserAsync_DeactivatesUser_WhenUserExists()
    {
        var user = CreateTestUser(1, "test@example.com", UserRole.User);
        _userRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(user);

        await _sut.DeleteUserAsync(1);

        user.IsActive.Should().BeFalse();
        _userRepoMock.Verify(r => r.UpdateAsync(user), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task DeleteUserAsync_ThrowsException_WhenUserNotFound()
    {
        _userRepoMock.Setup(r => r.GetByIdAsync(999)).ReturnsAsync((User?)null);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.DeleteUserAsync(999));
        ex.Message.Should().Be("User not found");
    }

    [Fact]
    public async Task DeleteUserAsync_ThrowsException_WhenTryingToDeleteAdmin()
    {
        var adminUser = CreateTestUser(1, "admin@example.com", UserRole.Admin);
        _userRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(adminUser);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.DeleteUserAsync(1));
        ex.Message.Should().Be("Không thể vô hiệu hóa tài khoản Admin");
    }

    #endregion

    #region GetTotalUsersAsync Tests

    [Fact]
    public async Task GetTotalUsersAsync_ReturnsCorrectCount()
    {
        _userRepoMock.Setup(r => r.GetTotalCountAsync()).ReturnsAsync(10);

        var result = await _sut.GetTotalUsersAsync();

        result.Should().Be(10);
    }

    #endregion

    #region PromoteToExpertAsync Tests

    [Fact]
    public async Task PromoteToExpertAsync_PromotesUser_WhenUserIsNotExpert()
    {
        var user = CreateTestUser(1, "test@example.com", UserRole.User);
        _userRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(user);

        var result = await _sut.PromoteToExpertAsync(1);

        result.Should().NotBeNull();
        result.Role.Should().Be("Expert");
        _userRepoMock.Verify(r => r.UpdateAsync(user), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task PromoteToExpertAsync_ThrowsException_WhenUserNotFound()
    {
        _userRepoMock.Setup(r => r.GetByIdAsync(999)).ReturnsAsync((User?)null);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.PromoteToExpertAsync(999));
        ex.Message.Should().Be("User not found");
    }

    [Fact]
    public async Task PromoteToExpertAsync_ThrowsException_WhenUserIsAlreadyExpert()
    {
        var expertUser = CreateTestUser(1, "expert@example.com", UserRole.Expert);
        _userRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(expertUser);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.PromoteToExpertAsync(1));
        ex.Message.Should().Be("User is already an Expert");
    }

    #endregion

    #region ActivateUserAsync Tests

    [Fact]
    public async Task ActivateUserAsync_ActivatesUser_WhenUserExists()
    {
        var user = CreateTestUser(1, "test@example.com", UserRole.User);
        user.IsActive = false;
        _userRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(user);

        var result = await _sut.ActivateUserAsync(1);

        result.Should().NotBeNull();
        result.IsActive.Should().BeTrue();
        _userRepoMock.Verify(r => r.UpdateAsync(user), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task ActivateUserAsync_ThrowsException_WhenUserNotFound()
    {
        _userRepoMock.Setup(r => r.GetByIdAsync(999)).ReturnsAsync((User?)null);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.ActivateUserAsync(999));
        ex.Message.Should().Be("User not found");
    }

    #endregion

    #region Helper Methods

    private static User CreateTestUser(long id, string email, UserRole role)
    {
        return new User
        {
            Id = id,
            FullName = $"Test User {id}",
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Test123!"),
            IsActive = true,
            Role = role,
            CreatedAt = DateTime.UtcNow
        };
    }

    #endregion
}
