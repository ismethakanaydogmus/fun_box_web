using Microsoft.EntityFrameworkCore;

namespace FunBox.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<FriendRequest> FriendRequests => Set<FriendRequest>();
    public DbSet<Friendship> Friendships => Set<Friendship>();
    public DbSet<TabuCard> TabuCards => Set<TabuCard>();
    public DbSet<SeenCard> SeenCards => Set<SeenCard>();
    public DbSet<MuhtemelQuestion> MuhtemelQuestions => Set<MuhtemelQuestion>();
    public DbSet<SeenQuestion> SeenQuestions => Set<SeenQuestion>();
    public DbSet<KarisikWord> KarisikWords => Set<KarisikWord>();
    public DbSet<SeenWord> SeenWords => Set<SeenWord>();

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
        b.Entity<TabuCard>(c =>
        {
            c.Property(x => x.Word).HasMaxLength(40);
            c.Property(x => x.Category).HasMaxLength(20);
            c.HasIndex(x => x.Word).IsUnique();
        });
        b.Entity<SeenCard>(s =>
        {
            s.HasKey(x => new { x.UserId, x.CardId });
            s.HasIndex(x => x.CardId);
            s.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            s.HasOne<TabuCard>().WithMany().HasForeignKey(x => x.CardId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<MuhtemelQuestion>(q =>
        {
            q.Property(x => x.Text).HasMaxLength(120);
            q.Property(x => x.Category).HasMaxLength(20);
            q.HasIndex(x => x.Text).IsUnique();
        });
        b.Entity<SeenQuestion>(s =>
        {
            s.HasKey(x => new { x.UserId, x.QuestionId });
            s.HasIndex(x => x.QuestionId);
            s.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            s.HasOne<MuhtemelQuestion>().WithMany().HasForeignKey(x => x.QuestionId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<KarisikWord>(w =>
        {
            w.Property(x => x.Text).HasMaxLength(9);
            w.HasIndex(x => x.Text).IsUnique();
        });
        b.Entity<SeenWord>(s =>
        {
            s.HasKey(x => new { x.UserId, x.WordId });
            s.HasIndex(x => x.WordId);
            s.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            s.HasOne<KarisikWord>().WithMany().HasForeignKey(x => x.WordId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<User>(u =>
        {
            u.Property(x => x.Username).HasMaxLength(20);
            u.Property(x => x.UsernameNormalized).HasMaxLength(20);
            u.HasIndex(x => x.UsernameNormalized).IsUnique();
            u.HasIndex(x => x.Tag); // not unique: the username is the unique key
        });
    }
}
