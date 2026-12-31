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

    public Task RemoveAsync(User user)
    {
        _dbSet.Remove(user);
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
        var active = await _dbSet
            .Where(v => v.UserId == userId && v.Type == type && !v.IsUsed && v.ExpiredAt > DateTime.UtcNow)
            .OrderByDescending(v => v.CreatedAt)
            .FirstOrDefaultAsync();
        if (active == null) return null;

        // Count the attempt before comparing, in one statement, so parallel guesses cannot exceed the limit.
        var counted = await _dbSet
            .Where(v => v.Id == active.Id && v.FailedAttempts < VerificationCode.MaxAttempts)
            .ExecuteUpdateAsync(s => s.SetProperty(v => v.FailedAttempts, v => v.FailedAttempts + 1));
        if (counted == 0) return null;

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(active.Code),
            Encoding.UTF8.GetBytes(code))
            ? active
            : null;
    }

    public Task<bool> WasSentSinceAsync(long userId, VerificationCodeType type, DateTime since) =>
        _dbSet.AnyAsync(v => v.UserId == userId && v.Type == type && v.CreatedAt > since);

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

    public Task<RefreshToken?> GetByHashAsync(string tokenHash) =>
        _dbSet.AsNoTracking().FirstOrDefaultAsync(r => r.Token == tokenHash);

    public async Task<RefreshToken> AddAsync(RefreshToken refreshToken)
    {
        await _dbSet.AddAsync(refreshToken);
        return refreshToken;
    }

    public async Task<bool> RevokeAsync(string tokenHash) =>
        await _dbSet
            .Where(r => r.Token == tokenHash && !r.IsRevoked)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.IsRevoked, true)) > 0;

    public async Task RevokeAllUserTokensAsync(long userId)
    {
        await _dbSet
            .Where(r => r.UserId == userId && !r.IsRevoked)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.IsRevoked, true));
    }
}
