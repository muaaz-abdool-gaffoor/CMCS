using Microsoft.EntityFrameworkCore;
using CMCSPrototype.Models;

namespace CMCSPrototype.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Claim> Claims { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure User entity
            modelBuilder.Entity<User>(entity =>
            {
                entity.HasKey(e => e.UserId);
                entity.HasIndex(e => e.Email).IsUnique();

                entity.Property(e => e.HourlyRate)
                    .HasPrecision(18, 2);
            });

            // Configure Claim entity
            modelBuilder.Entity<Claim>(entity =>
            {
                entity.HasKey(e => e.ClaimId);

                entity.Property(e => e.HoursWorked)
                    .HasPrecision(18, 2);

                entity.Property(e => e.HourlyRate)
                    .HasPrecision(18, 2);

                entity.Property(e => e.TotalAmount)
                    .HasPrecision(18, 2);

                // Configure relationships
                entity.HasOne(e => e.Lecturer)
                    .WithMany(u => u.Claims)
                    .HasForeignKey(e => e.LecturerId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.VerifiedByUser)
                    .WithMany()
                    .HasForeignKey(e => e.VerifiedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.ApprovedByUser)
                    .WithMany()
                    .HasForeignKey(e => e.ApprovedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Seed initial HR user with plain text password
            modelBuilder.Entity<User>().HasData(
                new User
                {
                    UserId = 1,
                    FirstName = "System",
                    LastName = "Administrator",
                    Email = "hr@cmcs.com",
                    PasswordHash = "HR@2024",
                    Role = UserRoles.HR,
                    IsActive = true,
                    CreatedDate = DateTime.Now
                }
            );
        }
    }
}