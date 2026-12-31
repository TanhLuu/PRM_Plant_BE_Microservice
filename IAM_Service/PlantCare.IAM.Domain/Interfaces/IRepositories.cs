using PlantCare.IAM.Domain.Entities;

namespace PlantCare.IAM.Domain.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(long id);
    Task<User?> GetByEmailAsync(string email);
    Task<IEnumerable<User>> GetAllAsync();
    Task<User> AddAsync(User user);
    Task UpdateAsync(User user);
    Task RemoveAsync(User user);
    Task<int> GetTotalCountAsync();
}

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> GetByHashAsync(string tokenHash);
    Task<RefreshToken> AddAsync(RefreshToken refreshToken);
    /// <summary>Returns false when the token does not exist or was already revoked.</summary>
    Task<bool> RevokeAsync(string tokenHash);
    Task RevokeAllUserTokensAsync(long userId);
}

public interface IVerificationCodeRepository
{
    Task<VerificationCode> AddAsync(VerificationCode verificationCode);
    /// <summary>Uses up one attempt and returns the active code if it matches.</summary>
    Task<VerificationCode?> GetValidCodeAsync(long userId, string code, VerificationCodeType type);
    Task<bool> WasSentSinceAsync(long userId, VerificationCodeType type, DateTime since);
    Task MarkAsUsedAsync(VerificationCode verificationCode);
    Task InvalidatePreviousCodesAsync(long userId, VerificationCodeType type);
}
