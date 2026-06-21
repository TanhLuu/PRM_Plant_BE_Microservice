using Microsoft.EntityFrameworkCore;
using PlantCare.IAM.Domain.Entities;
using PlantCare.IAM.Domain.Interfaces;
using PlantCare.IAM.Infrastructure.Data;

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
        return await _dbSet.Where(u => u.IsActive).ToListAsync();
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
        return await _dbSet.CountAsync(u => u.IsActive);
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
