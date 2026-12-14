using Microsoft.EntityFrameworkCore;
using Workout_Tracker.Models;

namespace Workout_Tracker
{
    public class WorkoutTrackerDb : DbContext
    {
        public WorkoutTrackerDb(DbContextOptions<WorkoutTrackerDb> options) : base(options) { }
        public DbSet<Workouts> Workouts { get; set; }
        public DbSet<Categories> Categories { get; set; }
        public DbSet<MuscleGroups> MuscleGroups { get; set; }
        public DbSet<Users> Users { get; set; }
        public DbSet<Exercises> Exercises { get; set; }
        public DbSet<WorkoutSets> WorkoutSets { get; set; }
        public DbSet<RefreshTokens> RefreshTokens { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<Workouts>(e =>
            {
                e.ToTable("Workouts");
                e.Property(w => w.Version).IsRowVersion();
                e.HasIndex(w => new { w.userId, w.DateStart });
                e.HasIndex(w => new { w.userId, w.Id });
            });

            modelBuilder.Entity<RefreshTokens>(e =>
            {
                e.ToTable("RefreshTokens");
                e.HasIndex(r => r.TokenHash).IsUnique();
                e.HasIndex(r => r.FamilyId);
            });

            modelBuilder.Entity<Categories>().ToTable("Categories");
            modelBuilder.Entity<MuscleGroups>().ToTable("MuscleGroups");
            modelBuilder.Entity<Users>().ToTable("Users");
            modelBuilder.Entity<Exercises>().ToTable("Exercises");
            modelBuilder.Entity<WorkoutSets>().ToTable("WorkoutSets")
                    .HasIndex(w => new { w.WorkoutId, w.ExerciseId });
        }
    }
}
