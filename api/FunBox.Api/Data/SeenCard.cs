namespace FunBox.Api.Data;

/// <summary>A Tabu card a user has seen; keeps cards from repeating for the same group, even across server restarts.</summary>
public class SeenCard
{
    public Guid UserId { get; set; }
    public int CardId { get; set; }
    public DateTimeOffset SeenAt { get; set; }
}
