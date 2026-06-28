using Xunit;
using Moq;
using FluentAssertions;
using PlantCare.IAM.Application.DTOs.Auth;
using PlantCare.IAM.Application.Interfaces;
using PlantCare.IAM.Application.Services;
using PlantCare.IAM.Domain.Entities;
using PlantCare.IAM.Domain.Interfaces;
using PlantCare.Shared.Domain.Enums;
using Microsoft.Extensions.Configuration;

namespace PlantCare.IAM.Tests.Services;

public class AuthServiceTests
{
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<IConfiguration> _configurationMock;
    private readonly Mock<IEmailService> _emailServiceMock;
    private readonly Mock<IUserRepository> _userRepoMock;
    private readonly Mock<IRefreshTokenRepository> _refreshTokenRepoMock;
    private readonly Mock<IVerificationCodeRepository> _verificationCodeRepoMock;
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _configurationMock = new Mock<IConfiguration>();
        _emailServiceMock = new Mock<IEmailService>();
        _userRepoMock = new Mock<IUserRepository>();
        _refreshTokenRepoMock = new Mock<IRefreshTokenRepository>();
        _verificationCodeRepoMock = new Mock<IVerificationCodeRepository>();

        _unitOfWorkMock.Setup(u => u.Users).Returns(_userRepoMock.Object);
        _unitOfWorkMock.Setup(u => u.RefreshTokens).Returns(_refreshTokenRepoMock.Object);
        _unitOfWorkMock.Setup(u => u.VerificationCodes).Returns(_verificationCodeRepoMock.Object);

        _configurationMock.Setup(c => c["Jwt:Key"]).Returns("PlantCareSuperSecretKeyForJWTTokenGeneration2024!");
        _configurationMock.Setup(c => c["Jwt:Issuer"]).Returns("PlantCareIAM");
        _configurationMock.Setup(c => c["Jwt:Audience"]).Returns("PlantCareAPI");

        _sut = new AuthService(_unitOfWorkMock.Object, _configurationMock.Object, _emailServiceMock.Object);
    }

    #region RegisterAsync Tests

    [Fact]
    public async Task RegisterAsync_CreatesUserWithInactiveStatus_AndSendsVerificationCode()
    {
        // Arrange
        var request = new RegisterRequest
        {
            FullName = "Test User",
            Email = "test@example.com",
            Password = "Test123!"
        };

        _userRepoMock.Setup(r => r.GetByEmailAsync(request.Email)).ReturnsAsync((User?)null);
        _userRepoMock.Setup(r => r.AddAsync(It.IsAny<User>()))
            .Callback<User>(u => u.Id = 1)
            .ReturnsAsync((User u) => u);

        // Act
        var result = await _sut.RegisterAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.User.Email.Should().Be(request.Email);
        result.User.FullName.Should().Be(request.FullName);
        result.User.IsActive.Should().BeFalse();
        result.User.Role.Should().Be("User");
        result.AccessToken.Should().BeEmpty();
        result.RefreshToken.Should().BeEmpty();

        _userRepoMock.Verify(r => r.AddAsync(It.IsAny<User>()), Times.Once);
        _verificationCodeRepoMock.Verify(r => r.AddAsync(It.IsAny<VerificationCode>()), Times.Once);
        _emailServiceMock.Verify(e => e.SendVerificationCodeAsync(
            request.Email, request.FullName, It.IsAny<string>(), VerificationCodeType.Registration), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(), Times.Exactly(2));
    }

    [Fact]
    public async Task RegisterAsync_ThrowsException_WhenEmailAlreadyExists()
    {
        // Arrange
        var request = new RegisterRequest
        {
            FullName = "Test User",
            Email = "existing@example.com",
            Password = "Test123!"
        };

        var existingUser = new User { Id = 1, Email = request.Email, IsActive = true };
        _userRepoMock.Setup(r => r.GetByEmailAsync(request.Email)).ReturnsAsync(existingUser);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.RegisterAsync(request));
        ex.Message.Should().Be("Email already exists");
    }

    #endregion

    #region LoginAsync Tests

    [Fact]
    public async Task LoginAsync_ReturnsTokens_WhenCredentialsAreValid()
    {
        // Arrange
        var password = "Test123!";
        var user = CreateTestUser(1, "test@example.com", password, isActive: true);
        var request = new LoginRequest { Email = user.Email, Password = password };

        _userRepoMock.Setup(r => r.GetByEmailAsync(user.Email)).ReturnsAsync(user);
        _refreshTokenRepoMock.Setup(r => r.AddAsync(It.IsAny<RefreshToken>()))
            .ReturnsAsync((RefreshToken rt) => rt);

        // Act
        var result = await _sut.LoginAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.AccessToken.Should().NotBeEmpty();
        result.RefreshToken.Should().NotBeEmpty();
        result.User.Email.Should().Be(user.Email);
    }

    [Fact]
    public async Task LoginAsync_ThrowsException_WhenUserNotFound()
    {
        // Arrange
        var request = new LoginRequest { Email = "nonexistent@example.com", Password = "Test123!" };
        _userRepoMock.Setup(r => r.GetByEmailAsync(request.Email)).ReturnsAsync((User?)null);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.LoginAsync(request));
        ex.Message.Should().Be("Invalid email or password");
    }

    [Fact]
    public async Task LoginAsync_ThrowsException_WhenUserIsInactive()
    {
        // Arrange
        var password = "Test123!";
        var user = CreateTestUser(1, "test@example.com", password, isActive: false);
        var request = new LoginRequest { Email = user.Email, Password = password };

        _userRepoMock.Setup(r => r.GetByEmailAsync(user.Email)).ReturnsAsync(user);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.LoginAsync(request));
        ex.Message.Should().Be("Invalid email or password");
    }

    [Fact]
    public async Task LoginAsync_ThrowsException_WhenPasswordIsIncorrect()
    {
        // Arrange
        var user = CreateTestUser(1, "test@example.com", "CorrectPassword1!", isActive: true);
        var request = new LoginRequest { Email = user.Email, Password = "WrongPassword1!" };

        _userRepoMock.Setup(r => r.GetByEmailAsync(user.Email)).ReturnsAsync(user);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.LoginAsync(request));
        ex.Message.Should().Be("Invalid email or password");
    }

    #endregion

    #region RefreshTokenAsync Tests

    [Fact]
    public async Task RefreshTokenAsync_ReturnsNewTokens_WhenTokenIsValid()
    {
        // Arrange
        var user = CreateTestUser(1, "test@example.com", "Test123!", isActive: true);
        var refreshToken = new RefreshToken
        {
            Id = 1,
            UserId = user.Id,
            Token = "valid-refresh-token",
            ExpiredAt = DateTime.UtcNow.AddDays(7),
            IsRevoked = false
        };

        _refreshTokenRepoMock.Setup(r => r.GetByTokenAsync("valid-refresh-token")).ReturnsAsync(refreshToken);
        _userRepoMock.Setup(r => r.GetByIdAsync(user.Id)).ReturnsAsync(user);
        _refreshTokenRepoMock.Setup(r => r.AddAsync(It.IsAny<RefreshToken>()))
            .ReturnsAsync((RefreshToken rt) => rt);

        // Act
        var result = await _sut.RefreshTokenAsync("valid-refresh-token");

        // Assert
        result.Should().NotBeNull();
        result.AccessToken.Should().NotBeEmpty();
        result.RefreshToken.Should().NotBeEmpty();
        _refreshTokenRepoMock.Verify(r => r.RevokeTokenAsync("valid-refresh-token"), Times.Once);
    }

    [Fact]
    public async Task RefreshTokenAsync_ThrowsException_WhenTokenNotFound()
    {
        _refreshTokenRepoMock.Setup(r => r.GetByTokenAsync("invalid-token")).ReturnsAsync((RefreshToken?)null);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.RefreshTokenAsync("invalid-token"));
        ex.Message.Should().Be("Invalid or expired refresh token");
    }

    [Fact]
    public async Task RefreshTokenAsync_ThrowsException_WhenTokenIsRevoked()
    {
        var refreshToken = new RefreshToken
        {
            Id = 1, UserId = 1, Token = "revoked-token",
            ExpiredAt = DateTime.UtcNow.AddDays(7), IsRevoked = true
        };
        _refreshTokenRepoMock.Setup(r => r.GetByTokenAsync("revoked-token")).ReturnsAsync(refreshToken);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.RefreshTokenAsync("revoked-token"));
        ex.Message.Should().Be("Invalid or expired refresh token");
    }

    [Fact]
    public async Task RefreshTokenAsync_ThrowsException_WhenTokenIsExpired()
    {
        var refreshToken = new RefreshToken
        {
            Id = 1, UserId = 1, Token = "expired-token",
            ExpiredAt = DateTime.UtcNow.AddDays(-1), IsRevoked = false
        };
        _refreshTokenRepoMock.Setup(r => r.GetByTokenAsync("expired-token")).ReturnsAsync(refreshToken);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.RefreshTokenAsync("expired-token"));
        ex.Message.Should().Be("Invalid or expired refresh token");
    }

    [Fact]
    public async Task RefreshTokenAsync_ThrowsException_WhenUserNotFound()
    {
        var refreshToken = new RefreshToken
        {
            Id = 1, UserId = 999, Token = "valid-token",
            ExpiredAt = DateTime.UtcNow.AddDays(7), IsRevoked = false
        };
        _refreshTokenRepoMock.Setup(r => r.GetByTokenAsync("valid-token")).ReturnsAsync(refreshToken);
        _userRepoMock.Setup(r => r.GetByIdAsync(999)).ReturnsAsync((User?)null);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.RefreshTokenAsync("valid-token"));
        ex.Message.Should().Be("User not found or inactive");
    }

    #endregion

    #region ChangePasswordAsync Tests

    [Fact]
    public async Task ChangePasswordAsync_UpdatesPassword_WhenCurrentPasswordIsValid()
    {
        // Arrange
        var currentPassword = "OldPassword1!";
        var newPassword = "NewPassword1!";
        var user = CreateTestUser(1, "test@example.com", currentPassword, isActive: true);

        _userRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(user);

        // Act
        await _sut.ChangePasswordAsync(1, new ChangePasswordRequest
        {
            CurrentPassword = currentPassword,
            NewPassword = newPassword
        });

        // Assert
        _userRepoMock.Verify(r => r.UpdateAsync(It.IsAny<User>()), Times.Once);
        _refreshTokenRepoMock.Verify(r => r.RevokeAllUserTokensAsync(1), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task ChangePasswordAsync_ThrowsException_WhenUserNotFound()
    {
        _userRepoMock.Setup(r => r.GetByIdAsync(999)).ReturnsAsync((User?)null);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.ChangePasswordAsync(999, new ChangePasswordRequest
            {
                CurrentPassword = "Old1!",
                NewPassword = "NewPassword1!"
            }));
        ex.Message.Should().Be("User not found");
    }

    [Fact]
    public async Task ChangePasswordAsync_ThrowsException_WhenCurrentPasswordIsIncorrect()
    {
        var user = CreateTestUser(1, "test@example.com", "CorrectPassword1!", isActive: true);
        _userRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(user);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.ChangePasswordAsync(1, new ChangePasswordRequest
            {
                CurrentPassword = "WrongPassword1!",
                NewPassword = "NewPassword1!"
            }));
        ex.Message.Should().Be("Current password is incorrect");
    }

    #endregion

    #region LogoutAsync Tests

    [Fact]
    public async Task LogoutAsync_RevokesToken_AndSavesChanges()
    {
        await _sut.LogoutAsync("some-token");

        _refreshTokenRepoMock.Verify(r => r.RevokeTokenAsync("some-token"), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(), Times.Once);
    }

    #endregion

    #region CreateExpertAsync Tests

    [Fact]
    public async Task CreateExpertAsync_CreatesExpertUser_AndSendsEmail()
    {
        // Arrange
        var request = new CreateExpertRequest
        {
            FullName = "Expert User",
            Email = "expert@example.com"
        };

        _userRepoMock.Setup(r => r.GetByEmailAsync(request.Email)).ReturnsAsync((User?)null);
        _userRepoMock.Setup(r => r.AddAsync(It.IsAny<User>()))
            .Callback<User>(u => u.Id = 2)
            .ReturnsAsync((User u) => u);

        // Act
        var result = await _sut.CreateExpertAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.Email.Should().Be(request.Email);
        result.UserId.Should().Be(2);

        _userRepoMock.Verify(r => r.AddAsync(It.Is<User>(u =>
            u.Role == UserRole.Expert && u.IsActive == true)), Times.Once);
        _emailServiceMock.Verify(e => e.SendExpertCredentialsAsync(
            request.Email, request.FullName, It.IsAny<string>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task CreateExpertAsync_ThrowsException_WhenEmailAlreadyExists()
    {
        var request = new CreateExpertRequest
        {
            FullName = "Expert User",
            Email = "existing@example.com"
        };

        var existingUser = CreateTestUser(1, request.Email, "Test123!", isActive: true);
        _userRepoMock.Setup(r => r.GetByEmailAsync(request.Email)).ReturnsAsync(existingUser);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.CreateExpertAsync(request));
        ex.Message.Should().Be("Email already exists");
    }

    #endregion

    #region VerifyEmailAsync Tests

    [Fact]
    public async Task VerifyEmailAsync_ActivatesUser_WhenCodeIsValid()
    {
        // Arrange
        var user = CreateTestUser(1, "test@example.com", "Test123!", isActive: false);
        var verificationCode = new VerificationCode
        {
            Id = 1, UserId = 1, Code = "123456",
            Type = VerificationCodeType.Registration,
            ExpiredAt = DateTime.UtcNow.AddMinutes(5), IsUsed = false
        };

        _userRepoMock.Setup(r => r.GetByEmailAsync(user.Email)).ReturnsAsync(user);
        _verificationCodeRepoMock.Setup(r => r.GetValidCodeAsync(1, "123456", VerificationCodeType.Registration))
            .ReturnsAsync(verificationCode);

        // Act
        await _sut.VerifyEmailAsync(new VerifyEmailRequest { Email = user.Email, Code = "123456" });

        // Assert
        user.IsActive.Should().BeTrue();
        _verificationCodeRepoMock.Verify(r => r.MarkAsUsedAsync(verificationCode), Times.Once);
        _userRepoMock.Verify(r => r.UpdateAsync(user), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task VerifyEmailAsync_ThrowsException_WhenUserNotFound()
    {
        _userRepoMock.Setup(r => r.GetByEmailAsync("nonexistent@example.com")).ReturnsAsync((User?)null);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.VerifyEmailAsync(new VerifyEmailRequest { Email = "nonexistent@example.com", Code = "123456" }));
        ex.Message.Should().Be("User not found");
    }

    [Fact]
    public async Task VerifyEmailAsync_ThrowsException_WhenEmailAlreadyVerified()
    {
        var user = CreateTestUser(1, "test@example.com", "Test123!", isActive: true);
        _userRepoMock.Setup(r => r.GetByEmailAsync(user.Email)).ReturnsAsync(user);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.VerifyEmailAsync(new VerifyEmailRequest { Email = user.Email, Code = "123456" }));
        ex.Message.Should().Be("Email is already verified");
    }

    [Fact]
    public async Task VerifyEmailAsync_ThrowsException_WhenCodeIsInvalid()
    {
        var user = CreateTestUser(1, "test@example.com", "Test123!", isActive: false);
        _userRepoMock.Setup(r => r.GetByEmailAsync(user.Email)).ReturnsAsync(user);
        _verificationCodeRepoMock.Setup(r => r.GetValidCodeAsync(1, "000000", VerificationCodeType.Registration))
            .ReturnsAsync((VerificationCode?)null);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.VerifyEmailAsync(new VerifyEmailRequest { Email = user.Email, Code = "000000" }));
        ex.Message.Should().Be("Invalid or expired verification code");
    }

    #endregion

    #region ResendVerificationCodeAsync Tests

    [Fact]
    public async Task ResendVerificationCodeAsync_SendsNewCode_WhenUserExistsAndNotVerified()
    {
        var user = CreateTestUser(1, "test@example.com", "Test123!", isActive: false);
        _userRepoMock.Setup(r => r.GetByEmailAsync(user.Email)).ReturnsAsync(user);

        await _sut.ResendVerificationCodeAsync(new ResendVerificationCodeRequest { Email = user.Email });

        _verificationCodeRepoMock.Verify(r => r.InvalidatePreviousCodesAsync(1, VerificationCodeType.Registration), Times.Once);
        _verificationCodeRepoMock.Verify(r => r.AddAsync(It.IsAny<VerificationCode>()), Times.Once);
        _emailServiceMock.Verify(e => e.SendVerificationCodeAsync(
            user.Email, user.FullName, It.IsAny<string>(), VerificationCodeType.Registration), Times.Once);
    }

    [Fact]
    public async Task ResendVerificationCodeAsync_ThrowsException_WhenUserNotFound()
    {
        _userRepoMock.Setup(r => r.GetByEmailAsync("nonexistent@example.com")).ReturnsAsync((User?)null);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.ResendVerificationCodeAsync(new ResendVerificationCodeRequest { Email = "nonexistent@example.com" }));
        ex.Message.Should().Be("User not found");
    }

    [Fact]
    public async Task ResendVerificationCodeAsync_ThrowsException_WhenEmailAlreadyVerified()
    {
        var user = CreateTestUser(1, "test@example.com", "Test123!", isActive: true);
        _userRepoMock.Setup(r => r.GetByEmailAsync(user.Email)).ReturnsAsync(user);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.ResendVerificationCodeAsync(new ResendVerificationCodeRequest { Email = user.Email }));
        ex.Message.Should().Be("Email is already verified");
    }

    #endregion

    #region ForgotPasswordAsync Tests

    [Fact]
    public async Task ForgotPasswordAsync_SendsCode_WhenUserExists()
    {
        var user = CreateTestUser(1, "test@example.com", "Test123!", isActive: true);
        _userRepoMock.Setup(r => r.GetByEmailAsync(user.Email)).ReturnsAsync(user);

        await _sut.ForgotPasswordAsync(new ForgotPasswordRequest { Email = user.Email });

        _verificationCodeRepoMock.Verify(r => r.InvalidatePreviousCodesAsync(1, VerificationCodeType.PasswordReset), Times.Once);
        _verificationCodeRepoMock.Verify(r => r.AddAsync(It.IsAny<VerificationCode>()), Times.Once);
        _emailServiceMock.Verify(e => e.SendVerificationCodeAsync(
            user.Email, user.FullName, It.IsAny<string>(), VerificationCodeType.PasswordReset), Times.Once);
    }

    [Fact]
    public async Task ForgotPasswordAsync_DoesNotThrow_WhenUserNotFound()
    {
        _userRepoMock.Setup(r => r.GetByEmailAsync("nonexistent@example.com")).ReturnsAsync((User?)null);

        // Should not throw - silent return for security
        await _sut.ForgotPasswordAsync(new ForgotPasswordRequest { Email = "nonexistent@example.com" });

        _verificationCodeRepoMock.Verify(r => r.AddAsync(It.IsAny<VerificationCode>()), Times.Never);
    }

    #endregion

    #region ResetPasswordAsync Tests

    [Fact]
    public async Task ResetPasswordAsync_UpdatesPassword_WhenCodeIsValid()
    {
        // Arrange
        var user = CreateTestUser(1, "test@example.com", "OldPassword1!", isActive: true);
        var verificationCode = new VerificationCode
        {
            Id = 1, UserId = 1, Code = "123456",
            Type = VerificationCodeType.PasswordReset,
            ExpiredAt = DateTime.UtcNow.AddMinutes(5), IsUsed = false
        };

        _userRepoMock.Setup(r => r.GetByEmailAsync(user.Email)).ReturnsAsync(user);
        _verificationCodeRepoMock.Setup(r => r.GetValidCodeAsync(1, "123456", VerificationCodeType.PasswordReset))
            .ReturnsAsync(verificationCode);

        // Act
        await _sut.ResetPasswordAsync(new ResetPasswordRequest
        {
            Email = user.Email,
            Code = "123456",
            NewPassword = "NewPassword1!"
        });

        // Assert
        _verificationCodeRepoMock.Verify(r => r.MarkAsUsedAsync(verificationCode), Times.Once);
        _userRepoMock.Verify(r => r.UpdateAsync(It.IsAny<User>()), Times.Once);
        _refreshTokenRepoMock.Verify(r => r.RevokeAllUserTokensAsync(1), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task ResetPasswordAsync_ThrowsException_WhenUserNotFound()
    {
        _userRepoMock.Setup(r => r.GetByEmailAsync("nonexistent@example.com")).ReturnsAsync((User?)null);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.ResetPasswordAsync(new ResetPasswordRequest
            {
                Email = "nonexistent@example.com",
                Code = "123456",
                NewPassword = "NewPassword1!"
            }));
        ex.Message.Should().Be("User not found");
    }

    [Fact]
    public async Task ResetPasswordAsync_ThrowsException_WhenCodeIsInvalid()
    {
        var user = CreateTestUser(1, "test@example.com", "Test123!", isActive: true);
        _userRepoMock.Setup(r => r.GetByEmailAsync(user.Email)).ReturnsAsync(user);
        _verificationCodeRepoMock.Setup(r => r.GetValidCodeAsync(1, "000000", VerificationCodeType.PasswordReset))
            .ReturnsAsync((VerificationCode?)null);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.ResetPasswordAsync(new ResetPasswordRequest
            {
                Email = user.Email,
                Code = "000000",
                NewPassword = "NewPassword1!"
            }));
        ex.Message.Should().Be("Invalid or expired verification code");
    }

    #endregion

    #region Helper Methods

    private static User CreateTestUser(long id, string email, string password, bool isActive)
    {
        return new User
        {
            Id = id,
            FullName = "Test User",
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            IsActive = isActive,
            Role = UserRole.User,
            CreatedAt = DateTime.UtcNow
        };
    }

    #endregion
}
