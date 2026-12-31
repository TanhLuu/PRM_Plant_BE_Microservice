using Microsoft.Extensions.Logging;
using PlantCare.IAM.Application.DTOs.Auth;
using PlantCare.IAM.Application.DTOs.User;
using PlantCare.IAM.Application.Interfaces;
using PlantCare.IAM.Domain.Entities;
using PlantCare.Shared.Domain.Enums;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace PlantCare.IAM.Application.Services;

public class AuthService : IAuthService
{
    // Slightly shorter than the 60-second countdown shown by the clients.
    private static readonly TimeSpan ResendCooldown = TimeSpan.FromSeconds(55);

    private readonly IUnitOfWork _unitOfWork;
    private readonly IConfiguration _configuration;
    private readonly IEmailService _emailService;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        IUnitOfWork unitOfWork,
        IConfiguration configuration,
        IEmailService emailService,
        ILogger<AuthService> logger)
    {
        _unitOfWork = unitOfWork;
        _configuration = configuration;
        _emailService = emailService;
        _logger = logger;
    }

    public async Task<CreateExpertResponse> CreateExpertAsync(CreateExpertRequest request)
    {
        var existingUser = await _unitOfWork.Users.GetByEmailAsync(request.Email);
        if (existingUser != null)
        {
            throw new InvalidOperationException("Email already exists");
        }

        var tempPassword = GenerateTempPassword();

        var user = new User
        {
            FullName = request.FullName,
            Email = request.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(tempPassword),
            Role = UserRole.Expert,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var createdUser = await _unitOfWork.Users.AddAsync(user);
        await _unitOfWork.SaveChangesAsync();

        // The password exists only in this email, so an account whose email failed would be unusable.
        try
        {
            await _emailService.SendExpertCredentialsAsync(request.Email, request.FullName, tempPassword);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not email credentials to new expert {UserId}", createdUser.Id);
            await _unitOfWork.Users.RemoveAsync(createdUser);
            await _unitOfWork.SaveChangesAsync();
            throw new InvalidOperationException("Could not send the credentials email, so the account was not created.");
        }

        return new CreateExpertResponse
        {
            UserId = createdUser.Id,
            Email = createdUser.Email,
            Message = "Expert account created successfully. Password has been sent to their email."
        };
    }

    private static string GenerateVerificationCode() =>
        RandomNumberGenerator.GetInt32(100_000, 1_000_000).ToString();

    private static string GenerateTempPassword() =>
        RandomNumberGenerator.GetString("abcdefghijkmnopqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789!@#$%^&*", 16);

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        var existingUser = await _unitOfWork.Users.GetByEmailAsync(request.Email);
        if (existingUser != null)
        {
            throw new InvalidOperationException("Email already exists");
        }

        var user = new User
        {
            FullName = request.FullName,
            Email = request.Email,
            PasswordHash = string.Empty,
            Role = UserRole.User,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);

        var createdUser = await _unitOfWork.Users.AddAsync(user);
        await _unitOfWork.SaveChangesAsync();

        return new AuthResponse
        {
            AccessToken = string.Empty,
            RefreshToken = string.Empty,
            ExpiresAt = DateTime.MinValue,
            User = MapToUserDto(createdUser)
        };
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        var user = await _unitOfWork.Users.GetByEmailAsync(request.Email);
        if (user == null || !user.IsActive)
        {
            throw new InvalidOperationException("Invalid email or password");
        }

        var isValid = BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash);
        if (!isValid)
        {
            throw new InvalidOperationException("Invalid email or password");
        }

        return await IssueTokensAsync(user);
    }

    public async Task<AuthResponse> RefreshTokenAsync(string refreshToken)
    {
        var tokenHash = RefreshToken.Hash(refreshToken);
        var tokenEntity = await _unitOfWork.RefreshTokens.GetByHashAsync(tokenHash);
        if (tokenEntity == null || tokenEntity.IsRevoked || tokenEntity.ExpiredAt < DateTime.UtcNow)
        {
            throw new InvalidOperationException("Invalid or expired refresh token");
        }

        var user = await _unitOfWork.Users.GetByIdAsync(tokenEntity.UserId);
        if (user == null || !user.IsActive)
        {
            throw new InvalidOperationException("User not found or inactive");
        }

        // Of two requests using the same token at once, only one gets new tokens.
        if (!await _unitOfWork.RefreshTokens.RevokeAsync(tokenHash))
        {
            throw new InvalidOperationException("Invalid or expired refresh token");
        }

        return await IssueTokensAsync(user);
    }

    private async Task<AuthResponse> IssueTokensAsync(User user)
    {
        var expiresAt = DateTime.UtcNow.AddMinutes(
            double.TryParse(_configuration["Jwt:AccessTokenMinutes"], out var minutes) ? minutes : 60);

        return new AuthResponse
        {
            AccessToken = GenerateAccessToken(user, expiresAt),
            RefreshToken = await GenerateRefreshTokenAsync(user.Id),
            ExpiresAt = expiresAt,
            User = MapToUserDto(user)
        };
    }

    public async Task ChangePasswordAsync(long userId, ChangePasswordRequest request)
    {
        var user = await _unitOfWork.Users.GetByIdAsync(userId);
        if (user == null)
        {
            throw new InvalidOperationException("User not found");
        }

        var isValid = BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.PasswordHash);
        if (!isValid)
        {
            throw new InvalidOperationException("Current password is incorrect");
        }

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        user.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.Users.UpdateAsync(user);
        await _unitOfWork.RefreshTokens.RevokeAllUserTokensAsync(userId);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task LogoutAsync(string refreshToken)
    {
        await _unitOfWork.RefreshTokens.RevokeAsync(RefreshToken.Hash(refreshToken));
    }

    // Password reset is the only flow that sends codes.
    public Task ResendVerificationCodeAsync(ResendVerificationCodeRequest request) =>
        ForgotPasswordAsync(new ForgotPasswordRequest { Email = request.Email });

    public async Task ForgotPasswordAsync(ForgotPasswordRequest request)
    {
        var user = await _unitOfWork.Users.GetByEmailAsync(request.Email);
        if (user == null || !user.IsActive)
        {
            return;
        }

        // Limits how often someone can fill another person's inbox or get fresh attempts at a code.
        if (await _unitOfWork.VerificationCodes.WasSentSinceAsync(
                user.Id, VerificationCodeType.PasswordReset, DateTime.UtcNow - ResendCooldown))
        {
            return;
        }

        await _unitOfWork.VerificationCodes.InvalidatePreviousCodesAsync(user.Id, VerificationCodeType.PasswordReset);

        var code = GenerateVerificationCode();
        var verificationCode = new VerificationCode
        {
            UserId = user.Id,
            Code = code,
            Type = VerificationCodeType.PasswordReset,
            ExpiredAt = DateTime.UtcNow.AddMinutes(5),
            CreatedAt = DateTime.UtcNow
        };

        await _unitOfWork.VerificationCodes.AddAsync(verificationCode);
        await _unitOfWork.SaveChangesAsync();

        // Not awaited: a slower answer for registered addresses would reveal which ones exist.
        _ = SendResetCodeAsync(user.Id, user.Email, user.FullName, code);
    }

    private async Task SendResetCodeAsync(long userId, string email, string fullName, string code)
    {
        try
        {
            await _emailService.SendVerificationCodeAsync(email, fullName, code, VerificationCodeType.PasswordReset);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not email a password reset code to user {UserId}", userId);
        }
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request)
    {
        var user = await _unitOfWork.Users.GetByEmailAsync(request.Email);
        var validCode = user == null
            ? null
            : await _unitOfWork.VerificationCodes.GetValidCodeAsync(
                user.Id, request.Code, VerificationCodeType.PasswordReset);

        // One message for every case, so the answer does not reveal whether the email is registered.
        if (user == null || validCode == null)
        {
            throw new InvalidOperationException("Invalid or expired verification code");
        }

        await _unitOfWork.VerificationCodes.MarkAsUsedAsync(validCode);

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        user.UpdatedAt = DateTime.UtcNow;
        await _unitOfWork.Users.UpdateAsync(user);

        await _unitOfWork.RefreshTokens.RevokeAllUserTokensAsync(user.Id);
        await _unitOfWork.SaveChangesAsync();
    }

    private string GenerateAccessToken(User user, DateTime expiresAt)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(ClaimTypes.Role, user.Role.ToString())
        };

        var token = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"],
            audience: _configuration["Jwt:Audience"],
            claims: claims,
            expires: expiresAt,
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private async Task<string> GenerateRefreshTokenAsync(long userId)
    {
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

        await _unitOfWork.RefreshTokens.AddAsync(new RefreshToken
        {
            UserId = userId,
            Token = RefreshToken.Hash(token),
            ExpiredAt = DateTime.UtcNow.AddDays(7),
            CreatedAt = DateTime.UtcNow
        });
        await _unitOfWork.SaveChangesAsync();

        return token;
    }

    private static UserDto MapToUserDto(User user)
    {
        return new UserDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            AvatarUrl = user.AvatarUrl,
            IsActive = user.IsActive,
            Role = user.Role.ToString(),
            CreatedAt = user.CreatedAt
        };
    }
}
