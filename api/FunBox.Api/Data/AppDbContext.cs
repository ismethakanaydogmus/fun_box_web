using Microsoft.EntityFrameworkCore;

namespace FunBox.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<FriendRequest> FriendRequests => Set<FriendRequest>();
    public DbSet<Friendship> Friendships => Set<Friendship>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<FriendRequest>(r =>
        {
            r.HasIndex(x => new { x.FromId, x.ToId }).IsUnique();
            r.HasIndex(x => x.ToId);
            r.HasOne(x => x.From).WithMany().HasForeignKey(x => x.FromId).OnDelete(DeleteBehavior.Cascade);
            r.HasOne(x => x.To).WithMany().HasForeignKey(x => x.ToId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<Friendship>(f =>
        {
            f.HasKey(x => new { x.UserAId, x.UserBId });
            f.HasIndex(x => x.UserBId);
            f.HasOne(x => x.UserA).WithMany().HasForeignKey(x => x.UserAId).OnDelete(DeleteBehavior.Cascade);
            f.HasOne(x => x.UserB).WithMany().HasForeignKey(x => x.UserBId).OnDelete(DeleteBehavior.Cascade);
            f.ToTable(t => t.HasCheckConstraint("CK_Friendship_Order", "\"UserAId\" < \"UserBId\""));
        });
        b.Entity<User>(u =>
        {
            u.Property(x => x.Username).HasMaxLength(20);
            u.Property(x => x.UsernameNormalized).HasMaxLength(20);
            u.HasIndex(x => x.UsernameNormalized).IsUnique();
            u.HasIndex(x => x.Tag).IsUnique();
        });
    }
}
