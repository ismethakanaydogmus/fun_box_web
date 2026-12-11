using System.Security.Cryptography;
using System.Text.Json;
using FunBox.Api.Common;

namespace FunBox.Api.Games.CizGecir;

/// <summary>
/// One Çiz Geçir game. "setup" (host picks pace and length) → "playing" (everyone works at once, step by step: write,
/// draw, describe, draw, …, each on the next album) → "album" (the host reveals every album step by step) → "finished".
/// Everything lives in memory; every call happens under the room gate. Drawings stay here and are handed out by
/// <see cref="AssetFor"/> only to whoever may see them.
/// </summary>
/// <param name="hostId">The room's current host, read on every call.</param>
/// <param name="players">Who is in the room right now, with their connection.</param>
/// <param name="remembered">Settings from this room's previous game of this kind, if any.</param>
/// <param name="remember">Saves the settings to the room when the game begins.</param>
/// <param name="order">Puts the players in play order; defaults to a random shuffle.</param>
/// <param name="random">Gives 0..n−1, for ideas.</param>
public sealed class CizGecirSession(
    Func<Guid> hostId,
    Func<IReadOnlyList<CizPlayer>> players,
    TimeProvider time,
    CizSettings? remembered,
    Action<CizSettings> remember,
    Func<IReadOnlyList<UserDto>, List<UserDto>>? order = null,
    Func<int, int>? random = null) : IGameSession
{
    public const int MinPlayers = 3;
    public static readonly TimeSpan Grace = TimeSpan.FromSeconds(3);
    private static readonly string[] Paces = ["hizli", "normal", "yavas", "suresiz"], Lengths = ["tam", "kisa"];
    private const string HostOnly = "Bunu yalnızca oda sahibi yapabilir.", StepOver = "Bu adım bitti.";
    private const string DrawHere = "Bu adımda çizim yapılır.", WriteHere = "Bu adımda yazı yazılır.";

    private readonly Func<int, int> _random = random ?? RandomNumberGenerator.GetInt32;
    private readonly Func<IReadOnlyList<UserDto>, List<UserDto>> _order = order ?? Shuffle;
    private CizSettings _settings = remembered ?? CizSettings.Default;
    private string _gameId = "";

    private readonly List<UserDto> _players = [];
    private int _steps, _step;
    private DateTimeOffset? _deadline;
    /// <summary>Album a was started by player a; entry k of it was made in step k.</summary>
    private readonly List<List<Entry>> _albums = [];
    private readonly Dictionary<Guid, Submission> _subs = [];
    private readonly HashSet<Guid> _done = [];
    private readonly Dictionary<Guid, string> _ideas = [];
    private readonly Dictionary<string, Drawing> _drawings = [];
    private int _drawingSeq;
    private int _showAlbum, _revealed;

    /// <summary>A refused action can still change the game (the step closed); the next tick must broadcast that.</summary>
    private bool _unbroadcast;

    public string Stage { get; private set; } = "setup";
    public bool IsFinished => Stage == "finished";

    private DateTimeOffset Now => time.GetUtcNow();
    private int N => _players.Count;
    private string Kind => KindOf(_step);

    private static string KindOf(int step) => step == 0 ? "write" : step % 2 == 1 ? "draw" : "describe";

    public async Task<string?> HandleAsync(Guid userId, string action, JsonElement payload)
    {
        await Task.CompletedTask;
        if (IsFinished) return "Oyun bitti.";
        var changed = Sync() | Expire();
        var error = action switch
        {
            "settings" => Settings(userId, payload),
            "begin" => Begin(userId),
            "submit" => Submit(userId, payload),
            "edit" => Edit(userId, payload),
            "idea" => Idea(userId, payload),
            "endStep" => EndStep(userId, payload),
            "next" => Next(userId, payload),
            _ => "Bilinmeyen hamle.",
        };
        if (error is not null && changed) _unbroadcast = true;
        return error;
    }

    public bool Tick()
    {
        var changed = Sync() | Expire() | _unbroadcast;
        _unbroadcast = false;
        return changed;
    }

    public void OnPlayerConnectionChanged(Guid userId, bool connected) { }

    // ---------- setup ----------

    private string? Settings(Guid userId, JsonElement payload)
    {
        if (userId != hostId()) return HostOnly;
        if (Stage != "setup") return "Oyun başladı.";
        var pace = Str(payload, "pace");
        var length = Str(payload, "length");
        if (!Paces.Contains(pace) || !Lengths.Contains(length)) return "Geçersiz ayar.";
        _settings = new CizSettings(pace!, length!);
        return null;
    }

    private string? Begin(Guid userId)
    {
        if (userId != hostId()) return HostOnly;
        if (Stage != "setup") return "Oyun başladı.";
        var connected = players().Where(p => p.Connected).Select(p => p.User).ToList();
        if (connected.Count < MinPlayers) return "En az 3 kişi gerekli.";

        _players.AddRange(_order(connected));
        _steps = _settings.Length == "tam" ? N : Math.Min(N, Math.Max(3, (N + 1) / 2));
        for (var a = 0; a < N; a++) _albums.Add([]);
        _gameId = RandomNumberGenerator.GetHexString(8, lowercase: true);
        remember(_settings);
        Stage = "playing";
        StartStep(0);
        return null;
    }

    // ---------- a step ----------

    private void StartStep(int step)
    {
        _step = step;
        _subs.Clear();
        _done.Clear();
        _ideas.Clear();
        _deadline = Duration(Kind) is { } d ? Now + d : null;
    }

    private TimeSpan? Duration(string kind)
    {
        var normal = kind == "draw" ? 90 : 40;
        return _settings.Pace switch
        {
            "hizli" => TimeSpan.FromSeconds(normal / 2.0),
            "yavas" => TimeSpan.FromSeconds(normal * 2),
            "suresiz" => null,
            _ => TimeSpan.FromSeconds(normal),
        };
    }

    /// <summary>The step's player check: null if this user may act in the current step.</summary>
    private string? CanAct(Guid userId, JsonElement payload)
    {
        if (Stage == "setup") return "Oyun başlamadı.";
        if (!_players.Any(p => p.Id == userId)) return "Bu oyunda oynamıyorsun.";
        if (Stage != "playing" || Int(payload, "step") != _step) return StepOver;
        return null;
    }

    private string? Submit(Guid userId, JsonElement payload)
    {
        if (CanAct(userId, payload) is { } error) return error;
        var hasText = payload.TryGetProperty("text", out var text);
        var hasDrawing = payload.TryGetProperty("drawing", out var drawing);
        Submission sub;
        if (Kind == "draw")
        {
            if (!hasDrawing) return DrawHere;
            if (CizGecirDrawing.Validate(drawing, out var json) is { } bad) return bad;
            // Unique across games: the web client caches drawings by id for as long as the page is open.
            var id = $"{_gameId}-{++_drawingSeq}";
            _drawings[id] = new Drawing(userId, json);
            sub = new Submission(null, id, CizGecirDrawing.IsBlank(json));
        }
        else
        {
            if (!hasText || text.ValueKind != JsonValueKind.String) return hasDrawing ? WriteHere : "Bir şey yaz.";
            var clean = CizGecirText.Clean(text.GetString()!);
            if (clean.Length == 0) return "Bir şey yaz.";
            if (clean.Length > CizGecirText.MaxLength) return $"En fazla {CizGecirText.MaxLength} karakter.";
            sub = new Submission(clean, null, false);
        }
        if (_subs.TryGetValue(userId, out var old) && old.DrawingId is { } oldId) _drawings.Remove(oldId);
        _subs[userId] = sub;
        _done.Add(userId);
        if (EveryoneDone()) CloseStep();
        return null;
    }

    private string? Edit(Guid userId, JsonElement payload)
    {
        if (CanAct(userId, payload) is { } error) return error;
        _done.Remove(userId);
        return null;
    }

    private string? Idea(Guid userId, JsonElement payload)
    {
        if (CanAct(userId, payload) is { } error) return error;
        if (Kind != "write") return Kind == "draw" ? DrawHere : "Fikir yalnızca ilk adımda.";
        var all = CizGecirIdeas.All;
        var i = _random(all.Length);
        if (_ideas.TryGetValue(userId, out var current) && all[i] == current) i = (i + 1) % all.Length;
        _ideas[userId] = all[i];
        return null;
    }

    private string? EndStep(Guid userId, JsonElement payload)
    {
        if (userId != hostId()) return HostOnly;
        if (CanAct(userId, payload) is { } error && error != "Bu oyunda oynamıyorsun.") return error;
        if (_deadline is null || _deadline > Now) _deadline = Now;
        return null;
    }

    /// <summary>Everyone in the room who could still act has pressed "Bitti" (and at least one connected player has).</summary>
    private bool EveryoneDone()
    {
        var here = players().ToDictionary(p => p.User.Id, p => p.Connected);
        var waiting = _players.Where(p => here.GetValueOrDefault(p.Id) && !_done.Contains(p.Id));
        var anyDone = _players.Any(p => here.GetValueOrDefault(p.Id) && _done.Contains(p.Id));
        return anyDone && !waiting.Any();
    }

    /// <summary>
    /// Catches up with who is in the room: with fewer than two players left the rest of the game is skipped to the album,
    /// and a step whose last awaited player left ends now.
    /// </summary>
    private bool Sync()
    {
        if (Stage != "playing") return false;
        var here = players().Select(p => p.User.Id).ToHashSet();
        if (_players.Count(p => here.Contains(p.Id)) < 2)
        {
            while (Stage == "playing") CloseStep();
            return true;
        }
        if (!EveryoneDone()) return false;
        CloseStep();
        return true;
    }

    /// <summary>Closes the step once its time and the grace period have run out.</summary>
    private bool Expire()
    {
        if (Stage != "playing" || _deadline is not { } d || Now < d + Grace) return false;
        CloseStep();
        return true;
    }

    private void CloseStep()
    {
        for (var i = 0; i < N; i++)
        {
            var user = _players[i];
            var album = _albums[AlbumOf(i, _step)];
            var sub = _subs.GetValueOrDefault(user.Id);
            var kind = Kind == "draw" ? "drawing" : "text";
            if (sub is null || sub.Blank)
            {
                if (sub?.DrawingId is { } blankId) _drawings.Remove(blankId);
                if (_step == 0)
                    album.Add(new Entry(user.Id, kind, CizGecirIdeas.All[_random(CizGecirIdeas.All.Length)], null, false, true));
                else
                    album.Add(new Entry(user.Id, kind, null, null, true, false));
            }
            else album.Add(new Entry(user.Id, kind, sub.Text, sub.DrawingId, false, false));
        }
        if (_step + 1 < _steps) StartStep(_step + 1);
        else
        {
            Stage = "album";
            _showAlbum = 0;
            _revealed = 1;
            _deadline = null;
            _subs.Clear();
            _done.Clear();
        }
    }

    // ---------- the album ----------

    private string? Next(Guid userId, JsonElement payload)
    {
        if (userId != hostId()) return HostOnly;
        if (Stage != "album") return "Albüm gösterimi başlamadı.";
        if (Int(payload, "album") != _showAlbum || Int(payload, "revealed") != _revealed) return "Zaten açıldı.";
        if (_revealed < _steps) _revealed++;
        else if (_showAlbum + 1 < N) (_showAlbum, _revealed) = (_showAlbum + 1, 1);
        else Stage = "finished";
        return null;
    }

    /// <summary>The album player i works on in step k.</summary>
    private int AlbumOf(int i, int k) => ((i - k) % N + N) % N;

    // ---------- views ----------

    public object? ViewFor(Guid userId)
    {
        var playing = Stage == "playing";
        var me = _players.FindIndex(p => p.Id == userId);
        return new CizView(
            _gameId,
            Stage,
            userId == hostId(),
            me >= 0,
            _settings,
            [.. _players],
            Stage == "setup" ? [.. players().Where(p => p.Connected).Select(p => p.User)] : [],
            _step,
            _steps,
            playing ? Kind : null,
            playing && _deadline is { } d ? (int)Math.Max(0, (d - Now).TotalMilliseconds) : null,
            playing && me >= 0 ? TaskFor(me) : null,
            playing ? [.. _players.Where(p => _done.Contains(p.Id)).Select(p => p.Id)] : [],
            Stage == "album" ? new ShowView(_showAlbum, N, _players[_showAlbum].Id, _revealed, _steps,
                [.. _albums[_showAlbum].Take(_revealed).Select(e => e.ToView())]) : null,
            IsFinished ? [.. _albums.Select((entries, a) => new AlbumView(_players[a].Id, [.. entries.Select(e => e.ToView())]))] : null);
    }

    private MyTask TaskFor(int i)
    {
        var user = _players[i].Id;
        var sub = _subs.GetValueOrDefault(user);
        EntryView? prompt = null;
        bool redo = false, skipped = false;
        if (_step > 0)
        {
            var album = _albums[AlbumOf(i, _step)];
            var last = album.FindLastIndex(e => !e.Empty);
            prompt = album[last].ToView();
            skipped = album[^1].Empty;
            redo = (Kind == "draw") == (prompt.Kind == "drawing");
        }
        return new MyTask(Kind, prompt, redo, skipped, _done.Contains(user), sub?.Text, sub?.DrawingId, _ideas.GetValueOrDefault(user));
    }

    public object? AssetFor(Guid userId, string id)
    {
        if (!_drawings.TryGetValue(id, out var drawing)) return null;
        if (drawing.Author != userId && !MaySee(userId, id)) return null;
        return JsonDocument.Parse(drawing.Json).RootElement.Clone();
    }

    private bool MaySee(Guid userId, string id)
    {
        switch (Stage)
        {
            case "playing":
                var me = _players.FindIndex(p => p.Id == userId);
                return me >= 0 && _step > 0 && TaskFor(me).Prompt?.DrawingId == id;
            case "album":
                return _albums.Take(_showAlbum).Any(a => a.Any(e => e.DrawingId == id))
                    || _albums[_showAlbum].Take(_revealed).Any(e => e.DrawingId == id);
            case "finished":
                return _albums.Any(a => a.Any(e => e.DrawingId == id));
            default:
                return false;
        }
    }

    // ---------- helpers ----------

    private static string? Str(JsonElement p, string name) =>
        p.ValueKind == JsonValueKind.Object && p.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static int? Int(JsonElement p, string name) =>
        p.ValueKind == JsonValueKind.Object && p.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var i) ? i : null;

    private static List<UserDto> Shuffle(IReadOnlyList<UserDto> users)
    {
        var list = users.ToList();
        for (var i = list.Count - 1; i > 0; i--)
        {
            var j = RandomNumberGenerator.GetInt32(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
        return list;
    }

    private sealed record Submission(string? Text, string? DrawingId, bool Blank);

    private sealed record Drawing(Guid Author, string Json);

    private sealed record Entry(Guid Author, string Kind, string? Text, string? DrawingId, bool Empty, bool Suggested)
    {
        public EntryView ToView() => new(Author, Kind, Text, DrawingId, Empty, Suggested);
    }
}
