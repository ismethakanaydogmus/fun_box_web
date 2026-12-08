using System.Collections.Concurrent;
using FunBox.Api.Common;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;

namespace FunBox.Api.Tests;

/// <summary>Test SignalR client that records every server push.</summary>
public sealed class HubClient : IAsyncDisposable
{
    public HubConnection Connection { get; }
    public ConcurrentQueue<RoomView> Rooms { get; } = new();
    public ConcurrentQueue<InviteDto> Invites { get; } = new();
    public ConcurrentQueue<(Guid user, string status)> Statuses { get; } = new();
    public ConcurrentQueue<FriendRequestDto> Requests { get; } = new();
    public ConcurrentQueue<string> Closed { get; } = new();
    public int ReplacedCount;

    private HubClient(HubConnection c)
    {
        Connection = c;
        c.On<RoomView>("RoomState", Rooms.Enqueue);
        c.On<InviteDto>("Invited", Invites.Enqueue);
        c.On<Guid, string>("FriendStatus", (u, s) => Statuses.Enqueue((u, s)));
        c.On<FriendRequestDto>("FriendRequest", Requests.Enqueue);
        c.On<string>("RoomClosed", Closed.Enqueue);
        c.On("Replaced", () => Interlocked.Increment(ref ReplacedCount));
    }

    public static async Task<HubClient> ConnectAsync(ApiFactory api, string token)
    {
        var conn = new HubConnectionBuilder()
            .WithUrl(new Uri(api.Server.BaseAddress, "/hubs/game"), o =>
            {
                o.HttpMessageHandlerFactory = _ => api.Server.CreateHandler();
                o.Transports = HttpTransportType.LongPolling;
                o.AccessTokenProvider = () => Task.FromResult<string?>(token);
            })
            .Build();
        var client = new HubClient(conn);
        await conn.StartAsync();
        return client;
    }

    public Task<T> Invoke<T>(string method, params object?[] args) => Connection.InvokeCoreAsync<T>(method, args);
    public Task Invoke(string method, params object?[] args) => Connection.InvokeCoreAsync(method, args);

    public static async Task<T> WaitFor<T>(Func<T?> probe, int timeoutMs = 5000) where T : class
    {
        var until = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        while (DateTime.UtcNow < until)
        {
            if (probe() is { } v) return v;
            await Task.Delay(20);
        }
        throw new TimeoutException("Beklenen mesaj gelmedi.");
    }

    public static async Task WaitUntil(Func<bool> cond, int timeoutMs = 5000) =>
        await WaitFor(() => cond() ? "ok" : null, timeoutMs);

    public RoomView? LastRoom => Rooms.LastOrDefault();

    public async ValueTask DisposeAsync() => await Connection.DisposeAsync();
}
