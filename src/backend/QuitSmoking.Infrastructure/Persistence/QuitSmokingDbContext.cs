using Microsoft.EntityFrameworkCore;
using QuitSmoking.Domain.Users;

namespace QuitSmoking.Infrastructure.Persistence;

public sealed class QuitSmokingDbContext : DbContext
{
    public QuitSmokingDbContext(DbContextOptions<QuitSmokingDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Email)
                .HasMaxLength(320)
                .IsRequired();

            entity.Property(x => x.NormalizedEmail)
                .HasMaxLength(320)
                .IsRequired();

            entity.Property(x => x.PasswordHash)
                .IsRequired();

            entity.Property(x => x.TimeZone)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.CreatedAtUtc)
                .IsRequired();

            entity.HasIndex(x => x.NormalizedEmail)
                .IsUnique();
        });
    }
}
