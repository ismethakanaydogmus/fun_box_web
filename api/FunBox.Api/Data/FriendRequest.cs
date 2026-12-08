namespace FunBox.Api.Data;

public class FriendRequest
{
    public Guid Id { get; set; }
    public Guid FromId { get; set; }
    public User From { get; set; } = null!;
    public Guid ToId { get; set; }
    public User To { get; set; } = null!;
    public DateTimeOffset CreatedAt { get; set; }
}
