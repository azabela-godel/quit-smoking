using Microsoft.EntityFrameworkCore;
using QuitSmoking.Domain.CollectionWindows;
using QuitSmoking.Domain.QuitPlans;
using QuitSmoking.Domain.QuitWindows;
using QuitSmoking.Domain.Relapses;
using QuitSmoking.Domain.SmokingEvents;
using QuitSmoking.Domain.Users;

namespace QuitSmoking.Infrastructure.Persistence;

public sealed class QuitSmokingDbContext : DbContext
{
    public QuitSmokingDbContext(DbContextOptions<QuitSmokingDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<SmokingEvent> SmokingEvents => Set<SmokingEvent>();
    public DbSet<CollectionWindow> CollectionWindows => Set<CollectionWindow>();
    public DbSet<QuitWindow> QuitWindows => Set<QuitWindow>();
    public DbSet<QuitPlan> QuitPlans => Set<QuitPlan>();
    public DbSet<QuitPlanTask> QuitPlanTasks => Set<QuitPlanTask>();
    public DbSet<RelapseEvent> RelapseEvents => Set<RelapseEvent>();
    public DbSet<PlanAdjustment> PlanAdjustments => Set<PlanAdjustment>();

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

        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.ToTable("refresh_tokens");
            entity.HasKey(x => x.Id);

            entity.Property(x => x.TokenHash)
                .HasMaxLength(128)
                .IsRequired();

            entity.Property(x => x.ExpiresAtUtc)
                .IsRequired();

            entity.Property(x => x.CreatedAtUtc)
                .IsRequired();

            entity.Property(x => x.RevokedAtUtc);

            entity.HasIndex(x => x.TokenHash)
                .IsUnique();

            entity.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SmokingEvent>(entity =>
        {
            entity.ToTable("smoking_events");
            entity.HasKey(x => x.Id);

            entity.Property(x => x.UserId)
                .IsRequired();

            entity.Property(x => x.EventTimeUtc)
                .IsRequired();

            entity.Property(x => x.Count)
                .IsRequired();

            entity.Property(x => x.CreatedAtUtc)
                .IsRequired();

            entity.HasIndex(x => x.UserId);
            entity.HasIndex(x => new { x.UserId, x.EventTimeUtc });

            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CollectionWindow>(entity =>
        {
            entity.ToTable("collection_windows");
            entity.HasKey(x => x.Id);

            entity.Property(x => x.UserId)
                .IsRequired();

            entity.Property(x => x.StartDate)
                .IsRequired();

            entity.Property(x => x.EndDate)
                .IsRequired();

            entity.Property(x => x.CreatedAtUtc)
                .IsRequired();

            entity.HasIndex(x => x.UserId);
            entity.HasIndex(x => new { x.UserId, x.CreatedAtUtc });

            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<QuitWindow>(entity =>
        {
            entity.ToTable("quit_windows");
            entity.HasKey(x => x.Id);

            entity.Property(x => x.UserId)
                .IsRequired();

            entity.Property(x => x.StartDate)
                .IsRequired();

            entity.Property(x => x.EndDate)
                .IsRequired();

            entity.Property(x => x.CreatedAtUtc)
                .IsRequired();

            entity.HasIndex(x => x.UserId);
            entity.HasIndex(x => new { x.UserId, x.CreatedAtUtc });

            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<QuitPlan>(entity =>
        {
            entity.ToTable("quit_plans");
            entity.HasKey(x => x.Id);

            entity.Property(x => x.UserId)
                .IsRequired();

            entity.Property(x => x.Version)
                .IsRequired();

            entity.Property(x => x.StartDate)
                .IsRequired();

            entity.Property(x => x.EndDate)
                .IsRequired();

            entity.Property(x => x.Title)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(x => x.Description)
                .HasMaxLength(2000);

            entity.Property(x => x.Status)
                .IsRequired();

            entity.Property(x => x.CreatedAtUtc)
                .IsRequired();

            entity.Property(x => x.AcceptedAtUtc);

            entity.HasIndex(x => x.UserId);
            entity.HasIndex(x => new { x.UserId, x.Version });
            entity.HasIndex(x => new { x.UserId, x.Status });

            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(x => x.Tasks)
                .WithOne()
                .HasForeignKey(x => x.QuitPlanId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<QuitPlanTask>(entity =>
        {
            entity.ToTable("quit_plan_tasks");
            entity.HasKey(x => x.Id);

            entity.Property(x => x.QuitPlanId)
                .IsRequired();

            entity.Property(x => x.Title)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(x => x.Description)
                .HasMaxLength(1000);

            entity.Property(x => x.ScheduledDate)
                .IsRequired();

            entity.Property(x => x.DayNumber)
                .IsRequired();

            entity.Property(x => x.Category)
                .HasMaxLength(50);

            entity.Property(x => x.Status)
                .IsRequired();

            entity.Property(x => x.CreatedAtUtc)
                .IsRequired();

            entity.Property(x => x.CompletedAtUtc);

            entity.HasIndex(x => x.QuitPlanId);
            entity.HasIndex(x => new { x.QuitPlanId, x.ScheduledDate });
            entity.HasIndex(x => new { x.QuitPlanId, x.Status });
        });

        modelBuilder.Entity<RelapseEvent>(entity =>
        {
            entity.ToTable("relapse_events");
            entity.HasKey(x => x.Id);

            entity.Property(x => x.UserId)
                .IsRequired();

            entity.Property(x => x.RelapseTimeUtc)
                .IsRequired();

            entity.Property(x => x.Note)
                .HasMaxLength(1000);

            entity.Property(x => x.CreatedAtUtc)
                .IsRequired();

            entity.HasIndex(x => x.UserId);
            entity.HasIndex(x => new { x.UserId, x.RelapseTimeUtc });

            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PlanAdjustment>(entity =>
        {
            entity.ToTable("plan_adjustments");
            entity.HasKey(x => x.Id);

            entity.Property(x => x.PreviousPlanId)
                .IsRequired();

            entity.Property(x => x.NewPlanId)
                .IsRequired();

            entity.Property(x => x.TriggerType)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(x => x.Reason)
                .HasMaxLength(500)
                .IsRequired();

            entity.Property(x => x.CreatedAtUtc)
                .IsRequired();

            entity.HasIndex(x => x.PreviousPlanId);
            entity.HasIndex(x => x.NewPlanId);

            entity.HasOne<QuitPlan>()
                .WithMany()
                .HasForeignKey(x => x.PreviousPlanId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<QuitPlan>()
                .WithMany()
                .HasForeignKey(x => x.NewPlanId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
