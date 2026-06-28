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
    private readonly IUnitOfWork _unitOfWork;
    private readonly IConfiguration _configuration;
    private readonly IEmailService _emailService;

    public AuthService(
        IUnitOfWork unitOfWork,
        IConfiguration configuration,
        IEmailService emailService)
    {
        _unitOfWork = unitOfWork;
        _configuration = configuration;
        _emailService = emailService;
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

        await _emailService.SendExpertCredentialsAsync(request.Email, request.FullName, tempPassword);

        return new CreateExpertResponse
        {
            UserId = createdUser.Id,
            Email = createdUser.Email,
            Message = "Expert account created successfully. Password has been sent to their email."
        };
    }

    private static string GenerateTempPassword()
    {
        const string chars = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789!@#$%^&*";
        var random = new Random();
        return new string(Enumerable.Repeat(chars, 12)
            .Select(s => s[random.Next(s.Length)]).ToArray());
    }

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
            IsActive = false,
            CreatedAt = DateTime.UtcNow
        };

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);

        var createdUser = await _unitOfWork.Users.AddAsync(user);
        await _unitOfWork.SaveChangesAsync();

        var code = GenerateVerificationCode();
        var verificationCode = new VerificationCode
        {
            UserId = createdUser.Id,
            Code = code,
            Type = VerificationCodeType.Registration,
            ExpiredAt = DateTime.UtcNow.AddMinutes(5),
            CreatedAt = DateTime.UtcNow
        };

        await _unitOfWork.VerificationCodes.AddAsync(verificationCode);
        await _unitOfWork.SaveChangesAsync();

        await _emailService.SendVerificationCodeAsync(createdUser.Email, createdUser.FullName, code, VerificationCodeType.Registration);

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

        var accessToken = GenerateAccessToken(user);
        var refreshToken = await GenerateRefreshTokenAsync(user.Id);

        user.UpdatedAt = DateTime.UtcNow;
        await _unitOfWork.Users.UpdateAsync(user);

        return new AuthResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresAt = DateTime.UtcNow.AddHours(1),
            User = MapToUserDto(user)
        };
    }

    public async Task<AuthResponse> RefreshTokenAsync(string refreshToken)
    {
        var tokenEntity = await _unitOfWork.RefreshTokens.GetByTokenAsync(refreshToken);
        if (tokenEntity == null || tokenEntity.IsRevoked || tokenEntity.ExpiredAt < DateTime.UtcNow)
        {
            throw new InvalidOperationException("Invalid or expired refresh token");
        }

        var user = await _unitOfWork.Users.GetByIdAsync(tokenEntity.UserId);
        if (user == null || !user.IsActive)
        {
            throw new InvalidOperationException("User not found or inactive");
        }

        await _unitOfWork.RefreshTokens.RevokeTokenAsync(refreshToken);
        
        var newAccessToken = GenerateAccessToken(user);
        var newRefreshToken = await GenerateRefreshTokenAsync(user.Id);

        return new AuthResponse
        {
            AccessToken = newAccessToken,
            RefreshToken = newRefreshToken,
            ExpiresAt = DateTime.UtcNow.AddHours(1),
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
        await _unitOfWork.RefreshTokens.RevokeTokenAsync(refreshToken);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task VerifyEmailAsync(VerifyEmailRequest request)
    {
        var user = await _unitOfWork.Users.GetByEmailAsync(request.Email);
        if (user == null)
        {
            throw new InvalidOperationException("User not found");
        }

        if (user.IsActive)
        {
            throw new InvalidOperationException("Email is already verified");
        }

        var validCode = await _unitOfWork.VerificationCodes.GetValidCodeAsync(user.Id, request.Code, VerificationCodeType.Registration);
        if (validCode == null)
        {
            throw new InvalidOperationException("Invalid or expired verification code");
        }

        await _unitOfWork.VerificationCodes.MarkAsUsedAsync(validCode);

        user.IsActive = true;
        user.UpdatedAt = DateTime.UtcNow;
        await _unitOfWork.Users.UpdateAsync(user);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task ResendVerificationCodeAsync(ResendVerificationCodeRequest request)
    {
        var user = await _unitOfWork.Users.GetByEmailAsync(request.Email);
        if (user == null)
        {
            throw new InvalidOperationException("User not found");
        }

        if (user.IsActive)
        {
            throw new InvalidOperationException("Email is already verified");
        }

        await _unitOfWork.VerificationCodes.InvalidatePreviousCodesAsync(user.Id, VerificationCodeType.Registration);

        var code = GenerateVerificationCode();
        var verificationCode = new VerificationCode
        {
            UserId = user.Id,
            Code = code,
            Type = VerificationCodeType.Registration,
            ExpiredAt = DateTime.UtcNow.AddMinutes(5),
            CreatedAt = DateTime.UtcNow
        };

        await _unitOfWork.VerificationCodes.AddAsync(verificationCode);
        await _unitOfWork.SaveChangesAsync();

        await _emailService.SendVerificationCodeAsync(user.Email, user.FullName, code, VerificationCodeType.Registration);
    }

    public async Task ForgotPasswordAsync(ForgotPasswordRequest request)
    {
        var user = await _unitOfWork.Users.GetByEmailAsync(request.Email);
        if (user == null)
        {
            Console.WriteLine($"[FORGOT PASSWORD] User not found for email: {request.Email}");
            return;
        }

        Console.WriteLine($"[FORGOT PASSWORD] Found user: {user.FullName} ({user.Email}), sending code...");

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

        Console.WriteLine($"[FORGOT PASSWORD] Verification code saved. Sending email to: {user.Email}");

        await _emailService.SendVerificationCodeAsync(user.Email, user.FullName, code, VerificationCodeType.PasswordReset);

        Console.WriteLine($"[FORGOT PASSWORD] Email sent successfully to: {user.Email}");
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request)
    {
        var user = await _unitOfWork.Users.GetByEmailAsync(request.Email);
        if (user == null)
        {
            throw new InvalidOperationException("User not found");
        }

        var validCode = await _unitOfWork.VerificationCodes.GetValidCodeAsync(user.Id, request.Code, VerificationCodeType.PasswordReset);
        if (validCode == null)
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

    private static string GenerateVerificationCode()
    {
        var random = new Random();
        return random.Next(100000, 999999).ToString();
    }

    private string GenerateAccessToken(User user)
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
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private async Task<string> GenerateRefreshTokenAsync(long userId)
    {
        var randomBytes = new byte[64];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomBytes);

        var refreshToken = new RefreshToken
        {
            UserId = userId,
            Token = Convert.ToBase64String(randomBytes),
            ExpiredAt = DateTime.UtcNow.AddDays(7),
            CreatedAt = DateTime.UtcNow
        };

        await _unitOfWork.RefreshTokens.AddAsync(refreshToken);
        await _unitOfWork.SaveChangesAsync();

        return refreshToken.Token;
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
