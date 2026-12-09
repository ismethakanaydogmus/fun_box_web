using System.Text.Json;
using FunBox.Api.Common;
using FunBox.Api.Rooms;
using Microsoft.Extensions.Time.Testing;

namespace FunBox.Api.Tests;

public class RoomManagerTests
{
    private readonly FakeTimeProvider _time = new(DateTimeOffset.Parse("2026-12-08T12:00:00Z"));
    private readonly RoomManager _rooms;

    public RoomManagerTests() => _rooms = new RoomManager(_time, [new FakeGameModule()]);

    private static UserDto U(string name) => new(Guid.NewGuid(), name, 1234, new AvatarDto("none", null));

    private Room RoomWith(params UserDto[] users)
    {
        var room = _rooms.Create(users[0]);
        foreach (var u in users) Assert.Equal(JoinResult.Ok, _rooms.Join(room.Code, u));
        return room;
    }

    [Fact]
    public void Create_CodeIsEightDigits_AndUniqueAcross1000Rooms()
    {
        var codes = Enumerable.Range(0, 1000).Select(_ => _rooms.Create(U("h")).Code).ToList();

        Assert.All(codes, c => Assert.Matches("^[1-9][0-9]{7}$", c));
        Assert.Equal(1000, codes.Distinct().Count());
    }

    [Fact]
    public void Join_UnknownCode_NotFound() => Assert.Equal(JoinResult.NotFound, _rooms.Join("12345678", U("a")));

    [Fact]
    public void Join_21stPlayer_Full()
    {
        var room = _rooms.Create(U("h0")); // host holds seat 1
        for (var i = 1; i < RoomManager.Capacity; i++) Assert.Equal(JoinResult.Ok, _rooms.Join(room.Code, U($"p{i}")));
        Assert.Equal(RoomManager.Capacity, room.Players.Count);

        Assert.Equal(JoinResult.Full, _rooms.Join(room.Code, U("late")));
    }

    [Fact]
    public void Join_AlreadyInside_KeepsSingleSeat()
    {
        var h = U("h");
        var room = RoomWith(h);

        Assert.Equal(JoinResult.Ok, _rooms.Join(room.Code, h));
        Assert.Single(room.Players);
    }

    [Fact]
    public void HostLeaves_OwnershipGoesToEarliestJoinedConnected()
    {
        var (h, a, b) = (U("h"), U("a"), U("b"));
        var room = RoomWith(h, a);
        _time.Advance(TimeSpan.FromSeconds(1));
        _rooms.Join(room.Code, b);

        _rooms.Leave(room.Code, h.Id);

        Assert.Equal(a.Id, room.HostId);
        Assert.DoesNotContain(room.Players, p => p.User.Id == h.Id);
    }

    [Fact]
    public void HostLeaves_SkipsDisconnectedForConnected()
    {
        var (h, a, b) = (U("h"), U("a"), U("b"));
        var room = RoomWith(h, a);
        _time.Advance(TimeSpan.FromSeconds(1));
        _rooms.Join(room.Code, b);
        _rooms.SetConnected(room.Code, a.Id, false);

        _rooms.Leave(room.Code, h.Id);

        Assert.Equal(b.Id, room.HostId);
    }

    [Fact]
    public void Reconnect_WithinHold_KeepsSeatAndHost()
    {
        var (h, a) = (U("h"), U("a"));
        var room = RoomWith(h, a);
        _rooms.SetConnected(room.Code, h.Id, false);

        _time.Advance(TimeSpan.FromSeconds(119));
        _rooms.Sweep();
        _rooms.SetConnected(room.Code, h.Id, true);
        _time.Advance(TimeSpan.FromMinutes(5));
        _rooms.Sweep();

        Assert.Equal(h.Id, room.HostId);
        Assert.True(room.Players.Single(p => p.User.Id == h.Id).Connected);
    }

    [Fact]
    public void Disconnected_After2Min_RemovedAndHostTransferred()
    {
        var (h, a) = (U("h"), U("a"));
        var room = RoomWith(h, a);
        _rooms.SetConnected(room.Code, h.Id, false);

        _time.Advance(TimeSpan.FromMinutes(2));
        var result = _rooms.Sweep();

        Assert.Equal(a.Id, room.HostId);
        Assert.Single(room.Players);
        Assert.Null(_rooms.RoomOf(h.Id));
        Assert.Contains(room, result.Changed);
    }

    [Fact]
    public void EmptyRoom_ClosedAfter5Min_NotBefore()
    {
        var h = U("h");
        var room = RoomWith(h);
        _rooms.SetConnected(room.Code, h.Id, false);

        _time.Advance(TimeSpan.FromSeconds(299));
        _rooms.Sweep();
        Assert.NotNull(_rooms.Get(room.Code));

        _time.Advance(TimeSpan.FromSeconds(1));
        var result = _rooms.Sweep();

        Assert.Null(_rooms.Get(room.Code));
        Assert.Contains(result.Closed, c => c.Code == room.Code);
        Assert.Equal(JoinResult.NotFound, _rooms.Join(room.Code, U("x")));
    }

    [Fact]
    public void CreatedRoom_NeverJoined_ClosedAfter5Min()
    {
        var room = _rooms.Create(U("h"));

        _time.Advance(TimeSpan.FromMinutes(5));
        _rooms.Sweep();

        Assert.Null(_rooms.Get(room.Code));
    }

    [Fact]
    public void SelectGame_NonHost_Rejected()
    {
        var (h, a) = (U("h"), U("a"));
        var room = RoomWith(h, a);

        Assert.False(_rooms.SelectGame(room.Code, a.Id, "fake"));
        Assert.Null(room.SelectedGame);
    }

    [Fact]
    public void SelectGame_UnknownKey_Rejected()
    {
        var h = U("h");
        var room = RoomWith(h);
        Assert.False(_rooms.SelectGame(room.Code, h.Id, "chess"));
    }

    [Fact]
    public void StartGame_CreatesSession_PhasePlaying()
    {
        var (h, a) = (U("h"), U("a"));
        var room = RoomWith(h, a);
        _rooms.SelectGame(room.Code, h.Id, "fake");

        var error = _rooms.StartGame(room.Code, h.Id);

        Assert.Null(error);
        Assert.Equal("playing", room.Phase);
        Assert.NotNull(room.Session);
        Assert.False(_rooms.SelectGame(room.Code, h.Id, "fake")); // not while playing
    }

    [Fact]
    public void StartGame_ModuleRejects_ReturnsMessage_StaysInLobby()
    {
        var h = U("h");
        var room = RoomWith(h);
        _rooms.SelectGame(room.Code, h.Id, "fake");

        var error = _rooms.StartGame(room.Code, h.Id);

        Assert.Equal("En az 2 oyuncu gerekli.", error);
        Assert.Equal("lobby", room.Phase);
    }

    [Fact]
    public void EndGame_ReturnsToLobby_KeepsSelectedGame()
    {
        var (h, a) = (U("h"), U("a"));
        var room = RoomWith(h, a);
        _rooms.SelectGame(room.Code, h.Id, "fake");
        _rooms.StartGame(room.Code, h.Id);

        Assert.Equal("Oyunu yalnızca oda sahibi bitirebilir.", _rooms.EndGame(room.Code, a.Id));
        Assert.Null(_rooms.EndGame(room.Code, h.Id));

        Assert.Equal("lobby", room.Phase);
        Assert.Null(room.Session);
        Assert.Equal("fake", room.SelectedGame);
    }

    [Fact]
    public void StartGame_ByNonHost_ReturnsMessage()
    {
        var (h, a) = (U("h"), U("a"));
        var room = RoomWith(h, a);
        _rooms.SelectGame(room.Code, h.Id, "fake");

        Assert.Equal("Oyunu yalnızca oda sahibi başlatabilir.", _rooms.StartGame(room.Code, a.Id));
        Assert.Equal("lobby", room.Phase);
    }

    [Fact]
    public void EndGame_NoGame_ReturnsMessage()
    {
        var h = U("h");
        var room = RoomWith(h);
        Assert.Equal("Oyun yok.", _rooms.EndGame(room.Code, h.Id));
    }

    [Fact]
    public void FinishedSession_PhaseFinished()
    {
        var (h, a) = (U("h"), U("a"));
        var room = RoomWith(h, a);
        _rooms.SelectGame(room.Code, h.Id, "fake");
        _rooms.StartGame(room.Code, h.Id);

        ((FakeGameModule.FakeSession)room.Session!).IsFinished = true;

        Assert.Equal("finished", room.Phase);
    }

    [Fact]
    public void JoinAnotherRoom_LeavesPrevious()
    {
        var (h1, h2, a) = (U("h1"), U("h2"), U("a"));
        var r1 = RoomWith(h1, a);
        var r2 = RoomWith(h2);

        _rooms.Join(r2.Code, a);

        Assert.Equal(r2.Code, _rooms.RoomOf(a.Id));
        Assert.DoesNotContain(r1.Players, p => p.User.Id == a.Id);
    }

    [Fact]
    public void ViewFor_IncludesHostFlagAndPerUserGameView()
    {
        var (h, a) = (U("h"), U("a"));
        var room = RoomWith(h, a);
        _rooms.SelectGame(room.Code, h.Id, "fake");
        _rooms.StartGame(room.Code, h.Id);

        var view = room.ViewFor(a.Id);

        Assert.Equal(room.Code, view.Code);
        Assert.True(view.Players.Single(p => p.User.Id == h.Id).IsHost);
        Assert.False(view.Players.Single(p => p.User.Id == a.Id).IsHost);
        Assert.Equal(a.Id, ((Dictionary<string, object>)view.Game!)["me"]);
    }

    private Room PlayingRoom()
    {
        var (h, a) = (U("h"), U("a"));
        var room = RoomWith(h, a);
        _rooms.SelectGame(room.Code, h.Id, "fake");
        Assert.Null(_rooms.StartGame(room.Code, h.Id));
        return room;
    }

    private static JsonElement P(object o) => JsonSerializer.SerializeToElement(o);

    [Fact]
    public async Task TickGames_ReturnsOnlyRoomsWhoseSessionChanged()
    {
        var (changed, quiet) = (PlayingRoom(), PlayingRoom());
        await changed.Session!.HandleAsync(changed.HostId, "tickme", P(new { }));

        Assert.Equal([changed], _rooms.TickGames());
        Assert.Empty(_rooms.TickGames());
        Assert.NotNull(quiet.Session);
    }

    [Fact]
    public async Task GameMemory_SurvivesEndGameAndRestart()
    {
        var room = PlayingRoom();
        await room.Session!.HandleAsync(room.HostId, "remember", P(new { value = "takımlar" }));

        Assert.Null(_rooms.EndGame(room.Code, room.HostId));
        Assert.Null(_rooms.StartGame(room.Code, room.HostId));

        Assert.Equal("takımlar", room.GameMemory["fake"]);
    }

    [Fact]
    public async Task CreateRacingJoin_NeverLeavesASeatOutsideTheUsersRoom()
    {
        for (var i = 0; i < 300; i++)
        {
            var host = U("h");
            var other = _rooms.Create(host);
            var me = U("me");
            using var go = new Barrier(2);
            var join = Task.Run(() => { go.SignalAndWait(); _rooms.Join(other.Code, me); });
            var create = Task.Run(() => { go.SignalAndWait(); _rooms.Create(me); });
            await Task.WhenAll(join, create);

            var mine = _rooms.RoomOf(me.Id);
            Assert.DoesNotContain(other.Players, p => p.User.Id == me.Id && mine != other.Code);
        }
    }

    private Room Playing(string action)
    {
        var (h, a) = (U("h"), U("a"));
        var room = RoomWith(h, a);
        Assert.True(_rooms.SelectGame(room.Code, h.Id, "fake"));
        Assert.Null(_rooms.StartGame(room.Code, h.Id));
        room.Session!.HandleAsync(h.Id, action, default).GetAwaiter().GetResult();
        return room;
    }

    [Fact]
    public void TickGames_OneFailingGame_DoesNotStopTheOthers()
    {
        Playing("tickthrow");
        var healthy = Playing("tickme");

        Assert.Contains(healthy, _rooms.TickGames());
    }

    [Fact]
    public async Task TickAndSweep_SkipARoomThatIsBusy_InsteadOfWaiting()
    {
        var busy = Playing("tickme");
        var healthy = Playing("tickme");
        await busy.Gate.WaitAsync(); // e.g. a turn action waiting on the database
        try
        {
            var ticked = await Task.Run(_rooms.TickGames).WaitAsync(TimeSpan.FromSeconds(2));
            Assert.Equal([healthy], ticked);
            await Task.Run(_rooms.Sweep).WaitAsync(TimeSpan.FromSeconds(2));
        }
        finally
        {
            busy.Gate.Release();
        }
        Assert.Contains(busy, _rooms.TickGames()); // its turn comes on the next tick
    }

    [Fact]
    public void SelectGame_NullKey_False()
    {
        var h = U("h");
        var room = RoomWith(h);
        Assert.False(_rooms.SelectGame(room.Code, h.Id, null!));
    }
}
