using PlantCare.IAM.Application.DTOs.Auth;
using PlantCare.IAM.Application.DTOs.User;
using PlantCare.IAM.Domain.Interfaces;
using PlantCare.Shared.Domain.Enums;

namespace PlantCare.IAM.Application.Interfaces;

public interface IUnitOfWork : IDisposable
{
    IUserRepository Users { get; }
    IRefreshTokenRepository RefreshTokens { get; }
    IVerificationCodeRepository VerificationCodes { get; }
    Task<int> SaveChangesAsync();
}

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request);
    Task<CreateExpertResponse> CreateExpertAsync(CreateExpertRequest request);
    Task<AuthResponse> LoginAsync(LoginRequest request);
    Task<AuthResponse> RefreshTokenAsync(string refreshToken);
    Task ChangePasswordAsync(long userId, ChangePasswordRequest request);
    Task LogoutAsync(string refreshToken);
    Task VerifyEmailAsync(VerifyEmailRequest request);
    Task ResendVerificationCodeAsync(ResendVerificationCodeRequest request);
    Task ForgotPasswordAsync(ForgotPasswordRequest request);
    Task ResetPasswordAsync(ResetPasswordRequest request);
}

public interface IUserService
{
    Task<UserDto?> GetByIdAsync(long id);
    Task<UserDto?> GetByEmailAsync(string email);
    Task<IEnumerable<UserDto>> GetAllAsync();
    Task<IEnumerable<UserDto>> GetByRoleAsync(UserRole role);
    Task<UserDto> UpdateProfileAsync(long userId, UpdateProfileRequest request);
    Task DeleteUserAsync(long id);
    Task<int> GetTotalUsersAsync();
    Task<UserDto> PromoteToExpertAsync(long userId);
    Task<UserDto> ActivateUserAsync(long userId);
}
