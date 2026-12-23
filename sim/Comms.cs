namespace ColdBlack.Sim;

/// <summary>Chat: the open channel (everybody on the server, <see cref="Chat"/>), a syndicate's own channel (<see cref="SynChat"/>) and direct messages between two players. All of it is passed on as events the moment it is said and kept nowhere:
/// not in a save, not on the server (beyond the dedicated server's own log, server/Journal.cs), so every join starts with an empty history.
/// A direct message is a "dm" event: to the one it is for, V 0 and the text "SENDER_ID\nSENDER_NAME\nWORDS"; back to the sender, V 1 and "TO_ID\nTO_NAME\nWORDS". The first two lines are always the other side of the conversation.</summary>
public partial class World
{
    /// <summary>A direct message: only to a player online, never to oneself.</summary>
    void Direct(Player p, string to, string text)
    {
        text = new string((text ?? "").Where(c => !char.IsControl(c)).Take(MaxChat).ToArray()).Trim(); if (text == "") return;
        var q = Who(to ?? ""); if (q == p) { Tell(p, "That is you"); return; } if (q is not { Online: true }) { Tell(p, $"{q?.Name ?? "Nobody by that name"} is not on the server. Direct messages reach only players online"); return; }
        Event("dm", q.Id, 0, $"{p.Id}\n{p.Name}\n{text}"); Event("dm", p.Id, 1, $"{q.Id}\n{q.Name}\n{text}");
    }
}
