using Microsoft.EntityFrameworkCore;

namespace FunBox.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>(u =>
        {
            u.Property(x => x.Username).HasMaxLength(20);
            u.Property(x => x.UsernameNormalized).HasMaxLength(20);
            u.HasIndex(x => x.UsernameNormalized).IsUnique();
            u.HasIndex(x => x.Tag).IsUnique();
        });
    }
}
