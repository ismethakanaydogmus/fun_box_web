using FunBox.Api.Auth;
using FunBox.Api.Common;
using FunBox.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace FunBox.Api.Friends;

public record SendRequestBody(string? Username, int? Tag, Guid? UserId);

public static class FriendEndpoints
{
    public static void MapFriends(this WebApplication app)
    {
        var g = app.MapGroup("/api/friends").RequireAuthorization();

        g.MapGet("", (HttpContext http, FriendService friends, IPresenceReader presence) =>
            friends.ListAsync(http.User.UserId(), presence));

        g.MapPost("/requests", async (SendRequestBody body, HttpContext http, AppDbContext db, FriendService friends) =>
        {
            Guid? targetId = body.UserId;
            if (targetId is null && body.Username is not null && body.Tag is not null)
            {
                var norm = UsernameRules.Normalize(body.Username);
                targetId = await db.Users.Where(u => u.UsernameNormalized == norm && u.Tag == body.Tag)
                    .Select(u => (Guid?)u.Id).FirstOrDefaultAsync();
            }
            else if (targetId is not null && !await db.Users.AnyAsync(u => u.Id == targetId))
            {
                targetId = null;
            }
            if (targetId is null) return Results.NotFound(new ErrorResponse("Kullanıcı bulunamadı"));

            var result = await friends.SendAsync(http.User.UserId(), targetId.Value);
            return result == FriendRequestResult.Self
                ? Results.BadRequest(new ErrorResponse("Kendini ekleyemezsin"))
                : Results.Ok(new { result = result.ToString() });
        });

        g.MapPost("/requests/{id:guid}/accept", async (Guid id, HttpContext http, FriendService friends) =>
            await friends.AcceptAsync(http.User.UserId(), id) ? Results.NoContent() : Results.NotFound());

        g.MapPost("/requests/{id:guid}/decline", async (Guid id, HttpContext http, FriendService friends) =>
            await friends.DeclineAsync(http.User.UserId(), id) ? Results.NoContent() : Results.NotFound());

        g.MapDelete("/{friendId:guid}", async (Guid friendId, HttpContext http, FriendService friends) =>
            await friends.RemoveAsync(http.User.UserId(), friendId) ? Results.NoContent() : Results.NotFound());
    }
}
