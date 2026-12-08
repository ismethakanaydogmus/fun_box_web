namespace FunBox.Api.Rooms;

/// <summary>Receives sweep results so clients can be told (SignalR implementation in Realtime).</summary>
public interface IRoomEvents
{
    Task OnSweptAsync(SweepResult result);
}

public class NullRoomEvents : IRoomEvents
{
    public Task OnSweptAsync(SweepResult result) => Task.CompletedTask;
}

public class RoomCleanupService(RoomManager rooms, IRoomEvents events, TimeProvider time, ILogger<RoomCleanupService> log) : BackgroundService
{
    public static readonly TimeSpan Interval = TimeSpan.FromSeconds(15);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, time);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                var result = rooms.Sweep();
                if (result.Changed.Count > 0 || result.Closed.Count > 0) await events.OnSweptAsync(result);
            }
            catch (Exception e)
            {
                log.LogError(e, "Oda temizliği başarısız oldu.");
            }
        }
    }
}
