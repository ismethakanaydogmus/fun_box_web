using System.Text;
using System.Text.Json;

namespace FunBox.Api.Games.CizGecir;

/// <summary>
/// Checks a drawing sent by a player: <c>{"ops":[...]}</c> on an 800×800 canvas, where each op is a stroke
/// <c>{"t":"s","c","w","p":[x,y,...]}</c>, a fill <c>{"t":"f","c","x","y"}</c> or a clear <c>{"t":"c"}</c>.
/// </summary>
public static class CizGecirDrawing
{
    public const int Size = 800, Colors = 18, Widths = 4, MaxOps = 3000, MaxPoints = 60_000, MaxBytes = 256 * 1024;
    public const string Unreadable = "Çizim okunamadı.", TooBig = "Çizim çok büyük.";

    /// <returns>null if valid, with <paramref name="json"/> rewritten from the known fields only; otherwise a Turkish message.</returns>
    public static string? Validate(JsonElement drawing, out string json)
    {
        json = "";
        if (drawing.GetRawText().Length > MaxBytes) return TooBig;
        if (drawing.ValueKind != JsonValueKind.Object || !OnlyFields(drawing, "ops")
            || !drawing.TryGetProperty("ops", out var ops) || ops.ValueKind != JsonValueKind.Array) return Unreadable;
        if (ops.GetArrayLength() > MaxOps) return TooBig;

        var buffer = new MemoryStream();
        using (var w = new Utf8JsonWriter(buffer))
        {
            w.WriteStartObject();
            w.WriteStartArray("ops");
            var points = 0;
            foreach (var op in ops.EnumerateArray())
            {
                if (op.ValueKind != JsonValueKind.Object || !op.TryGetProperty("t", out var t) || t.ValueKind != JsonValueKind.String) return Unreadable;
                w.WriteStartObject();
                switch (t.GetString())
                {
                    case "s":
                        if (!OnlyFields(op, "t", "c", "w", "p") || !Int(op, "c", Colors - 1, out var c) || !Int(op, "w", Widths - 1, out var width)
                            || !op.TryGetProperty("p", out var p) || p.ValueKind != JsonValueKind.Array) return Unreadable;
                        var n = p.GetArrayLength();
                        if (n < 2 || n % 2 != 0) return Unreadable;
                        points += n / 2;
                        if (points > MaxPoints) return TooBig;
                        w.WriteString("t", "s");
                        w.WriteNumber("c", c);
                        w.WriteNumber("w", width);
                        w.WriteStartArray("p");
                        foreach (var v in p.EnumerateArray())
                        {
                            if (!Coord(v, out var xy)) return Unreadable;
                            w.WriteNumberValue(xy);
                        }
                        w.WriteEndArray();
                        break;
                    case "f":
                        if (!OnlyFields(op, "t", "c", "x", "y") || !Int(op, "c", Colors - 1, out var fc)
                            || !Int(op, "x", Size, out var x) || !Int(op, "y", Size, out var y)) return Unreadable;
                        w.WriteString("t", "f");
                        w.WriteNumber("c", fc);
                        w.WriteNumber("x", x);
                        w.WriteNumber("y", y);
                        break;
                    case "c":
                        if (!OnlyFields(op, "t")) return Unreadable;
                        w.WriteString("t", "c");
                        break;
                    default:
                        return Unreadable;
                }
                w.WriteEndObject();
            }
            w.WriteEndArray();
            w.WriteEndObject();
        }
        json = Encoding.UTF8.GetString(buffer.ToArray());
        return null;
    }

    /// <summary>True if the drawing has nothing on it after its last clear.</summary>
    public static bool IsBlank(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var blank = true;
        foreach (var op in doc.RootElement.GetProperty("ops").EnumerateArray()) blank = op.GetProperty("t").GetString() == "c";
        return blank;
    }

    private static bool OnlyFields(JsonElement o, params string[] names) => o.EnumerateObject().All(p => names.Contains(p.Name));

    private static bool Int(JsonElement o, string name, int max, out int value)
    {
        value = 0;
        return o.TryGetProperty(name, out var v) && Coord(v, out value) && value <= max;
    }

    private static bool Coord(JsonElement v, out int value)
    {
        value = 0;
        return v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out value) && value is >= 0 and <= Size;
    }
}
