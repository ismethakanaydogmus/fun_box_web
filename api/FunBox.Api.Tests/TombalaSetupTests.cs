using System.Text.Json;
using FunBox.Api.Common;
using FunBox.Api.Games.Tombala;
using Microsoft.Extensions.Time.Testing;

namespace FunBox.Api.Tests;

/// <summary>Builds a Tombala session over an in-memory "room" (host + members) for direct rule tests.</summary>
public class TombalaTable
{
    public Dictionary<Guid, UserDto> Members { get; } = [];
    public FakeTimeProvider Time { get; } = new(DateTimeOffset.Parse("2026-12-09T20:00:00Z"));
    public UserDto Host { get; set; }
    public TombalaSession Session { get; }

    public TombalaTable(int[]? drawOrder = null)
    {
        Host = Add("host");
        Session = new TombalaSession(() => Host.Id, id => Members.GetValueOrDefault(id), Time, drawOrder);
    }

    public UserDto Add(string name)
    {
        var u = new UserDto(Guid.NewGuid(), name, 1000 + Members.Count, new AvatarDto("none", null));
        Members[u.Id] = u;
        return u;
    }

    public Task<string?> Act(UserDto u, string action, object? payload = null) =>
        Session.HandleAsync(u.Id, action, JsonSerializer.SerializeToElement(payload ?? new { }));

    public TombalaView View(UserDto u) => (TombalaView)Session.ViewFor(u.Id)!;
}

public class TombalaSetupTests
{
    [Fact]
    public async Task AddCard_UpToSix_ThenRejects()
    {
        var t = new TombalaTable();
        var a = t.Add("a");
        for (var i = 0; i < 6; i++) Assert.Null(await t.Act(a, "addCard"));

        Assert.Equal("En fazla 6 kart alabilirsin.", await t.Act(a, "addCard"));
        Assert.Equal(6, t.View(a).MyCards.Count);
        Assert.Equal(6, t.View(a).MaxCards);
    }

    [Fact]
    public async Task RemoveCard_DropsIt()
    {
        var t = new TombalaTable();
        var a = t.Add("a");
        await t.Act(a, "addCard");
        await t.Act(a, "addCard");
        var second = t.View(a).MyCards[1];

        Assert.Null(await t.Act(a, "removeCard", new { index = 0 }));

        Assert.Equal([second.Rows], t.View(a).MyCards.Select(c => c.Rows));
    }

    [Fact]
    public async Task RenewCard_ReplacesWithDifferentCard()
    {
        var t = new TombalaTable();
        var a = t.Add("a");
        await t.Act(a, "addCard");
        var before = t.View(a).MyCards[0].Key;

        Assert.Null(await t.Act(a, "renewCard", new { index = 0 }));

        Assert.Single(t.View(a).MyCards);
        Assert.NotEqual(before, t.View(a).MyCards[0].Key);
    }

    [Fact]
    public async Task Cards_UniqueAcrossPlayers()
    {
        var t = new TombalaTable();
        var players = Enumerable.Range(0, 6).Select(i => t.Add("p" + i)).ToList();
        foreach (var p in players)
            for (var i = 0; i < 6; i++) await t.Act(p, "addCard");

        var keys = players.SelectMany(p => t.View(p).MyCards).Select(c => c.Key).ToList();
        Assert.Equal(36, keys.Distinct().Count());
    }

    [Fact]
    public async Task View_ShowsOnlyMyCards_AndOthersCounts()
    {
        var t = new TombalaTable();
        var (a, b) = (t.Add("a"), t.Add("b"));
        await t.Act(a, "addCard");
        await t.Act(a, "addCard");
        await t.Act(b, "addCard");

        var view = t.View(b);

        Assert.Equal("setup", view.Stage);
        Assert.Single(view.MyCards);
        Assert.Equal(2, view.Counts.Single(c => c.User.Id == a.Id).Cards);
        Assert.Equal(1, view.Counts.Single(c => c.User.Id == b.Id).Cards);
        Assert.Null(view.Drawing);
        Assert.False(view.IsHost);
        Assert.True(t.View(t.Host).IsHost);
    }

    [Fact]
    public async Task Begin_NonHost_Rejected()
    {
        var t = new TombalaTable();
        var a = t.Add("a");
        await t.Act(a, "addCard");

        Assert.Equal("Çekilişi oda sahibi başlatır.", await t.Act(a, "begin"));
        Assert.Equal("setup", t.Session.Stage);
    }

    [Fact]
    public async Task Begin_NoCards_ReturnsMessage()
    {
        var t = new TombalaTable();
        Assert.Equal("Başlamak için en az iki kişi kart almalı.", await t.Act(t.Host, "begin"));
    }

    [Fact]
    public async Task Begin_OneWithCards_NotEnough()
    {
        var t = new TombalaTable();
        var (a, b) = (t.Add("a"), t.Add("b"));
        await t.Act(a, "addCard");
        await t.Act(a, "addCard");
        Assert.Equal("Başlamak için en az iki kişi kart almalı.", await t.Act(t.Host, "begin"));
        Assert.Equal("setup", t.Session.Stage);
        await t.Act(b, "addCard");
        Assert.Null(await t.Act(t.Host, "begin"));
    }

    [Fact]
    public async Task Begin_IgnoresCardsOfPlayersWhoLeft()
    {
        var t = new TombalaTable();
        var (a, b, c) = (t.Add("a"), t.Add("b"), t.Add("c"));
        await t.Act(a, "addCard");
        await t.Act(b, "addCard");
        await t.Act(c, "addCard");
        t.Members.Remove(b.Id);

        Assert.Null(await t.Act(t.Host, "begin"));

        Assert.True(t.View(a).Drawing!.Participant);
        Assert.False(t.View(b).Drawing!.Participant);
        Assert.Equal("drawing", t.Session.Stage);
    }

    [Fact]
    public async Task CardActions_AfterBegin_Rejected()
    {
        var t = new TombalaTable();
        var a = t.Add("a");
        await t.Act(a, "addCard");
        await t.Act(t.Add("b"), "addCard");
        await t.Act(t.Host, "begin");

        Assert.Equal("Kartlar kilitlendi.", await t.Act(a, "addCard"));
        Assert.Equal("Kartlar kilitlendi.", await t.Act(a, "removeCard", new { index = 0 }));
    }

    [Fact]
    public async Task BadIndex_ReturnsMessage()
    {
        var t = new TombalaTable();
        var a = t.Add("a");
        await t.Act(a, "addCard");

        Assert.Equal("Kart bulunamadı.", await t.Act(a, "removeCard", new { index = 3 }));
        Assert.Equal("Kart bulunamadı.", await t.Act(a, "renewCard", new { index = -1 }));
        Assert.Equal("Kart bulunamadı.", await t.Act(a, "removeCard"));
        Assert.Equal("Kart bulunamadı.", await t.Act(a, "removeCard", new { index = "0" }));
        Assert.Equal("Kart bulunamadı.", await t.Act(a, "renewCard", new { index = 1.5 }));
    }

    [Fact]
    public async Task NonMember_Rejected()
    {
        var t = new TombalaTable();
        var stranger = new UserDto(Guid.NewGuid(), "x", 1, new AvatarDto("none", null));
        Assert.Equal("Odada değilsin.", await t.Act(stranger, "addCard"));
    }
}
