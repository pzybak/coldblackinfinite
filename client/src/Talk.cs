using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>One line heard since joining: on which channel (0 everybody, 1 the syndicate, 2 direct), who said it (their id where known, and name), the words, the game time it came, whether it was one's own, and whether it is the syndicate's own notice rather than a member speaking.</summary>
public record struct TalkLine(int Ch, string With, string Who, string Text, double At, bool Mine, bool Notice);

/// <summary>What has been said since joining, for the hub's Comms tab. Kept in memory only: never saved, and emptied whenever a game is loaded or joined (sim/Comms.cs keeps nothing either).</summary>
public class Talk
{
    public const int Everyone = 0, Syndicate = 1, Direct = 2;
    public readonly List<TalkLine> Lines = new();
    /// <summary>Direct messages not yet seen, by the other side's id.</summary>
    public readonly Dictionary<string, int> Unread = new();
    /// <summary>Counts every line added, so views know to catch up.</summary>
    public int Count;
    public void Clear() { Lines.Clear(); Unread.Clear(); Count++; }
    /// <summary>Adds a line as heard (the screenshot tour puts lines in by hand).</summary>
    public void Add(TalkLine l) { Lines.Add(l); if (Lines.Count > 400) Lines.RemoveAt(0); Count++; }
    /// <summary>A "chat" event: V 0 somebody on the open channel, 1 oneself there; 2 oneself on the syndicate's channel, -1 a member there or the syndicate's own notice (named for the syndicate alone).</summary>
    public void Chat(GameEvent e, double now, string? synName)
    {
        int i = e.Text.IndexOf('\n'); string who = i < 0 ? "" : e.Text[..i], text = e.Text[(i + 1)..]; int v = (int)e.V;
        if (v is 0 or 1) { Add(new(Everyone, "", who, text, now, v == 1, false)); return; }
        bool notice = synName != null && who == synName || !who.EndsWith(')'); if (!notice) { int k = who.LastIndexOf(" ("); if (k > 0) who = who[..k]; }
        Add(new(Syndicate, "", who, text, now, v == 2, notice));
    }
    /// <summary>A "dm" event (sim/Comms.cs): the other side's id and name, then the words; V 1 for one's own.</summary>
    public void Dm(GameEvent e, double now)
    {
        var f = e.Text.Split('\n', 3); if (f.Length < 3) return; bool mine = e.V > 0; Add(new(Direct, f[0], f[1], f[2], now, mine, false));
        if (!mine) Unread[f[0]] = Unread.GetValueOrDefault(f[0]) + 1;
    }
    public int UnreadAll => Unread.Values.Sum();
}
