using System.Text.Json;

namespace FunBox.Api.Games.Tombala;

public sealed partial class TombalaSession
{
    private readonly HashSet<Guid> _participants = [];
    private readonly Dictionary<Guid, List<HashSet<int>>> _marks = [];
    private readonly List<int> _drawn = [];
    private int[] _order = [];

    private string? HandleDrawing(Guid userId, string action, JsonElement payload) => "Bilinmeyen işlem.";

    private TombalaDrawState DrawStateFor(Guid userId)
    {
        var participant = _participants.Contains(userId);
        var myCards = participant
            ? _cards[userId].Select((c, i) => new MarkedCard(c.Rows, [.. _marks[userId][i].Order()])).ToList()
            : [];
        return new TombalaDrawState([.. _drawn], participant, myCards, [], [], 0, 0, false);
    }
}
