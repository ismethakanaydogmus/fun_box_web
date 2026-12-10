namespace FunBox.Api.Data;

/// <summary>A Karışık Kelimeler word, lower case, 4–9 letters.</summary>
public class KarisikWord
{
    public int Id { get; set; }
    public required string Text { get; set; }
}
