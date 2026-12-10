namespace FunBox.Api.Data;

/// <summary>A Karışık Kelimeler word a user has played; keeps words from repeating for the same group.</summary>
public class SeenWord
{
    public Guid UserId { get; set; }
    public int WordId { get; set; }
    public DateTimeOffset SeenAt { get; set; }
}
