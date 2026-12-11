using System.Text.RegularExpressions;
using FunBox.Api.Games.CizGecir;

namespace FunBox.Api.Tests;

public class CizGecirIdeasTests
{
    [Fact]
    public void Ideas_AtLeast200_Distinct_Short()
    {
        var all = CizGecirIdeas.All;
        Assert.True(all.Length >= 200, $"only {all.Length}");
        Assert.Equal(all.Length, all.Distinct().Count());
        foreach (var s in all)
        {
            Assert.InRange(s.Length, 1, 80);
            Assert.Equal(Regex.Replace(s.Trim(), @"\s+", " "), s);
        }
    }
}
