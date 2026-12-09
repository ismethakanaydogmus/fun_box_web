namespace FunBox.Api.Data;

public class TabuCard
{
    public int Id { get; set; }
    public required string Word { get; set; }
    public required string Category { get; set; }
    public required string[] Forbidden { get; set; }
}
