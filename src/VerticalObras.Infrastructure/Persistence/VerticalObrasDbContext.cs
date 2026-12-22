using Microsoft.EntityFrameworkCore;
using VerticalObras.Domain;

namespace VerticalObras.Infrastructure.Persistence;

public sealed class VerticalObrasDbContext(DbContextOptions<VerticalObrasDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.ToTable("UserRoles");
            entity.HasKey(role => role.UserRoleId);
            entity.Property(role => role.UserRoleId).ValueGeneratedOnAdd();
            entity.Property(role => role.Name).HasMaxLength(100).IsRequired();
            entity.Property(role => role.Description).HasMaxLength(250);
            entity.Property(role => role.IsActive).IsRequired();
            entity.Property(role => role.CreatedAt).IsRequired();
            entity.HasIndex(role => role.Name).IsUnique();
            entity.HasData(
                new
                {
                    UserRoleId = 1,
                    Name = "Administrator",
                    Description = "Acesso administrativo",
                    IsActive = true,
                    CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                },
                new
                {
                    UserRoleId = 2,
                    Name = "User",
                    Description = "Acesso padrão",
                    IsActive = true,
                    CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                });
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users");
            entity.HasKey(user => user.CodeUser);
            entity.Property(user => user.CodeUser).ValueGeneratedNever();
            entity.Property(user => user.Name).HasMaxLength(150).IsRequired();
            entity.Property(user => user.Email).HasMaxLength(200).IsRequired();
            entity.Property(user => user.UserName).HasColumnName("User").HasMaxLength(100).IsRequired();
            entity.Property(user => user.PasswordHash).HasMaxLength(500).IsRequired();
            entity.Property(user => user.UserRoleId).IsRequired();
            entity.Property(user => user.CreatedAt).IsRequired();
            entity.HasIndex(user => user.Email).IsUnique();
            entity.HasIndex(user => user.UserName).IsUnique();
            entity.HasOne(user => user.UserRole)
                .WithMany(role => role.Users)
                .HasForeignKey(user => user.UserRoleId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();
        });
    }
}
