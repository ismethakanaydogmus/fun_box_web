using FunBox.Api.Auth;
using FunBox.Api.Data;
using FunBox.Api.Realtime;

namespace FunBox.Api.Rooms;

public static class RoomEndpoints
{
    public static void MapRooms(this WebApplication app)
    {
        app.MapPost("/api/rooms", async (HttpContext http, AppDbContext db, RoomManager rooms, RoomBroadcaster broadcaster, CancellationToken ct) =>
        {
            var user = await db.Users.FindAsync([http.User.UserId()], ct);
            if (user is null) return Results.Unauthorized();
            var previous = rooms.RoomOf(user.Id);
            var room = rooms.Create(user.ToDto());
            if (previous is not null && rooms.Get(previous) is { } old) await broadcaster.BroadcastAsync(old);
            return Results.Ok(new { code = room.Code });
        }).RequireAuthorization().RequireRateLimiting("rooms");
    }
}
