using FunBox.Api.Auth;
using FunBox.Api.Data;

namespace FunBox.Api.Rooms;

public static class RoomEndpoints
{
    public static void MapRooms(this WebApplication app)
    {
        app.MapPost("/api/rooms", async (HttpContext http, AppDbContext db, RoomManager rooms, CancellationToken ct) =>
        {
            var user = await db.Users.FindAsync([http.User.UserId()], ct);
            if (user is null) return Results.Unauthorized();
            var room = rooms.Create(user.ToDto());
            return Results.Ok(new { code = room.Code });
        }).RequireAuthorization();
    }
}
