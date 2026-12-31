using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using PlantCare.IAM.Domain.Entities;
using PlantCare.Shared.Domain.Enums;

namespace PlantCare.IAM.Infrastructure.Data;

public static class IAMDataSeeder
{
    // The Core service seeds sample plants for the user with this id.
    private const long DemoExpertId = 2;
    private const long DemoUserId = 3;

    /// <summary>
    /// Creates the first administrator from SeedAdmin:Email and SeedAdmin:Password, and the demo accounts
    /// when DemoData:Password is set. Existing accounts are never changed.
    /// </summary>
    public static async Task SeedAsync(IAMDbContext db, IConfiguration configuration)
    {
        await AddAsync(db, null, "Administrator", configuration["SeedAdmin:Email"],
            configuration["SeedAdmin:Password"], UserRole.Admin);

        var demoPassword = configuration["DemoData:Password"];
        await AddAsync(db, DemoExpertId, "Expert User", "expert@plantcare.com", demoPassword, UserRole.Expert);
        await AddAsync(db, DemoUserId, "Regular User", "user@plantcare.com", demoPassword, UserRole.User);
    }

    private static async Task AddAsync(
        IAMDbContext db, long? id, string fullName, string? email, string? password, UserRole role)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            return;

        if (await db.Users.AnyAsync(u => u.Email.ToLower() == email.ToLower() || u.Id == id))
            return;

        var user = new User
        {
            FullName = fullName,
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            Role = role
        };
        if (id is not null)
            user.Id = id.Value;

        db.Users.Add(user);
        await db.SaveChangesAsync();
    }
}
