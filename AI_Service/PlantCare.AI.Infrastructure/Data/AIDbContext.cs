using Microsoft.EntityFrameworkCore;
using PlantCare.AI.Domain.Entities;

namespace PlantCare.AI.Infrastructure.Data;

public class AIDbContext : DbContext
{
    public const string Schema = "ai";

    public AIDbContext(DbContextOptions<AIDbContext> options) : base(options)
    {
    }

    public DbSet<ChatHistory> ChatHistories => Set<ChatHistory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<ChatHistory>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Role).IsRequired().HasMaxLength(20);
            entity.Property(e => e.Content).HasColumnType("text");
            entity.Property(e => e.CreatedAt).HasColumnType("timestamp with time zone");
            entity.HasIndex(e => e.UserId);
        });
    }
}
