using Microsoft.EntityFrameworkCore;
using PlantCare.IAM.Application.Interfaces;
using PlantCare.IAM.Domain.Interfaces;
using PlantCare.IAM.Infrastructure.Data;
using PlantCare.IAM.Infrastructure.Repositories;

namespace PlantCare.IAM.Infrastructure;

public class UnitOfWork : IUnitOfWork
{
    private readonly IAMDbContext _context;
    private IUserRepository? _users;
    private IRefreshTokenRepository? _refreshTokens;
    private IVerificationCodeRepository? _verificationCodes;

    public UnitOfWork(IAMDbContext context)
    {
        _context = context;
    }

    public IUserRepository Users => _users ??= new UserRepository(_context);
    public IRefreshTokenRepository RefreshTokens => _refreshTokens ??= new RefreshTokenRepository(_context);
    public IVerificationCodeRepository VerificationCodes => _verificationCodes ??= new VerificationCodeRepository(_context);

    public async Task<int> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync();
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}
