namespace FunBox.Api.Data;

/// <summary>A Kim Daha Muhtemel question a user has seen; keeps questions from repeating for the same group.</summary>
public class SeenQuestion
{
    public Guid UserId { get; set; }
    public int QuestionId { get; set; }
    public DateTimeOffset SeenAt { get; set; }
}
