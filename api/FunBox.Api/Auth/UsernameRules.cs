using System.Globalization;
using System.Text.RegularExpressions;

namespace FunBox.Api.Auth;

public static partial class UsernameRules
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    [GeneratedRegex(@"^[a-zA-ZçğıöşüÇĞİÖŞÜ0-9_]{3,20}\z")]
    private static partial Regex Pattern();

    public static bool IsValid(string? name) => name is not null && Pattern().IsMatch(name);

    public static string Normalize(string name) => name.ToLower(Tr);
}
