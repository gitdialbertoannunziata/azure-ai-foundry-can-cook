using Microsoft.EntityFrameworkCore;
using GlobalAzure.Models;

namespace GlobalAzure.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<User> Users { get; set; }
    public DbSet<Speaker> Speakers { get; set; }
    public DbSet<Session> Sessions { get; set; }
    public DbSet<UserSession> UserSessions { get; set; }
    public DbSet<GlobalAzure.Models.OneTimePassword> OneTimePasswords { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure User
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(u => u.Id);
            entity.HasIndex(u => u.Email).IsUnique();
            entity.Property(u => u.Email).IsRequired().HasMaxLength(256);
        });

        // Configure Speaker
        modelBuilder.Entity<Speaker>(entity =>
        {
            entity.HasKey(s => s.Id);
            entity.Property(s => s.Name).IsRequired().HasMaxLength(200);
            entity.Property(s => s.Photo).HasMaxLength(500);
        });

        // Configure Session
        modelBuilder.Entity<Session>(entity =>
        {
            entity.HasKey(s => s.Id);
            entity.Property(s => s.Name).IsRequired().HasMaxLength(300);
            
            entity.HasOne(s => s.Speaker)
                .WithMany(sp => sp.Sessions)
                .HasForeignKey(s => s.SpeakerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Configure UserSession (many-to-many with counter)
        modelBuilder.Entity<UserSession>(entity =>
        {
            entity.HasKey(us => new { us.UserId, us.SessionId });
            
            entity.HasOne(us => us.User)
                .WithMany(u => u.UserSessions)
                .HasForeignKey(us => us.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            
            entity.HasOne(us => us.Session)
                .WithMany(s => s.UserSessions)
                .HasForeignKey(us => us.SessionId)
                .OnDelete(DeleteBehavior.Cascade);
            
            entity.Property(us => us.ChoiceCounter).HasDefaultValue(0);
        });

        // Configure OneTimePassword
        modelBuilder.Entity<OneTimePassword>(entity =>
        {
            entity.HasKey(o => o.Id);
            entity.HasIndex(o => o.Email);
            entity.HasIndex(o => o.Code).IsUnique();
            entity.Property(o => o.Email).IsRequired().HasMaxLength(256);
            entity.Property(o => o.Code).IsRequired().HasMaxLength(20);
        });
    }
}
