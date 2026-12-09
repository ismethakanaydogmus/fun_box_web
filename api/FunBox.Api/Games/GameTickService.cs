using FunBox.Api.Realtime;
using FunBox.Api.Rooms;

namespace FunBox.Api.Games;

/// <summary>The game clock: once a second, lets timed games move on and broadcasts the rooms that changed.</summary>
public class GameTickService(RoomManager rooms, RoomBroadcaster broadcaster, TimeProvider time, ILogger<GameTickService> log) : BackgroundService
{
    public static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, time);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                foreach (var room in rooms.TickGames()) await broadcaster.BroadcastAsync(room);
            }
            catch (Exception e)
            {
                log.LogError(e, "Oyun saati başarısız oldu.");
            }
        }
    }
}
