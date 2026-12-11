using System.Text.Json;
using FunBox.Api.Games.CizGecir;

namespace FunBox.Api.Tests;

public class CizGecirDrawingTests
{
    private static JsonElement J(string s) => JsonDocument.Parse(s).RootElement;

    private static string? Check(string s) => CizGecirDrawing.Validate(J(s), out _);

    [Fact]
    public void Valid_StrokeFillClear_RoundTrips()
    {
        var src = """{"ops":[{"t":"s","c":3,"w":1,"p":[0,0,800,800]},{"t":"f","c":17,"x":400,"y":10},{"t":"c"}]}""";
        Assert.Null(CizGecirDrawing.Validate(J(src), out var json));
        Assert.Equal(src, json);
        Assert.Null(Check("""{"ops":[]}"""));
    }

    [Theory]
    [InlineData("""{"ops":[{"t":"s","c":18,"w":1,"p":[1,1]}]}""")]
    [InlineData("""{"ops":[{"t":"s","c":1,"w":4,"p":[1,1]}]}""")]
    [InlineData("""{"ops":[{"t":"s","c":1,"w":1,"p":[1,1,2]}]}""")]
    [InlineData("""{"ops":[{"t":"s","c":1,"w":1,"p":[]}]}""")]
    [InlineData("""{"ops":[{"t":"s","c":1,"w":1,"p":[1,801]}]}""")]
    [InlineData("""{"ops":[{"t":"s","c":1,"w":1,"p":[1,-1]}]}""")]
    [InlineData("""{"ops":[{"t":"s","c":1,"w":1,"p":[1.5,1]}]}""")]
    [InlineData("""{"ops":[{"t":"f","c":1,"x":900,"y":1}]}""")]
    [InlineData("""{"ops":[{"t":"z"}]}""")]
    [InlineData("""{"ops":[5]}""")]
    [InlineData("""{"ops":{}}""")]
    [InlineData("""[]""")]
    [InlineData("""{}""")]
    public void Rejects_BadColor_OddPoints_OutOfRange_UnknownType(string s) => Assert.Equal("Çizim okunamadı.", Check(s));

    [Theory]
    [InlineData("""{"ops":[{"t":"c","x":1}]}""")]
    [InlineData("""{"ops":[{"t":"f","c":1,"x":1,"y":1,"w":1}]}""")]
    [InlineData("""{"ops":[],"evil":1}""")]
    public void Rejects_ExtraFields(string s) => Assert.Equal("Çizim okunamadı.", Check(s));

    [Fact]
    public void Rejects_TooManyOps_TooManyPoints()
    {
        var ops = string.Join(",", Enumerable.Repeat("""{"t":"c"}""", 3001));
        Assert.Equal("Çizim çok büyük.", Check($$"""{"ops":[{{ops}}]}"""));
        var pts = string.Join(",", Enumerable.Repeat("1", 120_002));
        var stroke = $$"""{"t":"s","c":0,"w":0,"p":[{{pts}}]}""";
        Assert.Equal("Çizim çok büyük.", Check($$"""{"ops":[{{stroke}},{"t":"s","c":0,"w":0,"p":[1,1]}]}"""));
    }

    [Fact]
    public void Rejects_Over256KB()
    {
        var ops = string.Join(",", Enumerable.Repeat("""{"t":"s","c":0,"w":0,"p":[800,800,800,800,800,800,800,800,800,800,800,800,800,800,800,800,800,800,800,800]}""", 2999));
        Assert.True(ops.Length > 256 * 1024, ops.Length.ToString());
        Assert.Equal("Çizim çok büyük.", Check($$"""{"ops":[{{ops}}]}"""));
    }

    [Fact]
    public void IsBlank_NothingAfterLastClear()
    {
        Assert.True(CizGecirDrawing.IsBlank("""{"ops":[]}"""));
        Assert.True(CizGecirDrawing.IsBlank("""{"ops":[{"t":"f","c":1,"x":1,"y":1},{"t":"c"}]}"""));
        Assert.False(CizGecirDrawing.IsBlank("""{"ops":[{"t":"c"},{"t":"f","c":1,"x":1,"y":1}]}"""));
    }
}
