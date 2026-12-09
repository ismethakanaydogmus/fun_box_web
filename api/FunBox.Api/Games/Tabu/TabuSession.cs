using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using FunBox.Api.Common;

namespace FunBox.Api.Games.Tabu;

/// <summary>
/// One Tabu game. Stage "setup": teams, colors and settings. Then "ready" (last turn's summary, next narrator says ready)
/// and "turn" (the card, the clock) alternate until the game is "finished". All calls happen under the room gate.
/// </summary>
/// <param name="hostId">The room's current host, read on every call (the host can change mid-game).</param>
/// <param name="players">Who is in the room right now, in join order, with their connection.</param>
/// <param name="remembered">Teams and settings from this room's previous Tabu game, if any.</param>
/// <param name="remember">Saves teams and settings to the room when the game begins.</param>
public sealed partial class TabuSession : IGameSession
{
    public static readonly string[] Palette = ["brick", "felt", "mustard", "plum", "sea", "olive"];
    public static readonly int[] TurnSecondOptions = [30, 45, 60, 90, 120];
    public const int MaxTeams = 4, MinTeams = 2, MinPlayers = 4, MinPerTeam = 2, MaxNameLength = 16;
    private const string HostOnly = "Bunu yalnızca oda sahibi yapabilir.";

    private static readonly HashSet<string> SetupActions =
        ["joinTeam", "moveTeam", "randomize", "addTeam", "removeTeam", "renameTeam", "colorTeam", "settings", "begin"];

    private sealed class Team(string name, string color, List<Guid> members)
    {
        public string Name = name;
        public string Color = color;
        public readonly List<Guid> Members = members;
        public int Score;
        public int Cursor; // index of this team's next narrator in Members
    }

    private readonly Func<Guid> _hostId;
    private readonly Func<IReadOnlyList<TabuPlayer>> _players;
    private readonly ITabuCardSource _cards;
    private readonly TimeProvider _time;
    private readonly Action<TabuMemory> _remember;
    private readonly List<Team> _teams;
    private readonly Dictionary<Guid, UserDto> _profiles = [];
    private TabuSettings _settings;

    public TabuSession(Func<Guid> hostId, Func<IReadOnlyList<TabuPlayer>> players, ITabuCardSource cards, TimeProvider time,
        TabuMemory? remembered, Action<TabuMemory> remember)
    {
        (_hostId, _players, _cards, _time, _remember) = (hostId, players, cards, time, remember);
        var present = Present();
        _teams = remembered is { Teams.Count: >= MinTeams } m
            ? [.. m.Teams.Take(MaxTeams).Select(t => new Team(t.Name, t.Color, [.. t.Members.Where(present.Contains).Distinct()]))]
            : [new Team("Takım 1", Palette[0], []), new Team("Takım 2", Palette[1], [])];
        _settings = remembered?.Settings ?? new TabuSettings(60, 3, "score", 30);
    }

    public string Stage { get; private set; } = "setup";
    public bool IsFinished => Stage == "finished";

    public async Task<string?> HandleAsync(Guid userId, string action, JsonElement payload)
    {
        if (IsFinished) return "Oyun bitti.";
        if (Player(userId) is not { } me) return "Odada değilsin.";
        _profiles[userId] = me.User;
        if (!SetupActions.Contains(action)) return await HandleTurnAsync(userId, action, payload);
        if (Stage != "setup") return "Takımlar kilitlendi.";
        if (action != "joinTeam" && userId != _hostId()) return HostOnly;
        return action switch
        {
            "joinTeam" => WithTeam(payload, t => Assign(userId, t)),
            "moveTeam" => GuidProp(payload, "user") is { } u && Player(u) is not null
                ? WithTeam(payload, t => Assign(u, t))
                : "Oyuncu bulunamadı.",
            "randomize" => Randomize(),
            "addTeam" => AddTeam(),
            "removeTeam" => WithTeam(payload, RemoveTeam),
            "renameTeam" => WithTeam(payload, t => Rename(t, StrProp(payload, "name"))),
            "colorTeam" => WithTeam(payload, t => Recolor(t, StrProp(payload, "color"))),
            "settings" => ChangeSettings(payload),
            _ => Begin(),
        };
    }

    public object? ViewFor(Guid userId)
    {
        var present = Present();
        var teams = _teams.Select(t => new TeamView(t.Name, t.Color, [.. t.Members.Where(present.Contains).Select(Profile)], t.Score)).ToList();
        var assigned = _teams.SelectMany(t => t.Members).ToHashSet();
        var unassigned = _players().Where(p => !assigned.Contains(p.User.Id)).Select(p => p.User).ToList();
        return new TabuView(Stage, userId == _hostId(), teams, unassigned, _settings, Round,
            TurnViewFor(userId), ReadyViewFor(userId), FinishedViewFor(userId));
    }

    private TabuPlayer? Player(Guid id) => _players().FirstOrDefault(p => p.User.Id == id);
    private HashSet<Guid> Present() => [.. _players().Select(p => p.User.Id)];
    private UserDto Profile(Guid id) => Player(id)?.User ?? _profiles.GetValueOrDefault(id) ?? new UserDto(id, "?", 0, new AvatarDto("none", null));

    private string? WithTeam(JsonElement payload, Func<Team, string?> action) =>
        IntProp(payload, "team") is { } i && i >= 0 && i < _teams.Count ? action(_teams[i]) : "Takım bulunamadı.";

    private string? Assign(Guid userId, Team team)
    {
        foreach (var t in _teams) t.Members.Remove(userId);
        team.Members.Add(userId);
        return null;
    }

    private string? Randomize()
    {
        var everyone = _players().Select(p => p.User.Id).ToArray();
        RandomNumberGenerator.Shuffle<Guid>(everyone);
        // Shuffle the teams too, so the bigger team isn't always the first one.
        var order = Enumerable.Range(0, _teams.Count).ToArray();
        RandomNumberGenerator.Shuffle<int>(order);
        foreach (var t in _teams) t.Members.Clear();
        for (var i = 0; i < everyone.Length; i++) _teams[order[i % _teams.Count]].Members.Add(everyone[i]);
        return null;
    }

    private string? AddTeam()
    {
        if (_teams.Count >= MaxTeams) return "En fazla 4 takım olabilir.";
        var color = Palette.First(c => _teams.All(t => t.Color != c));
        _teams.Add(new Team($"Takım {_teams.Count + 1}", color, []));
        return null;
    }

    private string? RemoveTeam(Team team)
    {
        if (_teams.Count <= MinTeams) return "En az 2 takım gerekli.";
        _teams.Remove(team);
        return null;
    }

    private static string? Rename(Team team, string? name)
    {
        try { name = name?.Trim().Normalize(); } // NFC; throws on a lone surrogate
        catch (ArgumentException) { return BadNameChars; }
        if (string.IsNullOrEmpty(name) || name.Length > MaxNameLength) return "Takım adı 1–16 karakter olmalı.";
        if (!IsPlainText(name)) return BadNameChars;
        team.Name = name;
        return null;
    }

    private string? Recolor(Team team, string? color)
    {
        if (color is null || !Palette.Contains(color) || _teams.Any(t => t != team && t.Color == color)) return "Bu renk kullanılamaz.";
        team.Color = color;
        return null;
    }

    private string? ChangeSettings(JsonElement p)
    {
        if (IntProp(p, "turnSeconds") is not { } seconds || !TurnSecondOptions.Contains(seconds)
            || IntProp(p, "passes") is not (>= 0 and <= 5) || IntProp(p, "target") is not { } target
            || StrProp(p, "goal") switch { "score" => target is < 10 or > 100, "rounds" => target is < 1 or > 20, _ => true })
            return "Geçersiz ayar.";
        _settings = new TabuSettings(seconds, IntProp(p, "passes")!.Value, StrProp(p, "goal")!, target);
        return null;
    }

    private string? Begin()
    {
        var present = Present();
        var sizes = _teams.Select(t => t.Members.Count(present.Contains)).ToList();
        if (sizes.Sum() < MinPlayers || sizes.Any(s => s < MinPerTeam)) return "En az 4 kişi ve her takımda en az 2 kişi gerekli.";
        foreach (var t in _teams)
        {
            t.Members.RemoveAll(id => !present.Contains(id));
            foreach (var id in t.Members) _profiles[id] = Profile(id);
        }
        _remember(new TabuMemory([.. _teams.Select(t => new TabuTeam(t.Name, t.Color, [.. t.Members]))], _settings));
        StartGame();
        return null;
    }

    private const string BadNameChars = "Takım adında görünmez ya da üst üste binen karakter olamaz.";

    /// <summary>
    /// No control or format characters (bidi overrides, zero-width spaces), except the zero-width joiner emoji use,
    /// and at most two combining marks in a row, so a name can't flip or smear the text around it.
    /// </summary>
    private static bool IsPlainText(string s)
    {
        var marks = 0;
        foreach (var r in s.EnumerateRunes())
        {
            var cat = Rune.GetUnicodeCategory(r);
            if (cat == UnicodeCategory.Control || (cat == UnicodeCategory.Format && r.Value != 0x200D)) return false;
            marks = cat is UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark or UnicodeCategory.SpacingCombiningMark ? marks + 1 : 0;
            if (marks > 2) return false;
        }
        return true;
    }

    private static int? IntProp(JsonElement p, string name) =>
        p.ValueKind == JsonValueKind.Object && p.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var i) ? i : null;

    private static string? StrProp(JsonElement p, string name) =>
        p.ValueKind == JsonValueKind.Object && p.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static Guid? GuidProp(JsonElement p, string name) =>
        p.ValueKind == JsonValueKind.Object && p.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String && v.TryGetGuid(out var g) ? g : null;
}
