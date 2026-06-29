using PlantCare.IAM.Domain.Entities;

namespace PlantCare.IAM.Domain.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(long id);
    Task<User?> GetByEmailAsync(string email);
    Task<IEnumerable<User>> GetAllAsync();
    Task<User> AddAsync(User user);
    Task UpdateAsync(User user);
    Task<int> GetTotalCountAsync();
}

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> GetByTokenAsync(string token);
    Task<RefreshToken> AddAsync(RefreshToken refreshToken);
    Task RevokeTokenAsync(string token);
    Task RevokeAllUserTokensAsync(long userId);
}

public interface IVerificationCodeRepository
{
    Task<VerificationCode> AddAsync(VerificationCode verificationCode);
    Task<VerificationCode?> GetValidCodeAsync(long userId, string code, VerificationCodeType type);
    Task<VerificationCode?> GetActiveCodeAsync(long userId, VerificationCodeType type);
    Task MarkAsUsedAsync(VerificationCode verificationCode);
    Task InvalidatePreviousCodesAsync(long userId, VerificationCodeType type);
    Task IncrementFailedAttemptsAsync(VerificationCode verificationCode);
    Task ResetFailedAttemptsAsync(VerificationCode verificationCode);
}
