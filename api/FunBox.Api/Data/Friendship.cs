namespace FunBox.Api.Data;

/// <summary>Undirected friendship, stored once with UserAId &lt; UserBId.</summary>
public class Friendship
{
    public Guid UserAId { get; set; }
    public User UserA { get; set; } = null!;
    public Guid UserBId { get; set; }
    public User UserB { get; set; } = null!;
    public DateTimeOffset CreatedAt { get; set; }

    public static (Guid a, Guid b) Order(Guid x, Guid y) => x.CompareTo(y) < 0 ? (x, y) : (y, x);
}
