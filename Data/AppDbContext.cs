using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using WorkoutCalendar.Models;

namespace WorkoutCalendar.Data;

/// <summary>
/// Application database context combining ASP.NET Core Identity with the Workouts table.
/// </summary>
public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Workout> Workouts => Set<Workout>();
    public DbSet<FoodEntry> FoodEntries { get; set; }
    public DbSet<BodyWeightEntry> BodyWeightEntries { get; set; }
    public DbSet<BodyDimensionEntry> BodyDimensionEntries { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // ---- Workouts configuration ----
        builder.Entity<Workout>(entity =>
        {
            entity.HasKey(w => w.Id);

            entity.Property(w => w.WorkoutDate)
                  .IsRequired();

            entity.Property(w => w.WorkoutType)
                  .HasConversion<string>()
                  .HasMaxLength(20);

            entity.Property(w => w.Notes)
                  .HasMaxLength(2000);

            // Composite index: (UserId, WorkoutDate)
            entity.HasIndex(w => new { w.UserId, w.WorkoutDate })
                  .HasDatabaseName("IX_Workouts_UserId_WorkoutDate");

            // Single-column index: WorkoutDate
            entity.HasIndex(w => w.WorkoutDate)
                  .HasDatabaseName("IX_Workouts_WorkoutDate");

            // Relationship to user
            entity.HasOne(w => w.User)
                  .WithMany()
                  .HasForeignKey(w => w.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // ---- FoodEntries configuration ----
        builder.Entity<FoodEntry>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.UserId, e.Date }).HasDatabaseName("IX_FoodEntries_UserId_Date");
            entity.HasOne(e => e.User).WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        // ---- BodyWeightEntries configuration ----
        builder.Entity<BodyWeightEntry>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.UserId, e.Date }).HasDatabaseName("IX_BodyWeightEntries_UserId_Date");
            entity.HasOne(e => e.User).WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        // ---- ApplicationUser configuration ----
        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(u => u.FullName)
                  .HasMaxLength(200);
        });
    }

    /// <summary>
    /// Seeds a default admin user and a small set of sample workouts.
    /// </summary>
    public static async Task SeedAsync(AppDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        if (context == null || userManager == null)
        {
            return;
        }

        await context.Database.MigrateAsync();

        const string adminEmail = "admin@workoutcalendar.local";
        const string adminPassword = "Admin@12345";

        var admin = await userManager.FindByEmailAsync(adminEmail);
        if (admin == null)
        {
            admin = new ApplicationUser
            {
                UserName = "admin",
                Email = adminEmail,
                EmailConfirmed = true,
                FullName = "Administrator",
                CreatedAt = DateTime.UtcNow
            };

            var result = await userManager.CreateAsync(admin, adminPassword);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    "Failed to seed admin user: " +
                    string.Join(", ", result.Errors.Select(e => e.Description)));
            }
        }

        // Seed sample workouts only if none exist for the admin.
        var hasWorkouts = await context.Workouts.AnyAsync(w => w.UserId == admin.Id);
        if (!hasWorkouts)
        {
            var today = DateTime.Today;
            var samples = new List<Workout>
            {
                new Workout
                {
                    UserId = admin.Id,
                    WorkoutDate = today.AddDays(-6),
                    WorkoutType = Models.Enums.WorkoutType.Running,
                    DistanceKm = 5.2,
                    DurationMinutes = 32,
                    CaloriesBurned = 410,
                    Notes = "Morning run, felt good.",
                    CreatedAt = DateTime.UtcNow
                },
                new Workout
                {
                    UserId = admin.Id,
                    WorkoutDate = today.AddDays(-4),
                    WorkoutType = Models.Enums.WorkoutType.Gym,
                    DurationMinutes = 60,
                    CaloriesBurned = 350,
                    Notes = "Upper body push day.",
                    CreatedAt = DateTime.UtcNow
                },
                new Workout
                {
                    UserId = admin.Id,
                    WorkoutDate = today.AddDays(-2),
                    WorkoutType = Models.Enums.WorkoutType.Cycling,
                    DistanceKm = 22.5,
                    DurationMinutes = 75,
                    CaloriesBurned = 520,
                    Notes = "Evening ride around the lake.",
                    CreatedAt = DateTime.UtcNow
                },
                new Workout
                {
                    UserId = admin.Id,
                    WorkoutDate = today,
                    WorkoutType = Models.Enums.WorkoutType.Yoga,
                    DurationMinutes = 45,
                    CaloriesBurned = 180,
                    Notes = "Vinyasa flow.",
                    CreatedAt = DateTime.UtcNow
                }
            };

            context.Workouts.AddRange(samples);
            await context.SaveChangesAsync();
        }
    }
}
