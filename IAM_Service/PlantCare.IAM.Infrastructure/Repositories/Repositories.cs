using Microsoft.EntityFrameworkCore;
using PlantCare.IAM.Domain.Entities;
using PlantCare.IAM.Domain.Interfaces;
using PlantCare.IAM.Infrastructure.Data;
using System.Security.Cryptography;
using System.Text;

namespace PlantCare.IAM.Infrastructure.Repositories;

public class UserRepository : IUserRepository
{
    private readonly IAMDbContext _context;
    private readonly DbSet<User> _dbSet;

    public UserRepository(IAMDbContext context)
    {
        _context = context;
        _dbSet = context.Set<User>();
    }

    public async Task<User?> GetByIdAsync(long id)
    {
        return await _dbSet.FirstOrDefaultAsync(u => u.Id == id);
    }

    public async Task<User?> GetByEmailAsync(string email)
    {
        return await _dbSet.FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower());
    }

    public async Task<IEnumerable<User>> GetAllAsync()
    {
        return await _dbSet.ToListAsync();
    }

    public async Task<User> AddAsync(User user)
    {
        await _dbSet.AddAsync(user);
        return user;
    }

    public Task UpdateAsync(User user)
    {
        _dbSet.Update(user);
        return Task.CompletedTask;
    }

    public async Task<int> GetTotalCountAsync()
    {
        return await _dbSet.CountAsync();
    }
}

public class VerificationCodeRepository : IVerificationCodeRepository
{
    private readonly IAMDbContext _context;
    private readonly DbSet<VerificationCode> _dbSet;

    public VerificationCodeRepository(IAMDbContext context)
    {
        _context = context;
        _dbSet = context.Set<VerificationCode>();
    }

    public async Task<VerificationCode> AddAsync(VerificationCode verificationCode)
    {
        await _dbSet.AddAsync(verificationCode);
        return verificationCode;
    }

    public async Task<VerificationCode?> GetValidCodeAsync(long userId, string code, VerificationCodeType type)
    {
        var activeCode = await GetActiveCodeAsync(userId, type);
        if (activeCode == null) return null;

        if (CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(activeCode.Code),
            Encoding.UTF8.GetBytes(code)))
        {
            return activeCode;
        }

        await IncrementFailedAttemptsAsync(activeCode);
        return null;
    }

    public async Task<VerificationCode?> GetActiveCodeAsync(long userId, VerificationCodeType type)
    {
        return await _dbSet.FirstOrDefaultAsync(v =>
            v.UserId == userId &&
            v.Type == type &&
            !v.IsUsed &&
            v.ExpiredAt > DateTime.UtcNow &&
            (v.LockedUntil == null || v.LockedUntil <= DateTime.UtcNow));
    }

    public async Task MarkAsUsedAsync(VerificationCode verificationCode)
    {
        verificationCode.IsUsed = true;
        await _context.SaveChangesAsync();
    }

    public async Task InvalidatePreviousCodesAsync(long userId, VerificationCodeType type)
    {
        var codes = await _dbSet.Where(v =>
            v.UserId == userId &&
            v.Type == type &&
            !v.IsUsed).ToListAsync();

        foreach (var code in codes)
        {
            code.IsUsed = true;
        }
        await _context.SaveChangesAsync();
    }

    public async Task IncrementFailedAttemptsAsync(VerificationCode verificationCode)
    {
        verificationCode.FailedAttempts++;
        if (verificationCode.FailedAttempts >= 5)
        {
            verificationCode.LockedUntil = DateTime.UtcNow.AddMinutes(15);
        }
        await _context.SaveChangesAsync();
    }

    public async Task ResetFailedAttemptsAsync(VerificationCode verificationCode)
    {
        verificationCode.FailedAttempts = 0;
        verificationCode.LockedUntil = null;
        await _context.SaveChangesAsync();
    }
}

public class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly IAMDbContext _context;
    private readonly DbSet<RefreshToken> _dbSet;

    public RefreshTokenRepository(IAMDbContext context)
    {
        _context = context;
        _dbSet = context.Set<RefreshToken>();
    }

    public async Task<RefreshToken?> GetByTokenAsync(string token)
    {
        return await _dbSet.FirstOrDefaultAsync(r => r.Token == token);
    }

    public async Task<RefreshToken> AddAsync(RefreshToken refreshToken)
    {
        await _dbSet.AddAsync(refreshToken);
        return refreshToken;
    }

    public async Task RevokeTokenAsync(string token)
    {
        var refreshToken = await _dbSet.FirstOrDefaultAsync(r => r.Token == token);
        if (refreshToken != null)
        {
            refreshToken.IsRevoked = true;
            await _context.SaveChangesAsync();
        }
    }

    public async Task RevokeAllUserTokensAsync(long userId)
    {
        var tokens = await _dbSet.Where(r => r.UserId == userId && !r.IsRevoked).ToListAsync();
        foreach (var token in tokens)
        {
            token.IsRevoked = true;
        }
        await _context.SaveChangesAsync();
    }
}
