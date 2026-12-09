namespace FunBox.Api.Data;

/// <summary>A Kim Daha Muhtemel question ("Kim ...?").</summary>
public class MuhtemelQuestion
{
    public int Id { get; set; }
    public required string Category { get; set; }
    public required string Text { get; set; }
}
